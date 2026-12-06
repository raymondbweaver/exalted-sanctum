using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class PictureAtlas
    {
        private sealed class Page { public Texture2D Tex; public int Key, X, Y, RowHeight; public long Used; public int Count; public bool Dirty; }

        private static readonly List<Page> pages = new List<Page>();
        private static bool hooked;

        public static Sprite Make(Color[] px, int w, int h, Vector2 pivot, float pixelsPerUnit, int align, FilterMode filter, Color clear, bool moving = false)
        {
            int key = align * 4 + (moving ? 2 : 0) + (filter == FilterMode.Point ? 0 : 1);
            int cw = Up(w, align), ch = Up(h, align);
            Page p = null;
            for (int i = pages.Count - 1; i >= 0; i--) if (pages[i].Key == key) { p = pages[i]; break; }
            if (p != null && p.X + cw > p.Tex.width) { p.X = 0; p.Y += p.RowHeight; p.RowHeight = 0; }
            if (p == null || p.X + cw > p.Tex.width || p.Y + ch > p.Tex.height)
            {
                int size = Up(Mathf.Max(moving ? 256 : align > 1 ? 1024 : 512, cw, ch), align);
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = filter, wrapMode = TextureWrapMode.Clamp };
                var fill = new Color32[size * size];
                Color32 c = clear;
                for (int i = 0; i < fill.Length; i++) fill[i] = c;
                t.SetPixels32(fill);
                p = new Page { Tex = t, Key = key, Dirty = true };
                pages.Add(p);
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
                    p.Tex.width, p.Count, 100.0 * p.Used / ((double)p.Tex.width * p.Tex.height), (p.Key & 2) != 0 ? " moving" : ""));
            return pages.Count + " pages" + (parts.Count > 0 ? ": " + string.Join(", ", parts.ToArray()) : "");
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
