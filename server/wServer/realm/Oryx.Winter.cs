using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.setpieces;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.realm
{
    internal partial class Oryx
    {
        public const string PermafrostLord = "FR Boss";
        private sealed class LordSpawner
        {
            public string Name;
            public WmapTerrain Biome;
            public double Mark;
            public bool Done;
        }
        private readonly LordSpawner[] lordSpawners =
        {
            new LordSpawner { Name = "Permafrost Lord Realm Spawner 30RS", Biome = WmapTerrain.RealmRunicTundra, Mark = 0.3 },
            new LordSpawner { Name = "Permafrost Lord Realm Spawner 60RS", Biome = WmapTerrain.RealmRunicTundra, Mark = 0.6 },
            new LordSpawner { Name = "Permafrost Lord Oryxmas Spawner 30RS", Biome = WmapTerrain.RealmEternalFrost, Mark = 0.3 },
            new LordSpawner { Name = "Permafrost Lord Oryxmas Spawner 60RS", Biome = WmapTerrain.RealmEternalFrost, Mark = 0.6 },
        };
        private LordSpawner lordComing;

        private static List<Encounter> EncountersFor(bool winter)
        {
            var all = AllEncounters();
            all.Add(LordIn(WmapTerrain.RealmRunicTundra));
            if (winter) all.AddRange(WinterEncounters(all).ToList());
            return all;
        }

        private static IEnumerable<Encounter> WinterEncounters(List<Encounter> all)
        {
            foreach (string name in new[] { "New Pentaract", "New Hermit God", "New Ghost Ship", "New LOD Rock Dragon Head",
                "New Cube God", "New Skull Shrine", "New Grand Sphinx" })
            {
                Encounter own = all.Find(e => e.Name == name);
                if (own == null) continue;
                yield return new Encounter { Name = own.Name, SetPiece = own.SetPiece, Biome = WmapTerrain.RealmEternalFrost,
                    MaxPerRealm = own.MaxPerRealm, Weight = own.Weight }.CountWith(own);
            }
            yield return LordIn(WmapTerrain.RealmEternalFrost);
            yield return JotunnEncounter();
        }

        private static Encounter LordIn(WmapTerrain biome)
        {
            return new Encounter { Name = PermafrostLord, SetPiece = new EncounterSetPiece(PermafrostLord), Biome = biome, MaxPerRealm = 2, EventOnly = true };
        }

        private Enemy Standing(LordSpawner s) { return world.Enemies.Values.FirstOrDefault(e => e.ObjectDesc?.ObjectId == s.Name); }

        private IntPoint? WinterSpot(Encounter evt, List<RealmSetpieces.Footprint> taken)
        {
            if (evt.Name != PermafrostLord) return null;
            LordSpawner by = lordComing ?? lordSpawners.FirstOrDefault(s => s.Biome == evt.Biome && !s.Done);
            Enemy at = by == null ? null : Standing(by);
            if (at == null) return null;
            int size = evt.SetPiece.Size, half = (size - 1) / 2, x0 = (int)at.X - half, y0 = (int)at.Y - half;
            return RealmSetpieces.Fits(world, taken, x0, y0, x0 + size - 1, y0 + size - 1) ? new IntPoint(x0, y0) : (IntPoint?)null;
        }

        private void PermafrostTick(RealmTime time)
        {
            if (RealmMap.Configured == null || RealmClosed || time.tickCount % world.Manager.Logic.TicksFor(1000) != 0) return;
            foreach (LordSpawner s in lordSpawners)
            {
                if (s.Done || Score < ScoreGoal * s.Mark) continue;
                s.Done = true;
                Encounter lord = events.Find(e => e.Name == PermafrostLord && e.Biome == s.Biome);
                if (lord == null || lord.Spawned >= lord.MaxPerRealm) continue;
                lordComing = s;
                bool came = SpawnEvent(lord) != null;
                lordComing = null;
                Enemy at = Standing(s);
                if (came && at != null && s.Biome == WmapTerrain.RealmRunicTundra)
                    world.BroadcastPacket(new TextPacket
                    {
                        Name = "#Permafrost Lord", ObjectId = at.Id, Stars = -1, BubbleTime = 5, Recipient = "", CleanText = "",
                        Text = "The Permafrost Lord descends upon the Runic Tundra, bringing chaos with every frozen step!"
                    }, null);
            }
        }

        private void WinterTick(RealmTime time)
        {
            if (!world.Winter || RealmMap.Configured == null || RealmClosed) return;
            JotunnTick(time);
        }

        public List<string> WinterLines()
        {
            var lines = new List<string>();
            Func<List<Encounter>, string> frost = l => string.Join(", ", l.Where(e => e.Biome == WmapTerrain.RealmEternalFrost).Select(e => e.Name));
            var lords = events.FindAll(e => e.Name == PermafrostLord);
            lines.Add(string.Format("Winter events: realm {0}; offered [{1}]; Permafrost Lord {2} of {3}; score {4} of {5}; EternalFrost score {6}",
                world.Winter ? "winter" : "not winter", frost(events), lords.Sum(l => l.Spawned), lords.Sum(l => l.MaxPerRealm),
                Score, ScoreGoal, BiomeScore(WmapTerrain.RealmEternalFrost)));
            lines.Add("Permafrost spawners: " + string.Join("; ", lordSpawners.Select(s =>
            {
                Enemy at = Standing(s);
                return s.Name.Substring(16) + (at == null ? " none" : " " + (int)at.X + "," + (int)at.Y + ":" + world.Map[(int)at.X, (int)at.Y].Terrain) + (s.Done ? " done" : "");
            })));
            lines.Add("Winter events other season: offered [" + frost(EncountersFor(!world.Winter)) + "]");
            Func<string, List<Enemy>> standing = n => world.Enemies.Values.Where(e => e.ObjectDesc?.ObjectId == n).ToList();
            var gens = standing("RSM Snowman Body Generator");
            lines.Add(string.Format("Winter objects: generators {0} [{1}]; Elf Spawners Haunted Hallows {2}, Shipwreck Cove {3}", gens.Count,
                string.Join(" ", gens.Select(g => (int)g.X + "," + (int)g.Y + ":" + world.Map[(int)g.X, (int)g.Y].Terrain)),
                standing("Elf Spawner Haunted Hallows").Count, standing("Elf Spawner Shipwreck Cove").Count));
            return lines;
        }

        private static readonly Tuple<string, TauntData>[] winterTaunts =
        {
            Tuple.Create(PermafrostLord, new TauntData
            {
                spawn = new[] { "Permafrost Lord has appeared!", "Nothing can melt the Permafrost Lord." },
                final = new[] { "The Permafrost Lord's body is made of magical ice that doesn't melt." },
                death = new[] { "No! How will I get my special ice cubes for my cocktails?!" },
                killed = new[] { "{KILLER} has killed the Permafrost Lord.", "Global warming is not a joke, {KILLER}. Thanks to you the Realm has gotten warmer." }
            }),
        };
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
