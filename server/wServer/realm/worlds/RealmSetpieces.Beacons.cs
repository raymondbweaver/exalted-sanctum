using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    internal static partial class RealmSetpieces
    {
        private const int PadW = 12, PadN = 15, PadSize = 25, PadRing = 3;
        private static Dictionary<int, long> beaconBare;
        private static readonly ConditionalWeakTable<World, List<Fight>> tableFights = new ConditionalWeakTable<World, List<Fight>>();
        private static readonly ConditionalWeakTable<World, string> beaconAtOpen = new ConditionalWeakTable<World, string>();
        private static readonly ConditionalWeakTable<World, List<string>> beaconProblemsAtOpen = new ConditionalWeakTable<World, List<string>>();

        private static void BeaconArea(RealmMap.Beacon b, out int x0, out int y0, out int x1, out int y1)
        {
            x0 = b.x - PadW - PadRing;
            y0 = b.y - PadN - PadRing;
            x1 = b.x - PadW + PadSize - 1 + PadRing;
            y1 = b.y - PadN + PadSize - 1 + PadRing;
        }

        internal static bool TouchesBeacon(int x0, int y0, int x1, int y1)
        {
            foreach (RealmMap.Beacon b in RealmMap.Beacons.Concat(RealmMap.WinterBeacons))
            {
                int bx0, by0, bx1, by1;
                BeaconArea(b, out bx0, out by0, out bx1, out by1);
                if (x0 <= bx1 && bx0 <= x1 && y0 <= by1 && by0 <= y1) return true;
            }
            return false;
        }

        internal static bool InBeaconArea(int x, int y)
        {
            return TouchesBeacon(x, y, x, y);
        }

        internal static bool OnBeaconArea(RealmMap.Beacon b, float x, float y)
        {
            int x0, y0, x1, y1;
            BeaconArea(b, out x0, out y0, out x1, out y1);
            return x >= x0 && x < x1 + 1 && y >= y0 && y < y1 + 1;
        }

        internal static bool PlatformsOwn(Entity e, bool guarded)
        {
            string id = e.ObjectDesc?.ObjectId ?? "";
            if (id.IndexOf("Beacon", StringComparison.Ordinal) < 0) return false;
            return guarded || !id.StartsWith("Beacon Guardian", StringComparison.Ordinal);
        }

        internal static List<string> ClearBeaconArea(World world, RealmMap.Beacon b, RealmTime? time)
        {
            var cleared = new List<string>();
            if (world.Enemies == null) return cleared;
            var present = world.Players.Values.Where(p => OnBeaconArea(b, p.X, p.Y)).ToList();
            foreach (var e in world.Enemies.Values.ToList())
            {
                if (e.ObjectDesc == null || e.HP <= 0 || PlatformsOwn(e, false) || !OnBeaconArea(b, e.X, e.Y)) continue;
                if (time == null) world.LeaveWorld(e);
                else
                {
                    if (e.ObjectDesc.Invincible) continue;
                    e.HP = 0;
                    e.UpdateCount++;
                    e.DeathWithoutDrops(time.Value, present);
                }
                cleared.Add(e.ObjectDesc.ObjectId + " " + (int)e.X + "," + (int)e.Y);
            }
            return cleared;
        }

        private static void KeepBeaconAreas(World world)
        {
            var bare = new Dictionary<int, long>();
            foreach (RealmMap.Beacon b in RealmMap.Beacons)
            {
                int x0, y0, x1, y1;
                BeaconArea(b, out x0, out y0, out x1, out y1);
                for (int y = Math.Max(0, y0); y <= Math.Min(world.Map.Height - 1, y1); y++)
                    for (int x = Math.Max(0, x0); x <= Math.Min(world.Map.Width - 1, x1); x++)
                    {
                        WmapTile t = world.Map[x, y];
                        bare[x + y * world.Map.Width] = (long)t.TileId << 16 | t.ObjType;
                    }
            }
            beaconBare = bare;
        }

        internal static List<string> BeaconAreaProblems(World world, bool enemies)
        {
            var problems = new List<string>();
            if (beaconBare == null) return problems;
            List<Footprint> taken = Footprints(world);
            Footprint[] all;
            lock (taken) all = taken.ToArray();
            var standing = enemies && world.Enemies != null ? world.Enemies.Values.ToArray() : new Enemy[0];
            int w = world.Map.Width;
            foreach (RealmMap.Beacon b in RealmMap.Beacons)
            {
                int x0, y0, x1, y1;
                BeaconArea(b, out x0, out y0, out x1, out y1);
                int changed = 0;
                string first = null;
                for (int y = Math.Max(0, y0); y <= Math.Min(world.Map.Height - 1, y1); y++)
                    for (int x = Math.Max(0, x0); x <= Math.Min(w - 1, x1); x++)
                    {
                        long was;
                        WmapTile t = world.Map[x, y];
                        if (!beaconBare.TryGetValue(x + y * w, out was) || was == ((long)t.TileId << 16 | t.ObjType)) continue;
                        changed++;
                        if (first == null) first = x + "," + y;
                    }
                var over = all.Where(f => f.Overlaps(x0, y0, x1, y1)).Select(f => f.Name).ToList();
                bool guarded = RealmBeacons.Guarded(world, b);
                var strangers = standing.Where(e => OnBeaconArea(b, e.X, e.Y) && !PlatformsOwn(e, guarded))
                    .Select(e => e.ObjectDesc?.ObjectId + " " + (int)e.X + "," + (int)e.Y).ToList();
                if (changed == 0 && over.Count == 0 && strangers.Count == 0) continue;
                problems.Add(string.Format("{0} {1},{2}: {3} tiles changed{4}; footprints: {5}; enemies: {6}", b.name, b.x, b.y, changed,
                    first != null ? " (first " + first + ")" : "", over.Count == 0 ? "none" : string.Join(", ", over),
                    strangers.Count == 0 ? "none" : string.Join(", ", strangers.Take(5))));
            }
            return problems;
        }

        public static void CheckBeaconAreas(World world)
        {
            var problems = BeaconAreaProblems(world, true);
            string line = (RealmMap.Beacons.Length - problems.Count) + " of " + RealmMap.Beacons.Length + " clear";
            beaconAtOpen.Remove(world);
            beaconAtOpen.Add(world, line);
            beaconProblemsAtOpen.Remove(world);
            beaconProblemsAtOpen.Add(world, problems);
            if (problems.Count == 0) log.InfoFormat("Realm beacon areas: {0}", line);
            else foreach (string p in problems) log.WarnFormat("Realm beacon area {0}", p);
        }

        private static HeroTable LoadHeroTable(string mapName)
        {
            lock (gate)
            {
                if (heroesName != mapName)
                {
                    heroesName = mapName;
                    heroes = null;
                    string path = Path.Combine(MapStore.Folder, Path.GetFileNameWithoutExtension(mapName) + ".heroes.json");
                    if (File.Exists(path)) heroes = JsonConvert.DeserializeObject<HeroTable>(File.ReadAllText(path), SharedRows.Settings());
                }
                return heroes;
            }
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
