using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        private static MaterialPropertyBlock flashBlock;
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor"), FlashAmountId = Shader.PropertyToID("_FlashAmount");

        private static int TexelScale(Sprite sp) { return Mathf.Max(1, Mathf.RoundToInt(sp.pixelsPerUnit / 8f)); }

        private static Material SpriteMaterial(Sprite sp) { return SpriteMaterial(TexelScale(sp)); }

        internal static Material ShotMaterial { get { return SpriteMaterial(1); } }

        private static Material SpriteMaterial(int scale)
        {
            int key = scale;
            Material m;
            if (spriteMaterials.TryGetValue(key, out m)) return m;
            var shader = Shader.Find("ExaltedSanctum/Sprite Outline");
            if (shader == null) { Debug.LogError("ExaltedSanctum/Sprite Outline shader is missing from the build"); shader = Shader.Find("Sprites/Default"); }
            m = new Material(shader);
            m.SetFloat("_TexelScale", scale);
            m.SetFloat("_FlashAmount", 0f);
            spriteMaterials[key] = m;
            return m;
        }

        private static readonly Dictionary<Sprite, bool> blank = new Dictionary<Sprite, bool>();

        internal static bool Blank(Sprite sp)
        {
            if (sp == null) return false;
            bool b;
            if (blank.TryGetValue(sp, out b)) return b;
            b = false;
            try
            {
                var t = sp.texture;
                var r = sp.textureRect;
                int w = t.width, x0 = Mathf.FloorToInt(r.x), y0 = Mathf.FloorToInt(r.y), x1 = Mathf.CeilToInt(r.xMax), y1 = Mathf.CeilToInt(r.yMax);
                if (t.format == TextureFormat.RGBA32 && t.isReadable)
                {
                    var px = t.GetPixelData<Color32>(0);
                    b = true;
                    for (int y = y0; y < y1 && b; y++)
                        for (int x = x0; x < x1; x++)
                            if (px[y * w + x].a != 0) { b = false; break; }
                }
            }
            catch (System.Exception) { b = false; }
            blank[sp] = b;
            return b;
        }

        private static readonly Dictionary<Sprite, Sprite> outlined = new Dictionary<Sprite, Sprite>();
        private static readonly Dictionary<Sprite, Sprite> padded = new Dictionary<Sprite, Sprite>();
        private static readonly Dictionary<Sprite, Sprite> halos = new Dictionary<Sprite, Sprite>();
        private static readonly Dictionary<KeyValuePair<Sprite, int>, Sprite> sunk = new Dictionary<KeyValuePair<Sprite, int>, Sprite>();

        private const int Pad = 2;

        private static Sprite Padded(Sprite sp)
        {
            Sprite result;
            if (padded.TryGetValue(sp, out result)) return result;
            int p = Pad * TexelScale(sp), w = (int)sp.rect.width, h = (int)sp.rect.height, bw = w + 2 * p, bh = h + 2 * p;
            var src = sp.texture.GetPixels((int)sp.rect.x, (int)sp.rect.y, w, h);
            var px = new Color[bw * bh];
            for (int y = 0; y < h; y++) System.Array.Copy(src, y * w, px, (y + p) * bw + p, w);
            result = PictureAtlas.Make(px, bw, bh, new Vector2((sp.pivot.x + p) / bw, (sp.pivot.y + p) / bh), sp.pixelsPerUnit, TexelScale(sp), FilterMode.Point, Color.clear,
                CharAnim.MovingFrames.Contains(sp));
            padded[sp] = result;
            if (CharAnim.Redyed == null) CharAnim.Redyed = Repad;
            return result;
        }

        private static void Repad(Sprite sp, Color[] px)
        {
            Sprite result;
            if (!padded.TryGetValue(sp, out result)) return;
            int p = Pad * TexelScale(sp), w = (int)sp.rect.width, h = (int)sp.rect.height;
            PictureAtlas.Rewrite(result, p, p, w, h, px.Length == w * h ? px : sp.texture.GetPixels((int)sp.rect.x, (int)sp.rect.y, w, h));
        }

        internal static Sprite OutlinedPicture(Sprite sp)
        {
            Sprite result;
            if (outlined.TryGetValue(sp, out result)) return result;
            int w = (int)sp.rect.width, h = (int)sp.rect.height;
            const int k = 4;
            int bw = w * k + 2, bh = h * k + 2;
            var src = sp.texture.GetPixels((int)sp.rect.x, (int)sp.rect.y, w, h);
            System.Func<int, int, bool> solid = (x, y) => x >= 0 && y >= 0 && x < bw - 2 && y < bh - 2 && src[(y / k) * w + x / k].a > 0f;
            var px = new Color[bw * bh];
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    int sx = x - 1, sy = y - 1;
                    if (solid(sx, sy)) px[y * bw + x] = src[(sy / k) * w + sx / k];
                    else if (solid(sx - 1, sy) || solid(sx + 1, sy) || solid(sx, sy - 1) || solid(sx, sy + 1)) px[y * bw + x] = new Color(0f, 0f, 0f, 0.64f);
                }
            var t = new Texture2D(bw, bh, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px);
            t.Apply(false, false);
            var pivot = new Vector2((sp.pivot.x * k + 1f) / bw, (sp.pivot.y * k + 1f) / bh);
            result = Sprite.Create(t, new Rect(0, 0, bw, bh), pivot, sp.pixelsPerUnit * k, 0, SpriteMeshType.FullRect);
            outlined[sp] = result;
            return result;
        }

        private static Sprite Halo(Sprite sp)
        {
            Sprite result;
            if (halos.TryGetValue(sp, out result)) return result;
            const float perUnit = 16f;
            const int pad = 7, radius = 2, passes = 2;
            int w = (int)sp.rect.width, h = (int)sp.rect.height;
            int sw = Mathf.CeilToInt(w / sp.pixelsPerUnit * perUnit), sh = Mathf.CeilToInt(h / sp.pixelsPerUnit * perUnit);
            int bw = sw + pad * 2, bh = sh + pad * 2;
            var src = sp.texture.GetPixels((int)sp.rect.x, (int)sp.rect.y, w, h);
            var a = new float[bw * bh];
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                    a[(y + pad) * bw + x + pad] = src[Mathf.Min(h - 1, y * h / sh) * w + Mathf.Min(w - 1, x * w / sw)].a;
            for (int pass = 0; pass < passes * 2; pass++)
            {
                int dx = pass % 2 == 0 ? 1 : 0, dy = 1 - dx;
                var b = new float[a.Length];
                for (int y = 0; y < bh; y++)
                    for (int x = 0; x < bw; x++)
                    {
                        float sum = 0f;
                        for (int r = -radius; r <= radius; r++)
                        {
                            int nx = x + dx * r, ny = y + dy * r;
                            if (nx >= 0 && ny >= 0 && nx < bw && ny < bh) sum += a[ny * bw + nx];
                        }
                        b[y * bw + x] = sum / (radius * 2 + 1);
                    }
                a = b;
            }
            var px = new Color[a.Length];
            for (int i = 0; i < a.Length; i++) px[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(a[i] * 2f));
            var pivot = new Vector2((sp.pivot.x / sp.pixelsPerUnit * perUnit + pad) / bw, (sp.pivot.y / sp.pixelsPerUnit * perUnit + pad) / bh);
            result = PictureAtlas.Make(px, bw, bh, pivot, perUnit, 1, FilterMode.Bilinear, new Color(1f, 1f, 1f, 0f));
            halos[sp] = result;
            return result;
        }

        private static Sprite Sunk(Sprite sp, int rows)
        {
            var key = new KeyValuePair<Sprite, int>(sp, rows);
            Sprite result;
            if (sunk.TryGetValue(key, out result)) return result;
            result = Sprite.Create(sp.texture, new Rect(sp.rect.x, sp.rect.y + rows, sp.rect.width, sp.rect.height - rows), new Vector2(0.5f, 0f), sp.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sunk[key] = result;
            return result;
        }

        public int OwnSinkLevel;
        public const int SinkMax = 18;
        private const float SinkFull = 0.25f, SinkMaskTop = 0.04f;

        internal int SinkOf(WorldObject o)
        {
            if (o.Info == null || FlyingNow(o) || o.Info.Static) return 0;
            if (noSink.Contains(Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y)))) return 0;
            var tile = GroundAt(o.Position.x, o.Position.y);
            int square = tile != null && tile.Sink ? (tile.Edge.IsValid ? 6 : 12) : 0;
            return square + (o.IsSelf ? OwnSinkLevel : Stat(o, StatsType.SinkOffset, 0));
        }

        internal static float SinkCutTiles(WorldObject o)
        {
            if (o.Shown == null || o.ShownSunk <= 0 || o.Go == null) return 0f;
            return o.ShownSunk / o.Shown.pixelsPerUnit * o.Go.transform.localScale.y;
        }

        internal static float SinkDepthOf(int sink) { return Mathf.Min(sink, SinkMax) * SinkFull / SinkMax; }

        private static int SinkRows(float depth, Sprite frame)
        {
            if (depth <= SinkMaskTop || frame == null) return 0;
            float texels = (depth - SinkMaskTop) * 8f / SpriteUnit;
            return Mathf.Min(Mathf.RoundToInt(texels * TexelScale(frame)), (int)frame.rect.height - 1);
        }

        private void UpdateGlow(WorldObject o)
        {
            int color = Stat(o, StatsType.Glowing, -1);
            if (color <= 0) { if (o.Glow != null) o.Glow.enabled = false; return; }
            if (o.Glow == null)
            {
                var g = new GameObject("glow");
                g.transform.SetParent(o.Go.transform, false);
                o.Glow = g.AddComponent<SpriteRenderer>();
            }
            o.Glow.enabled = true;
            if (color != o.GlowColor)
            {
                o.GlowColor = color;
                o.Glow.color = new Color(((color >> 16) & 255) / 255f, ((color >> 8) & 255) / 255f, (color & 255) / 255f, 0.3f);
            }
            if (o.Renderer.sprite != null) o.Glow.sprite = Halo(o.Renderer.sprite);
            o.Glow.sortingOrder = o.Renderer.sortingOrder - 2;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
