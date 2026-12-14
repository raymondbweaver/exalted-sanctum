using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class Dye
    {
        public const int Scale = 5;

        public sealed class Motion
        {
            public int Type, Speed;
            public float PivotX, PivotY;
        }

        public const int AnimatedBit = 0x800000;

        public static Dictionary<int, Motion> Motions { get; } = new Dictionary<int, Motion>();

        public static void Use(Dictionary<int, Motion> motions)
        {
            Motions.Clear();
            foreach (var kv in motions) Motions[kv.Key] = kv.Value;
        }

        public static bool Moves(int id) { return id != 0 && Motions.ContainsKey(id); }

        private sealed class Cloth
        {
            public Color[] Pixels;
            public int W, H;
            public Motion Motion;
            public float Time = float.NaN, Cos, Sin;
        }

        private static bool Clear(Color[] px)
        {
            for (int i = 0; i < px.Length; i++) if (px[i].a > 0f) return false;
            return true;
        }

        private static Color[] Trim(Color[] px, ref int w, ref int h)
        {
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x].a > 0f) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
            if (x0 == 0 && y0 == 0 && x1 == w - 1 && y1 == h - 1) return px;
            int tw = x1 - x0 + 1, th = y1 - y0 + 1;
            var cut = new Color[tw * th];
            for (int y = 0; y < th; y++) for (int x = 0; x < tw; x++) cut[y * tw + x] = px[(y0 + y) * w + x0 + x];
            w = tw; h = th;
            return cut;
        }

        private static readonly Dictionary<int, Cloth> cloths = new Dictionary<int, Cloth>();
        private static SheetLibrary clothsFrom;

        private static Cloth Find(SheetLibrary sheets, int id)
        {
            if (sheets != clothsFrom) { cloths.Clear(); clothsFrom = sheets; }
            Cloth c;
            if (!cloths.TryGetValue(id, out c)) cloths[id] = c = Read(sheets, id);
            return c;
        }

        private static Cloth Read(SheetLibrary sheets, int id)
        {
            int kind = (id >> 24) & 0xFF, low = id & 0xFFFFFF;
            if (kind == 1) return new Cloth { W = 1, H = 1, Pixels = new[] { (Color)new Color32((byte)(low >> 16), (byte)(low >> 8), (byte)low, 255) } };
            if (kind != 4 && kind != 5 && kind != 9 && kind != 10) return null;
            string sheet = "textile" + kind + "x" + kind;
            var sp = sheets.Get(sheet, low & ~AnimatedBit);
            var px = sp != null ? sp.texture.GetPixels() : null;
            if (px == null || Clear(px))
            {
                sp = sheets.Get(sheet + "Big", low & ~AnimatedBit);
                if (sp == null) return null;
                px = sp.texture.GetPixels();
            }
            int w = sp.texture.width, h = sp.texture.height;
            px = Trim(px, ref w, ref h);
            Motion m;
            Motions.TryGetValue(id, out m);
            return new Cloth { W = w, H = h, Pixels = px, Motion = m };
        }

        private static float Frac(float v) { return v - Mathf.Floor(v); }

        private static Color Sample(Cloth c, float sx, float sy, int rectW, int rectH, float time)
        {
            var m = c.Motion;
            if (m != null)
            {
                float a = time * 0.1f * m.Speed;
                if (m.Type == 1) sx += a;
                else if (m.Type == 2) sy += a;
                else if (m.Type == 3)
                {
                    if (c.Time.CompareTo(time) != 0) { c.Time = time; c.Cos = Mathf.Cos(a); c.Sin = Mathf.Sin(a); }
                    float px = m.PivotX + 0.4f, py = m.PivotY + 0.35f, dx = sx - px, dy = sy - py;
                    sx = px + dx * c.Cos + dy * c.Sin;
                    sy = py + dy * c.Cos - dx * c.Sin;
                }
            }
            int x = Mathf.Min(c.W - 1, (int)(Frac(sx * rectW * Scale / c.W) * c.W));
            int y = Mathf.Min(c.H - 1, (int)(Frac(sy * rectH * Scale / c.H) * c.H));
            return c.Pixels[y * c.W + x];
        }

        public static Color[] Apply(SheetLibrary sheets, Color[] picture, Color[] mask, int w, int h, int tex1, int tex2, float time = 0f, int originX = 0, int rectW = 0)
        {
            return ApplyInto(null, sheets, picture, mask, w, h, tex1, tex2, time, originX, rectW);
        }

        public static Color[] ApplyInto(Color[] result, SheetLibrary sheets, Color[] picture, Color[] mask, int w, int h, int tex1, int tex2, float time = 0f, int originX = 0, int rectW = 0)
        {
            Cloth c1 = Find(sheets, tex1), c2 = Find(sheets, tex2);
            if (rectW <= 0) rectW = w;
            int bw = w * Scale, bh = h * Scale;
            if (result == null || result.Length != bw * bh) result = new Color[bw * bh];
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    int i = (y / Scale) * w + x / Scale;
                    Color c = picture[i], m = mask[i];
                    if (m.a > 0f)
                    {
                        Cloth cloth = m.r > 0f ? c1 : m.g > 0f ? c2 : null;
                        float shade = m.r > 0f ? m.r : m.g;
                        if (cloth != null)
                        {
                            var d = Sample(cloth, (x - originX * Scale + 0.5f) / (rectW * Scale), (y + 0.5f) / bh, rectW, h, time);
                            c = new Color(d.r * shade, d.g * shade, d.b * shade, c.a);
                        }
                    }
                    result[y * bw + x] = c;
                }
            return result;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
