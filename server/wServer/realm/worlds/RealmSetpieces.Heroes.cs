using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.realm.worlds
{
    internal static partial class RealmSetpieces
    {
        private static string heroesName;
        private static HeroTable heroes;
        private static readonly ConditionalWeakTable<World, HeroState> heroStates = new ConditionalWeakTable<World, HeroState>();

#pragma warning disable 0649
        private sealed class HeroTable
        {
            public List<HeroPlace> places;
            public List<Fight> fights;
            public List<HeroGround> grounds;
            public Dictionary<string, EncounterPiece> encounters;
        }

        internal sealed class EncounterPiece
        {
            public string piece;
            public int size;
            public double[] anchor;
            public object[][] tiles, props;
        }

        private sealed class HeroPlace
        {
            public string place;
            public int x, y;
            public List<HeroChoice> roll;
            public List<List<string>> seen;
        }

        private sealed class HeroChoice
        {
            public string setpiece, ground;
            public int dx, dy;
        }

        private sealed class HeroGround
        {
            public string ground;
            public object[][] props, tiles;
        }
#pragma warning restore 0649

        private sealed class HeroState
        {
            public HeroTable Table;
            public List<Rolled> Places = new List<Rolled>();
            public List<Placed> Fights;
            public int Refused;
        }

        private sealed class Rolled
        {
            public HeroPlace Place;
            public HeroChoice Choice;
            public Fight Fight;
            public string Refused;
            public List<int> NoSpawn;
            public Dictionary<IntPoint, WmapTile> Under = new Dictionary<IntPoint, WmapTile>(new IntPointComparer());
        }

        private static IEnumerable<Fight> Heroes(World world, string mapName)
        {
            HeroTable t;
            lock (gate)
            {
                if (heroesName != mapName)
                {
                    heroesName = mapName;
                    heroes = null;
                    string path = Path.Combine(MapStore.Folder, Path.GetFileNameWithoutExtension(mapName) + ".heroes.json");
                    if (File.Exists(path)) heroes = JsonConvert.DeserializeObject<HeroTable>(File.ReadAllText(path), SharedRows.Settings());
                }
                t = heroes;
            }
            if (t == null || t.places == null || t.fights == null) return new Fight[0];
            var state = new HeroState { Table = t };
            heroStates.Remove(world);
            heroStates.Add(world, state);
            var rand = wServer.logic.Behavior.Random;
            int tiles = 0, props = 0, empty = 0;
            var lacking = new Dictionary<string, int>();
            foreach (HeroPlace p in t.places)
            {
                if (p.roll == null || p.roll.Count == 0) continue;
                var r = new Rolled { Place = p };
                HeroChoice c = PickChoice(world, t, p, Footprints(world), rand, r, out r.Refused);
                if (c != null) Lay(world, t, r, c, ref tiles, ref props, lacking);
                else log.InfoFormat("Realm heroes: nothing at {0}, no room for the ground ({1})", p.place, r.Refused);
                if (r.Fight == null) empty++;
                state.Places.Add(r);
            }
            state.Refused = state.Places.Count(_ => _.Refused != null);
            log.InfoFormat("Realm heroes: {0} places, {1} refused (no room for the ground)", state.Places.Count, state.Refused);
            log.InfoFormat("Realm heroes: {0} places, {1} heroes, {2} empty; {3} tiles and {4} props laid",
                state.Places.Count, state.Places.Count - empty, empty, tiles, props);
            LogLacking("Realm heroes", lacking);
            return state.Places.Where(r => r.Fight != null).Select(r => r.Fight).ToList();
        }

        private static void HeroFights(World world, List<Placed> placed)
        {
            HeroState state;
            if (heroStates.TryGetValue(world, out state)) state.Fights = placed;
        }

        private static void Lay(World world, HeroTable t, Rolled r, HeroChoice c, ref int tiles, ref int props, Dictionary<string, int> lacking)
        {
            r.Choice = c;
            r.Fight = null;
            object[][] groundTiles, groundProps;
            int dx = c.dx, dy = c.dy;
            if (c.setpiece != null)
            {
                Fight f = t.fights.FirstOrDefault(_ => _.setpiece == c.setpiece);
                if (f == null) return;
                groundTiles = f.tiles;
                groundProps = f.props;
                r.Fight = new Fight
                {
                    setpiece = f.setpiece + " at " + r.Place.place, kind = f.kind, fight = f.fight,
                    enemies = (f.enemies ?? new object[0][]).Select(e => new object[] { e[0], Convert.ToDouble(e[1]) + dx, Convert.ToDouble(e[2]) + dy }).ToArray()
                };
                Around(f, r.Fight.enemies);
            }
            else
            {
                HeroGround g = t.grounds?.FirstOrDefault(_ => _.ground == c.ground);
                if (g == null) return;
                groundTiles = g.tiles;
                groundProps = g.props;
            }
            var dat = world.Manager.GameData;
            var walls = new HashSet<int>();
            int bx0 = int.MaxValue, by0 = int.MaxValue, bx1 = int.MinValue, by1 = int.MinValue;
            foreach (object[] g in groundTiles ?? new object[0][])
            {
                ushort ground;
                int x = Convert.ToInt32(g[0]) + dx, y = Convert.ToInt32(g[1]) + dy;
                if (!InMap(world, x, y)) continue;
                if (!dat.IdToTileType.TryGetValue((string)g[2], out ground)) { Lacking(lacking, (string)g[2]); continue; }
                Keep(world, r, x, y);
                WmapTile tile = world.Map[x, y].Clone();
                tile.TileId = ground;
                tile.ObjType = 0;
                world.Map[x, y] = tile;
                tiles++;
                bx0 = Math.Min(bx0, x); by0 = Math.Min(by0, y); bx1 = Math.Max(bx1, x); by1 = Math.Max(by1, y);
                if (floorTypes != null && floorTypes.Contains(ground)) walls.Add(x << 16 | y);
            }
            foreach (object[] o in groundProps ?? new object[0][])
            {
                ushort kind;
                int x = Convert.ToInt32(o[1]) + dx, y = Convert.ToInt32(o[2]) + dy;
                if (!InMap(world, x, y)) continue;
                if (!dat.IdToObjectType.TryGetValue((string)o[0], out kind)) { Lacking(lacking, (string)o[0]); continue; }
                Keep(world, r, x, y);
                WmapTile tile = world.Map[x, y].Clone();
                tile.ObjType = kind;
                if (tile.ObjId == 0) tile.ObjId = world.GetNextEntityId();
                world.Map[x, y] = tile;
                props++;
                bx0 = Math.Min(bx0, x); by0 = Math.Min(by0, y); bx1 = Math.Max(bx1, x); by1 = Math.Max(by1, y);
                ObjectDesc pd;
                if (dat.ObjectDescs.TryGetValue(kind, out pd) && (pd.FullOccupy || pd.OccupySquare || pd.EnemyOccupySquare || pd.Class == "Wall"))
                    walls.Add(x << 16 | y);
            }
            r.NoSpawn = KeepSpawnsOff(world, walls, bx0, by0, bx1, by1);
        }

        private static Random aroundRand => wServer.logic.Behavior.Random;

        private static void Around(Fight f, object[][] enemies)
        {
            if (f.around == null || enemies.Length == 0) return;
            double ax = Convert.ToDouble(enemies[0][1]), ay = Convert.ToDouble(enemies[0][2]);
            for (int i = 1; i < enemies.Length; i++)
            {
                double tiles;
                if (!f.around.TryGetValue((string)enemies[i][0], out tiles)) continue;
                double a;
                lock (aroundRand) a = aroundRand.NextDouble() * 2 * Math.PI;
                enemies[i][1] = Math.Round(ax + tiles * Math.Cos(a), 1);
                enemies[i][2] = Math.Round(ay + tiles * Math.Sin(a), 1);
            }
        }

        private static void Keep(World world, Rolled r, int x, int y)
        {
            var at = new IntPoint(x, y);
            if (!r.Under.ContainsKey(at)) r.Under[at] = world.Map[x, y].Clone();
        }

        private static void Unlay(World world, Rolled r)
        {
            ClearSpawnsOff(world, r.NoSpawn);
            foreach (var kv in r.Under)
            {
                WmapTile tile = kv.Value.Clone();
                tile.UpdateCount = (byte) (world.Map[kv.Key.X, kv.Key.Y].UpdateCount + 1);
                if (tile.ObjType == 0) tile.ObjId = world.Map[kv.Key.X, kv.Key.Y].ObjId;
                world.Map[kv.Key.X, kv.Key.Y] = tile;
            }
            r.Under.Clear();
        }

        public static IEnumerable<string> HeroLines(World world)
        {
            HeroState state;
            if (!heroStates.TryGetValue(world, out state)) yield break;
            foreach (Rolled r in state.Places)
                yield return string.Format("{0} ({1}, {2}): {3}", r.Place.place, r.Place.x, r.Place.y, r.Fight != null ? Anchor(r.Fight) : "nothing");
        }

        public static int HeroRefused(World world)
        {
            HeroState state;
            return heroStates.TryGetValue(world, out state) ? state.Refused : 0;
        }

        private static string Anchor(Fight f)
        {
            return string.Format("{0} ({1} at {2}, {3})", f.kind, f.enemies[0][0], Convert.ToInt32(f.enemies[0][1]), Convert.ToInt32(f.enemies[0][2]));
        }

        public static string ForceHero(World world, string kind)
        {
            HeroState state;
            if (!heroStates.TryGetValue(world, out state) || state.Fights == null) return null;
            Func<Fight, bool> named = f => f != null && (string.Equals(f.kind, kind, StringComparison.OrdinalIgnoreCase) ||
                string.Equals((string)f.enemies[0][0], kind, StringComparison.OrdinalIgnoreCase));
            Func<HeroChoice, bool> isKind = c => c.setpiece != null && named(state.Table.fights.FirstOrDefault(f => f.setpiece == c.setpiece));
            Rolled r = state.Places.FirstOrDefault(_ => named(_.Fight))
                       ?? state.Places.FirstOrDefault(_ => _.Place.roll.Any(c => isKind(c) && c.dx == 0 && c.dy == 0))
                       ?? state.Places.FirstOrDefault(_ => _.Place.roll.Any(isKind));
            if (r == null) return null;
            if (!named(r.Fight))
            {
                Placed old = state.Fights.FirstOrDefault(p => p.Fight == r.Fight);
                if (old != null)
                {
                    foreach (Entity e in old.Enemies)
                        if (e.Owner != null) world.LeaveWorld(e);
                    state.Fights.Remove(old);
                }
                Unlay(world, r);
                Release(Footprints(world), r);
                HeroChoice c = r.Place.roll.FirstOrDefault(_ => isKind(_) && _.dx == 0 && _.dy == 0) ?? r.Place.roll.First(isKind);
                int tiles = 0, props = 0;
                var lacking = new Dictionary<string, int>();
                Lay(world, state.Table, r, c, ref tiles, ref props, lacking);
                LogLacking("Realm heroes", lacking);
                int x0, y0, x1, y1;
                if (ChoiceSquare(state.Table, c, out x0, out y0, out x1, out y1))
                    Reserve(Footprints(world), r.Place.place + ": " + c.setpiece, x0, y0, x1, y1, r);
                if (r.Fight == null) return null;
                var placed = new Placed { Fight = r.Fight };
                Place(world, placed);
                state.Fights.Add(placed);
                log.InfoFormat("Realm heroes: {0} set to {1} by /heroes ({2} tiles, {3} props)", r.Place.place, r.Fight.setpiece, tiles, props);
            }
            return r.Place.place + ": " + Anchor(r.Fight);
        }

        private static EncounterPiece FindEncounter(string name)
        {
            EncounterPiece e = null;
            lock (gate)
                if (heroes?.encounters != null) heroes.encounters.TryGetValue(name, out e);
            return e;
        }

        public static int EncounterSize(string name)
        {
            return FindEncounter(name)?.size ?? 0;
        }

        public static bool LayEncounter(World world, string name, int x0, int y0, out double bossX, out double bossY)
        {
            bossX = bossY = 0;
            EncounterPiece e = FindEncounter(name);
            if (e == null) return false;
            var dat = world.Manager.GameData;
            var walls = new List<IntPoint>();
            var lacking = new Dictionary<string, int>();
            foreach (object[] g in e.tiles ?? new object[0][])
            {
                ushort ground;
                int x = x0 + Convert.ToInt32(g[0]), y = y0 + Convert.ToInt32(g[1]);
                if (!InMap(world, x, y)) continue;
                if (!dat.IdToTileType.TryGetValue((string)g[2], out ground)) { Lacking(lacking, (string)g[2]); continue; }
                WmapTile tile = world.Map[x, y].Clone();
                tile.TileId = ground;
                tile.ObjType = 0;
                world.Map[x, y] = tile;
            }
            foreach (object[] o in e.props ?? new object[0][])
            {
                ushort kind;
                int x = x0 + Convert.ToInt32(o[1]), y = y0 + Convert.ToInt32(o[2]);
                if (!InMap(world, x, y)) continue;
                if (!dat.IdToObjectType.TryGetValue((string)o[0], out kind)) { Lacking(lacking, (string)o[0]); continue; }
                WmapTile tile = world.Map[x, y].Clone();
                tile.ObjType = kind;
                if (tile.ObjId == 0) tile.ObjId = world.GetNextEntityId();
                world.Map[x, y] = tile;
                if (dat.ObjectDescs[kind].Class == "ConnectedWall") walls.Add(new IntPoint(x, y));
            }
            foreach (IntPoint w in walls)
            {
                WmapTile tile = world.Map[w.X, w.Y].Clone();
                ushort kind = tile.ObjType;
                tile.Name = ConnectionComputer.GetConnString((dx, dy) => InMap(world, w.X + dx, w.Y + dy) && world.Map[w.X + dx, w.Y + dy].ObjType == kind);
                world.Map[w.X, w.Y] = tile;
            }
            LogLacking("Realm Encounter " + name, lacking);
            bossX = x0 + e.anchor[0];
            bossY = y0 + e.anchor[1];
            return true;
        }

        private static bool InMap(World world, int x, int y)
        {
            return x >= 0 && y >= 0 && x < world.Map.Width && y < world.Map.Height;
        }
    }
}

namespace wServer.realm.commands
{
    internal class HeroesCommand : Command
    {
        public HeroesCommand() : base("heroes", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if ((player.Owner as worlds.GameWorld)?.Overseer == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            if (string.IsNullOrWhiteSpace(args))
            {
                var lines = worlds.RealmSetpieces.HeroLines(player.Owner).ToList();
                player.SendInfo("Realm heroes: " + lines.Count + " places, " + worlds.RealmSetpieces.HeroRefused(player.Owner) + " refused (no room for the ground)");
                foreach (string line in lines) player.SendInfo(line);
                return true;
            }
            string where = worlds.RealmSetpieces.ForceHero(player.Owner, args.Trim());
            if (where == null)
            {
                player.SendError("No hero place may hold " + args.Trim() + ".");
                return false;
            }
            player.SendInfo("Hero: " + where);
            return true;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
