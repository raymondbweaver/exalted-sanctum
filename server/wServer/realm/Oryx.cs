using System;
using System.Collections.Generic;
using System.Linq;
using log4net;
using wServer.realm.entities;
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

        private readonly List<Encounter> events;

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

        private readonly Dictionary<WmapTerrain, Tuple<int, Tuple<string, double>[]>> table;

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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
