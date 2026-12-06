using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using wServer.realm;
using wServer.realm.terrain;

namespace wServer.logic.behaviors
{
    internal class AbyssTreasureSeal : Behavior
    {
        private const int Near = 7, Far = 14, Half = 2;
        internal static readonly ConditionalWeakTable<Entity, List<IntPoint>> Sealed = new ConditionalWeakTable<Entity, List<IntPoint>>();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World w = host.Owner;
            if (w == null) return;
            var dat = w.Manager.GameData;
            ushort checker = dat.IdToTileType["Abyss Fort Tile Checkboard"], clean = dat.IdToTileType["Abyss Fort Tile Clean"],
                fortLava = dat.IdToTileType["Abyss Fort Tile Lava"], lava = dat.IdToTileType["Abyss Lava Clean"];
            int cx = (int) host.X, cy = (int) host.Y;
            int bestDx = 0, bestDy = 0, best = 0;
            foreach (var dir in new[] {new[] {1, 0}, new[] {-1, 0}, new[] {0, 1}, new[] {0, -1}})
            {
                int n = 0;
                foreach (IntPoint p in Corridor(cx, cy, dir[0], dir[1], Near, Far))
                    if (p.X >= 0 && p.Y >= 0 && p.X < w.Map.Width && p.Y < w.Map.Height && w.Map[p.X, p.Y].TileId == checker) n++;
                if (n > best) { best = n; bestDx = dir[0]; bestDy = dir[1]; }
            }
            if (best < 20) return;
            var floods = new List<IntPoint>();
            foreach (IntPoint p in Corridor(cx, cy, bestDx, bestDy, Near, Far))
            {
                if (p.X < 0 || p.Y < 0 || p.X >= w.Map.Width || p.Y >= w.Map.Height) continue;
                ushort id = w.Map[p.X, p.Y].TileId;
                if (id == checker) { Set(w, p, fortLava); floods.Add(p); }
                else if (id == clean) Set(w, p, checker);
            }
            Sealed.GetOrCreateValue(host).AddRange(floods);
            foreach (var wave in new[] {new[] {Near, Near + 4, 1200}, new[] {Near + 5, Near + 5, 1300}, new[] {Near + 6, Near + 6, 1500}, new[] {Far, Far, 1700}})
            {
                var tiles = new List<IntPoint>(Corridor(cx, cy, bestDx, bestDy, wave[0], wave[1]));
                w.Timers.Add(new WorldTimer(wave[2], (ww, t) =>
                {
                    foreach (IntPoint p in tiles)
                        if (floods.Contains(p)) Set(ww, p, lava);
                }));
            }
        }

        private static IEnumerable<IntPoint> Corridor(int cx, int cy, int dx, int dy, int from, int to)
        {
            for (int d = from; d <= to; d++)
                for (int s = -Half; s <= Half; s++)
                    yield return new IntPoint(cx + dx*d + dy*s, cy + dy*d + dx*s);
        }

        internal static void Set(World w, IntPoint p, ushort id)
        {
            WmapTile tile = w.Map[p.X, p.Y].Clone();
            if (tile.TileId == id) return;
            tile.TileId = id;
            w.Map[p.X, p.Y] = tile;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class AbyssTreasureOpen : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                List<IntPoint> tiles;
                World w = e.Host.Owner;
                if (w == null || !AbyssTreasureSeal.Sealed.TryGetValue(e.Host, out tiles)) return;
                var dat = w.Manager.GameData;
                ushort checker = dat.IdToTileType["Abyss Fort Tile Checkboard"], fortLava = dat.IdToTileType["Abyss Fort Tile Lava"];
                w.Timers.Add(new WorldTimer(200, (ww, t) => { foreach (IntPoint p in tiles) AbyssTreasureSeal.Set(ww, p, fortLava); }));
                w.Timers.Add(new WorldTimer(1200, (ww, t) => { foreach (IntPoint p in tiles) AbyssTreasureSeal.Set(ww, p, checker); }));
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
