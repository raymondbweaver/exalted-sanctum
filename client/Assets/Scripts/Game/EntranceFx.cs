using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class EntranceFx
    {
        public struct Piece
        {
            public bool Square;
            public bool Bar;
            public float BarWidth, BarHeight, Across;
            public string Sheet;
            public int Cell, Width, Height;
            public Color Color;
            public Vector2 Ground;
            public float Z;
            public float Size;
        }

        private const float BeamDrop = 21.8f, BeamPower = 1.25f, Frame = 1f / 30f;
        private static readonly float BeamTop = BeamDrop * Mathf.Pow(EntranceRules.BeamFall, BeamPower);
        private static readonly float[] BeamWidths = { 0.10f, 0.15f, 0.21f, 0.26f, 0.48f, 0.83f, 1.30f, 1.39f, 1.33f, 1.78f };
        private const float TipLength = 1.2f, StepLength = 0.8f;
        private const float GhostWidth = 2.15f, GhostBottom = 6.9f, GhostAlpha = 0.5f;
        private const float Retreat = 2f * Frame, RetreatFrom = 3.7f;
        internal const float BeamShowAt = 1f / 3f, BeamOpaqueAt = 0.5f;

        public static void Sample(EntranceDef def, float t, List<Piece> into)
        {
            if (def == null || t < 0f) return;
            if (def.BeamColor >= 0 && t < EntranceRules.BeamFall + Retreat)
            {
                int first = into.Count;
                Beam(def, t, into);
                if (def.BeamRise)
                    for (int i = first; i < into.Count; i++) { var p = into[i]; p.Z = -(p.Z + p.BarHeight); p.Across = -p.Across; into[i] = p; }
            }
            if (def.Animated != null && t < def.AnimatedTime && def.Animated.Cells.Length > 0)
                into.Add(new Piece
                {
                    Sheet = def.Animated.Sheet, Cell = def.Animated.CellAt(t), Width = def.Animated.Width, Height = def.Animated.Height,
                    Color = new Color(1f, 1f, 1f, t < def.Animated.Times[0] ? 1f : def.Intensity), Z = def.BottomOffset / 10f, Size = 100f
                });
            float flown = (t - EntranceRules.BurstDelay) * def.BurstSpeed;
            if (def.Burst != null && def.Burst.Cells.Length > 0 && flown >= 0f && flown <= def.BurstDistance)
            {
                for (int i = 0; i < def.BurstCount; i++)
                {
                    float a = 2f * Mathf.PI * i / def.BurstCount;
                    into.Add(new Piece
                    {
                        Sheet = def.Burst.Sheet, Cell = def.Burst.CellAt(t - EntranceRules.BurstDelay), Width = def.Burst.Width, Height = def.Burst.Height,
                        Color = Color.white, Ground = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * flown, Size = 100f
                    });
                }
            }
        }

        public static float Arrival(EntranceDef def, float t, out bool white)
        {
            white = false;
            if (def == null || t < 0f || t >= def.Length) return 1f;
            float back = t - def.ReturnAt;
            if (back < 0f) return 0f;
            if (back >= EntranceRules.WhiteTime) return 1f;
            white = true;
            return Mathf.Max(0.01f, EntranceRules.WhiteGrow(back / EntranceRules.WhiteTime));
        }

        public static bool Waiting(WorldObject o)
        {
            int type;
            return o.Entrance == null && o.Stats.TryGetValue(StatsType.EntranceArriving, out type) && type != EntranceRules.Default;
        }

        public static bool Arriving(WorldObject o, ref float fade, ref float pop)
        {
            if (o.Entrance == null) { if (!Waiting(o)) return false; fade = 0f; return true; }
            float t = Time.time - o.EntranceStart;
            if (t >= o.Entrance.Length) { o.Entrance = null; return Waiting(o); }
            bool white;
            float show = Arrival(o.Entrance, t, out white);
            if (show <= 0f) { fade = 0f; return true; }
            pop *= show;
            return false;
        }

        public static bool Hiding(WorldObject o)
        {
            if (o.Entrance == null) return Waiting(o);
            bool white;
            return Arrival(o.Entrance, Time.time - o.EntranceStart, out white) < 1f || white;
        }

        public static float SoundAt(EntranceDef def)
        {
            return def != null && def.BeamColor >= 0 ? EntranceRules.BeamFall - 0.13f : AudioManager.EntranceSoundDelay;
        }

        public static Vector2 Reach(EntranceDef def)
        {
            float up = 1f, out_ = 0.5f;
            if (def == null) return new Vector2(out_, up);
            if (def.BeamColor >= 0) { up = Mathf.Max(up, 3.8f); out_ = Mathf.Max(out_, 1.3f); }
            if (def.Animated != null) { up = Mathf.Max(up, (def.Animated.Height + def.BottomOffset) / 10f); out_ = Mathf.Max(out_, def.Animated.Width / 20f); }
            if (def.Burst != null) out_ = Mathf.Max(out_, def.BurstDistance + def.Burst.Width / 20f);
            return new Vector2(out_, up);
        }

        private static readonly Dictionary<string, Sprite> cut = new Dictionary<string, Sprite>();

        public static Sprite Picture(SheetLibrary sheets, string sheet, int cell, int w, int h, bool standing = true)
        {
            string key = sheet + "#" + cell + "#" + w + "x" + h + (standing ? "s" : "");
            Sprite sp;
            if (cut.TryGetValue(key, out sp)) return sp;
            var whole = sheets.Get(sheet, cell);
            if (whole != null)
            {
                var r = whole.textureRect;
                w = Mathf.Clamp(w, 1, (int)r.width); h = Mathf.Clamp(h, 1, (int)r.height);
                sp = Sprite.Create(whole.texture, new Rect(r.x + Mathf.Floor((r.width - w) / 2f), r.y, w, h), standing ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f),
                    whole.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
            cut[key] = sp;
            return sp;
        }

        private static readonly Dictionary<Sprite, Texture2D> whites = new Dictionary<Sprite, Texture2D>();

        public static Texture2D White(Sprite sp)
        {
            Texture2D tex;
            if (sp == null) return null;
            if (whites.TryGetValue(sp, out tex)) return tex;
            try
            {
                var r = sp.textureRect;
                var px = sp.texture.GetPixels32();
                int w = (int)r.width, h = (int)r.height, tw = sp.texture.width;
                var shape = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        shape[y * w + x] = new Color32(255, 255, 255, px[((int)r.y + y) * tw + (int)r.x + x].a);
                tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                tex.SetPixels32(shape); tex.Apply();
            }
            catch (UnityException) { tex = null; }
            whites[sp] = tex;
            return tex;
        }

        private static float Rand(int i, int salt)
        {
            uint h = (uint)(i * 374761393 + salt * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }

        private static float BeamWidth(float before)
        {
            float f = Mathf.Clamp(before / Frame, 0f, BeamWidths.Length - 1);
            int i = Mathf.Min((int)f, BeamWidths.Length - 2);
            return Mathf.Lerp(BeamWidths[i], BeamWidths[i + 1], f - i);
        }

        private static void Beam(EntranceDef def, float t, List<Piece> into)
        {
            if (t < BeamShowAt) return;
            float u = Mathf.Clamp01((t - BeamShowAt) / (BeamOpaqueAt - BeamShowAt));
            var c = new Color(((def.BeamColor >> 16) & 255) / 255f, ((def.BeamColor >> 8) & 255) / 255f, (def.BeamColor & 255) / 255f, u * u * (3f - 2f * u));
            float before = EntranceRules.BeamFall - t;
            if (before < 0f)
            {
                float top = RetreatFrom * (1f + before / Retreat);
                if (top > 0f) Bar(into, c, 0f, top, BeamWidths[0], 0f);
                return;
            }
            float tip = BeamDrop * Mathf.Pow(before, BeamPower), w = BeamWidth(before), tipW = Mathf.Min(w, 0.08f + 1.1f * before);
            int step = (int)(t / Frame);
            float wander = (Rand(step, 5) - 0.5f) * 0.8f * Mathf.Clamp01((before - 0.13f) / 0.17f);
            Bar(into, c, tip, TipLength, tipW, 0f);
            Bar(into, c, tip + TipLength, StepLength, Mathf.Min(w, 2f * tipW), wander / 2f);
            Bar(into, c, tip + TipLength + StepLength, BeamTop - tip - TipLength - StepLength, w, wander);
            if (before > 0.2f)
            {
                var faint = c; faint.a *= GhostAlpha;
                Bar(into, faint, GhostBottom, BeamTop - GhostBottom, GhostWidth * (0.8f + 0.2f * Rand(step, 6)), (Rand(step, 7) - 0.5f) * 0.8f);
            }
        }

        private static void Bar(List<Piece> into, Color c, float from, float length, float width, float across)
        {
            if (length <= 0f || width <= 0f) return;
            into.Add(new Piece { Bar = true, Color = c, Z = from, BarHeight = length, BarWidth = width, Across = across });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
