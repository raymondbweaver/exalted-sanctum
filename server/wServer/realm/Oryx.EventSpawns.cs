using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.setpieces;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.realm
{
    internal partial class Oryx
    {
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

        private static List<Encounter> AllEncounters()
        {
            var events = BaseEncounters();
            events.Add(new Encounter { Name = "New Train Encounter", SetPiece = new EncounterSetPiece("New Train Encounter"), Biome = WmapTerrain.RealmRunicTundra,
                MaxPerRealm = 1 }.CountWith(events.Find(e => e.Name == "New Train Encounter")));
            events.AddRange(MoreEncounters());
            return events;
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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
