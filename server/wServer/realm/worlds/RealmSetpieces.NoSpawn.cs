using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace wServer.realm.worlds
{
    internal static partial class RealmSetpieces
    {
        private static readonly ConditionalWeakTable<World, HashSet<int>> noSpawn = new ConditionalWeakTable<World, HashSet<int>>();

        internal static bool NoSpawn(World world, int x, int y)
        {
            HashSet<int> cells;
            if (!noSpawn.TryGetValue(world, out cells)) return false;
            lock (cells) return cells.Contains(x << 16 | y);
        }

        internal static int HeroNoSpawnCount(World world)
        {
            HeroState state;
            if (!heroStates.TryGetValue(world, out state)) return 0;
            return state.Places.Sum(r => r.NoSpawn?.Count ?? 0);
        }

        internal static HashSet<int> HeroNoSpawnCells(World world)
        {
            var all = new HashSet<int>();
            HeroState state;
            if (heroStates.TryGetValue(world, out state))
                foreach (var r in state.Places)
                    if (r.NoSpawn != null) all.UnionWith(r.NoSpawn);
            return all;
        }

        internal static int NoSpawnCount(World world)
        {
            HashSet<int> cells;
            if (!noSpawn.TryGetValue(world, out cells)) return 0;
            lock (cells) return cells.Count;
        }

        private static List<int> KeepSpawnsOff(World world, HashSet<int> walls, int x0, int y0, int x1, int y1)
        {
            var added = new List<int>();
            if (walls.Count == 0 || x0 > x1) return added;
            HashSet<int> cells = noSpawn.GetValue(world, _ => new HashSet<int>());
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            var wall = new bool[w * h];
            foreach (int c in walls)
            {
                int x = (c >> 16) - x0, y = (c & 0xffff) - y0;
                if (x >= 0 && y >= 0 && x < w && y < h) wall[x + y * w] = true;
            }
            var left = new int[h]; var right = new int[h]; var top = new int[w]; var bottom = new int[w];
            for (int y = 0; y < h; y++) { left[y] = w; right[y] = -1; }
            for (int x = 0; x < w; x++) { top[x] = h; bottom[x] = -1; }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (wall[x + y * w])
                    {
                        if (x < left[y]) left[y] = x;
                        if (x > right[y]) right[y] = x;
                        if (y < top[x]) top[x] = y;
                        if (y > bottom[x]) bottom[x] = y;
                    }
            lock (cells)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (wall[x + y * w] || (left[y] < x && x < right[y] && top[x] < y && y < bottom[x]))
                            if (cells.Add((x0 + x) << 16 | (y0 + y))) added.Add((x0 + x) << 16 | (y0 + y));
            return added;
        }

        private static void ClearSpawnsOff(World world, List<int> added)
        {
            HashSet<int> cells;
            if (added == null || added.Count == 0 || !noSpawn.TryGetValue(world, out cells)) return;
            lock (cells) foreach (int c in added) cells.Remove(c);
            added.Clear();
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
