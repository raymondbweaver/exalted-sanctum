using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class PictureAtlas
    {
        private sealed class Page { public Texture2D Tex; public int Key, X, Y, RowHeight; public long Used; public int Count; public bool Dirty; public int SX, SY, SRow; }

        private static readonly List<Page> pages = new List<Page>();
        private static bool hooked;
        public const bool ShotBandOff = false;

        private const int PageSize = 512, ShotPageSize = 1024, ShotRows = 512, Gap = 2;
        private static Page shotPage;
        private static bool Band { get { return !ShotBandOff; } }

        public static Sprite Make(Color[] px, int w, int h, Vector2 pivot, float pixelsPerUnit, int align, FilterMode filter, Color clear, bool moving = false)
        {
            int key = align * 4 + (moving ? 2 : 0) + (filter == FilterMode.Point ? 0 : 1);
            int cw = Up(w, align), ch = Up(h, align);
            Page p = null;
            for (int i = pages.Count - 1; i >= 0; i--) if (pages[i].Key == key) { p = pages[i]; break; }
            if (p != null && p.X + cw > p.Tex.width) { p.X = 0; p.Y += p.RowHeight; p.RowHeight = 0; }
            if (p == null || p.X + cw > p.Tex.width || p.Y + ch > p.Tex.height)
            {
                bool shared = key == 4 && Band;
                int size = Up(Mathf.Max(moving ? 256 : align > 1 ? 1024 : shared ? ShotPageSize : PageSize, cw, ch), align);
                if (shared && (cw > ShotPageSize || ch > ShotPageSize - ShotRows - Gap) && size == ShotPageSize) size += 1;
                p = NewPage(key, size, filter, clear);
            }
            int x0 = p.X, y0 = p.Y;
            p.X += cw; p.RowHeight = Mathf.Max(p.RowHeight, ch);
            p.Tex.SetPixels(x0, y0, w, h, px);
            p.Used += (long)w * h; p.Count++;
            p.Dirty = true;
            if (!hooked) { hooked = true; Camera.onPreCull += cam => Flush(); }
            return Sprite.Create(p.Tex, new Rect(x0, y0, w, h), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        public static void Rewrite(Sprite s, int x, int y, int w, int h, Color[] px)
        {
            var t = s.texture;
            t.SetPixels((int)s.rect.x + x, (int)s.rect.y + y, w, h, px);
            for (int i = 0; i < pages.Count; i++) if (pages[i].Tex == t) { pages[i].Dirty = true; return; }
            t.Apply(false, false);
        }

        private static readonly int ShotBandId = Shader.PropertyToID("_ShotBand");

        private static Page NewPage(int key, int size, FilterMode filter, Color clear)
        {
            bool band = key == 4 && size == ShotPageSize && Band;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = filter, wrapMode = TextureWrapMode.Clamp };
            var fill = new Color32[size * size];
            Color32 c = clear;
            for (int i = 0; i < fill.Length; i++) fill[i] = c;
            t.SetPixels32(fill);
            var p = new Page { Tex = t, Key = key, Dirty = true };
            pages.Add(p);
            if (band)
            {
                p.Y = ShotRows + Gap;
                shotPage = p;
                Shader.SetGlobalVector(ShotBandId, new Vector4(ShotPageSize, ShotPageSize, ShotRows, 0f));
            }
            return p;
        }

        public static Texture2D ShotPage
        {
            get
            {
                return shotPage != null ? shotPage.Tex : null;
            }
        }

        public static Sprite Shot(Sprite sp)
        {
            var p = shotPage;
            if (p == null || sp == null) return null;
            var tex = sp.texture;
            var r = sp.textureRect;
            int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height), sx = Mathf.RoundToInt(r.x), sy = Mathf.RoundToInt(r.y);
            if (tex == null || w <= 0 || h <= 0 || w + 2 > ShotPageSize || h + 2 > ShotRows || tex.format != TextureFormat.RGBA32 || tex.mipmapCount != 1
                || sp.packed || r.width.CompareTo((float)w) != 0 || r.height.CompareTo((float)h) != 0 || sp.rect != r) return null;
            if (p.SX + w + 2 > ShotPageSize) { p.SX = 0; p.SY += p.SRow; p.SRow = 0; }
            if (p.SY + h + 2 > ShotRows)
            {
                p = NewPage(4, ShotPageSize, FilterMode.Point, Color.clear);
            }
            int x0 = p.SX, y0 = p.SY, bw = w + 2, bh = h + 2, tw = tex.width;
            p.SX += bw; p.SRow = Mathf.Max(p.SRow, bh);
            if (!tex.isReadable) return null;
            var src = tex.GetPixelData<Color32>(0);
            var px = new Color32[bw * bh];
            for (int y = 0; y < bh; y++)
            {
                int ty = sy + Mathf.Clamp(y - 1, 0, h - 1);
                for (int x = 0; x < bw; x++) px[y * bw + x] = src[ty * tw + sx + Mathf.Clamp(x - 1, 0, w - 1)];
            }
            p.Tex.SetPixels32(x0, y0, bw, bh, px);
            p.Dirty = true;
            if (!hooked) { hooked = true; Camera.onPreCull += cam => Flush(); }
            return Sprite.Create(p.Tex, new Rect(x0 + 1, y0 + 1, w, h), new Vector2(sp.pivot.x / w, sp.pivot.y / h), sp.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private static int Up(int n, int align) { return (n + align - 1) / align * align; }

        private static void Flush()
        {
            for (int i = 0; i < pages.Count; i++)
            {
                if (!pages[i].Dirty) continue;
                pages[i].Dirty = false;
                pages[i].Tex.Apply(false, false);
            }
        }

        public static string Report()
        {
            var parts = new List<string>();
            foreach (var p in pages)
                parts.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "x{0} {1}{5} {2}x{2} {3} pictures {4:0}% full", p.Key / 4, p.Key % 2 == 0 ? "point" : "bilinear",
                    p.Tex.width, p.Count, 100.0 * p.Used / ((double)p.Tex.width * p.Tex.height), ((p.Key & 2) != 0 ? " moving" : "") + (p == shotPage || p.SY + p.SRow > 0 ? " (shots band " + (p.SY + p.SRow) + " of " + ShotRows + " rows)" : "")));
            return pages.Count + " pages" + (parts.Count > 0 ? ": " + string.Join(", ", parts.ToArray()) : "");
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
