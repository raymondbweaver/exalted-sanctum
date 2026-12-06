using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class ExaltUi
    {
        private static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        private static Texture2D diamond;

        public static Texture2D Tex(string name)
        {
            Texture2D t;
            if (cache.TryGetValue(name, out t) && t != null) return t;
            t = null;
            try
            {
                string path = "UI/" + name + ".png";
                if (AssetFiles.Exists(path))
                {
                    t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    t.LoadImage(AssetFiles.ReadBytes(path));
                    t.name = name;
                    GuiAtlas.Allow(t);
                }
            }
            catch (System.Exception) { t = null; }
            cache[name] = t;
            return t;
        }

        public static void Draw(Rect r, string name, Color tint)
        {
            var t = Tex(name);
            if (t == null) return;
            var old = GUI.color; GUI.color = tint;
            GuiBatch.DrawTexture(r, t, ScaleMode.StretchToFill);
            GUI.color = old;
        }

        public static void Slice(Rect r, string name, float left, float top, float right, float bottom, float scale, Color tint, bool fillCenter = true)
        {
            var t = Tex(name);
            if (t == null) return;
            float w = t.width, h = t.height;
            float l = left * scale, tp = top * scale, rt = right * scale, b = bottom * scale;
            if (l + rt > r.width) { float k = r.width / (l + rt); l *= k; rt *= k; }
            if (tp + b > r.height) { float k = r.height / (tp + b); tp *= k; b *= k; }
            float[] xs = sliceXs, ys = sliceYs, us = sliceUs, vs = sliceVs;
            xs[0] = r.x; xs[1] = r.x + l; xs[2] = r.xMax - rt; xs[3] = r.xMax;
            ys[0] = r.y; ys[1] = r.y + tp; ys[2] = r.yMax - b; ys[3] = r.yMax;
            HudArt.SnapEdges(xs, ys);
            us[0] = 0f; us[1] = left / w; us[2] = 1f - right / w; us[3] = 1f;
            vs[0] = 1f; vs[1] = 1f - top / h; vs[2] = bottom / h; vs[3] = 0f;
            var old = GUI.color; GUI.color = tint;
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                {
                    if (!fillCenter && i == 1 && j == 1) continue;
                    var dst = new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]);
                    if (dst.width <= 0f || dst.height <= 0f) continue;
                    var uv = new Rect(us[i], vs[j + 1], us[i + 1] - us[i], vs[j] - vs[j + 1]);
                    GuiBatch.DrawTextureWithTexCoords(dst, t, uv);
                }
            GUI.color = old;
        }

        private static readonly float[] sliceXs = new float[4], sliceYs = new float[4], sliceUs = new float[4], sliceVs = new float[4];

        public static void Diamond(Rect r, Color c)
        {
            if (diamond == null)
            {
                const int n = 11;
                diamond = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        diamond.SetPixel(x, y, Mathf.Abs(x - 5) + Mathf.Abs(y - 5) <= 5 ? Color.white : new Color(1, 1, 1, 0));
                diamond.Apply();
                GuiAtlas.Allow(diamond);
            }
            var old = GUI.color; GUI.color = c;
            GuiBatch.DrawTexture(r, diamond);
            GUI.color = old;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
