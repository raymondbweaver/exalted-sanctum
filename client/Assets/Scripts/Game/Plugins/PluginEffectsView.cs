using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class PluginEffectsView
    {
        private const int GroundLayer = WorldView.ShadowOrder - 9, AboveLayer = 30000;
        private const float ShakeReach = 0.3f;

        private sealed class Drawing
        {
            public PluginEffectShape Shape;
            public float SparksDue;
            public readonly List<SpriteRenderer> Pictures = new List<SpriteRenderer>();
        }

        private static readonly PluginEffectList list = Make();
        private static readonly Stack<PluginEffectShape> freeShapes = new Stack<PluginEffectShape>();
        private static readonly Stack<SpriteRenderer> freePictures = new Stack<SpriteRenderer>();
        private static readonly HashSet<string> said = new HashSet<string>();
        private static SheetLibrary sheets;
        private static Transform root;
        private static Color tint = Color.clear;
        private static float tintUntil = -1f;
        private static Vector2 shakeGoal, shakeAt;
        private static float shakeNext;

        public static Vector3 Shake { get; private set; }

        private static PluginEffectList Make() { return new PluginEffectList { Ended = Release }; }
        private static long Now { get { return (long)(Time.realtimeSinceStartupAsDouble * 1000.0); } }

        internal static void On(PluginEffectPacket p, SheetLibrary library, WorldObject me)
        {
            sheets = library;
            long now = Now;
            string wrong = p.Message == null ? p.Wrong : list.Take(p.Message, now);
            if (wrong != null) { Say("dropped: " + wrong); return; }
            var e = p.Message.Effect;
            if (e == null) return;
            if (e.Kind.Id == PluginEffectRules.Sound) Sound(e, me);
            else if (e.Pictures > 0 && !sheets.Has(e.Content)) Say("the sheet " + e.Content + " is not here");
        }

        private static void Say(string what)
        {
            if (said.Count < 50 && said.Add(what)) Debug.LogWarning("[effects] " + what);
        }

        private static void Sound(PluginEffect e, WorldObject me)
        {
            if (e.AgeMs > PluginEffectRules.SoundLateMs || !InReach(e, me)) return;
            if (!AudioManager.Play(e.Content.ToLowerInvariant(), e["volume"])) Say("the sound " + e.Content + " is not here");
        }

        private static bool InReach(PluginEffect e, WorldObject me)
        {
            float range = e["range"];
            Vector2 at;
            if (range <= 0f) return true;
            if (!Where(e.On, e.X, e.Y, out at)) at = new Vector2(e.X, e.Y);
            return me != null && (me.Position - at).sqrMagnitude <= range * range;
        }

        private static bool Where(int on, float x, float y, out Vector2 at)
        {
            at = new Vector2(x, y);
            if (on == 0) return true;
            var o = WorldView.Current != null ? WorldView.Current.Find(on) : null;
            if (o == null || o.Go == null || o.Dead) return false;
            at = o.Position;
            return true;
        }

        internal static void Clear()
        {
            list.Clear();
            tint = Color.clear;
            Shake = Vector3.zero;
            shakeAt = Vector2.zero;
        }

        internal static void SwapPlugins() { Clear(); said.Clear(); }

        internal static void Draw(Transform world, WorldObject me, float dt)
        {
            if (list.Alive.Count == 0 && tint.a <= 0f && Shake.sqrMagnitude <= 0f) return;
            if (root == null) { root = new GameObject("Plugin effects").transform; root.SetParent(world, false); }
            long now = Now;
            list.Tick(now);
            float shake = 0f;
            var wanted = Color.clear;
            for (int i = 0; i < list.Alive.Count; i++)
            {
                var r = list.Alive[i];
                var e = r.Effect;
                float age = r.Age(now);
                switch (e.Kind.Id)
                {
                    case PluginEffectRules.Picture: case PluginEffectRules.Group: DrawPictures(r, age); break;
                    case PluginEffectRules.Tint:
                        float strength = e["strength"] * e.Faded(age);
                        if (strength > wanted.a) { wanted = Rgb(e["color"]); wanted.a = strength; }
                        break;
                    case PluginEffectRules.Shake: if (InReach(e, me)) shake = Mathf.Max(shake, e["strength"]); break;
                    case PluginEffectRules.Sound: break;
                    case PluginEffectRules.Throw: DrawThrow(r, age, dt); break;
                    default: DrawShape(r, age); break;
                }
            }
            ShowTint(wanted, dt);
            ShakeBy(shake, dt);
        }

        internal static Color Rgb(float colour)
        {
            int c = (int)colour;
            return new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, 1f);
        }

        private static void ShowTint(Color wanted, float dt)
        {
            float step = 1000f / 300f * dt;
            if (wanted.a > 0f)
            {
                if (tint.a <= 0f) { tint = wanted; tint.a = 0f; }
                tint.r = Mathf.MoveTowards(tint.r, wanted.r, step); tint.g = Mathf.MoveTowards(tint.g, wanted.g, step); tint.b = Mathf.MoveTowards(tint.b, wanted.b, step);
            }
            tint.a = Mathf.MoveTowards(tint.a, wanted.a, Particles.ScreenTintMax * step);
            if (tint.a <= 0f) return;
            if (Time.time < Particles.ScreenTintEnd && !Mathf.Approximately(Particles.ScreenTintEnd, tintUntil)) return;
            Particles.ScreenTint = tint;
            Particles.ScreenTintEnd = tintUntil = Time.time + 0.1f;
        }

        private static void ShakeBy(float strength, float dt)
        {
            if (strength <= 0f) { Shake = Vector3.zero; shakeAt = Vector2.zero; return; }
            if (Time.time >= shakeNext) { shakeGoal = Random.insideUnitCircle * (ShakeReach * strength); shakeNext = Time.time + Random.Range(0.001f, 0.0683f); }
            shakeAt = Vector2.Lerp(shakeGoal, shakeAt, Mathf.Exp(-20f * dt));
            Shake = new Vector3(shakeAt.x, shakeAt.y, 0f);
        }

        private static Drawing DrawingOf(PluginEffectList.Running r)
        {
            var d = r.Drawn as Drawing;
            if (d == null) r.Drawn = d = new Drawing();
            return d;
        }

        private static void DrawShape(PluginEffectList.Running r, float age)
        {
            var d = DrawingOf(r);
            var e = r.Effect;
            Vector2 at, end = Vector2.zero;
            bool there = Where(e.On, e.X, e.Y, out at) && (!e.Kind.Ends || Where(e.EndOn, e.EndX, e.EndY, out end));
            if (!there) { if (d.Shape != null) d.Shape.Show(false); return; }
            if (d.Shape == null) d.Shape = freeShapes.Count > 0 ? freeShapes.Pop() : new PluginEffectShape(root);
            d.Shape.Show(true);
            d.Shape.Draw(e, age, at, end, e.Kind.Ends ? AboveLayer : GroundLayer + (e.Id & 7));
        }

        private static void DrawThrow(PluginEffectList.Running r, float age, float dt)
        {
            var d = DrawingOf(r);
            var e = r.Effect;
            Vector2 from, to;
            d.SparksDue += dt * 60f;
            if (d.SparksDue < 1f || WorldView.Current == null || !Where(e.On, e.X, e.Y, out from) || !Where(e.EndOn, e.EndX, e.EndY, out to)) return;
            d.SparksDue = Mathf.Min(d.SparksDue - 1f, 1f);
            float height, t = e.Flown(age, out height);
            WorldView.Current.Fx.Spark(Vector2.Lerp(from, to, t), e["size"] * (height + 1f), 0.4f, Rgb(e["color"]), height, 1f);
        }

        private static void DrawPictures(PluginEffectList.Running r, float age)
        {
            var d = DrawingOf(r);
            var e = r.Effect;
            Vector2 at;
            bool group = e.Kind.Id == PluginEffectRules.Group, there = Where(e.On, e.X, e.Y, out at);
            int layer = (int)e["layer"];
            float size = e["size"] + (group ? 0f : e["grow"] * (age / e.Ms)), turned = group ? 0f : e["angle"] + e["turn"] * age / 1000f, height = e["height"];
            bool standing = layer == PluginEffectRules.LayerStanding && !(group ? e.Is("outward") : Mathf.Abs(e["turn"]) > 0.001f || Mathf.Abs(e["angle"]) > 0.001f);
            var sprite = there && size > 0f ? sheets.Get(e.Content, e.Cell(age), standing) : null;
            var colour = Rgb(e["color"]);
            colour.a = e["opacity"] * e.Faded(age);
            var rot = layer == PluginEffectRules.LayerGround ? Quaternion.identity : WorldView.CamRotation;
            var scale = Vector3.one * (size / 100f * WorldView.SpriteUnit);
            for (int i = 0; i < e.Pictures; i++)
            {
                if (i == d.Pictures.Count) d.Pictures.Add(Picture());
                var sr = d.Pictures[i];
                if (sr.enabled != (sprite != null)) sr.enabled = sprite != null;
                if (sprite == null) continue;
                var spot = at;
                float angle = turned;
                if (group) { float x, y; e.Member(i, age, out x, out y, out angle); spot += new Vector2(x, y); }
                var w = WorldView.ToWorld(spot);
                sr.sprite = sprite;
                sr.color = colour;
                sr.sortingOrder = layer == PluginEffectRules.LayerGround ? GroundLayer + (e.Id & 7) : layer == PluginEffectRules.LayerAbove ? AboveLayer : WorldView.DepthOrder(w) + 2;
                w.z = -height;
                sr.transform.SetPositionAndRotation(w, rot * Quaternion.Euler(0f, 0f, -angle));
                sr.transform.localScale = scale;
            }
        }

        private static SpriteRenderer Picture()
        {
            SpriteRenderer sr = null;
            while (sr == null && freePictures.Count > 0) sr = freePictures.Pop();
            if (sr == null)
            {
                sr = new GameObject("plugin picture").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(root, false);
                sr.enabled = false;
            }
            return sr;
        }

        private static void Release(PluginEffectList.Running r)
        {
            var d = r.Drawn as Drawing;
            r.Drawn = null;
            if (d == null) return;
            if (d.Shape != null) { d.Shape.Show(false); freeShapes.Push(d.Shape); }
            foreach (var sr in d.Pictures) { if (sr == null) continue; sr.enabled = false; sr.sprite = null; freePictures.Push(sr); }
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
