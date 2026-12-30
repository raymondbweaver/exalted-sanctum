using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {

        private int Jitter(AnimDef d)
        {
            return d.JitterMs == 0 ? d.PeriodMs : (d.PeriodMs - d.JitterMs) + (int)(2f * Random.value * d.JitterMs);
        }

        private int NextStart(AnimDef d, int now)
        {
            if (d.Sync && d.PeriodMs > 0) return (now / d.PeriodMs) * d.PeriodMs + d.PeriodMs;
            return now + Jitter(d);
        }

        private bool RunningFrame(WorldObject o, AnimDef d, int now)
        {
            var st = o.Frames;
            var frame = d.Frames[st.FrameId];
            while (now - st.FrameStart > frame.TimeMs)
            {
                if (st.FrameId >= d.Frames.Count - 1)
                {
                    if (d.Once) break;
                    return false;
                }
                st.FrameStart += frame.TimeMs;
                st.FrameId++;
                frame = d.Frames[st.FrameId];
                st.HasFrame = false;
            }
            if (!st.HasFrame)
            {
                st.Frame = frame.Textures[Random.Range(0, frame.Textures.Count)];
                st.HasFrame = true;
            }
            return true;
        }

        private static bool StyleFrame(WorldObject o, WorldObject.AnimState st, int now)
        {
            var d = o.StyleAnim;
            int total = 0;
            foreach (var f in d.Frames) total += f.TimeMs;
            int t = now - o.StyleAnimStartMs;
            if (t >= total)
            {
                if (o.StyleAnimPeriodMs <= 0 && total > 0 && (o.StyleAnimPlays <= 0 || t < (long)total * o.StyleAnimPlays)) t %= total;
                else if (o.StyleAnimPeriodMs > 0)
                {
                    if (t >= o.StyleAnimPeriodMs) { o.StyleAnimStartMs += o.StyleAnimPeriodMs; t -= o.StyleAnimPeriodMs; }
                    if (t >= total) return false;
                }
                else { o.StyleAnim = null; return false; }
            }
            int i = 0;
            while (i < d.Frames.Count - 1 && t >= d.Frames[i].TimeMs) { t -= d.Frames[i].TimeMs; i++; }
            var frame = d.Frames[i];
            if (!st.HasFrame || !frame.Textures.Contains(st.Frame))
            {
                st.Frame = frame.Textures[Random.Range(0, frame.Textures.Count)];
                st.HasFrame = true;
            }
            return true;
        }

        private void AnimateFrames(WorldObject o)
        {
            var defs = o.Info.Animations;
            int now = (int)(Time.time * 1000f);
            if (o.Frames == null)
            {
                o.Frames = new WorldObject.AnimState { Next = new int[defs.Count] };
                for (int i = 0; i < defs.Count; i++)
                    o.Frames.Next[i] = defs[i].Sync && defs[i].PeriodMs > 0 ? (now / defs[i].PeriodMs) * defs[i].PeriodMs : now + Jitter(defs[i]) + (int)(200f * Random.value);
            }
            var st = o.Frames;
            bool showing = o.StyleAnim != null && StyleFrame(o, st, now);
            if (!showing && st.Running >= 0)
            {
                showing = RunningFrame(o, defs[st.Running], now);
                if (!showing) st.Running = -1;
            }
            if (!showing)
            {
                for (int i = 0; i < defs.Count; i++)
                {
                    if (now <= st.Next[i]) continue;
                    int start = st.Next[i];
                    st.Next[i] = NextStart(defs[i], now);
                    if (defs[i].Prob.CompareTo(1f) != 0 && Random.value > defs[i].Prob) continue;
                    st.Running = i; st.FrameId = 0; st.FrameStart = start; st.HasFrame = false;
                    showing = RunningFrame(o, defs[i], now);
                    if (!showing) st.Running = -1;
                    break;
                }
            }

            if (o.Faces != null)
            {
                var sprite = sheets.Get(showing ? st.Frame : o.Info.TextureFor(o.Id));
                if (sprite != null) for (int k = 1; k < o.Faces.Length; k++) if (o.Faces[k] != null && o.Faces[k].sprite != sprite) o.Faces[k].sprite = sprite;
            }
            else if (o.ModelRenderer != null && o.Model != null && !string.IsNullOrEmpty(o.Info.Model))
            {
                var sprite = sheets.Get(showing ? st.Frame : o.Info.TextureFor(o.Id));
                if (sprite != null) o.ModelRenderer.sharedMaterial = ModelData.ModelMaterial(sprite.texture, o.Info.Model);
            }
            else if (o.Renderer != null && o.Renderer.sprite != null || o.Renderer != null && showing)
            {
                var sprite = showing ? sheets.Get(st.Frame, !o.Flat) : o.BaseSprite;
                if (sprite != null) ShowPicture(o, sprite);
            }
        }

        private static void TrackMovement(WorldObject o)
        {
            var d = o.Position - o.LastPos;
            o.LastPos = o.Position;
            if (d.sqrMagnitude < 1e-9f) return;
            float len = d.magnitude / (Mathf.Max(Time.deltaTime, 0.0001f) * 1000f);
            if (len > 0.05f) return;
            o.MoveLen = o.MoveLen > 0f ? Mathf.Lerp(o.MoveLen, len, 0.2f) : len;
            o.MoveVec = Vector2.Lerp(o.MoveVec.sqrMagnitude > 0f && Time.time - o.LastMoveTime < 0.12f ? o.MoveVec : d.normalized, d.normalized, 0.15f);
            o.MoveAngle = Mathf.Atan2(o.MoveVec.y, o.MoveVec.x);
            o.LastMoveTime = Time.time;
        }

        private static Sprite AnimFrame(WorldObject o) { return AnimFrameAt(o, (int)(Time.time * 1000f)); }

        internal static Sprite AnimFrameAt(WorldObject o, int now)
        {
            int action = CharAnim.Stand;
            float p = 0f;
            bool player = o.Info != null && o.Info.IsPlayer;
            if (now < o.AttackStartMs + o.AttackPeriodMs || now < o.AttackHoldUntilMs)
            {
                if (o.Info == null || !o.Info.DontFaceAttacks) o.Facing = o.AttackAngle;
                action = CharAnim.Attack;
                p = ((now - o.AttackStartMs) % o.AttackPeriodMs) / (float)o.AttackPeriodMs;
            }
            else if (now / 1000f - o.LastMoveTime < 0.12f)
            {
                if (o.Info == null || !o.Info.DontFaceMovement) o.Facing = o.MoveAngle;
                action = player ? CharAnim.PlayerWalk : CharAnim.Walk;
                float period = !player ? CharAnim.WalkPeriodMs(o.MoveLen) : o.WalkPeriodMs > 0f ? o.WalkPeriodMs : CharAnim.PlayerWalkPeriodMs(o.MoveLen);
                p = (now % period) / period;
            }
            return o.Anim.Pick(o.Facing + Yaw * Mathf.Deg2Rad, action, p, ref o.Sector);
        }

        public static bool Hallucinating;
        public static WorldView Current;
        private List<ObjectInfo> hallPool;

        private void Hallucinate(WorldObject o)
        {
            if (o.Renderer == null) return;
            if (hallPool == null)
            {
                hallPool = new List<ObjectInfo>();
                foreach (var info in data.Objects.Values)
                    if (info.Texture.IsValid && string.IsNullOrEmpty(info.Model) && !info.Static && !info.DrawOnGround && (info.IsEnemy || info.IsPlayer || info.Class == "Character")) hallPool.Add(info);
            }
            if (hallPool.Count == 0) return;
            if (o.HallSprite == null || Time.time > o.HallNext)
            {
                o.HallNext = Time.time + 0.8f + Random.value * 1.2f;
                var cur = o.Shown ?? o.Renderer.sprite;
                float want = cur != null && o.Info != null ? cur.bounds.size.x * o.Info.Scale : 0f;
                for (int tries = 0; tries < 25; tries++)
                {
                    var pick = hallPool[Random.Range(0, hallPool.Count)];
                    var sp = sheets.Get(pick.Texture.Sheet, pick.Texture.Index, true);
                    if (sp == null) continue;
                    float size = sp.bounds.size.x * pick.Scale;
                    if (want > 0f && Mathf.Abs(size - want) > want * 0.25f) continue;
                    o.HallSprite = sp; break;
                }
            }
            if (o.HallSprite != null && o.Shown != o.HallSprite) ShowPicture(o, o.HallSprite);
        }

        private static void ShowPicture(WorldObject o, Sprite sprite, int sunkRows = 0)
        {
            if (o.Flat || sprite == null)
            {
                o.Shown = null;
                if (o.Renderer.sprite == sprite) return;
                o.Renderer.sprite = sprite;
                o.Renderer.forceRenderingOff = Blank(sprite);
                return;
            }
            if (sprite == o.Shown && sunkRows == o.ShownSunk) return;
            o.Shown = sprite; o.ShownSunk = sunkRows;
            var drawn = Padded(sprite);
            if (sunkRows > 0) drawn = Sunk(drawn, sunkRows + Pad * TexelScale(sprite));
            o.Renderer.sprite = drawn;
            o.Renderer.forceRenderingOff = Blank(sprite);
            if (o.StyleShown != 0) o.LookApplied = false;
            var m = SpriteMaterial(sprite);
            if (o.Renderer.sharedMaterial != m) o.Renderer.sharedMaterial = m;
        }

        private static readonly Dictionary<int, Material> spriteMaterials = new Dictionary<int, Material>();
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
