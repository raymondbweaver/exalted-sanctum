using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        private const int CullCellShift = 3;
        private readonly Dictionary<long, List<WorldObject>> culledCells = new Dictionary<long, List<WorldObject>>();
        private readonly List<WorldObject> culledMovers = new List<WorldObject>();
        private readonly List<WorldObject> cullShown = new List<WorldObject>(), cullNear = new List<WorldObject>();
        internal static bool CullScan;

        private static long CullCellKey(int cx, int cy) { return ((long)cx << 32) ^ (uint)cy; }

        private void SetCulled(WorldObject o, bool culled)
        {
            if (o.Culled == culled) return;
            o.Culled = culled;
            if (culled)
            {
                List<WorldObject> into;
                if (o.Info != null && o.Info.Static)
                {
                    o.CullCell = CullCellKey(Mathf.FloorToInt(o.Position.x) >> CullCellShift, Mathf.FloorToInt(o.Position.y) >> CullCellShift);
                    if (!culledCells.TryGetValue(o.CullCell, out into)) culledCells[o.CullCell] = into = new List<WorldObject>();
                }
                else { o.CullCell = long.MinValue; into = culledMovers; }
                o.CullSlot = into.Count;
                into.Add(o);
            }
            else Unindex(o);
        }

        private void Unindex(WorldObject o)
        {
            if (o.CullSlot < 0) return;
            List<WorldObject> from;
            if (o.CullCell == long.MinValue) from = culledMovers;
            else if (!culledCells.TryGetValue(o.CullCell, out from)) { o.CullSlot = -1; return; }
            int last = from.Count - 1, at = o.CullSlot <= last && from[o.CullSlot] == o ? o.CullSlot : from.IndexOf(o);
            if (at >= 0)
            {
                var moved = from[last];
                from[at] = moved; moved.CullSlot = at;
                from.RemoveAt(last);
            }
            o.CullSlot = -1;
        }

        private void ClearCullIndex()
        {
            foreach (var cell in culledCells.Values) cell.Clear();
            culledMovers.Clear();
        }

        private void CulledNear(Vector2 center)
        {
            cullNear.Clear();
            float show = ShowRadius * ShowRadius;
            for (int i = 0; i < culledMovers.Count; i++) if ((culledMovers[i].Position - center).sqrMagnitude <= show) cullNear.Add(culledMovers[i]);
            const int size = 1 << CullCellShift;
            int x0 = Mathf.FloorToInt(center.x - ShowRadius) >> CullCellShift, x1 = Mathf.FloorToInt(center.x + ShowRadius) >> CullCellShift;
            int y0 = Mathf.FloorToInt(center.y - ShowRadius) >> CullCellShift, y1 = Mathf.FloorToInt(center.y + ShowRadius) >> CullCellShift;
            for (int cx = x0; cx <= x1; cx++)
                for (int cy = y0; cy <= y1; cy++)
                {
                    float nx = Mathf.Clamp(center.x, cx * size, cx * size + size) - center.x, ny = Mathf.Clamp(center.y, cy * size, cy * size + size) - center.y;
                    if (nx * nx + ny * ny > show) continue;
                    List<WorldObject> cell;
                    if (!culledCells.TryGetValue(CullCellKey(cx, cy), out cell)) continue;
                    for (int i = 0; i < cell.Count; i++) if ((cell[i].Position - center).sqrMagnitude <= show) cullNear.Add(cell[i]);
                }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
