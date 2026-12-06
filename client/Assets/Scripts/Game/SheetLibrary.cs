using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    [Serializable]
    public class SheetDef
    {
        public string name, file, mask, kind, facing;
        public int cellW, cellH, sheetW, sheetH;
        public int walkFrames;
        public int[] standSteps;
    }

    [Serializable]
    internal class SheetList { public SheetDef[] items; }

    public sealed class SheetLibrary
    {
        private readonly Dictionary<string, SheetDef> defs = new Dictionary<string, SheetDef>();
        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly string folder;

        private struct CellKey
        {
            public readonly string Sheet; public readonly int Index, A, B, Kind;
            public CellKey(string sheet, int index, int a, int b, int kind) { Sheet = sheet; Index = index; A = a; B = b; Kind = kind; }
        }
        private sealed class CellKeys : IEqualityComparer<CellKey>
        {
            public bool Equals(CellKey x, CellKey y) { return x.Index == y.Index && x.A == y.A && x.B == y.B && x.Kind == y.Kind && string.Equals(x.Sheet, y.Sheet, StringComparison.Ordinal); }
            public int GetHashCode(CellKey k) { unchecked { return (((k.Sheet != null ? k.Sheet.GetHashCode() : 0) * 31 + k.Index) * 31 + k.A) * 31 + k.B * 7 + k.Kind; } }
        }
        private readonly Dictionary<CellKey, Sprite> cells = new Dictionary<CellKey, Sprite>(new CellKeys());
        private const int CellPlain = 0, CellStanding = 1, CellPicture = 2, CellShinyPicture = 3;

        private sealed class Moving
        {
            public Color[] Pixels, Mask, Dyed;
            public int W, H, Tex1, Tex2;
            public float Baked;
        }
        private readonly Dictionary<Sprite, Moving> moving = new Dictionary<Sprite, Moving>();

        public const float ShineTime = 0.5f;
        private readonly Dictionary<int, Sprite> sweeps = new Dictionary<int, Sprite>();

        public SheetLibrary()
        {
            folder = "Sheets";
            var json = AssetFiles.ReadText(folder + "/sheets.json");
            var list = JsonUtility.FromJson<SheetList>("{\"items\":" + json + "}");
            foreach (var d in list.items) defs[d.name] = d;
            var heightsFile = folder + "/sprite-heights.txt";
            if (AssetFiles.Exists(heightsFile))
                foreach (var line in AssetFiles.ReadLines(heightsFile))
                {
                    var f = line.Split(' ');
                    int index, h;
                    if (f.Length == 3 && int.TryParse(f[1], out index) && int.TryParse(f[2], out h)) heights[f[0] + "#" + index] = h;
                }
        }

        private readonly Dictionary<string, int> heights = new Dictionary<string, int>();

        public int Height(string sheet, int index)
        {
            int h;
            if (heights.TryGetValue(sheet + "#" + index, out h)) return h;
            SheetDef def;
            return defs.TryGetValue(sheet, out def) ? def.cellH : 0;
        }

        public bool Has(string sheet) { return defs.ContainsKey(sheet); }

        public Texture2D ShinyBadge { get { return GetTexture("shiny_item_icon.png"); } }

        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte[]> prefetched = new System.Collections.Concurrent.ConcurrentDictionary<string, byte[]>();
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> loadedFiles = new System.Collections.Concurrent.ConcurrentDictionary<string, bool>();

        public void PrefetchFiles()
        {
            var files = new List<KeyValuePair<string, string>>();
            var seen = new HashSet<string>();
            foreach (var d in defs.Values)
                foreach (var f in new[] { d.file, d.mask })
                {
                    if (string.IsNullOrEmpty(f) || !seen.Add(f)) continue;
                    var path = AssetFiles.PlainPath(folder + "/" + f);
                    if (path != null) files.Add(new KeyValuePair<string, string>(f, path));
                }
            if (files.Count == 0) return;
            var worker = new System.Threading.Thread(() =>
            {
                foreach (var f in files)
                {
                    if (loadedFiles.ContainsKey(f.Key)) continue;
                    try { prefetched[f.Key] = System.IO.File.ReadAllBytes(f.Value); } catch (Exception) { }
                }
            }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Sheet files" };
            worker.Start();
        }

        private readonly Queue<string> ahead = new Queue<string>();
        private readonly HashSet<string> aheadQueued = new HashSet<string>();
        private const int AheadMaxTexels = 1024 * 1024;
        internal static readonly bool NoAhead = false;

        public void DecodeAhead(string sheet)
        {
            SheetDef def;
            if (NoAhead || string.IsNullOrEmpty(sheet) || !defs.TryGetValue(sheet, out def)) return;
            DecodeFileAhead(def.file);
            DecodeFileAhead(def.mask);
        }

        public void DecodeFileAhead(string file)
        {
            if (NoAhead || string.IsNullOrEmpty(file) || textures.ContainsKey(file) || !sheetFiles.Contains(file)) return;
            if (aheadQueued.Add(file)) ahead.Enqueue(file);
        }

        private HashSet<string> sheetFilesMade;
        private HashSet<string> sheetFiles
        {
            get
            {
                if (sheetFilesMade != null) return sheetFilesMade;
                sheetFilesMade = new HashSet<string>();
                foreach (var d in defs.Values) { if (!string.IsNullOrEmpty(d.file)) sheetFilesMade.Add(d.file); if (!string.IsNullOrEmpty(d.mask)) sheetFilesMade.Add(d.mask); }
                return sheetFilesMade;
            }
        }

        public HashSet<string> NeededFiles;
        private bool decodingAhead;

        public void DecodeAheadStep(long budget)
        {
            if (ahead.Count == 0) return;
            long began = System.Diagnostics.Stopwatch.GetTimestamp();
            while (ahead.Count > 0)
            {
                var f = ahead.Dequeue();
                if (textures.ContainsKey(f) || TooBigAhead(f)) continue;
                decodingAhead = true;
                try { GetTexture(f); }
                finally { decodingAhead = false; }
                if (System.Diagnostics.Stopwatch.GetTimestamp() - began > budget) return;
            }
        }

        public bool DecodingAhead { get { return ahead.Count > 0; } }

        private bool TooBigAhead(string file)
        {
            byte[] bytes;
            if (!prefetched.TryGetValue(file, out bytes) || bytes == null)
            {
                bytes = AssetFiles.ReadBytes(folder + "/" + file);
                if (bytes != null) prefetched[file] = bytes;
            }
            if (bytes == null || bytes.Length < 24) return false;
            long w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19], h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            return w * h > AheadMaxTexels;
        }

        private Texture2D GetTexture(string file)
        {
            Texture2D tex;
            if (textures.TryGetValue(file, out tex)) return tex;
            loadedFiles[file] = true;
            if (NeededFiles != null && !decodingAhead) NeededFiles.Add(file);
            byte[] bytes;
            bool early = prefetched.TryRemove(file, out bytes);
            if (!early) bytes = AssetFiles.ReadBytes(folder + "/" + file);
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(bytes, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            textures[file] = tex;
            return tex;
        }

        public Color[][] GetCharCells(string sheet, int index, out int cellW, out int cellH, out bool downFirst, out bool threeSteps)
        {
            cellW = cellH = 0; downFirst = threeSteps = false;
            SheetDef def;
            if (!defs.TryGetValue(sheet, out def) || def.kind != "char" || def.sheetW <= 0) return null;
            cellW = def.cellW; cellH = def.cellH; downFirst = def.facing == "down"; threeSteps = def.walkFrames >= 3;
            return CutCells(GetTexture(def.file), def, index);
        }

        public bool StandFirst(string sheet, int index, int row)
        {
            SheetDef def;
            return defs.TryGetValue(sheet, out def) && def.standSteps != null && Array.IndexOf(def.standSteps, index * 4 + row) >= 0;
        }

        public Color[][] GetCharMaskCells(string sheet, int index)
        {
            SheetDef def;
            if (!defs.TryGetValue(sheet, out def) || def.kind != "char" || def.sheetW <= 0 || string.IsNullOrEmpty(def.mask)) return null;
            return CutCells(GetTexture(def.mask), def, index);
        }

        public Texture2D GetSheet(string sheet, out int cellW, out int cellH)
        {
            SheetDef def;
            cellW = cellH = 0;
            if (!defs.TryGetValue(sheet, out def)) return null;
            cellW = def.cellW; cellH = def.cellH;
            return GetTexture(def.file);
        }

        private static Color[][] CutCells(Texture2D tex, SheetDef def, int index)
        {
            int cellW = def.cellW, cellH = def.cellH;
            int perRow = Math.Max(1, tex.width / def.sheetW);
            int left = (index % perRow) * def.sheetW, top = (index / perRow) * def.sheetH;
            int cols = def.sheetW / cellW, rows = def.sheetH / cellH;
            var cells = new Color[cols * rows][];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int x = left + c * cellW, y = tex.height - (top + (r + 1) * cellH);
                    if (x < 0 || y < 0 || x + cellW > tex.width || y + cellH > tex.height) return null;
                    cells[r * cols + c] = tex.GetPixels(x, y, cellW, cellH);
                }
            return cells;
        }

        public Sprite Picture(ObjectInfo info)
        {
            var t = info.Texture;
            bool dyed = info.Mask.IsValid && (info.Tex1 != 0 || info.Tex2 != 0);
            if (!dyed && !info.IsShiny) return Get(t.Sheet, t.Index);
            var cellKey = new CellKey(t.Sheet, t.Index, info.Tex1, info.Tex2, info.IsShiny ? CellShinyPicture : CellPicture);
            Sprite sp;
            if (cells.TryGetValue(cellKey, out sp)) return sp;
            sp = MakePicture(info, dyed);
            cells[cellKey] = sp;
            return sp;
        }

        private Sprite MakePicture(ObjectInfo info, bool dyed)
        {
            var t = info.Texture;
            var key = t.Sheet + "#" + t.Index + "#" + info.Tex1 + "#" + info.Tex2 + (info.IsShiny ? "#shines" : "");
            Sprite sp;
            if (sprites.TryGetValue(key, out sp)) return sp;
            Sprite plain = Get(t.Sheet, t.Index), mask = dyed ? Get(info.Mask.Sheet, info.Mask.Index) : null;
            sp = plain;
            bool maskFits = plain != null && mask != null && plain.texture.width == mask.texture.width && plain.texture.height == mask.texture.height;
            if (plain != null && (maskFits || info.IsShiny))
            {
                int w = plain.texture.width, h = plain.texture.height, bw = w * Dye.Scale, bh = h * Dye.Scale;
                Color[] px = plain.texture.GetPixels(), mp = maskFits ? mask.texture.GetPixels() : null;
                var big = new Texture2D(bw, bh, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                big.SetPixels(mp != null ? Dye.Apply(this, px, mp, w, h, info.Tex1, info.Tex2, Time.time) : Enlarged(px, w, h));
                big.Apply(false, false);
                sp = Sprite.Create(big, new Rect(0, 0, bw, bh), new Vector2(0.5f, 0.5f), 8 * Dye.Scale, 0, SpriteMeshType.FullRect);
                if (mp != null && (Dye.Moves(info.Tex1) || Dye.Moves(info.Tex2)))
                    moving[sp] = new Moving { Pixels = px, Mask = mp, W = w, H = h, Tex1 = info.Tex1, Tex2 = info.Tex2, Baked = Time.time };
                else GuiAtlas.Allow(big);
            }
            sprites[key] = sp;
            return sp;
        }

        private static Color[] Enlarged(Color[] px, int w, int h)
        {
            int bw = w * Dye.Scale, bh = h * Dye.Scale;
            var big = new Color[bw * bh];
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++) big[y * bw + x] = px[(y / Dye.Scale) * w + x / Dye.Scale];
            return big;
        }

        public void Animate(Sprite s)
        {
            Moving m;
            if (s == null || !moving.TryGetValue(s, out m) || m.Baked == Time.time) return;
            m.Baked = Time.time;
            m.Dyed = Dye.ApplyInto(m.Dyed, this, m.Pixels, m.Mask, m.W, m.H, m.Tex1, m.Tex2, Time.time);
            s.texture.SetPixels(m.Dyed);
            s.texture.Apply(false, false);
        }

        public Sprite Swept(Sprite s, int slot, float t)
        {
            if (s == null || t < 0f || t >= ShineTime) return s;
            int w = s.texture.width, h = s.texture.height;
            Sprite copy;
            if (!sweeps.TryGetValue(slot, out copy) || copy.texture.width != w || copy.texture.height != h)
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                copy = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                sweeps[slot] = copy;
            }
            var px = s.texture.GetPixels();
            Shine(px, w, h, t / ShineTime);
            copy.texture.SetPixels(px);
            copy.texture.Apply(false, false);
            return copy;
        }

        private static void Shine(Color[] px, int w, int h, float p)
        {
            float cx = (1f - 2f * p) * w / 2f, cy = (1f - 2f * p) * h / 2f, k = Mathf.Sqrt(0.5f);
            float halfLong = 0.75f * w, halfThick = 0.125f * w;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (px[y * w + x].a <= 0.001f) continue;
                    float dx = x + 0.5f - w / 2f - cx, dy = y + 0.5f - h / 2f - cy;
                    if (Mathf.Abs((dx - dy) * k) <= halfLong && Mathf.Abs((dx + dy) * k) <= halfThick) px[y * w + x] = Color.white;
                }
        }

        public Sprite Get(string sheet, int index, bool standing = false)
        {
            var cellKey = new CellKey(sheet, index, 0, 0, standing ? CellStanding : CellPlain);
            Sprite sp;
            if (cells.TryGetValue(cellKey, out sp)) return sp;
            sp = Cut(sheet, index, standing);
            cells[cellKey] = sp;
            return sp;
        }

        private Sprite Cut(string sheet, int index, bool standing)
        {
            var key = sheet + "#" + index + (standing ? "s" : "");
            Sprite sp;
            if (sprites.TryGetValue(key, out sp)) return sp;

            if (standing)
            {
                var centred = Get(sheet, index);
                if (centred != null) sp = Sprite.Create(centred.texture, centred.rect, new Vector2(0.5f, 0f), centred.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                sprites[key] = sp;
                return sp;
            }

            SheetDef def;
            if (!defs.TryGetValue(sheet, out def)) { sprites[key] = null; return null; }
            var tex = GetTexture(def.file);

            int cellW = def.cellW, cellH = def.cellH, col, row;
            if (def.kind == "char" && def.sheetW > 0)
            {
                int perRow = Math.Max(1, tex.width / def.sheetW);
                col = (index % perRow) * (def.sheetW / cellW);
                row = (index / perRow) * (def.sheetH / cellH);
            }
            else
            {
                int perRow = Math.Max(1, tex.width / cellW);
                col = index % perRow;
                row = index / perRow;
            }

            float x = col * cellW, y = tex.height - (row + 1) * cellH;
            if (x < 0 || y < 0 || x + cellW > tex.width || y + cellH > tex.height) { sprites[key] = null; return null; }
            if (!OldCells && (tex.format == TextureFormat.RGBA32 || tex.format == TextureFormat.ARGB32)) return CutBytes(sheet, index, key, tex, (int)x, (int)y, cellW, cellH);
            var pixels = tex.GetPixels((int)x, (int)y, cellW, cellH);
            if (!sheet.EndsWith("Big16") && !sheet.EndsWith("Big32") && Array.TrueForAll(pixels, c => c.a == 0f))
                foreach (var twin in new[] { sheet + "Big16", sheet + "Big32" })
                {
                    var big = defs.ContainsKey(twin) ? Get(twin, index) : null;
                    if (big != null && Array.Exists(big.texture.GetPixels(), c => c.a > 0f)) { sprites[key] = big; return big; }
                }
            var cell = new Texture2D(cellW, cellH, TextureFormat.RGBA32, false);
            cell.SetPixels(pixels);
            cell.Apply(false, false);
            cell.filterMode = FilterMode.Point;
            cell.wrapMode = TextureWrapMode.Clamp;
            GuiAtlas.Allow(cell);
            sp = Sprite.Create(cell, new Rect(0, 0, cellW, cellH), new Vector2(0.5f, 0.5f), 8, 0, SpriteMeshType.FullRect);
            sprites[key] = sp;
            return sp;
        }

        internal static readonly bool OldCells = false;

        private Sprite CutBytes(string sheet, int index, string key, Texture2D tex, int x, int y, int cellW, int cellH)
        {
            var src = tex.GetPixelData<Color32>(0);
            bool argb = tex.format == TextureFormat.ARGB32;
            int texW = tex.width;
            bool empty = true;
            for (int r = 0; r < cellH && empty; r++)
                for (int c = 0, at = (y + r) * texW + x; c < cellW; c++, at++) if ((argb ? src[at].r : src[at].a) != 0) { empty = false; break; }
            if (empty && !sheet.EndsWith("Big16") && !sheet.EndsWith("Big32"))
                for (int k = 0; k < 2; k++)
                {
                    var twin = sheet + (k == 0 ? "Big16" : "Big32");
                    var big = defs.ContainsKey(twin) ? Get(twin, index) : null;
                    if (big != null && Drawn(big.texture)) { sprites[key] = big; return big; }
                }
            var cell = new Texture2D(cellW, cellH, TextureFormat.RGBA32, false, false, true);
            var dst = cell.GetPixelData<Color32>(0);
            if (!argb) for (int r = 0; r < cellH; r++) Unity.Collections.NativeArray<Color32>.Copy(src, (y + r) * texW + x, dst, r * cellW, cellW);
            else
                for (int r = 0; r < cellH; r++)
                    for (int c = 0, at = (y + r) * texW + x, to = r * cellW; c < cellW; c++, at++, to++)
                    {
                        var v = src[at];
                        dst[to] = new Color32(v.g, v.b, v.a, v.r);
                    }
            cell.Apply(false, false);
            cell.filterMode = FilterMode.Point;
            cell.wrapMode = TextureWrapMode.Clamp;
            GuiAtlas.Allow(cell);
            var sp = Sprite.Create(cell, new Rect(0, 0, cellW, cellH), new Vector2(0.5f, 0.5f), 8, 0, SpriteMeshType.FullRect);
            sprites[key] = sp;
            return sp;
        }

        private static bool Drawn(Texture2D t)
        {
            if (t.format != TextureFormat.RGBA32) return Array.Exists(t.GetPixels(), c => c.a > 0f);
            var px = t.GetPixelData<Color32>(0);
            for (int i = 0; i < px.Length; i++) if (px[i].a != 0) return true;
            return false;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
