using System;
using System.Collections.Generic;
using System.Linq;
using log4net;
using wServer.realm.entities;
using wServer.realm.setpieces;
using wServer.realm.terrain;
using wServer.realm.worlds;
using db;

namespace wServer.realm
{
    internal partial class Oryx
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (Oryx));
        private readonly int[] enemyCounts = new int[40];
        private readonly int[] enemyMaxCounts = new int[40];
        private readonly int[] terrainTiles = new int[40];
        private readonly HashSet<int> lateIds = new HashSet<int>();
        private readonly HashSet<int> placedIds = new HashSet<int>();

        private sealed class Encounter
        {
            public string Name;
            public ISetPiece SetPiece;
            public WmapTerrain Biome;
            public int MaxPerRealm;
            public double Weight = 1;
            public int Spawned { get { return count[0]; } set { count[0] = value; } }
            private int[] count = new int[1];
            public bool EventOnly;
            public string[] AliveWith;

            public Encounter CountWith(Encounter other)
            {
                count = other.count;
                return this;
            }
        }

        private readonly List<Encounter> events;

        private static List<Encounter> BaseEncounters() => new List<Encounter>
        {
            new Encounter { Name = "New Cube God", SetPiece = new EncounterSetPiece("New Cube God"), Biome = WmapTerrain.RealmSpriteForest },
            new Encounter { Name = "Towering Perfection", SetPiece = WithGround("Towering Perfection"), Biome = WmapTerrain.RealmSpriteForest },
            new Encounter { Name = "Daughter of Limon", SetPiece = new CapturedSetPiece("Daughter of Limon"), Biome = WmapTerrain.RealmSpriteForest },
            new Encounter { Name = "Legion General", SetPiece = new CapturedSetPiece("Legion General"), Biome = WmapTerrain.RealmAbandonedCity },
            new Encounter { Name = "Maze Minotaur", SetPiece = new MazeMinotaurSetPiece(), Biome = WmapTerrain.RealmAbandonedCity },
            new Encounter { Name = "The Plague Doctor", SetPiece = WithGround("The Plague Doctor"), Biome = WmapTerrain.RealmDeadChurch },
            new Encounter { Name = "Sigma Werewolf", SetPiece = new EncounterSetPiece("Sigma Werewolf"), Biome = WmapTerrain.RealmHauntedHallows },
            new Encounter { Name = "Skull Knight", SetPiece = new EncounterSetPiece("Skull Knight"), Biome = WmapTerrain.RealmHauntedHallows },
            new Encounter { Name = "Bloodroot Heart", SetPiece = new EncounterSetPiece("Bloodroot Heart"), Biome = WmapTerrain.RealmSanguineForest },
            new Encounter { Name = "Adult Baneserpent", SetPiece = new EncounterSetPiece("Adult Baneserpent"), Biome = WmapTerrain.RealmDeepSeaAbyss },
            new Encounter { Name = "Cube Deity", SetPiece = new EncounterSetPiece("Cube Deity"), Biome = WmapTerrain.RealmDeepSeaAbyss },
            new Encounter { Name = "New Train Encounter", SetPiece = new EncounterSetPiece("New Train Encounter"), Biome = WmapTerrain.RealmFloralEscape, MaxPerRealm = 1 },
            new Encounter { Name = "New Pentaract", SetPiece = new Pentaract(), Biome = WmapTerrain.RealmDeadChurch },
            new Encounter { Name = "New Skull Shrine", SetPiece = new CapturedGroundSetPiece("New Skull Shrine", new[] { "New Skull Shrine" }, 0f), Biome = WmapTerrain.RealmRisenHell },
            new Encounter { Name = "New Ghost Ship", SetPiece = WithGround("Ghost Ship", "New Ghost Ship", "New Ghost Ship Anchor"), Biome = WmapTerrain.RealmShipwreckCove, MaxPerRealm = 1 },
            new Encounter { Name = "New Grand Sphinx", SetPiece = new CapturedSetPiece("Grand Sphinx", "New Grand Sphinx"), Biome = WmapTerrain.RealmAbandonedCity, MaxPerRealm = 2 },
            new Encounter { Name = "New Lord of the Lost Lands", SetPiece = new ElderLostLands(), Biome = WmapTerrain.RealmRunicTundra },
        };

        private Random rand => wServer.logic.Behavior.Random;

        private GameWorld world;
        public bool ClosingStarted { get; private set; }
        public bool RealmClosed { get; private set; }

        public const int ScoreGoal = 5000;
        public int Score { get { return (int)scoreExact; } }
        private double scoreExact;
        private readonly HashSet<string> eventNames;
        private readonly Dictionary<string, string> keptBy;
        public int HeroesLeft { get; private set; }
        private int sentHeroes = -1, sentScore = -1;

        public double ScoreFor(ObjectDesc desc)
        {
            if (desc == null) return 0;
            if (!desc.Hero) return Math.Min(10.0, desc.MaxHP / 2000.0);
            double hero = Math.Max(50, Math.Min(250, desc.MaxHP / 20));
            return eventNames.Contains(desc.ObjectId) ? hero + 250 : hero;
        }

        public void SetScore(int points)
        {
            scoreExact = Math.Max(0, Math.Min(ScoreGoal, points));
        }

        public static bool IsHeroOfOryx(ObjectDesc desc)
        {
            return desc != null && desc.Hero && !desc.ObjectId.StartsWith("Beacon Guardian ", StringComparison.Ordinal);
        }

        private void CountHeroes()
        {
            HeroesLeft = world.HeroesOfOryx;
        }

        public Oryx(GameWorld world)
        {
            this.world = world;
            table = RealmMap.Configured != null ? RealmMap.Spawns(world.Manager) : spawn;
            if (RealmMap.Configured != null && world.Winter) RealmMap.AddWinterSpawns(world.Manager, table);
            events = EncountersFor(world.Winter);
            eventNames = new HashSet<string>(events.ConvertAll(e => e.Name));
            keptBy = events.Where(e => e.AliveWith != null).SelectMany(e => e.AliveWith.Select(k => new { Kind = k, e.Name }))
                .ToDictionary(x => x.Kind, x => x.Name);
            Init();
        }

        private static List<Encounter> AllEncounters()
        {
            var events = BaseEncounters();
            events.Add(new Encounter { Name = "New Train Encounter", SetPiece = new EncounterSetPiece("New Train Encounter"), Biome = WmapTerrain.RealmRunicTundra,
                MaxPerRealm = 1 }.CountWith(events.Find(e => e.Name == "New Train Encounter")));
            events.AddRange(MoreEncounters());
            return events;
        }

        #region "Spawn data"

        private static readonly Dictionary<WmapTerrain, Tuple<int, Tuple<string, double>[]>>
            spawn = new Dictionary<WmapTerrain, Tuple<int, Tuple<string, double>[]>>
            {
                {
                    WmapTerrain.ShoreSand, Tuple.Create(
                        100, new[]
                        {
                            Tuple.Create("Pirate", 0.01),
                            Tuple.Create("Piratess", 0.01),
                            Tuple.Create("Snake", 0.01),
                            Tuple.Create("Scorpion Queen", 0.01)
                        })
                },
                {
                    WmapTerrain.ShorePlains, Tuple.Create(
                        150, new[]
                        {
                            Tuple.Create("Bandit Leader", 0.01),
                            Tuple.Create("Red Gelatinous Cube", 0.01),
                            Tuple.Create("Purple Gelatinous Cube", 0.01),
                            Tuple.Create("Green Gelatinous Cube", 0.01)
                        })
                },
                {
                    WmapTerrain.LowPlains, Tuple.Create(
                        200, new[]
                        {
                            Tuple.Create("Hobbit Mage", 0.005),
                            Tuple.Create("Undead Hobbit Mage", 0.005),
                            Tuple.Create("Sumo Master", 0.005)
                        })
                },
                {
                    WmapTerrain.LowForest, Tuple.Create(
                        200, new[]
                        {
                            Tuple.Create("Elf Wizard", 0.005),
                            Tuple.Create("Goblin Mage", 0.005),
                            Tuple.Create("Easily Enraged Bunny", 0.005),
                            Tuple.Create("Forest Nymph", 0.005)
                        })
                },
                {
                    WmapTerrain.LowSand, Tuple.Create(
                        200, new[]
                        {
                            Tuple.Create("Sandsman King", 0.005),
                            Tuple.Create("Giant Crab", 0.005),
                            Tuple.Create("Sand Devil", 0.005)
                        })
                },
                {
                    WmapTerrain.MidPlains, Tuple.Create(
                        150, new[]
                        {
                            Tuple.Create("Fire Sprite", 0.005),
                            Tuple.Create("Ice Sprite", 0.005),
                            Tuple.Create("Magic Sprite", 0.005),
                            Tuple.Create("Pink Blob", 0.005),
                            Tuple.Create("Gray Blob", 0.005),
                            Tuple.Create("Earth Golem", 0.005),
                            Tuple.Create("Paper Golem", 0.005),
                            Tuple.Create("Big Green Slime", 0.005),
                            Tuple.Create("Swarm", 0.005),
                            Tuple.Create("Wasp Queen", 0.005),
                            Tuple.Create("Shambling Sludge", 0.005),
                            Tuple.Create("Orc King", 0.005)
                        })
                },
                {
                    WmapTerrain.MidForest, Tuple.Create(
                        150, new[]
                        {
                            Tuple.Create("Dwarf King", 0.005),
                            Tuple.Create("Metal Golem", 0.005),
                            Tuple.Create("Clockwork Golem", 0.005),
                            Tuple.Create("Werelion", 0.005),
                            Tuple.Create("Horned Drake", 0.005),
                            Tuple.Create("Red Spider", 0.005),
                            Tuple.Create("Black Bat", 0.005)
                        })
                },
                {
                    WmapTerrain.MidSand, Tuple.Create(
                        300, new[]
                        {
                            Tuple.Create("Desert Werewolf", 0.005),
                            Tuple.Create("Fire Golem", 0.005),
                            Tuple.Create("Darkness Golem", 0.005),
                            Tuple.Create("Sand Phantom", 0.005),
                            Tuple.Create("Nomadic Shaman", 0.005),
                            Tuple.Create("Great Lizard", 0.005)
                        })
                },
                {
                    WmapTerrain.HighPlains, Tuple.Create(
                        300, new[]
                        {
                            Tuple.Create("Shield Orc Key", 0.005),
                            Tuple.Create("Undead Dwarf God", 0.005)
                        })
                },
                {
                    WmapTerrain.HighForest, Tuple.Create(
                        300, new[]
                        {
                            Tuple.Create("Ogre King", 0.005),
                            Tuple.Create("Dragon Egg", 0.005),
                            Tuple.Create("Lizard God", 0.005)
                        })
                },
                {
                    WmapTerrain.HighSand, Tuple.Create(
                        250, new[]
                        {
                            Tuple.Create("Minotaur", 0.005),
                            Tuple.Create("Flayer God", 0.005),
                            Tuple.Create("Flamer King", 0.005)
                        })
                },
                {
                    WmapTerrain.Mountains, Tuple.Create(
                        100, new[]
                        {
                            Tuple.Create("White Demon", 0.01),
                            Tuple.Create("Sprite God", 0.01),
                            Tuple.Create("Medusa", 0.01),
                            Tuple.Create("Ent God", 0.01),
                            Tuple.Create("Beholder", 0.01),
                            Tuple.Create("Flying Brain", 0.01),
                            Tuple.Create("Slime God", 0.01),
                            Tuple.Create("Ghost God", 0.01),                            
                            Tuple.Create("Djinn", 0.01),
                            Tuple.Create("Mysterious Crystal", 0.01)
                        })
                },
            };

        #endregion

        private readonly Dictionary<WmapTerrain, Tuple<int, Tuple<string, double>[]>> table;

        public static double GetUniform(Random rand)
        {
            var u = (uint) (rand.NextDouble()*uint.MaxValue);
            return (u + 1.0)*2.328306435454494e-10;
        }

        public static double GetNormal(Random rand)
        {
            double u1 = GetUniform(rand);
            double u2 = GetUniform(rand);
            double r = Math.Sqrt(-2.0*Math.Log(u1));
            double theta = 2.0*Math.PI*u2;
            return r*Math.Sin(theta);
        }

        public static double GetNormal(Random rand, double mean, double standardDeviation)
        {
            return mean + standardDeviation*GetNormal(rand);
        }

        private ushort GetRandomObjType(Tuple<string, double>[] dat)
        {
            double total = 0;
            foreach (var k in dat) total += k.Item2;
            double p = rand.NextDouble()*total;
            double n = 0;
            ushort objType = 0;
            foreach (var k in dat)
            {
                n += k.Item2;
                if (n > p)
                {
                    objType = world.Manager.GameData.IdToObjectType[k.Item1];
                    break;
                }
            }
            return objType;
        }

        private readonly Dictionary<WmapTerrain, List<IntPoint>> spawnPoints = new Dictionary<WmapTerrain, List<IntPoint>>();
        private readonly Dictionary<WmapTerrain, float> spawnSpacing = new Dictionary<WmapTerrain, float>();

        private static bool NearBeacon(int x, int y)
        {
            return worlds.RealmSetpieces.InBeaconArea(x, y);
        }

        private const int PackSpread = 8;

        private bool InSight(int x, int y)
        {
            int r = world.SightRadius + PackSpread;
            foreach (Entity p in world.PlayersCollision.HitTest(x, y, r))
                if ((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) < r * r) return true;
            return false;
        }

        private const int SpawnAttempts = 2000;

        private bool PickSpawnPoint(WmapTerrain terrain, int w, int h, out IntPoint pt)
        {
            List<IntPoint> used;
            if (!spawnPoints.TryGetValue(terrain, out used)) spawnPoints[terrain] = used = new List<IntPoint>();
            float spacing;
            if (!spawnSpacing.TryGetValue(terrain, out spacing)) spacing = 8f;
            float sq = spacing*spacing;
            pt = new IntPoint();
            for (int attempt = 0; ; attempt++)
            {
                if (attempt >= SpawnAttempts) return false;
                pt.X = rand.Next(0, w);
                pt.Y = rand.Next(0, h);
                if (world.Map[pt.X, pt.Y].Terrain != terrain || !world.IsPassable(pt.X, pt.Y) || InSight(pt.X, pt.Y) || NearBeacon(pt.X, pt.Y) ||
                    RealmSetpieces.NoSpawn(world, pt.X, pt.Y))
                    continue;
                bool crowded = false;
                if (attempt < 400)
                    foreach (var u in used)
                    {
                        int dx = u.X - pt.X, dy = u.Y - pt.Y;
                        if (dx*dx + dy*dy < sq) { crowded = true; break; }
                    }
                if (crowded) continue;
                break;
            }
            used.Add(pt);
            if (used.Count > 4000) used.RemoveAt(rand.Next(0, used.Count));
            return true;
        }
        private int Spawn(ObjectDesc desc, WmapTerrain terrain, int w, int h, bool single = false)
        {
            Entity entity;
            int ret = 0;
            IntPoint pt;
            if (desc.Spawn != null && !single)
            {
                var num = (int) GetNormal(rand, desc.Spawn.Mean, desc.Spawn.StdDev);
                if (num > desc.Spawn.Max) num = desc.Spawn.Max;
                else if (num < desc.Spawn.Min) num = desc.Spawn.Min;

                if (!PickSpawnPoint(terrain, w, h, out pt)) return 0;

                for (int k = 0; k < num; k++)
                {
                    entity = Entity.Resolve(world.Manager, desc.ObjectType);
                    float gx = pt.X, gy = pt.Y;
                    for (int tries = 0; tries < 8; tries++)
                    {
                        float tx = pt.X + (float) (rand.NextDouble()*2 - 1)*7, ty = pt.Y + (float) (rand.NextDouble()*2 - 1)*7;
                        if (tx >= 0 && ty >= 0 && tx < w && ty < h && world.IsPassable((int) tx, (int) ty)
                            && world.Map[(int) tx, (int) ty].Terrain == terrain && !NearBeacon((int) tx, (int) ty)
                            && !RealmSetpieces.NoSpawn(world, (int) tx, (int) ty)) { gx = tx; gy = ty; break; }
                    }
                    entity.Move(gx, gy);
                    (entity as Enemy).Terrain = terrain;
                    world.EnterWorld(entity);
                    placedIds.Add(entity.Id);
                    born?.Add(entity.Id);
                    if (RealmSetpieces.HeroNoSpawnCount(world) > 0) lateIds.Add(entity.Id);
                    ret++;
                }
            }
            else
            {
                if (!PickSpawnPoint(terrain, w, h, out pt)) return 0;

                entity = Entity.Resolve(world.Manager, desc.ObjectType);
                entity.Move(pt.X, pt.Y);
                (entity as Enemy).Terrain = terrain;
                world.EnterWorld(entity);
                placedIds.Add(entity.Id);
                born?.Add(entity.Id);
                    if (RealmSetpieces.HeroNoSpawnCount(world) > 0) lateIds.Add(entity.Id);
                ret++;
            }
            return ret;
        }

        public const int RefillMs = 90000;
        private int refillNext;

        public void Refill(WmapTerrain terrain)
        {
            Dictionary<ushort, int> dead;
            if (!died.TryGetValue(terrain, out dead) || dead.Count == 0) return;
            died[terrain] = new Dictionary<ushort, int>();
            var alive = new Dictionary<ushort, int>();
            foreach (var kv in world.Enemies)
                if (kv.Value.Terrain == terrain)
                {
                    int n;
                    alive.TryGetValue(kv.Value.ObjectType, out n);
                    alive[kv.Value.ObjectType] = n + 1;
                }
            int made = 0;
            bool full = false;
            var later = died[terrain];
            foreach (var kv in loadCounts)
            {
                int owed;
                if (kv.Key.Item1 != terrain || !dead.TryGetValue(kv.Key.Item2, out owed)) continue;
                ObjectDesc desc = world.Manager.GameData.ObjectDescs[kv.Key.Item2];
                if (desc.PerRealmMax != null) continue;
                if (desc.Hero && Score >= ScoreGoal) continue;
                int kindMade = 0;
                if (!full)
                {
                    int have;
                    alive.TryGetValue(desc.ObjectType, out have);
                    int want = Math.Min(kv.Value, have + owed);
                    while (have < want)
                    {
                        ObjectDesc alien = StandIn(terrain);
                        int n = alien != null ? SpawnStandIns(alien, desc, terrain, want - have)
                            : Spawn(desc, terrain, world.Map.Width, world.Map.Height, desc.Spawn == null || want - have < desc.Spawn.Max);
                        if (n == 0) { full = true; break; }
                        have += n;
                        kindMade += n;
                    }
                    made += kindMade;
                    if (!full) continue;
                }
                int prev;
                later.TryGetValue(kv.Key.Item2, out prev);
                if (owed - kindMade > 0) later[kv.Key.Item2] = prev + owed - kindMade;
            }
            if (made > 0) Refilled.Add(Tuple.Create(Environment.TickCount, terrain, made));
            if (Refilled.Count > 200) Refilled.RemoveAt(0);
        }

        private readonly Dictionary<WmapTerrain, Dictionary<ushort, int>> died = new Dictionary<WmapTerrain, Dictionary<ushort, int>>();

        private void Died(Enemy enemy)
        {
            if (RealmMap.Configured == null || enemy.ObjectDesc == null || enemy.Terrain == WmapTerrain.None) return;
            if (!loadCounts.ContainsKey(Tuple.Create(enemy.Terrain, enemy.ObjectType))) return;
            Owe(enemy.Terrain, enemy.ObjectType);
        }

        private void Owe(WmapTerrain terrain, ushort kind)
        {
            Dictionary<ushort, int> dead;
            if (!died.TryGetValue(terrain, out dead)) died[terrain] = dead = new Dictionary<ushort, int>();
            int n;
            dead.TryGetValue(kind, out n);
            dead[kind] = n + 1;
        }

        public int Owed(WmapTerrain terrain)
        {
            Dictionary<ushort, int> dead;
            return died.TryGetValue(terrain, out dead) ? dead.Values.Sum() : 0;
        }

        public readonly List<Tuple<int, WmapTerrain, int>> Refilled = new List<Tuple<int, WmapTerrain, int>>();

        public int RefillPassMs { get { return table.Count == 0 ? RefillMs : RefillMs / table.Count; } }

        public int PassesUntil(WmapTerrain terrain)
        {
            var keys = table.Keys.ToList();
            int i = keys.IndexOf(terrain);
            return i < 0 ? -1 : ((i - refillNext) % keys.Count + keys.Count) % keys.Count;
        }

        public List<Tuple<string, int, int>> KindsIn(WmapTerrain terrain)
        {
            var alive = new Dictionary<ushort, int>();
            foreach (var kv in world.Enemies)
                if (kv.Value.Terrain == terrain) { int n; alive.TryGetValue(kv.Value.ObjectType, out n); alive[kv.Value.ObjectType] = n + 1; }
            var list = new List<Tuple<string, int, int>>();
            foreach (var kv in loadCounts)
                if (kv.Key.Item1 == terrain)
                {
                    int n;
                    alive.TryGetValue(kv.Key.Item2, out n);
                    list.Add(Tuple.Create(world.Manager.GameData.ObjectDescs[kv.Key.Item2].ObjectId, n, kv.Value));
                }
            return list;
        }

        private readonly Dictionary<Tuple<WmapTerrain, ushort>, int> loadCounts = new Dictionary<Tuple<WmapTerrain, ushort>, int>();

        private int PlacedOf(ushort objType)
        {
            int n = 0;
            foreach (var kv in loadCounts)
                if (kv.Key.Item2 == objType) n += kv.Value;
            return n;
        }

        private bool PerRealmFull(ushort objType)
        {
            int? max = world.Manager.GameData.ObjectDescs[objType].PerRealmMax;
            return max != null && PlacedOf(objType) >= max.Value;
        }

        public void Init()
        {
            log.InfoFormat("Oryx is controlling world {0}({1})...", world.Id, world.Name);
            int w = world.Map.Width;
            int h = world.Map.Height;
            var stats = new int[40];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    WmapTile tile = world.Map[x, y];
                    if (tile.Terrain != WmapTerrain.None)
                        stats[(int) tile.Terrain - 1]++;
                }

            log.Info("Spawning minions...");
            foreach (var i in table)
            {
                WmapTerrain terrain = i.Key;
                int idx = (int) terrain - 1;
                int enemyCount = stats[idx]/i.Value.Item1;
                spawnSpacing[terrain] = Math.Max(6f, Math.Min(14f, 0.7f*(float) Math.Sqrt(i.Value.Item1)));
                enemyMaxCounts[idx] = enemyCount;
                enemyCounts[idx] = 0;
                for (int j = 0; j < enemyCount; j++)
                {
                    ushort objType = GetRandomObjType(i.Value.Item2);
                    if (objType == 0) continue;
                    if (PerRealmFull(objType)) continue;

                    int made = Spawn(world.Manager.GameData.ObjectDescs[objType], terrain, w, h);
                    enemyCounts[idx] += made;
                    var kind = Tuple.Create(terrain, objType);
                    int had;
                    loadCounts.TryGetValue(kind, out had);
                    loadCounts[kind] = had + made;
                    if (enemyCounts[idx] >= enemyCount) break;
                }
                if (RealmMap.Configured != null)
                    foreach (var k in i.Value.Item2)
                    {
                        ushort t;
                        if (!world.Manager.GameData.IdToObjectType.TryGetValue(k.Item1, out t)) continue;
                        ObjectDesc d = world.Manager.GameData.ObjectDescs[t];
                        if (d.PerRealmMax == null || PlacedOf(t) > 0) continue;
                        int made = Spawn(d, terrain, w, h, true);
                        enemyCounts[idx] += made;
                        loadCounts[Tuple.Create(terrain, t)] = made;
                    }
                terrainTiles[idx] = stats[idx];
                log.InfoFormat("  {0}: {1} tiles, target {2}, spawned {3}", terrain, stats[idx], enemyCount, enemyCounts[idx]);
            }
            log.Info("Oryx is done.");
        }

        public List<string> Densities(bool verbose = false)
        {
            placedIds.RemoveWhere(id => !world.Enemies.ContainsKey(id));
            var placed = new int[40];
            var made = new int[40];
            var kinds = new Dictionary<WmapTerrain, Dictionary<string, int>>();
            foreach (var kv in world.Enemies)
            {
                Enemy e = kv.Value;
                if (e.Terrain == WmapTerrain.None) continue;
                int idx = (int) e.Terrain - 1;
                if (placedIds.Contains(e.Id)) { placed[idx]++; continue; }
                made[idx]++;
                Dictionary<string, int> k;
                if (!kinds.TryGetValue(e.Terrain, out k)) kinds[e.Terrain] = k = new Dictionary<string, int>();
                string name = e.ObjectDesc?.ObjectId ?? "?";
                int n;
                k.TryGetValue(name, out n);
                k[name] = n + 1;
            }
            var lines = new List<string>();
            foreach (var i in table)
            {
                int idx = (int) i.Key - 1;
                lines.Add(string.Format("{0}: {1} enemies on {2} tiles, {3} tiles an enemy (target {4}), {5} more made by them", i.Key, placed[idx],
                    terrainTiles[idx], placed[idx] > 0 ? terrainTiles[idx] / placed[idx] : 0, i.Value.Item1, made[idx]));
                if (!verbose) continue;
                Dictionary<string, int> k;
                lines.Add(string.Format("  {0} made: {1}", i.Key, kinds.TryGetValue(i.Key, out k)
                    ? string.Join(", ", k.OrderByDescending(x => x.Value).Select(x => x.Key + " " + x.Value)) : "none"));
            }
            return lines;
        }

        public void Tick(RealmTime time)
        {
            if (time.tickCount % world.Manager.Logic.TicksFor(2000) == 0) CountHeroes();
            if (time.tickCount > 0 && time.tickCount % world.Manager.Logic.TicksFor(TauntMs) == 0 && !RealmClosed) HandleAnnouncements();
            if (RealmMap.Configured != null && table.Count > 0 && time.tickCount > 0 && time.tickCount % world.Manager.Logic.TicksFor(RefillPassMs) == 0)
                Refill(table.Keys.ElementAt(refillNext++ % table.Count));
            if (HeroesLeft != sentHeroes || Score != sentScore)
            {
                sentHeroes = HeroesLeft;
                sentScore = Score;
                foreach (var p in world.Players.Values) p.UpdateCount++;
            }
            if (!ClosingStarted && Score >= ScoreGoal) Close(CloseCountdownMs);
            InvasionTick();
            PermafrostTick(time);
            InterregnumTick(time);
            WinterTick(time);
        }

        public const int CloseCountdownMs = 120 * 1000;
        public const int CastleTransferMs = 10000;
        private const string ImpudenceLine = "I WILL SUFFER NO MORE OF YOUR IMPUDENCE!";
        private const string ClosedLine = "I HAVE CLOSED THIS REALM! YOU WILL NOT LIVE TO SEE THE LIGHT OF DAY!";
        private const string FailedLine = "MY MINIONS HAVE FAILED ME!";
        private const string WrathLine = "BUT NOW YOU SHALL FEEL MY WRATH";
        private const string CastleLine = "COME MEET YOUR DOOM AT THE WALLS OF MY CASTLE";
        private int castleAt = -1;

        public bool Close(int countdownMs)
        {
            if (ClosingStarted) return false;
            ClosingStarted = true;
            if (scoreExact < ScoreGoal) scoreExact = ScoreGoal;
            log.InfoFormat("Oryx closes realm {0}({1}); the castle in {2} s", world.Id, world.Name, countdownMs / 1000);
            BroadcastMsg(ImpudenceLine);
            BroadcastMsg(ClosedLine);
            world.Manager.Monitor.WorldClosed(world);
            castleAt = Environment.TickCount + countdownMs;
            world.Timers.Add(new WorldTimer(countdownMs, (w, t) => Shake()));
            return true;
        }

        public int SecondsToCastle { get { return ClosingStarted && !RealmClosed ? Math.Max(0, (castleAt - Environment.TickCount + 999) / 1000) : -1; } }

        private void Shake()
        {
            BroadcastMsg(FailedLine);
            BroadcastMsg(WrathLine);
            BroadcastMsg(CastleLine);
            foreach (var p in world.Players.Values)
            {
                p.Client.SendPacket(new networking.svrPackets.ShowEffectPacket { EffectType = EffectType.Earthquake, TargetId = p.Id, PosA = new Position(), PosB = new Position(), Color = new ARGB(0) });
                p.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invincible, DurationMS = -1 });
            }
            World castle = new OryxCastle();
            world.Manager.AddWorldAsync(castle, built => { });
            world.Timers.Add(new WorldTimer(CastleTransferMs, (w, t) => SendWhenBuilt(castle)));
        }

        private void SendWhenBuilt(World castle)
        {
            if (castle.Building) { world.Timers.Add(new WorldTimer(200, (w, t) => SendWhenBuilt(castle))); return; }
            SendToCastle(castle);
        }

        private void SendToCastle(World castle)
        {
            RealmClosed = true;
            foreach (var p in world.Players.Values)
                if (p.Client != null) p.Client.Reconnect(new networking.svrPackets.ReconnectPacket
                {
                    Host = "",
                    Port = Program.Port,
                    GameId = castle.Id,
                    Name = castle.Name,
                    Key = Empty<byte>.Array,
                });
            world.Reset();
        }

        private void BroadcastMsg(string message)
        {
            world.Manager.Chat.Oryx(world, message);
        }

        public const int TauntMs = 120 * 1000;
        private static Tuple<string, TauntData>[] announced;
        private static Tuple<string, TauntData>[] Announced
        {
            get { return announced ?? (announced = AllTaunts.Where(t => t.Item2.final != null || t.Item2.numberOfEnemies != null).ToArray()); }
        }

        public string HandleAnnouncements(string kind = null)
        {
            Tuple<string, TauntData> taunt = kind == null ? Announced[rand.Next(0, Announced.Length)] : Announced.FirstOrDefault(t => t.Item1 == kind);
            if (taunt == null) return null;
            int count = 0;
            foreach (var i in world.Enemies)
                if (i.Value.ObjectDesc != null && i.Value.ObjectDesc.ObjectId == taunt.Item1 && i.Value.HP > 0) count++;
            if (count == 0) return null;
            string[] arr = count > 1 && taunt.Item2.numberOfEnemies != null ? taunt.Item2.numberOfEnemies : taunt.Item2.final ?? taunt.Item2.numberOfEnemies;
            string msg = arr[rand.Next(0, arr.Length)].Replace("{COUNT}", count.ToString());
            BroadcastMsg(msg);
            return msg;
        }

        public void OnPlayerEntered(Player player)
        {
            player.SendEnemy("Oryx the Mad God", "You are food for my minions!");
        }

        private static bool IsEventGround(WmapTerrain t)
        {
            if (t >= WmapTerrain.Mountains && t <= WmapTerrain.MidForest) return true;
            return t == WmapTerrain.RealmHighDesert || t == WmapTerrain.RealmHighForest || t == WmapTerrain.RealmHighPlains ||
                   t >= WmapTerrain.RealmHauntedHallows;
        }

        public string SpawnRandomEvent(string name, out string noGround)
        {
            var open = OpenEncounters();
            var evt = name != null ? open.Find(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) : PickEncounter();
            noGround = null;
            if (evt == null) return null;
            string came = SpawnEvent(evt);
            if (came == null) noGround = this.noGround;
            return came;
        }

        private List<Encounter> OpenEncounters()
        {
            var alive = StandingEncounters();
            return events.FindAll(e => !alive.Contains(e.Name) && (e.MaxPerRealm == 0 || e.Spawned < e.MaxPerRealm));
        }

        private Encounter PickEncounter()
        {
            var open = OpenEncounters().FindAll(e => !e.EventOnly);
            return open.Count == 0 ? null : Weighed(open);
        }

        private Encounter Weighed(List<Encounter> open)
        {
            double roll = rand.NextDouble() * open.Sum(e => e.Weight);
            foreach (var e in open)
                if ((roll -= e.Weight) < 0) return e;
            return open[open.Count - 1];
        }

        private IntPoint? FindSpot(Encounter evt, Random rnd, List<worlds.RealmSetpieces.Footprint> taken, bool dry)
        {
            bool fixedRealm = RealmMap.Configured != null;
            IntPoint? jotunnSpot = fixedRealm ? JotunnSpot(evt) : null;
            if (jotunnSpot != null) { lastOnSpot = true; offSpots = null; noGround = null; return jotunnSpot; }
            IntPoint? lordSpot = fixedRealm ? WinterSpot(evt, taken) : null;
            if (lordSpot != null) { lastOnSpot = true; offSpots = null; noGround = null; return lordSpot; }
            int near = 0, spots = fixedRealm ? SpotsOf(evt.Biome).Count : 0;
            IntPoint? fixedSpot = fixedRealm ? FixedSpot(evt, rnd, taken, dry, out near) : null;
            lastOnSpot = fixedSpot != null;
            offSpots = fixedSpot != null || spots == 0 ? null : near == 0 ? "all taken" :
                string.Format("{0} taken, {1} with a player within 16 tiles", spots - near, near);
            noGround = null;
            if (fixedSpot != null) return fixedSpot;
            int size = evt.SetPiece.Size, half = (size - 1) / 2;
            for (int attempt = 0; ; attempt++)
            {
                int x = rnd.Next(0, world.Map.Width), y = rnd.Next(0, world.Map.Height);
                WmapTerrain t = world.Map[x, y].Terrain;
                bool ground = fixedRealm ? t == evt.Biome : IsEventGround(t);
                if (((fixedRealm || attempt < 200000) && !ground) || t == WmapTerrain.None || !world.IsPassable(x, y) ||
                    (!dry && world.AnyPlayerNearby(x, y)) ||
                    !worlds.RealmSetpieces.Fits(world, taken, x - half, y - half, x - half + size - 1, y - half + size - 1))
                {
                    if (attempt < (fixedRealm ? 200000 : 400000)) continue;
                    noGround = string.Format("no ground for {0}{1}{2}", evt.Name, fixedRealm ? " in " + evt.Biome : "",
                        offSpots != null ? " (its spots: " + offSpots + ")" : "");
                    if (!dry && offSpots == "all taken") log.InfoFormat("Oryx found no ground for {0}; it is not spawned: {1}", evt.Name, noGround);
                    else if (!dry) log.WarnFormat("Oryx found no ground for {0}; it is not spawned: {1}", evt.Name, noGround);
                    return null;
                }
                return new IntPoint(x - half, y - half);
            }
        }

        public int DryEncounters(List<worlds.RealmSetpieces.Footprint> taken, Random rnd)
        {
            int placed = 0;
            foreach (Encounter evt in events)
                for (int i = 0; i < Math.Max(evt.MaxPerRealm, 1); i++)
                {
                    IntPoint? at = FindSpot(evt, rnd, taken, true);
                    if (at == null) continue;
                    worlds.RealmSetpieces.Reserve(taken, FootprintName(evt), at.Value.X, at.Value.Y, at.Value.X + evt.SetPiece.Size - 1, at.Value.Y + evt.SetPiece.Size - 1,
                        new EventMark { Name = evt.Name });
                    placed++;
                }
            return placed;
        }

        private string SpawnEvent(Encounter evt)
        {
            var setpiece = evt.SetPiece;
            var taken = worlds.RealmSetpieces.Footprints(world);
            ReleaseGone(taken);
            IntPoint? spot = FindSpot(evt, rand, taken, false);
            if (spot == null) return null;
            var pt = spot.Value;
            worlds.RealmSetpieces.Reserve(taken, FootprintName(evt), pt.X, pt.Y, pt.X + setpiece.Size - 1, pt.Y + setpiece.Size - 1, new EventMark { Name = evt.Name });
            setpiece.RenderSetPiece(world, pt);
            evt.Spawned++;
            log.InfoFormat("Oryx spawned {0} at ({1}, {2}).", evt.Name, pt.X, pt.Y);
            var taunt = Taunts(evt.Name);
            if (taunt != null && taunt.Value.spawn != null) BroadcastMsg(taunt.Value.spawn[rand.Next(taunt.Value.spawn.Length)]);
            int cx = pt.X + (setpiece.Size - 1) / 2, cy = pt.Y + (setpiece.Size - 1) / 2;
            WmapTerrain under = SpotsOf(evt.Biome).Exists(s => s.X == cx && s.Y == cy) ? evt.Biome : world.Map[cx, cy].Terrain;
            return string.Format("{0} at {1}, {2} ({3}){4}", evt.Name, cx, cy, under, offSpots != null ? "; off its biome's spots, " + offSpots : "");
        }

        private static TauntData? Taunts(string objectId)
        {
            foreach (var i in AllTaunts)
                if (i.Item1 == objectId) return i.Item2;
            return null;
        }

        public void OnEnemyKilled(Enemy enemy, Player killer)
        {
            Died(enemy);
            InvasionKill(enemy);
            LayHeroHelper(enemy);
            if (scoreExact < ScoreGoal && !enemy.KilledByAdmin) scoreExact = Math.Min(ScoreGoal, scoreExact + ScoreFor(enemy.ObjectDesc));
            CountHeroes();
            if (IsHeroOfOryx(enemy.ObjectDesc) && HeroesLeft > 0) HeroesLeft--;
            if (enemy.ObjectDesc != null && (enemy.ObjectDesc.Quest || eventNames.Contains(enemy.ObjectDesc.ObjectId) ||
                Taunts(enemy.ObjectDesc.ObjectId)?.death != null))
            {
                var dat = Taunts(enemy.ObjectDesc.ObjectId);
                if (dat != null)
                {
                    var lines = new List<string>();
                    if (dat.Value.death != null) lines.AddRange(dat.Value.death);
                    if (killer != null && dat.Value.killed != null) lines.AddRange(dat.Value.killed);
                    if (lines.Count > 0) BroadcastMsg(lines[rand.Next(lines.Count)].Replace("{KILLER}", killer != null ? killer.Name : ""));
                }

                bool isEvent = eventNames.Contains(enemy.ObjectDesc.ObjectId);
                if (RealmMap.Configured == null && killer != null && !isEvent && enemy.ObjectDesc.Hero && !ClosingStarted &&
                    rand.NextDouble() < EncounterChance)
                {
                    var evt = PickEncounter();
                    if (evt != null) SpawnEvent(evt);
                }
            }
            if (RealmMap.Configured != null && enemy.ObjectDesc != null && enemy.ObjectDesc.RealmScore != null)
                foreach (string biome in enemy.ObjectDesc.RealmScoreBiomes)
                    AddBiomeScore(biome, enemy.ObjectDesc.RealmScore.Value, enemy.ObjectDesc.Hero ? enemy.ObjectDesc.ObjectId : null);
        }

        private const double EncounterChance = 0.25;

        private static readonly Dictionary<string, WmapTerrain> ExaltBiomes = new Dictionary<string, WmapTerrain>
        {
            { "Abandoned", WmapTerrain.RealmAbandonedCity }, { "SpriteForest", WmapTerrain.RealmSpriteForest },
            { "DeadChurch", WmapTerrain.RealmDeadChurch }, { "HauntedHallows", WmapTerrain.RealmHauntedHallows },
            { "CoralReefs", WmapTerrain.RealmCoralReefs }, { "ShipWreck", WmapTerrain.RealmShipwreckCove },
            { "RisenHell", WmapTerrain.RealmRisenHell }, { "SanguineForest", WmapTerrain.RealmSanguineForest },
            { "Carboniferous", WmapTerrain.RealmCarboniferous }, { "RunicTundra", WmapTerrain.RealmRunicTundra },
            { "DeepSea", WmapTerrain.RealmDeepSeaAbyss }, { "FloralEscape", WmapTerrain.RealmFloralEscape },
            { "Beach", WmapTerrain.RealmBeach }, { "UndeadForest", WmapTerrain.RealmUndeadForest }, { "Forest", WmapTerrain.RealmLowForest },
            { "Plains", WmapTerrain.RealmMidPlains }, { "Nature", WmapTerrain.RealmNatureRuins }, { "MidDesert", WmapTerrain.RealmDesert },
            { "HighDesert", WmapTerrain.RealmHighDesert }, { "HigherForest", WmapTerrain.RealmHighForest },
            { "HigherPlains", WmapTerrain.RealmHighPlains },
            { "EternalFrost", WmapTerrain.RealmEternalFrost },
        };
        private static readonly HashSet<WmapTerrain> VeteranBiomes = new HashSet<WmapTerrain>
        {
            WmapTerrain.RealmSanguineForest, WmapTerrain.RealmCarboniferous, WmapTerrain.RealmRunicTundra, WmapTerrain.RealmDeepSeaAbyss,
            WmapTerrain.RealmFloralEscape,
        };
        public const int AdeptMark = 2000, VeteranMark = 3000;
        private const double AdeptChance = 0.4, VeteranChance = 0.6;
        private readonly Dictionary<WmapTerrain, int> biomeScore = new Dictionary<WmapTerrain, int>();

        public static int MarkOf(WmapTerrain biome) { return VeteranBiomes.Contains(biome) ? VeteranMark : AdeptMark; }

        public int BiomeScore(WmapTerrain biome)
        {
            int s;
            return biomeScore.TryGetValue(biome, out s) ? s : 0;
        }

        public string AddBiomeScore(string exaltBiome, int points, string hero = null)
        {
            WmapTerrain biome;
            if (!ExaltBiomes.TryGetValue(exaltBiome.Trim(), out biome)) return null;
            return AddBiomeScore(biome, points, false, hero);
        }

        public string AddBiomeScore(WmapTerrain biome, int points, bool sure = false, string hero = null)
        {
            int before = BiomeScore(biome), after = before + points, mark = MarkOf(biome);
            biomeScore[biome] = after;
            var rec = LogOf(biome);
            if (hero != null)
            {
                rec.HeroKills++;
                rec.LastHero = hero;
            }
            if (after / mark <= before / mark) return null;
            rec.Steps++;
            string refused = RealmClosed ? "the Realm has closed (its players went to Oryx's Castle)" : null;
            sure |= rec.RollKept;
            var open = OpenEncounters().FindAll(e => e.Biome == biome && !e.EventOnly);
            if (refused == null && open.Count == 0) refused = "none of its Encounters may come (each alive or used up)";
            if (refused == null && !sure && rand.NextDouble() >= (mark == VeteranMark ? VeteranChance : AdeptChance))
            {
                rec.Missed++;
                log.InfoFormat("{0} reached {1} points: no Encounter this time", biome, after);
                return "no Encounter (the roll missed)";
            }
            string came = refused == null ? SpawnEvent(Weighed(open)) : null;
            if (came == null && refused == null)
            {
                refused = (noGround ?? "no ground for it") + "; the roll is kept for the next step";
                rec.RollKept = true;
            }
            if (refused != null)
            {
                rec.Refused++;
                rec.LastRefusal = refused;
                log.InfoFormat("{0} reached {1} points: no Encounter, {2}", biome, after, refused);
                return "no Encounter: " + refused;
            }
            rec.RollKept = false;
            rec.Brought++;
            rec.LastBrought = came;
            return came;
        }

        private struct TauntData
        {
            public string[] final;
            public string[] killed;
            public string[] death;
            public string[] numberOfEnemies;
            public string[] spawn;
        }

        #region "Taunt data"

        private static readonly Tuple<string, TauntData>[] criticalEnemies =
        {
            Tuple.Create("Legion General", new TauntData
            {
                spawn = new[]
                {
                    "A proper Legion General shall claim this Abandoned City for my rule alone!"
                },
                final = new[]
                {
                    "I expect the Legion to easily trample these cowards!"
                },
                death = new[]
                {
                    "A disgraceful general deserves no rank in my Legion!"
                },
                killed = new[]
                {
                    "{KILLER}, I must thank you for ridding my Legion of such an unworthy general!"
                }
            }),
            Tuple.Create("New Cube God", new TauntData
            {
                spawn = new[]
                {
                    "Your meager abilities cannot possibly challenge a Calcium God!"
                },
                numberOfEnemies = new[]
                {
                    "You piteous cretins! {COUNT} Calcium Gods still guard me!",
                    "Your pathetic rabble will never survive against my {COUNT} Calcium Gods!",
                    "Filthy vermin! My {COUNT} Calcium Gods will exterminate you!",
                    "You feeble creatures have no hope against my {COUNT} Calcium Gods!",
                    "Loathsome slugs! My {COUNT} Calcium Gods will defeat you!"
                },
                final = new[]
                {
                    "Worthless mortals! A mighty Calcium God defends me!",
                    "Wretched mongrels! An unconquerable Calcium God is my bulwark!"
                },
                death = new[]
                {
                    "You have dispatched my Calcium God, but you will never escape my Realm!"
                },
                killed = new[]
                {
                    "{KILLER}, you pathetic swine! How dare you assault my Calcium God?",
                    "{KILLER}, you wretched dog! You killed my Calcium God!",
                    "{KILLER}, you may have destroyed my Calcium God but you will never defeat me!",
                    "I have many more Calcium Gods, {KILLER}!"
                }
            }),
            Tuple.Create("Maze Minotaur", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! The Maze Minotaur has awakened in the Abandoned City!"
                },
                final = new[]
                {
                    "You will never survive my realm while the Maze Minotaur remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated that Maze Minotaur!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! That Maze Minotaur will not go unavenged!"
                }
            }),
            Tuple.Create("Towering Perfection", new TauntData
            {
                spawn = new[]
                {
                    "Those cubes in the Sprite Forest have assembled themselves into an unstoppable Towering Perfection!"
                },
                death = new[]
                {
                    "How could you have toppled perfection? I will see to it personally that your death is a painful one!"
                }
            }),
            Tuple.Create("The Plague Doctor", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! The Plague Doctor has arrived in the Dead Church!"
                },
                final = new[]
                {
                    "You will never survive my realm while the Plague Doctor remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated that Plague Doctor!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! That Plague Doctor will not go unavenged!"
                }
            }),
            Tuple.Create("Sigma Werewolf", new TauntData
            {
                spawn = new[]
                {
                    "Ah, the Sigma Werewolf! Troublesome as it is, I'm sure it will crush any opposition in the Haunted Hallows!"
                },
                final = new[]
                {
                    "The longer the Sigma Werewolf stays away from my Castle the better!"
                },
                death = new[]
                {
                    "What kind of soulless monster would kill the Sigma Werewolf?"
                },
                killed = new[]
                {
                    "What did the Sigma Werewolf ever do to you, {KILLER}?"
                }
            }),
            Tuple.Create("Daughter of Limon", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! The Daughter of Limon has arrived in the Sprite Forest!"
                },
                final = new[]
                {
                    "You will never survive my realm while the Daughter of Limon remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated the Daughter of Limon!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! The Daughter of Limon will return!"
                }
            }),
            Tuple.Create("Bloodroot Heart", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! The Bloodroot Heart has awakened in the Sanguine Forest!"
                },
                final = new[]
                {
                    "You will never survive my realm while the Bloodroot Heart remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated the Bloodroot Heart!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! The Bloodroot Heart will return!"
                }
            }),
            Tuple.Create("Adult Baneserpent", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! The Adult Baneserpent has arrived in the Deep Sea Abyss!"
                },
                final = new[]
                {
                    "You will never survive my realm while an Adult Baneserpent remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated that Adult Baneserpent!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! That Adult Baneserpent will not go unavenged!"
                }
            }),
            Tuple.Create("Cube Deity", new TauntData
            {
                spawn = new[]
                {
                    "A Cube Deity in the Deep Sea Abyss will succeed where my Cube Gods have failed in your extermination!"
                },
                death = new[]
                {
                    "You will pay with your life for your butchering of the Cube Deity!"
                }
            }),
            Tuple.Create("Skull Knight", new TauntData
            {
                spawn = new[]
                {
                    "Abandon hope! A Skull Knight has arrived in the Haunted Hallows!"
                },
                final = new[]
                {
                    "You will never survive my realm while a Skull Knight remains!"
                },
                death = new[]
                {
                    "Impossible! There's no way you could have defeated that Skull Knight!"
                },
                killed = new[]
                {
                    "Your days are numbered, {KILLER}! That Skull Knight will not go unavenged!"
                }
            }),
            Tuple.Create("New Train Encounter", new TauntData
            {
                spawn = new[]
                {
                    "Those puny Kogbolds are sending out another Expedition Engine!",
                    "That chuffing Core thinks it will be able to subjugate my realm?"
                },
                final = new[]
                {
                    "I will send those Kogbolds back to the stone age!",
                    "The only thing those Kogbolds will find up here is death!"
                },
                death = new[]
                {
                    "The Kogbolds Expeditionary force has been defeated!",
                    "You fools will meet your fates at the machines that lie within that factory."
                },
                killed = new[]
                {
                    "The Kogbolds Expeditionary force has been defeated!",
                    "You fools will meet your fates at the machines that lie within that factory."
                }
            }),
            Tuple.Create("Lich", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "I am invincible while my {COUNT} Liches still stand!",
                    "My {COUNT} Liches will feast on your essence!"
                },
                final = new[]
                {
                    "My final Lich will protect me forever!",
                    "My final Lich shall consume your souls!"
                }
            }),
            Tuple.Create("Ent Ancient", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "Mortal scum! My {COUNT} Ent Ancients will defend me forever!",
                    "My forest of {COUNT} Ent Ancients is all the protection I need!"
                },
                final = new[]
                {
                    "My final Ent Ancient will destroy you all!",
                    "My final Ent Ancient shall crush you!"
                }
            }),
            Tuple.Create("Oasis Giant", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "My {COUNT} Oasis Giants will feast on your flesh!",
                    "You have no hope against my {COUNT} Oasis Giants!"
                },
                final = new[]
                {
                    "A powerful Oasis Giant still fights for me!",
                    "You will never defeat me while an Oasis Giant remains!"
                }
            }),
            Tuple.Create("Phoenix Lord", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "Maggots! My {COUNT} Phoenix Lords will burn you to ash!",
                    "My {COUNT} Phoenix Lords will serve me forever!"
                },
                final = new[]
                {
                    "My last Phoenix Lord will blacken your bones!",
                    "My final Phoenix Lord will never fall!"
                }
            }),
            Tuple.Create("Ghost King", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "My {COUNT} Ghost Kings give me more than enough protection!",
                    "Pathetic humans! My {COUNT} Ghost Kings shall destroy you utterly!"
                },
                final = new[]
                {
                    "A mighty Ghost King remains to guard me!",
                    "My final Ghost King is untouchable!"
                }
            }),
            Tuple.Create("Cyclops God", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "My {COUNT} powerful Cyclops Gods will smash you!",
                    "Cretins! I have {COUNT} Cyclops Gods to guard me!"
                },
                final = new[]
                {
                    "My last Cyclops God will smash you to pieces!",
                    "My final Cyclops God shall crush your puny skulls!"
                }
            }),
            Tuple.Create("Red Demon", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "Fools! There is no escape from my {COUNT} Red Demons!",
                    "My legion of {COUNT} Red Demons live only to serve me!"
                },
                final = new[]
                {
                    "My final Red Demon is unassailable!",
                    "A Red Demon still guards me!"
                }
            }),
            Tuple.Create("Deathmage", new TauntData
            {
                numberOfEnemies = new[]
                {
                    "Fools! I still have {COUNT} deathmages protecting me!",
                    "My {COUNT} deathmages will collect your bones!"
                },
                final = new[]
                {
                    "My final Deathmage will kill you all!",
                    "My final Deathmage shall exterminate you!"
                }
            }),
            Tuple.Create("New Pentaract", new TauntData
            {
                spawn = new[]
                {
                    "Behold my Pentaract, and despair!"
                },
                numberOfEnemies = new[]
                {
                    "Wretched creatures! {COUNT} Pentaracts remain!",
                    "You detestable humans will never defeat my {COUNT} Pentaracts!",
                    "My {COUNT} Pentaracts will protect me forever!",
                    "Your weak efforts will never overcome my {COUNT} Pentaracts!",
                    "Defiance is useless! My {COUNT} Pentaracts will crush you!"
                },
                final = new[]
                {
                    "I am invincible while my Pentaract stands!",
                    "Ignorant fools! A Pentaract guards me still!"
                },
                death = new[]
                {
                    "That was but one of many Pentaracts!",
                    "You have razed my Pentaract, but you will die here in my Realm!"
                },
                killed = new[]
                {
                    "{KILLER}, you lowly scum! You'll regret that you ever touched my Pentaract!",
                    "{KILLER}, you flea-ridden animal! You destroyed my Pentaract!",
                    "{KILLER}, by destroying my Pentaract you have sealed your own doom!"
                }
            }),
            Tuple.Create("New Skull Shrine", new TauntData
            {
                spawn = new[]
                {
                    "Your futile efforts are no match for a Skull Shrine!"
                },
                numberOfEnemies = new[]
                {
                    "Insects! {COUNT} Skull Shrines still protect me",
                    "You hairless apes will never overcome my {COUNT} Skull Shrines!",
                    "You frail humans will never defeat my {COUNT} Skull Shrines!",
                    "Miserable worms like you cannot stand against my {COUNT} Skull Shrines!",
                    "Imbeciles! My {COUNT} Skull Shrines make me invincible!"
                },
                final = new[]
                {
                    "Pathetic fools! A Skull Shrine guards me!",
                    "Miserable scum! My Skull Shrine is invincible!"
                },
                death = new[]
                {
                    "You defaced a Skull Shrine! Minions, to arms!"
                },
                killed = new[]
                {
                    "{KILLER}, you insignificant cur! The penalty for destroying a Skull Shrine is death!",
                    "{KILLER}, you contemptible pig! Ruining my Skull Shrine will be the last mistake you ever make!",
                    "{KILLER}, you will rue the day you dared to defile my Skull Shrine!",
                    "{KILLER} razed one of my Skull Shrines - I WILL HAVE MY REVENGE!"
                }
            }),
            Tuple.Create("New Ghost Ship", new TauntData
            {
                spawn = new[]
                {
                    "The Flying Dutchman has entered the realm!",
                    "Who DARES disturb the Flying Dutchman?"
                },
                final = new[]
                {
                    "The Flying Dutchman will give you a burial at sea!",
                    "The Flying Dutchman shall set the Seven Seas ablaze with fear!",
                    "The Flying Dutchman's frights will spook your pathetic Knights!"
                },
                death = new[]
                {
                    "Fools! The loot in Davy Jones's Locker is only BASED on a real treasure!",
                    "Your victory is meaningless! It shall not be long before the Flying Dutchman buffs out those scratches!"
                },
                killed = new[]
                {
                    "{KILLER}, you foul creature. I shall see to your death personally!",
                    "{KILLER} has crossed me for the last time! The Flying Dutchman will sail again!",
                    "{KILLER} is such a jerk!",
                    "How could a creature like {KILLER} defeat the dreaded Flying Dutchman?!",
                    "The spirits of the sea will seek revenge on your worthless soul, {KILLER}!"
                }
            }),
            Tuple.Create("New Grand Sphinx", new TauntData
            {
                spawn = new[]
                {
                    "At last, a Withered Sphinx will teach you to respect!"
                },
                numberOfEnemies = new[]
                {
                    "My Withered Sphinxes will bewitch you with their beauty!",
                    "My {COUNT} Withered Sphinxes protect my Chamber with their lives!",
                    "Regret your choices, blasphemers! My {COUNT} Withered Sphinxes will teach you respect!",
                    "You dull-spirited apes! You shall pose no challenge for {COUNT} Withered Sphinxes!"
                },
                final = new[]
                {
                    "A Withered Sphinx is more than a match for this rabble.",
                    "Gaze upon the beauty of the Withered Sphinx and feel your last hopes drain away.",
                    "You festering rat-catchers! A Withered Sphinx will make you doubt your purpose!"
                },
                death = new[]
                {
                    "The death of my Withered Sphinx shall be avenged!"
                },
                killed = new[]
                {
                    "{KILLER}, you up-jumped goat herder! You shall pay for defeating my Withered Sphinx!",
                    "{KILLER}, you foul ruffian! Do not think I forget your defiling of my Withered Sphinx!",
                    "{KILLER}, you pestiferous lout! I will not forget what you did to my Withered Sphinx!",
                    "My Withered Sphinx, she was so beautiful. I will kill you myself, {KILLER}!",
                    "My Withered Sphinx had lived for thousands of years! You, {KILLER}, will not survive the day!"
                }
            }),
            Tuple.Create("New Lord of the Lost Lands", new TauntData
            {
                spawn = new[]
                {
                    "Cower in fear of my Lord of the Lost Lands!",
                    "My Lord of the Lost Lands will make short work of you!",
                    "Cower in fear of my Lord of the Lost Lands!"
                },
                numberOfEnemies = new[]
                {
                    "Cower before your destroyer! You stand no chance against {COUNT} Lords of the Lost Lands!",
                    "Your pathetic band of fighters will be crushed under the mighty feet of my {COUNT} Lords of the Lost Lands!",
                    "Feel the awesome might of my {COUNT} Lords of the Lost Lands!",
                    "Together, my {COUNT} Lords of the Lost Lands will squash you like a bug!",
                    "Do not run! My {COUNT} Lords of the Lost Lands only wish to greet you!"
                },
                final = new[]
                {
                    "Give up now! You stand no chance against a Lord of the Lost Lands!",
                    "Pathetic fools! MyLord of the Lost Lands will crush you all!",
                    "You are nothing but disgusting slime to be scraped off the foot of my Lord of the Lost Lands!",
                    "Pathetic fools! My Lord of the Lost Lands will crush you all!"
                },
                death = new[]
                {
                    "How dare you foul-mouthed hooligans treat my Lord of the Lost Lands with such indignity!",
                    "What trickery is this?! My Lord of the Lost Lands was invincible!",
                    "What trickery is this?! My Lord of the Lost Lands was invincible!"
                },
                killed = new[]
                {
                    "You win this time, {KILLER}, but mark my words: You will fall before the day is done.",
                    "{KILLER}, I will never forget you exploited my Lord of the Lost Lands' weakness!",
                    "{KILLER}, you have done me a service! That Lord of the Lost Lands was not worthy of serving me.",
                    "You got lucky this time {KILLER}, but you stand no chance against me!"
                }
            }),
            Tuple.Create("Hermit God", new TauntData
            {
                spawn = new[]
                {
                    "My Reanimated Hermit God's thousand tentacles shall drag you to a watery grave!"
                },
                numberOfEnemies = new[]
                {
                    "You will make a tasty snack for my Reanimated Hermit Gods!",
                    "I will enjoy watching my {COUNT} Reanimated Hermit Gods fight over your corpse!"
                },
                final = new[]
                {
                    "You will be pulled to the bottom of the sea by my mighty Reanimated Hermit God.",
                    "Flee from my Reanimated Hermit God, unless you desire a watery grave!",
                    "My Reanimated Hermit God awaits more sacrifices for the majestic Thessal.",
                    "My Reanimated Hermit God will pull you beneath the waves!",
                    "You will make a tasty snack for my Reanimated Hermit God!"
                },
                death = new[]
                {
                    "This is preposterous! There is no way you could have defeated my Reanimated Hermit God!"
                },
                killed = new[]
                {
                    "You were lucky this time, {KILLER}! You will rue the day you killed my Reanimated Hermit God!",
                    "You naive imbecile, {KILLER}! Without my Reanimated Hermit God, Dreadstump is free to roam the seas without fear!",
                    "My Reanimated Hermit God was more than you'll ever be, {KILLER}. I will kill you myself!"
                }
            })
        };

        #endregion
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
