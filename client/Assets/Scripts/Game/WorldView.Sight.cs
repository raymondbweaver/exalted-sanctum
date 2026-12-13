using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        private const byte SightGroundBit = 1, SightWallBit = 2, SightSeenBit = 4;
        private const byte ShownNone = 0, ShownHidden = 1, ShownPlain = 2, ShownGrey0 = 3;

        private sealed class SightChunk { public readonly byte[] Bits = new byte[256], Shown = new byte[256]; }

        private readonly Dictionary<long, SightChunk> sightChunks = new Dictionary<long, SightChunk>();
        private long sightLastKey = long.MinValue; private SightChunk sightLast;
        private readonly List<long> sightPending = new List<long>();
        private bool sightRan, sightDirty, sightWide;
        private int sightX, sightY, sightBox;
        private float sightR2;

        private SightChunk SightChunkAt(int x, int y, bool make)
        {
            long ck = Key(x >> 4, y >> 4);
            if (ck == sightLastKey) return sightLast;
            SightChunk c;
            if (!sightChunks.TryGetValue(ck, out c))
            {
                if (!make) return null;
                sightChunks[ck] = c = new SightChunk();
            }
            sightLastKey = ck; sightLast = c;
            return c;
        }

        private static int SightIndex(int x, int y) { return (y & 15) << 4 | (x & 15); }

        private static Color32 ShownColor(byte s) { return s >= ShownGrey0 ? SightGreys[s - ShownGrey0] : s == ShownPlain ? SightPlain : SightHidden; }

        private void SightKnown(long k, byte bit, bool on)
        {
            int x = KeyX(k), y = KeyY(k);
            var c = SightChunkAt(x, y, on);
            if (c == null) return;
            int i = SightIndex(x, y);
            c.Bits[i] = on ? (byte)(c.Bits[i] | bit) : (byte)(c.Bits[i] & ~bit);
        }

        private void ClearSight()
        {
            sightChunks.Clear(); sightPending.Clear();
            sightLastKey = long.MinValue; sightLast = null;
            sightRan = false;
        }

        private void SightRedrawn(IEnumerable<long> keys)
        {
            foreach (var k in keys)
            {
                int x = KeyX(k), y = KeyY(k);
                SightChunkAt(x, y, true).Shown[SightIndex(x, y)] = ShownNone;
                sightPending.Add(k);
            }
            sightDirty = true;
        }

        private void UpdateSight(Vector2 at)
        {
            int px = Mathf.FloorToInt(at.x), py = Mathf.FloorToInt(at.y);
            bool wide = Options.Bool(WideViewOption, true);
            float r1, r2;
            SightRadii(wide, out r1, out r2);
            if (sightRan && !sightDirty && px == sightX && py == sightY && wide == sightWide && r2.CompareTo(sightR2) == 0) return;
            int box = Mathf.CeilToInt(r2);
            bool ranBefore = sightRan;
            int ox = sightX, oy = sightY, ob = sightBox;
            sightRan = true; sightDirty = false; sightX = px; sightY = py; sightWide = wide; sightR2 = r2; sightBox = box;
            float r1sq = r1 * r1, r2sq = r2 * r2, seenSq = MapSeenRadius * MapSeenRadius;
            int x0 = px - box, x1 = px + box, y0 = py - box, y1 = py + box;

            if (ranBefore)
                for (int cy = (oy - ob) >> 4; cy <= (oy + ob) >> 4; cy++)
                    for (int cx = (ox - ob) >> 4; cx <= (ox + ob) >> 4; cx++)
                    {
                        SightChunk c;
                        if (!sightChunks.TryGetValue(Key(cx, cy), out c)) continue;
                        int ya = Mathf.Max(oy - ob, cy << 4), yb = Mathf.Min(oy + ob, (cy << 4) + 15);
                        int xa = Mathf.Max(ox - ob, cx << 4), xb = Mathf.Min(ox + ob, (cx << 4) + 15);
                        for (int y = ya; y <= yb; y++)
                            for (int x = xa; x <= xb; x++)
                            {
                                if (x >= x0 && x <= x1 && y >= y0 && y <= y1) continue;
                                int i = SightIndex(x, y);
                                if (c.Shown[i] >= ShownPlain) ApplySight(Key(x, y), SightHidden);
                                c.Shown[i] = ShownNone;
                            }
                    }
            foreach (var k in sightPending)
            {
                int x = KeyX(k), y = KeyY(k);
                var c = SightChunkAt(x, y, false);
                bool drawn = x >= x0 && x <= x1 && y >= y0 && y <= y1 && c != null && (c.Bits[SightIndex(x, y)] & (SightGroundBit | SightWallBit)) != 0;
                if (!drawn) ApplySight(k, SightHidden);
            }
            sightPending.Clear();

            for (int cy = y0 >> 4; cy <= y1 >> 4; cy++)
                for (int cx = x0 >> 4; cx <= x1 >> 4; cx++)
                {
                    SightChunk c;
                    if (!sightChunks.TryGetValue(Key(cx, cy), out c)) continue;
                    int ya = Mathf.Max(y0, cy << 4), yb = Mathf.Min(y1, (cy << 4) + 15);
                    int xa = Mathf.Max(x0, cx << 4), xb = Mathf.Min(x1, (cx << 4) + 15);
                    for (int y = ya; y <= yb; y++)
                        for (int x = xa; x <= xb; x++)
                        {
                            int i = SightIndex(x, y);
                            byte bits = c.Bits[i];
                            if ((bits & (SightGroundBit | SightWallBit)) == 0)
                            {
                                if (c.Shown[i] >= ShownPlain) ApplySight(Key(x, y), SightHidden);
                                c.Shown[i] = ShownNone;
                                continue;
                            }
                            int dx = x - px, dy = y - py;
                            float d2 = dx * dx + dy * dy;
                            if (d2 <= seenSq) { bits |= SightSeenBit; c.Bits[i] = bits; MarkMiniSeen(x, y); }
                            byte s;
                            if (d2 <= r1sq) s = ShownPlain;
                            else if (d2 < r2sq && (bits & SightSeenBit) != 0) s = (byte)(ShownGrey0 + SightLevel(wide, Mathf.Sqrt(d2), r1));
                            else s = ShownHidden;
                            if (c.Shown[i] != s) { ApplySight(Key(x, y), ShownColor(s)); c.Shown[i] = s; }
                        }
                }
        }

        private void ApplySight(long k, Color32 c)
        {
            var pos = new Vector3Int(KeyX(k), -KeyY(k) - 1, 0);
            SightTop(k, c);
            if (animatedSet.Contains(k))
            {
                var cur = animTilemap.GetColor(pos);
                animTilemap.SetTileFlags(pos, TileFlags.None);
                animTilemap.SetColor(pos, new Color(c.r / 255f, c.g / 255f, c.b / 255f, cur.a));
            }
            else
            {
                tilemap.SetTileFlags(pos, TileFlags.None);
                tilemap.SetColor(pos, c);
            }
        }

    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
