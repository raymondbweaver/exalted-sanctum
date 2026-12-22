using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    internal static partial class RealmSetpieces
    {
        internal sealed class Footprint
        {
            public string Name;
            public int X0, Y0, X1, Y1;
            public object Owner;

            public bool Overlaps(int x0, int y0, int x1, int y1)
            {
                return x0 <= X1 && X0 <= x1 && y0 <= Y1 && Y0 <= y1;
            }
        }

        private static readonly ConditionalWeakTable<World, List<Footprint>> footprints = new ConditionalWeakTable<World, List<Footprint>>();
        private static HashSet<ushort> roadTiles;

        internal static List<Footprint> Footprints(World world)
        {
            return footprints.GetValue(world, _ => new List<Footprint>());
        }

        internal static bool Fits(World world, List<Footprint> taken, int x0, int y0, int x1, int y1)
        {
            if (x0 < 0 || y0 < 0 || x1 >= world.Map.Width || y1 >= world.Map.Height || TouchesBeacon(x0, y0, x1, y1)) return false;
            lock (taken)
                if (taken.Any(f => f.Overlaps(x0, y0, x1, y1))) return false;
            return RoadTiles(world, x0, y0, x1, y1) == 0;
        }

        internal static void Reserve(List<Footprint> taken, string name, int x0, int y0, int x1, int y1, object owner = null)
        {
            lock (taken) taken.Add(new Footprint { Name = name, X0 = x0, Y0 = y0, X1 = x1, Y1 = y1, Owner = owner });
        }

        private static void Release(List<Footprint> taken, object owner)
        {
            lock (taken) taken.RemoveAll(f => f.Owner == owner);
        }

        internal static string KindOf(Footprint f)
        {
            return f.Owner is Rolled || f.Owner is HeroPlace ? "hero place" : f.Owner == pieceOwner ? "setpiece" : f.Owner is Oryx.EventMark || f.Owner == null ? "event" : "other";
        }

        internal static int RoadTiles(World world, int x0, int y0, int x1, int y1)
        {
            if (roadTiles == null)
                roadTiles = new HashSet<ushort>(world.Manager.GameData.Tiles.Where(t => t.Value.ObjectId.StartsWith("Road")).Select(t => t.Key));
            int n = 0;
            for (int y = Math.Max(y0, 0); y <= Math.Min(y1, world.Map.Height - 1); y++)
                for (int x = Math.Max(x0, 0); x <= Math.Min(x1, world.Map.Width - 1); x++)
                    if (roadTiles.Contains(world.Map[x, y].TileId)) n++;
            return n;
        }

        private static bool ChoiceSquare(HeroTable t, HeroChoice c, out int x0, out int y0, out int x1, out int y1)
        {
            x0 = y0 = int.MaxValue;
            x1 = y1 = int.MinValue;
            IEnumerable<object[]> tiles, props, enemies = new object[0][];
            if (c.setpiece != null)
            {
                Fight f = t.fights.FirstOrDefault(_ => _.setpiece == c.setpiece);
                if (f == null) return false;
                tiles = f.tiles ?? new object[0][];
                props = f.props ?? new object[0][];
                enemies = f.enemies ?? new object[0][];
            }
            else
            {
                HeroGround g = t.grounds?.FirstOrDefault(_ => _.ground == c.ground);
                if (g == null) return false;
                tiles = g.tiles ?? new object[0][];
                props = g.props ?? new object[0][];
            }
            var spots = tiles.Select(o => Tuple.Create(Convert.ToDouble(o[0]), Convert.ToDouble(o[1])))
                .Concat(props.Concat(enemies).Select(o => Tuple.Create(Convert.ToDouble(o[1]), Convert.ToDouble(o[2]))));
            foreach (var s in spots)
            {
                int x = (int)Math.Floor(s.Item1) + c.dx, y = (int)Math.Floor(s.Item2) + c.dy;
                x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y);
            }
            return x0 <= x1;
        }

        private static HeroChoice PickChoice(World world, HeroTable t, HeroPlace p, List<Footprint> taken, Random rand, object owner, out string refused)
        {
            refused = null;
            var free = new List<HeroChoice>();
            foreach (HeroChoice c in p.roll)
            {
                string why = NoRoom(world, t, p, c, taken);
                if (why == null) free.Add(c);
                else refused = (c.setpiece ?? "its empty ground") + ": " + why;
            }
            if (free.Count == 0) return null;
            refused = null;
            HeroChoice pick = free[rand.Next(free.Count)];
            int x0, y0, x1, y1;
            if (ChoiceSquare(t, pick, out x0, out y0, out x1, out y1))
                Reserve(taken, p.place + ": " + (pick.setpiece ?? "empty"), x0, y0, x1, y1, owner);
            return pick;
        }

        private static string NoRoom(World world, HeroTable t, HeroPlace p, HeroChoice c, List<Footprint> taken)
        {
            int x0, y0, x1, y1;
            if (!ChoiceSquare(t, c, out x0, out y0, out x1, out y1)) return null;
            if (x0 < 0 || y0 < 0 || x1 >= world.Map.Width || y1 >= world.Map.Height) return "the map's edge";
            if (TouchesBeacon(x0, y0, x1, y1)) return "a beacon area";
            Footprint over;
            lock (taken) over = taken.FirstOrDefault(f => f.Overlaps(x0, y0, x1, y1));
            if (over != null) return "another placement (" + over.Name + ")";
            if (c.ground != null || (p.seen != null && p.seen.Any(w => w != null && w.Count > 1 && w[1] == c.setpiece))) return null;
            object[][] tiles = c.setpiece != null ? t.fights.FirstOrDefault(_ => _.setpiece == c.setpiece)?.tiles
                : t.grounds?.FirstOrDefault(_ => _.ground == c.ground)?.tiles;
            var dat = world.Manager.GameData;
            if (roadTiles == null) RoadTiles(world, 0, 0, 0, 0);
            int biome = RealmMap.BiomeIndex(p.x, p.y);
            foreach (object[] g in tiles ?? new object[0][])
            {
                int x = Convert.ToInt32(g[0]) + c.dx, y = Convert.ToInt32(g[1]) + c.dy;
                ushort ground, under = world.Map[x, y].TileId;
                if (dat.IdToTileType.TryGetValue((string)g[2], out ground) && ground == under) continue;
                TileDesc td;
                if (roadTiles.Contains(under)) return "a road at " + x + "," + y;
                if (dat.Tiles.TryGetValue(under, out td) && (td.NoWalk || td.Sink)) return "water at " + x + "," + y;
                int b = RealmMap.BiomeIndex(x, y);
                if (biome >= 0 && b != biome) return "the biome's edge at " + x + "," + y;
            }
            return null;
        }

        public static IEnumerable<string> FootprintLines(World world)
        {
            List<Footprint> taken = Footprints(world);
            Footprint[] all;
            lock (taken) all = taken.ToArray();
            yield return string.Format("Footprints: {0}; {1} overlapping pairs; {2} road tiles under the Encounters", all.Length, Overlapping(all, true),
                EncounterRoads(world, all));
            foreach (Footprint f in all)
                yield return string.Format("Footprint {0} {1} {2} {3} {4}", f.X0, f.Y0, f.X1, f.Y1, f.Name);
        }

        private static int EncounterRoads(World world, IEnumerable<Footprint> all)
        {
            return all.Where(f => f.Owner is Oryx.EventMark && !f.Name.EndsWith(Oryx.OnSpotTag)).Sum(f => RoadTiles(world, f.X0, f.Y0, f.X1, f.Y1));
        }

        private static int Overlapping(IList<Footprint> all, bool pieces = false)
        {
            int n = 0;
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    if (all[i].Overlaps(all[j].X0, all[j].Y0, all[j].X1, all[j].Y1) &&
                        !(pieces && all[i].Owner == pieceOwner && all[j].Owner == pieceOwner) &&
                        !(pieces && (UnderHero(all[i], all[j]) || UnderHero(all[j], all[i]))) &&
                        !OnSpotOverHero(all[i], all[j]) && !OnSpotOverHero(all[j], all[i])) n++;
            return n;
        }

        private static bool OnSpotOverHero(Footprint evt, Footprint hero)
        {
            return evt.Name.EndsWith(Oryx.OnSpotTag) && KindOf(hero) == "hero place";
        }

        private static bool UnderHero(Footprint piece, Footprint hero)
        {
            return piece.Owner == pieceOwner && piece.Name.StartsWith(WalkPlace) && hero.Owner is Rolled;
        }

        public static IEnumerable<string> DryRolls(World world, int rolls, Func<List<Footprint>, Random, int> encounters)
        {
            HeroState state;
            heroStates.TryGetValue(world, out state);
            for (int i = 1; i <= rolls; i++)
            {
                var taken = new List<Footprint>();
                var rand = wServer.logic.Behavior.Random;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                string refused;
                if (state != null)
                    foreach (Rolled r in state.Places)
                        PickChoice(world, state.Table, r.Place, taken, rand, r.Place, out refused);
                int heroes = taken.Count;
                int placed = encounters(taken, rand);
                int roads = EncounterRoads(world, taken);
                yield return string.Format("Roll {0}: {1} hero footprints, {2} Encounters placed, {3} overlapping pairs, {4} road tiles under the Encounters ({5} ms)",
                    i, heroes, placed, Overlapping(taken), roads, watch.ElapsedMilliseconds);
            }
        }
    }
}

namespace wServer.realm.commands
{
    internal class FootprintsCommand : Command
    {
        public FootprintsCommand() : base("footprints", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as worlds.GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            string[] a = (args ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (a.Length == 0)
            {
                foreach (string line in worlds.RealmSetpieces.FootprintLines(player.Owner)) player.SendInfo(line);
                return true;
            }
            int n = 5;
            if (a[0] != "roll" || a.Length > 2 || (a.Length == 2 && (!int.TryParse(a[1], out n) || n < 1 || n > 20)))
            {
                player.SendError("Usage: /footprints, or /footprints roll [1 to 20]");
                return false;
            }
            foreach (string line in worlds.RealmSetpieces.DryRolls(player.Owner, n, oryx.DryEncounters)) player.SendInfo(line);
            return true;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
