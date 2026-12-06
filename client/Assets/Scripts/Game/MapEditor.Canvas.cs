using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class MapEditor
    {
        private const int Px = 16, ChunkTiles = 32, MaxChunks = 96;
        private const float RegionAlpha = 0x5F / 255f;
        private const float PicturesFrom = 8f;
        private static readonly float[] Zooms = { 0.25f, 0.5f, 1f, 2f, 3f, 4f, 6f, 8f, 12f, 16f, 24f, 32f, 48f };

        private sealed class Chunk { public Texture2D Tex; public Color32[] Pixels; public int W, H; public bool Dirty; public int Used; }
        private readonly Dictionary<int, Chunk> chunks = new Dictionary<int, Chunk>();
        private Texture2D overview;
        private Color32[] overviewPixels;
        private bool overviewDirty;

        private readonly Dictionary<string, Color32[]> groundPictures = new Dictionary<string, Color32[]>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Color32[]> objectPictures = new Dictionary<string, Color32[]>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Color32> groundColours = new Dictionary<string, Color32>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Color32> objectColours = new Dictionary<string, Color32>(StringComparer.OrdinalIgnoreCase);
        private static readonly Color32 Void = new Color32(0, 0, 0, 255), Unknown = new Color32(255, 0, 255, 255);
        private Color32[] placeholder;

        private float zoom = 16f;
        private Vector2 view;
        private bool fitPending = true;
        private Rect canvas;

        private Sprite SpriteOf(TextureRef t) { return t.IsValid ? sheets.Get(t.Sheet, t.Index) : null; }

        private static Color32[] Fit(Sprite s)
        {
            if (s == null) return null;
            var tex = s.texture;
            Color32[] src;
            try { src = tex.GetPixels32(); } catch (Exception) { return null; }
            int w = tex.width, h = tex.height;
            float k = Mathf.Min((float)Px / w, (float)Px / h);
            int dw = Mathf.Max(1, Mathf.RoundToInt(w * k)), dh = Mathf.Max(1, Mathf.RoundToInt(h * k)), ox = (Px - dw) / 2, oy = (Px - dh) / 2;
            var px = new Color32[Px * Px];
            for (int y = 0; y < dh; y++)
                for (int x = 0; x < dw; x++)
                    px[(oy + y) * Px + ox + x] = src[Mathf.Min(h - 1, (int)(y / k)) * w + Mathf.Min(w - 1, (int)(x / k))];
            return px;
        }

        private static Color32 Average(Color32[] px)
        {
            long r = 0, g = 0, b = 0, n = 0;
            foreach (var c in px) if (c.a >= 128) { r += c.r; g += c.g; b += c.b; n++; }
            return n == 0 ? Unknown : new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
        }

        private Color32[] GroundPicture(string id)
        {
            Color32[] px;
            if (groundPictures.TryGetValue(id, out px)) return px;
            GroundInfo g;
            px = groundsById.TryGetValue(id, out g) ? Fit(SpriteOf(g.Texture)) : null;
            groundPictures[id] = px;
            return px;
        }

        private Color32[] ObjectPicture(string id)
        {
            Color32[] px;
            if (objectPictures.TryGetValue(id, out px)) return px;
            ObjectInfo o;
            px = data.ObjectsById.TryGetValue(id, out o) ? Fit(SpriteOf(o.Texture)) : null;
            objectPictures[id] = px;
            return px;
        }

        private Color32[] Placeholder()
        {
            if (placeholder != null) return placeholder;
            placeholder = new Color32[Px * Px];
            for (int y = 2; y < Px - 2; y++)
                for (int x = 2; x < Px - 2; x++) placeholder[y * Px + x] = ((x / 3 + y / 3) & 1) == 0 ? Unknown : new Color32(40, 0, 40, 255);
            return placeholder;
        }

        private Color32 GroundColour(string id)
        {
            Color32 c;
            if (groundColours.TryGetValue(id, out c)) return c;
            GroundInfo g;
            if (!groundsById.TryGetValue(id, out g)) c = Unknown;
            else if (g.HasMapColor) c = new Color32(g.MapColor.r, g.MapColor.g, g.MapColor.b, 255);
            else { var px = GroundPicture(id); c = px == null ? Unknown : Average(px); }
            groundColours[id] = c;
            return c;
        }

        private Color32 ObjectColour(string id)
        {
            Color32 c;
            if (objectColours.TryGetValue(id, out c)) return c;
            ObjectInfo o;
            if (!data.ObjectsById.TryGetValue(id, out o)) c = Unknown;
            else if (o.HasMapColor) c = new Color32(o.MapColor.r, o.MapColor.g, o.MapColor.b, 255);
            else { var px = ObjectPicture(id); c = px == null ? Unknown : Average(px); }
            objectColours[id] = c;
            return c;
        }

        internal static Color32 RegionColour(string id)
        {
            if (id == "Spawn") return new Color32(40, 230, 60, 255);
            int n = Array.IndexOf(JmCatalog.Regions, (id ?? "").Replace('_', ' '));
            if (n < 0) return Unknown;
            Color c = Color.HSVToRGB((0.09f + n * 0.381966f) % 1f, 0.85f, 1f);
            return new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), 255);
        }

        private static Color32 Blend(Color32 a, Color32 b, float t)
        {
            return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), 255);
        }

        private Color32 TileColour(int i)
        {
            var c = Void;
            if (shown[Ground] && map.Ground[i] != null) c = GroundColour(map.Ground[i]);
            if (shown[Objects] && map.Object[i] != null) c = ObjectColour(map.Object[i]);
            if (shown[Regions] && map.Region[i] != null) c = Blend(c, RegionColour(map.Region[i]), RegionAlpha);
            return c;
        }

        private void BakeTile(Chunk ch, int x, int y)
        {
            int i = map.Index(x, y);
            int lx = x % ChunkTiles, ly = y % ChunkTiles, ox = lx * Px, oy = (ch.H - 1 - ly) * Px, rowW = ch.W * Px;
            Color32[] g = null, o = null;
            if (shown[Ground] && map.Ground[i] != null) g = GroundPicture(map.Ground[i]) ?? Placeholder();
            if (shown[Objects] && map.Object[i] != null) o = ObjectPicture(map.Object[i]) ?? Placeholder();
            bool hasRegion = shown[Regions] && map.Region[i] != null;
            var rc = hasRegion ? RegionColour(map.Region[i]) : Void;
            for (int py = 0; py < Px; py++)
                for (int px = 0; px < Px; px++)
                {
                    int k = py * Px + px;
                    var c = g != null && g[k].a >= 128 ? g[k] : Void;
                    if (o != null && o[k].a >= 128) c = o[k];
                    c.a = 255;
                    if (hasRegion) c = Blend(c, rc, RegionAlpha);
                    ch.Pixels[(oy + py) * rowW + ox + px] = c;
                }
        }

        private Chunk GetChunk(int cx, int cy)
        {
            int key = cy * 1000 + cx;
            Chunk ch;
            if (chunks.TryGetValue(key, out ch)) return ch;
            if (chunks.Count >= MaxChunks) DropOldChunks();
            ch = new Chunk { W = Mathf.Min(ChunkTiles, map.Width - cx * ChunkTiles), H = Mathf.Min(ChunkTiles, map.Height - cy * ChunkTiles) };
            ch.Pixels = new Color32[ch.W * Px * ch.H * Px];
            ch.Tex = new Texture2D(ch.W * Px, ch.H * Px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < ch.H; y++)
                for (int x = 0; x < ch.W; x++) BakeTile(ch, cx * ChunkTiles + x, cy * ChunkTiles + y);
            ch.Dirty = true;
            chunks[key] = ch;
            return ch;
        }

        private void DropOldChunks()
        {
            var keys = new List<int>(chunks.Keys);
            keys.Sort((a, b) => chunks[a].Used.CompareTo(chunks[b].Used));
            for (int n = 0; n < keys.Count && chunks.Count > MaxChunks * 3 / 4; n++)
            {
                if (chunks[keys[n]].Used == Time.frameCount) break;
                UnityEngine.Object.Destroy(chunks[keys[n]].Tex);
                chunks.Remove(keys[n]);
            }
        }

        private void ClearChunks()
        {
            foreach (var ch in chunks.Values) UnityEngine.Object.Destroy(ch.Tex);
            chunks.Clear();
        }

        private void Rebake()
        {
            ClearChunks();
            if (overview == null || overview.width != map.Width || overview.height != map.Height)
            {
                if (overview != null) UnityEngine.Object.Destroy(overview);
                overview = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                overviewPixels = new Color32[map.Width * map.Height];
            }
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++) overviewPixels[(map.Height - 1 - y) * map.Width + x] = TileColour(map.Index(x, y));
            overviewDirty = true;
        }

        private void TileChanged(int i)
        {
            int x = i % map.Width, y = i / map.Width;
            overviewPixels[(map.Height - 1 - y) * map.Width + x] = TileColour(i);
            overviewDirty = true;
            Chunk ch;
            if (chunks.TryGetValue((y / ChunkTiles) * 1000 + x / ChunkTiles, out ch)) { BakeTile(ch, x, y); ch.Dirty = true; }
        }

        private void MapReplaced() { Rebake(); fitPending = true; }

        private float K { get { return UnityEngine.Screen.height / DeathUi.CanvasH; } }

        private void FitView()
        {
            zoom = Zooms[0];
            foreach (var z in Zooms) if (z <= 32f && map.Width * z <= canvas.width && map.Height * z <= canvas.height) zoom = z;
            view = new Vector2(map.Width / 2f - canvas.width / 2f / zoom, map.Height / 2f - canvas.height / 2f / zoom);
        }

        private void ZoomAt(Vector2 local, int dir)
        {
            int n = Array.IndexOf(Zooms, zoom);
            if (n < 0) n = 9;
            n = Mathf.Clamp(n + dir, 0, Zooms.Length - 1);
            var under = view + local / zoom;
            zoom = Zooms[n];
            view = under - local / zoom;
        }

        private Vector2 TileAt(Vector2 mouse) { return view + (mouse - canvas.position) / zoom; }

        internal Vector2 TileCentreOnScreen(int x, int y) { return canvas.position + (new Vector2(x + 0.5f, y + 0.5f) - view) * zoom; }
        internal float Zoom { get { return zoom; } set { zoom = value; } }

        private Rect TileRect(float x, float y, float w, float h) { return new Rect((x - view.x) * zoom, (y - view.y) * zoom, w * zoom, h * zoom); }

        private void DrawMapPicture()
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = K;
            if (zoom * k >= PicturesFrom)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(view.x / ChunkTiles)), y0 = Mathf.Max(0, Mathf.FloorToInt(view.y / ChunkTiles));
                int x1 = Mathf.Min((map.Width - 1) / ChunkTiles, Mathf.FloorToInt((view.x + canvas.width / zoom) / ChunkTiles));
                int y1 = Mathf.Min((map.Height - 1) / ChunkTiles, Mathf.FloorToInt((view.y + canvas.height / zoom) / ChunkTiles));
                for (int cy = y0; cy <= y1; cy++)
                    for (int cx = x0; cx <= x1; cx++)
                    {
                        var ch = GetChunk(cx, cy);
                        ch.Used = Time.frameCount;
                        if (ch.Dirty) { ch.Tex.SetPixels32(ch.Pixels); ch.Tex.Apply(false, false); ch.Dirty = false; }
                        GuiBatch.DrawTexture(HudArt.Snap(TileRect(cx * ChunkTiles, cy * ChunkTiles, ch.W, ch.H)), ch.Tex);
                    }
            }
            else
            {
                if (overviewDirty) { overview.SetPixels32(overviewPixels); overview.Apply(false, false); overviewDirty = false; }
                GuiBatch.DrawTexture(HudArt.Snap(TileRect(0, 0, map.Width, map.Height)), overview);
            }
            float line = 1f / k;
            if (grid && zoom * k >= 5f)
            {
                int gx0 = Mathf.Max(0, Mathf.CeilToInt(view.x)), gx1 = Mathf.Min(map.Width, Mathf.FloorToInt(view.x + canvas.width / zoom));
                int gy0 = Mathf.Max(0, Mathf.CeilToInt(view.y)), gy1 = Mathf.Min(map.Height, Mathf.FloorToInt(view.y + canvas.height / zoom));
                var top = TileRect(0, 0, map.Width, map.Height);
                for (int x = gx0; x <= gx1; x++) Fill(new Rect((x - view.x) * zoom, top.y, line, top.height), new Color(1f, 1f, 1f, x % 8 == 0 ? 0.3f : 0.13f));
                for (int y = gy0; y <= gy1; y++) Fill(new Rect(top.x, (y - view.y) * zoom, top.width, line), new Color(1f, 1f, 1f, y % 8 == 0 ? 0.3f : 0.13f));
            }
            Outline(TileRect(0, 0, map.Width, map.Height), new Color(1f, 1f, 1f, 0.55f), line);
        }

        private static void Outline(Rect r, Color c, float t)
        {
            Fill(new Rect(r.x - t, r.y - t, r.width + 2 * t, t), c);
            Fill(new Rect(r.x - t, r.yMax, r.width + 2 * t, t), c);
            Fill(new Rect(r.x - t, r.y, t, r.height), c);
            Fill(new Rect(r.xMax, r.y, t, r.height), c);
        }

        private static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GuiBatch.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
