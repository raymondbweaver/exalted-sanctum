using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {

        private readonly int[] blendScratch = new int[9];
        private readonly int[] sideScratch = new int[4];
        private readonly Dictionary<BlendKey, TileBase> blendedTiles = new Dictionary<BlendKey, TileBase>();

        private struct BlendKey : System.IEquatable<BlendKey>
        {
            private readonly ulong a, b, c;
            public BlendKey(int[] t, int[] v)
            {
                a = (ulong)(uint)(t[0] & 0xffff) | (ulong)(uint)(t[1] & 0xffff) << 16 | (ulong)(uint)(t[2] & 0xffff) << 32 | (ulong)(uint)(t[3] & 0xffff) << 48;
                b = (ulong)(uint)(t[4] & 0xffff) | (ulong)(uint)(t[5] & 0xffff) << 16 | (ulong)(uint)(t[6] & 0xffff) << 32 | (ulong)(uint)(t[7] & 0xffff) << 48;
                c = (ulong)(uint)(t[8] & 0xffff) | (ulong)(uint)(v[0] | v[1] << 2 | v[2] << 4 | v[3] << 6) << 16;
            }
            public bool Equals(BlendKey o) { return a == o.a && b == o.b && c == o.c; }
            public override bool Equals(object o) { return o is BlendKey && Equals((BlendKey)o); }
            public override int GetHashCode()
            {
                unchecked { ulong h = a * 0x9E3779B97F4A7C15UL ^ b * 0xC2B2AE3D27D4EB4FUL ^ c * 0x165667B19E3779F9UL; return (int)(h ^ (h >> 32)); }
            }
        }
        private readonly Dictionary<int, Color[]> groundPixels = new Dictionary<int, Color[]>();

        private bool NewBlendsInto(int newType, GroundInfo neighbour)
        {
            GroundInfo ng;
            return data.Grounds.TryGetValue(newType, out ng) && Outranks(ng, neighbour);
        }

        private static bool Outranks(GroundInfo over, GroundInfo under)
        {
            return !under.NoBlend && over.BlendPriority > under.BlendPriority;
        }

        private bool BlendTypes(int x, int y, GroundInfo g, int[] t)
        {
            bool any = false;
            for (int i = 0; i < 9; i++)
            {
                int nt; GroundInfo ng;
                if (i == 4) { t[i] = g.Type; continue; }
                if (groundAt.TryGetValue(Key(x + i % 3 - 1, y + i / 3 - 1), out nt) && data.Grounds.TryGetValue(nt, out ng) && Outranks(ng, g))
                {
                    t[i] = nt;
                    if (nt != g.Type) any = true;
                }
                else t[i] = g.Type;
            }
            return any;
        }

        private Color[] PixelsOfGround(int type)
        {
            Color[] px;
            if (groundPixels.TryGetValue(type, out px)) return px;
            GroundInfo g;
            if (data.Grounds.TryGetValue(type, out g) && g.Texture.IsValid)
            {
                var sp = sheets.Get(g.Texture.Sheet, g.Texture.Index);
                if (sp != null && sp.texture.width == 8) px = sp.texture.GetPixels();
            }
            groundPixels[type] = px;
            return px;
        }

        private static float[][][][] blendMasks;

        private static float[] Turn4(float[] a, int quarterTurns)
        {
            int n = ((quarterTurns % 4) + 4) % 4;
            for (; n > 0; n--)
            {
                var d = new float[16];
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++) d[x * 4 + (3 - y)] = a[y * 4 + x];
                a = d;
            }
            return a;
        }

        private static List<float[]> LoadMask(string name)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(AssetFiles.ReadBytes("Masks/" + name + ".png"), false);
            var px = tex.GetPixels();
            var list = new List<float[]>();
            for (int v = 0; v < tex.width / 4; v++)
            {
                var a = new float[16];
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++) a[y * 4 + x] = px[(tex.height - 1 - y) * tex.width + v * 4 + x].a;
                list.Add(a);
            }
            return list;
        }

        private static void EnsureMasks()
        {
            if (blendMasks != null) return;
            var inner = LoadMask("inner"); var sides = LoadMask("sides"); var outer = LoadMask("outer"); var p1 = LoadMask("innerP1"); var p2 = LoadMask("innerP2");
            int[] rots = { -1, 0, 2, 1 };
            blendMasks = new float[4][][][];
            for (int q = 0; q < 4; q++)
            {
                int r = rots[q];
                blendMasks[q] = new float[6][][];
                blendMasks[q][0] = inner.ConvertAll(m => Turn4(m, r)).ToArray();
                blendMasks[q][1] = sides.ConvertAll(m => Turn4(m, r - 1)).ToArray();
                blendMasks[q][2] = sides.ConvertAll(m => Turn4(m, r)).ToArray();
                blendMasks[q][3] = outer.ConvertAll(m => Turn4(m, r)).ToArray();
                blendMasks[q][4] = p1.ConvertAll(m => Turn4(m, r)).ToArray();
                blendMasks[q][5] = p2.ConvertAll(m => Turn4(m, r)).ToArray();
            }
        }

        private static void ApplyMask(Color[] dst, Color[] src, int qx, int qy, float[] mask)
        {
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                {
                    int i = (7 - (qy + y)) * 8 + qx + x;
                    var mixed = Color.Lerp(dst[i], src[i], mask[y * 4 + x]);
                    mixed.a = dst[i].a;
                    dst[i] = mixed;
                }
        }

        private static readonly int[][] BlendQuarters = { new[] { 3, 0, 1 }, new[] { 1, 2, 5 }, new[] { 7, 6, 3 }, new[] { 5, 8, 7 } };

        private static int SideVariant(int x, int y, int quarter) { return TileHash(x * 4 + quarter, y * 4 + quarter) % 3; }

        private Sprite ComposeBlended(int[] t, int[] sideVariant)
        {
            var own = PixelsOfGround(t[4]);
            if (own == null) return null;
            var px = (Color[])own.Clone();
            BlendLayers(t, sideVariant, (ground, qx, qy, mask) =>
            {
                var s = PixelsOfGround(ground);
                if (s != null) ApplyMask(px, s, qx, qy, mask);
            });
            return TileAtlas.Make(px, 8, 8, 8);
        }

        private Tile AnimatedBlendTile(int[] t, int[] sideVariant, GroundAnim ga)
        {
            var own = PixelsOfGround(t[4]);
            if (own == null) return null;
            var weights = new Color[64];
            var still = new Color[64];
            for (int i = 0; i < 64; i++) weights[i] = new Color(1f, 0f, 0f, 1f);
            Color[] slideA = null, slideB = null;
            int typeA = -1, typeB = -1;
            BlendLayers(t, sideVariant, (ground, qx, qy, mask) =>
            {
                var s = PixelsOfGround(ground);
                if (s == null) return;
                GroundInfo ng;
                int channel = 0;
                if (data.Grounds.TryGetValue(ground, out ng) && ng.AnimateKind != 0 && ng.AnimateDx != 0)
                {
                    if (typeA < 0 || typeA == ground) { typeA = ground; slideA = s; channel = 1; }
                    else if (typeB < 0 || typeB == ground) { typeB = ground; slideB = s; channel = 2; }
                }
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                    {
                        int i = (7 - (qy + y)) * 8 + qx + x;
                        float m = mask[y * 4 + x], keep = 1f - m;
                        var w = weights[i];
                        w.r *= keep; w.g *= keep; w.b *= keep;
                        var c = still[i] * keep;
                        if (channel == 1) w.g += m;
                        else if (channel == 2) w.b += m;
                        else c += s[i] * m;
                        weights[i] = w; still[i] = c;
                    }
            });
            return AnimatedTile(AnimatedPicture(8, own, slideA, slideB, weights, still), ga.Slot);
        }

        private static void BlendLayers(int[] t, int[] sideVariant, System.Action<int, int, int, float[]> draw)
        {
            EnsureMasks();
            int layers = 0;
            System.Action<int, int, int, float[]> layer = (ground, qx, qy, mask) => { if (layers++ < 6) draw(ground, qx, qy, mask); };
            for (int q = 0; q < 4; q++)
            {
                int a = t[BlendQuarters[q][0]], d = t[BlendQuarters[q][1]], b = t[BlendQuarters[q][2]], c = t[4];
                if (a == c && b == c && d == c) continue;
                int qx = (q % 2) * 4, qy = (q / 2) * 4;
                var m = blendMasks[q];
                if (c == a && c == b) layer(d, qx, qy, m[3][0]);
                else if (c == a) layer(b, qx, qy, m[2][sideVariant[q] % m[2].Length]);
                else if (c == b) layer(a, qx, qy, m[1][sideVariant[q] % m[1].Length]);
                else if (a == b) layer(a, qx, qy, m[0][0]);
                else { layer(a, qx, qy, m[4][0]); layer(b, qx, qy, m[5][0]); }
            }
        }

        private const int AllSame = 0x1EF;

        private static readonly int[] TileHashPrimes = { 26171, 44789, 20333, 70429, 98257, 59393, 33961 };

        private static int TileHash(int x, int y)
        {
            long seed = (uint)((x << 16) | y) ^ 81397550u;
            return (int)(seed * TileHashPrimes[(x + y) % 7] % 0xFFFF);
        }

        private void RefreshTile(int x, int y)
        {
            int groundType = groundAt[Key(x, y)];
            GroundInfo g;
            data.Grounds.TryGetValue(groundType, out g);
            RefreshTop(x, y, g);

            if (groundType == CompositeGround)
            {
                PutTile(x, y, CompositeTile(x, y), false);
                return;
            }

            TileBase tile = null;
            bool slides = g != null && g.AnimateKind != 0 && !g.Edge.IsValid && g.Texture.IsValid;
            int mask = AllSame;
            if (g != null && g.Edge.IsValid)
            {
                mask = 0;
                for (int i = 0; i < 9; i++)
                {
                    if (i == 4) continue;
                    int nt;
                    bool same = !groundAt.TryGetValue(Key(x + i % 3 - 1, y + i / 3 - 1), out nt) || (g.SameTypeEdge ? nt == groundType : nt != EmptyGround);
                    if (same) mask |= 1 << i;
                }
            }

            if (g != null && (!g.Edge.IsValid || mask == AllSame) && g.Texture.IsValid)
            {
                var around = blendScratch;
                if (BlendTypes(x, y, g, around))
                {
                    var variants = sideScratch;
                    for (int q = 0; q < 4; q++) variants[q] = SideVariant(x, y, q);
                    var key = new BlendKey(around, variants);
                    var ga = slides ? GroundAnimFor(g) : null;
                    TileBase blended;
                    if (!blendedTiles.TryGetValue(key, out blended))
                    {
                        if (ga != null) blended = AnimatedBlendTile(around, variants, ga);
                        else
                        {
                            var bsp = ComposeBlended(around, variants);
                            if (bsp != null) { var bt = ScriptableObject.CreateInstance<Tile>(); bt.sprite = bsp; bt.colliderType = Tile.ColliderType.None; blended = bt; }
                        }
                        blendedTiles[key] = blended;
                    }
                    if (blended != null) { PutTile(x, y, blended, ga != null); return; }
                }
            }

            if (slides)
            {
                var ga = GroundAnimFor(g);
                if (ga != null) { PutTile(x, y, ga.Tile, true); return; }
            }

            int variant = g != null && mask == AllSame && g.Textures.Count > 1 ? TileHash(x, y) % g.Textures.Count : 0;
            int offset = g != null && mask == AllSame && g.RandomOffset ? (TileHash(y, x) & 63) + 1 : 0;
            long cacheKey = ((long)offset << 48) | ((long)variant << 40) | ((long)groundType << 16) | (uint)mask;
            if (!edgedTiles.TryGetValue(cacheKey, out tile))
            {
                Sprite sp = null;
                if (mask == AllSame || g == null)
                {
                    var picture = g != null && g.Textures.Count > 1 ? g.Textures[variant] : g != null ? g.Texture : new TextureRef();
                    if (picture.IsValid) sp = sheets.Get(picture.Sheet, picture.Index);
                    bool opaque = g != null && !g.Alpha;
                    if (sp != null && offset != 0) sp = ShiftedPicture(sp, (offset - 1) & 7, (offset - 1) >> 3, opaque);
                    else if (sp != null && opaque) sp = OpaqueTile(sp);
                }
                else sp = ComposeEdged(g, mask);
                if (sp != null)
                {
                    var t = ScriptableObject.CreateInstance<Tile>();
                    t.sprite = sp;
                    t.colliderType = Tile.ColliderType.None;
                    tile = t;
                }
                edgedTiles[cacheKey] = tile;
            }
            PutTile(x, y, tile, false);
        }

        private const int CompositeGround = 0xfd, EmptyGround = 0xff;
        private readonly Dictionary<string, TileBase> compositeTiles = new Dictionary<string, TileBase>();

        private int CompositeRank(int x, int y, out int type)
        {
            GroundInfo g;
            if (groundAt.TryGetValue(Key(x, y), out type) && data.Grounds.TryGetValue(type, out g)) return g.CompositePriority;
            type = -1;
            return -1;
        }

        private int CompositeQuarter(int x, int y, int dx, int dy)
        {
            int across, along, corner;
            int acrossRank = CompositeRank(x, y + dy, out across), alongRank = CompositeRank(x + dx, y, out along);
            if (acrossRank < 0 && alongRank < 0) return CompositeRank(x + dx, y + dy, out corner) < 0 ? -1 : corner;
            return acrossRank < alongRank ? along : across;
        }

        private TileBase CompositeTile(int x, int y)
        {
            int topLeft = CompositeQuarter(x, y, -1, -1), topRight = CompositeQuarter(x, y, 1, -1);
            int bottomLeft = CompositeQuarter(x, y, -1, 1), bottomRight = CompositeQuarter(x, y, 1, 1);
            string key = topLeft + "," + topRight + "," + bottomLeft + "," + bottomRight;
            TileBase tile;
            if (compositeTiles.TryGetValue(key, out tile)) return tile;

            var px = new Color[64];
            for (int row = 0; row < 8; row++)
                for (int col = 0; col < 8; col++)
                {
                    int type = row >= 4 ? (col < 4 ? topLeft : topRight) : (col < 4 ? bottomLeft : bottomRight);
                    var from = type >= 0 ? PixelsOfGround(type) : null;
                    px[row * 8 + col] = from != null ? from[row * 8 + col] : Color.black;
                }
            var made = ScriptableObject.CreateInstance<Tile>();
            made.sprite = TileAtlas.Make(px, 8, 8, 8);
            made.colliderType = Tile.ColliderType.None;
            compositeTiles[key] = made;
            return made;
        }

        private sealed class EdgeSet { public Color[] Base; public Color[][] Edge = new Color[9][], Corner = new Color[9][], Inner = new Color[9][]; public int Size; }
        private readonly Dictionary<int, EdgeSet> edgeSets = new Dictionary<int, EdgeSet>();
        private readonly Dictionary<long, TileBase> edgedTiles = new Dictionary<long, TileBase>();

        private Color[] Pixels(TextureRef r)
        {
            var sp = sheets.Get(r.Sheet, r.Index);
            return sp != null ? sp.texture.GetPixels() : null;
        }

        private static Color[] Turn(Color[] src, int size, int n)
        {
            for (; n > 0; n--)
            {
                var dst = new Color[src.Length];
                for (int py = 0; py < size; py++)
                    for (int px = 0; px < size; px++) dst[(size - 1 - px) * size + py] = src[py * size + px];
                src = dst;
            }
            return src;
        }

        private static void Quarters(Color[][] set, Color[] first, int size, int[] slots)
        {
            for (int k = 0; k < 4; k++) set[slots[k]] = Turn(first, size, k);
        }

        private EdgeSet GetEdgeSet(GroundInfo g)
        {
            EdgeSet e;
            if (edgeSets.TryGetValue(g.Type, out e)) return e;
            e = new EdgeSet { Base = Pixels(g.Texture) };
            if (e.Base != null)
            {
                e.Size = Mathf.RoundToInt(Mathf.Sqrt(e.Base.Length));
                var edge = Pixels(g.Edge);
                if (edge != null && edge.Length == e.Base.Length) Quarters(e.Edge, edge, e.Size, new[] { 3, 1, 5, 7 });
                var corner = g.Corner.IsValid ? Pixels(g.Corner) : null;
                if (corner != null && corner.Length == e.Base.Length) Quarters(e.Corner, corner, e.Size, new[] { 0, 2, 8, 6 });
                var inner = g.InnerCorner.IsValid ? Pixels(g.InnerCorner) : null;
                if (inner != null && inner.Length == e.Base.Length) Quarters(e.Inner, inner, e.Size, new[] { 0, 2, 8, 6 });
            }
            edgeSets[g.Type] = e;
            return e;
        }

        private static void Overlay(Color[] pixels, Color[] over)
        {
            if (over == null) return;
            for (int i = 0; i < pixels.Length; i++)
            {
                var o = over[i];
                if (o.a <= 0f) continue;
                var b = pixels[i];
                float a = o.a + b.a * (1f - o.a);
                pixels[i] = new Color(o.r * o.a + b.r * (1f - o.a), o.g * o.a + b.g * (1f - o.a), o.b * o.a + b.b * (1f - o.a), a);
            }
        }

        private readonly Dictionary<Sprite, Sprite> opaqueTiles = new Dictionary<Sprite, Sprite>();

        private Sprite OpaqueTile(Sprite sp)
        {
            Sprite made;
            if (opaqueTiles.TryGetValue(sp, out made)) return made;
            made = sp;
            var r = sp.textureRect;
            if (sp.texture.isReadable)
            {
                var px = sp.texture.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
                if (System.Array.Exists(px, c => c.a < 1f)) made = TileAtlas.Make(OpaquePixels(px), (int)r.width, (int)r.height, sp.pixelsPerUnit);
            }
            opaqueTiles[sp] = made;
            return made;
        }

        private static Color[] OpaquePixels(Color[] px)
        {
            var o = new Color[px.Length];
            for (int i = 0; i < px.Length; i++) o[i] = new Color(px[i].r * px[i].a, px[i].g * px[i].a, px[i].b * px[i].a, 1f);
            return o;
        }

        private Sprite ShiftedPicture(Sprite sp, int ox, int oy, bool opaque)
        {
            var r = sp.textureRect;
            int w = (int)r.width, h = (int)r.height;
            if (!sp.texture.isReadable || w % 8 != 0 || h % 8 != 0) return opaque ? OpaqueTile(sp) : sp;
            var src = sp.texture.GetPixels((int)r.x, (int)r.y, w, h);
            var px = new Color[src.Length];
            int dx = ox * w / 8, dy = oy * h / 8;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) px[y * w + x] = src[((y + dy) % h) * w + (x + dx) % w];
            return TileAtlas.Make(opaque ? OpaquePixels(px) : px, w, h, sp.pixelsPerUnit);
        }

        private Sprite ComposeEdged(GroundInfo g, int mask)
        {
            var e = GetEdgeSet(g);
            if (e.Base == null) return null;
            System.Func<int, bool> same = i => (mask & (1 << i)) != 0;
            var px = (Color[])e.Base.Clone();
            foreach (int i in new[] { 1, 3, 5, 7 }) if (!same(i)) Overlay(px, e.Edge[i]);
            if (e.Corner[0] != null)
            {
                if (same(3) && same(1) && !same(0)) Overlay(px, e.Corner[0]);
                if (same(1) && same(5) && !same(2)) Overlay(px, e.Corner[2]);
                if (same(5) && same(7) && !same(8)) Overlay(px, e.Corner[8]);
                if (same(3) && same(7) && !same(6)) Overlay(px, e.Corner[6]);
            }
            if (e.Inner[0] != null)
            {
                if (!same(3) && !same(1)) Overlay(px, e.Inner[0]);
                if (!same(1) && !same(5)) Overlay(px, e.Inner[2]);
                if (!same(5) && !same(7)) Overlay(px, e.Inner[8]);
                if (!same(3) && !same(7)) Overlay(px, e.Inner[6]);
            }
            return TileAtlas.Make(px, e.Size, e.Size, e.Size);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
