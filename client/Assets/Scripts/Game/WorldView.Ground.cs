using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using TileData = ExaltedSanctum.Protocol.TileData;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {

        private readonly TileData[] oneTile = new TileData[1];

        public void SetTile(int x, int y, int groundType)
        {
            oneTile[0] = new TileData { X = (short)x, Y = (short)y, Tile = (ushort)groundType };
            SetTiles(oneTile);
        }

        private readonly Dictionary<long, int> oldGrounds = new Dictionary<long, int>();
        private readonly HashSet<long> redraw = new HashSet<long>();
        private bool batching;
        private readonly List<Vector3Int> stillPos = new List<Vector3Int>(), animPos = new List<Vector3Int>();
        private readonly List<TileBase> stillTiles = new List<TileBase>(), animTiles = new List<TileBase>();

        public void SetTiles(TileData[] tiles)
        {
            oldGrounds.Clear();
            foreach (var t in tiles)
            {
                long k = Key(t.X, t.Y);
                int oldType;
                if (!oldGrounds.ContainsKey(k)) oldGrounds[k] = groundAt.TryGetValue(k, out oldType) ? oldType : -1;
                groundAt[k] = t.Tile;
                if (keptWalls.Count > 0) DropKeptWall(k);
                SightKnown(k, SightGroundBit, true);
                SetMini(t.X, t.Y, GroundColor(t.Tile));
            }
            redraw.Clear();
            bool defer = Windowed && !GroundAtOnce && oldGrounds.Count > DrawAtOnceTiles && !RimBatch();
            foreach (var kv in oldGrounds)
            {
                int x = KeyX(kv.Key), y = KeyY(kv.Key), oldType = kv.Value, groundType = groundAt[kv.Key];
                for (int i = 0; i < 9 && !wallsDirty; i++)
                    if (wallTiles.Contains(Key(x + i % 3 - 1, y + i / 3 - 1)) || joinedWalls.ContainsKey(Key(x + i % 3 - 1, y + i / 3 - 1))) wallsDirty = true;
                if (!IsOpen(kv.Key)) Wait(kv.Key);
                else if (defer) Queue(kv.Key);
                else redraw.Add(kv.Key);
                if (oldType == groundType) continue;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nt;
                        GroundInfo ng;
                        if ((dx != 0 || dy != 0) && IsOpen(Key(x + dx, y + dy)) && groundAt.TryGetValue(Key(x + dx, y + dy), out nt) && data.Grounds.TryGetValue(nt, out ng)
                            && (ng.Edge.IsValid || nt == CompositeGround || NewBlendsInto(groundType, ng) || (oldType >= 0 && NewBlendsInto(oldType, ng))))
                        {
                            if (defer) Queue(Key(x + dx, y + dy)); else redraw.Add(Key(x + dx, y + dy));
                        }
                    }
            }
            DrawRedraw();
        }

        public bool WindowTiles = true;
        private bool Windowed { get { return WindowTiles && MapW * MapH > 128 * 128; } }
        private readonly HashSet<long> openChunks = new HashSet<long>();
        private readonly Dictionary<long, List<long>> waitingTiles = new Dictionary<long, List<long>>();
        private int winX0 = 1, winX1 = 0, winY0, winY1;
        private bool aheadLeft;
        private TilemapRenderer groundRenderer, animRenderer;
        internal static bool OpenAhead = true;
        internal static bool SmallChunks = true;
        internal static bool GroundAtOnce;
        internal static bool MiniHalfSecond, WindowScreenOnly, RimOff;
        private const int DrawAtOnceTiles = 64, DrainStep = 96;
        private const int RimAtOnceTiles = 192, RimFrom = MapSightRadius - 6;
        private Vector2 windowCenter; private bool windowCentered;

        private bool RimBatch()
        {
            if (!windowCentered || RimOff || oldGrounds.Count > RimAtOnceTiles) return false;
            foreach (var k in oldGrounds.Keys)
            {
                float dx = KeyX(k) + 0.5f - windowCenter.x, dy = KeyY(k) + 0.5f - windowCenter.y;
                if (dx * dx + dy * dy < RimFrom * RimFrom) return false;
            }
            return true;
        }

        public double GroundBudgetMs = DrainBudgetMs;
        public const double DrainBudgetMs = 2.0;
        private readonly HashSet<long> drainChunks = new HashSet<long>();
        public bool GroundDrawn { get { return drainChunks.Count == 0; } }

        internal void GroundChunks()
        {
            var size = SmallChunks ? new Vector3Int(16, 16, 1) : new Vector3Int(32, 32, 1);
            if (groundRenderer != null) groundRenderer.chunkSize = size;
            if (animRenderer != null) animRenderer.chunkSize = size;
        }
        private long lastChunk = long.MinValue; private bool lastOpen;
        private static long ChunkOf(long k) { return Key(KeyX(k) >> 4, KeyY(k) >> 4); }

        private bool IsOpen(long k)
        {
            if (!Windowed) return true;
            long c = ChunkOf(k);
            if (c != lastChunk) { lastChunk = c; lastOpen = openChunks.Contains(c); }
            return lastOpen;
        }

        private void Wait(long k)
        {
            long c = ChunkOf(k);
            List<long> wait;
            if (!waitingTiles.TryGetValue(c, out wait)) waitingTiles[c] = wait = new List<long>();
            wait.Add(k);
        }

        private void Queue(long k)
        {
            if (!queued.Add(k)) return;
            Wait(k);
            drainChunks.Add(ChunkOf(k));
        }
        private readonly HashSet<long> queued = new HashSet<long>();

        private void ResetWindow()
        {
            openChunks.Clear(); waitingTiles.Clear(); drainChunks.Clear(); queued.Clear();
            winX0 = 1; winX1 = 0; lastChunk = long.MinValue; aheadLeft = false; windowCentered = false;
        }

        private void OpenWindow(Vector2 center)
        {
            if (!Windowed) return;
            windowCenter = center; windowCentered = true;
            float h = UnityEngine.Screen.height / (PixelsPerTile * Zoom), w = UnityEngine.Screen.width / (PixelsPerTile * Zoom);
            int r = Mathf.CeilToInt(0.5f * Mathf.Sqrt(h * h + w * w) + 0.25f * h) + 4;
            if (!WindowScreenOnly) r = Mathf.Max(r, MapSightRadius + 1);
            int cx = Mathf.FloorToInt(center.x), cy = Mathf.FloorToInt(center.y);
            int x0 = (cx - r) >> 4, x1 = (cx + r) >> 4, y0 = (cy - r) >> 4, y1 = (cy + r) >> 4;
            redraw.Clear();
            if (x0 != winX0 || x1 != winX1 || y0 != winY0 || y1 != winY1)
            {
                winX0 = x0; winX1 = x1; winY0 = y0; winY1 = y1;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) OpenChunk(Key(x, y));
                aheadLeft = OpenAhead;
            }
            else if (aheadLeft)
            {
                long best = 0; int bestD = int.MaxValue, ccx = cx >> 4, ccy = cy >> 4;
                for (int y = y0 - 1; y <= y1 + 1; y++)
                    for (int x = x0 - 1; x <= x1 + 1; x++)
                    {
                        if (x >= x0 && x <= x1 && y >= y0 && y <= y1) continue;
                        long ck = Key(x, y);
                        if (openChunks.Contains(ck)) continue;
                        int d = (x - ccx) * (x - ccx) + (y - ccy) * (y - ccy);
                        if (d < bestD) { bestD = d; best = ck; }
                    }
                if (bestD == int.MaxValue) aheadLeft = false;
                else OpenChunk(best);
            }
            lastChunk = long.MinValue;
            if (redraw.Count > 0) DrawRedraw();
            if (drainChunks.Count > 0) Drain(cx >> 4, cy >> 4);
        }

        private void OpenChunk(long ck)
        {
            List<long> wait;
            if (!openChunks.Add(ck)) return;
            if (!waitingTiles.TryGetValue(ck, out wait)) return;
            if (GroundAtOnce) { redraw.UnionWith(wait); waitingTiles.Remove(ck); }
            else drainChunks.Add(ck);
        }

        private void Drain(int ccx, int ccy)
        {
            long began = System.Diagnostics.Stopwatch.GetTimestamp();
            double budgetTicks = GroundBudgetMs * System.Diagnostics.Stopwatch.Frequency / 1000.0;
            while (drainChunks.Count > 0)
            {
                long best = 0; int bestD = int.MaxValue;
                foreach (long ck in drainChunks)
                {
                    int dx = KeyX(ck) - ccx, dy = KeyY(ck) - ccy, d = dx * dx + dy * dy;
                    if (d < bestD) { bestD = d; best = ck; }
                }
                List<long> wait;
                if (!waitingTiles.TryGetValue(best, out wait) || wait.Count == 0) { drainChunks.Remove(best); waitingTiles.Remove(best); continue; }
                int n = Mathf.Min(DrainStep, wait.Count);
                redraw.Clear();
                for (int i = wait.Count - n; i < wait.Count; i++) { redraw.Add(wait[i]); queued.Remove(wait[i]); }
                wait.RemoveRange(wait.Count - n, n);
                if (wait.Count == 0) { drainChunks.Remove(best); waitingTiles.Remove(best); }
                DrawRedraw();
                if (System.Diagnostics.Stopwatch.GetTimestamp() - began >= budgetTicks) break;
            }
            redraw.Clear();
        }

        private void DrawRedraw()
        {
            batching = true;
            foreach (var k in redraw) RefreshTile(KeyX(k), KeyY(k));
            batching = false;
            if (stillPos.Count > 0) { tilemap.SetTiles(stillPos.ToArray(), stillTiles.ToArray()); stillPos.Clear(); stillTiles.Clear(); }
            if (animPos.Count > 0) { animTilemap.SetTiles(animPos.ToArray(), animTiles.ToArray()); animPos.Clear(); animTiles.Clear(); }
            SightRedrawn(redraw);
        }

        public bool AllGroundKnown { get { return MapW > 0 && groundAt.Count >= MapW * MapH; } }

        public int GroundCount { get { return groundAt.Count; } }

        private sealed class GroundAnim
        {
            public GroundInfo Info;
            public Tile Tile;
            public int Slot;
        }

        private const int MaxGroundAnims = 64;
        private static readonly int AnimOffsetsId = Shader.PropertyToID("_AnimOffsets");
        private readonly Vector4[] animOffsets = new Vector4[MaxGroundAnims];
        private readonly Dictionary<int, GroundAnim> groundAnims = new Dictionary<int, GroundAnim>();
        private readonly List<GroundAnim> animList = new List<GroundAnim>();
        private readonly HashSet<long> animatedSet = new HashSet<long>();

        private GroundAnim GroundAnimFor(GroundInfo g)
        {
            GroundAnim ga;
            if (groundAnims.TryGetValue(g.Type, out ga)) return ga;
            var sp = sheets.Get(g.Texture.Sheet, g.Texture.Index);
            if (sp != null && animList.Count < MaxGroundAnims)
            {
                int n = sp.texture.width;
                var all = new Color[n * n];
                for (int i = 0; i < all.Length; i++) all[i] = new Color(1f, 0f, 0f, 1f);
                ga = new GroundAnim { Info = g, Slot = animList.Count };
                var own = sp.texture.GetPixels();
                if (!g.Alpha) own = OpaquePixels(own);
                ga.Tile = AnimatedTile(AnimatedPicture(n, own, null, null, all, null), ga.Slot);
                animList.Add(ga);
            }
            groundAnims[g.Type] = ga;
            return ga;
        }

        private static Sprite AnimatedPicture(int n, Color[] own, Color[] slideA, Color[] slideB, Color[] weights, Color[] still)
        {
            var blocks = new[] { own, slideA, slideB, weights, still };
            var px = new Color[5 * n * n];
            for (int k = 0; k < blocks.Length; k++)
                if (blocks[k] != null)
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++) px[y * 5 * n + k * n + x] = blocks[k][y * n + x];
            var t = new Texture2D(5 * n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px);
            t.Apply(false, false);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
        }

        private static Tile AnimatedTile(Sprite sp, int slot)
        {
            var t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = sp;
            t.colliderType = Tile.ColliderType.None;
            t.color = new Color(1f, 1f, 1f, slot / 255f);
            return t;
        }

        private void UpdateGroundAnimation()
        {
            if (animList.Count == 0) return;
            float t = Time.time;
            for (int i = 0; i < animList.Count; i++)
            {
                var g = animList[i].Info;
                float u = g.AnimateKind == 1 ? Mathf.Sin(g.AnimateDx * t) : g.AnimateDx * t;
                float v = g.AnimateKind == 1 ? Mathf.Sin(g.AnimateDy * t) : g.AnimateDy * t;
                animOffsets[i] = new Vector4(Mathf.Repeat(u, 1f), Mathf.Repeat(v, 1f), 0f, 0f);
            }
            animMaterial.SetVectorArray(AnimOffsetsId, animOffsets);
        }

        private void PutTile(int x, int y, TileBase tile, bool animated)
        {
            var pos = new Vector3Int(x, -y - 1, 0);
            if (animated)
            {
                if (batching) { animPos.Add(pos); animTiles.Add(tile); } else animTilemap.SetTile(pos, tile);
                if (animatedSet.Add(Key(x, y))) { if (batching) { stillPos.Add(pos); stillTiles.Add(null); } else tilemap.SetTile(pos, null); }
            }
            else
            {
                if (batching) { stillPos.Add(pos); stillTiles.Add(tile); } else tilemap.SetTile(pos, tile);
                if (animatedSet.Remove(Key(x, y))) { if (batching) { animPos.Add(pos); animTiles.Add(null); } else animTilemap.SetTile(pos, null); }
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
