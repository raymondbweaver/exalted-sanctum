using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class TileAtlas
    {
        private const int Size = 512, Gutter = 1;

        private sealed class Page { public Texture2D Tex; public Color32[] Px; public int X, Y, RowHeight, DirtyFrom, DirtyTo; public bool Dirty, Uploaded; }

        private const int StripRows = 32;
        private static readonly Texture2D[] strips = new Texture2D[Size / StripRows];
        private static bool? copies;

        private static readonly List<Page> pages = new List<Page>();
        private static bool hooked;

        public static Sprite Make(Color[] px, int w, int h, float pixelsPerUnit)
        {
            int cw = w + 2 * Gutter, ch = h + 2 * Gutter;
            var p = pages.Count > 0 ? pages[pages.Count - 1] : null;
            if (p != null && p.X + cw > Size) { p.X = 0; p.Y += p.RowHeight; p.RowHeight = 0; }
            if (p == null || p.Y + ch > Size)
            {
                p = new Page { Tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }, Px = new Color32[Size * Size] };
                pages.Add(p);
            }
            int x0 = p.X + Gutter, y0 = p.Y + Gutter;
            p.X += cw; p.RowHeight = Mathf.Max(p.RowHeight, ch);
            for (int y = -Gutter; y < h + Gutter; y++)
                for (int x = -Gutter; x < w + Gutter; x++)
                    p.Px[(y0 + y) * Size + x0 + x] = px[Mathf.Clamp(y, 0, h - 1) * w + Mathf.Clamp(x, 0, w - 1)];
            if (!p.Dirty) { p.DirtyFrom = y0 - Gutter; p.DirtyTo = y0 + h + Gutter; }
            else { p.DirtyFrom = Mathf.Min(p.DirtyFrom, y0 - Gutter); p.DirtyTo = Mathf.Max(p.DirtyTo, y0 + h + Gutter); }
            p.Dirty = true;
            if (!hooked) { hooked = true; Camera.onPreCull += c => Flush(); }
            return Sprite.Create(p.Tex, new Rect(x0, y0, w, h), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private static void Flush()
        {
            for (int i = 0; i < pages.Count; i++)
            {
                var p = pages[i];
                if (!p.Dirty) continue;
                p.Dirty = false;
                if (!p.Uploaded || !CanCopy())
                {
                    p.Tex.SetPixels32(p.Px);
                    p.Tex.Apply(false, false);
                    p.Uploaded = true;
                    continue;
                }
                var own = p.Tex.GetPixelData<Color32>(0);
                for (int band = p.DirtyFrom / StripRows; band * StripRows < p.DirtyTo; band++)
                {
                    var strip = strips[band];
                    if (strip == null) strips[band] = strip = new Texture2D(Size, StripRows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    var data = strip.GetPixelData<Color32>(0);
                    Unity.Collections.NativeArray<Color32>.Copy(p.Px, band * StripRows * Size, data, 0, StripRows * Size);
                    Unity.Collections.NativeArray<Color32>.Copy(p.Px, band * StripRows * Size, own, band * StripRows * Size, StripRows * Size);
                    strip.Apply(false, false);
                    Graphics.CopyTexture(strip, 0, 0, 0, 0, Size, StripRows, p.Tex, 0, 0, 0, band * StripRows);
                }
            }
        }

        private static bool CanCopy()
        {
            if (copies == null) copies = SystemInfo.copyTextureSupport != UnityEngine.Rendering.CopyTextureSupport.None
                && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            return copies.Value;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
