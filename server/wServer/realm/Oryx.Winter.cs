using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;
using wServer.realm.setpieces;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.realm
{
    internal partial class Oryx
    {
        public const string PermafrostLord = "FR Boss";
        private static readonly IntPoint[] PermafrostSpots = { new IntPoint(805, 919), new IntPoint(758, 876) };
        private static readonly double[] PermafrostMarks = { 0.3, 0.6 };
        private int permafrostDue;
        private int permafrostPassed;

        private static List<Encounter> EncountersFor(bool winter)
        {
            var all = AllEncounters();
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
            yield return new Encounter { Name = PermafrostLord, SetPiece = new EncounterSetPiece(PermafrostLord), Biome = WmapTerrain.RealmEternalFrost,
                MaxPerRealm = 2, EventOnly = true };
            yield return JotunnEncounter();
        }

        private IntPoint? WinterSpot(Encounter evt, List<RealmSetpieces.Footprint> taken)
        {
            if (evt.Name != PermafrostLord) return null;
            int size = evt.SetPiece.Size, half = (size - 1) / 2;
            for (int i = 0; i < PermafrostSpots.Length; i++)
            {
                IntPoint at = PermafrostSpots[(evt.Spawned + i) % PermafrostSpots.Length];
                int x0 = at.X - half, y0 = at.Y - half;
                if (RealmSetpieces.Fits(world, taken, x0, y0, x0 + size - 1, y0 + size - 1)) return new IntPoint(x0, y0);
            }
            return null;
        }

        private void WinterTick(RealmTime time)
        {
            if (!world.Winter || RealmMap.Configured == null || RealmClosed) return;
            JotunnTick(time);
            while (permafrostPassed < PermafrostMarks.Length && Score >= ScoreGoal * PermafrostMarks[permafrostPassed])
            {
                permafrostPassed++;
                permafrostDue++;
            }
            if (permafrostDue == 0 || time.tickCount % world.Manager.Logic.TicksFor(1000) != 0) return;
            Encounter lord = events.Find(e => e.Name == PermafrostLord);
            if (lord == null || lord.Spawned >= lord.MaxPerRealm) { permafrostDue = 0; return; }
            if (StandingEncounters().Contains(PermafrostLord)) return;
            if (SpawnEvent(lord) != null) permafrostDue--;
        }

        public List<string> WinterLines()
        {
            var lines = new List<string>();
            Func<List<Encounter>, string> frost = l => string.Join(", ", l.Where(e => e.Biome == WmapTerrain.RealmEternalFrost).Select(e => e.Name));
            Encounter lord = events.Find(e => e.Name == PermafrostLord);
            lines.Add(string.Format("Winter events: realm {0}; offered [{1}]; Permafrost Lord {2} of {3}, marks passed {4}, due {5}; score {6} of {7}; EternalFrost score {8}",
                world.Winter ? "winter" : "not winter", frost(events), lord != null ? lord.Spawned : 0, lord != null ? lord.MaxPerRealm : 0,
                permafrostPassed, permafrostDue, Score, ScoreGoal, BiomeScore(WmapTerrain.RealmEternalFrost)));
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
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
