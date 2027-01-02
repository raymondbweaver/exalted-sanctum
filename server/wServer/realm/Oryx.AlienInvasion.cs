using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;
using db;

namespace wServer.realm
{
    internal partial class Oryx
    {
        private enum Invasion { None, Waves, Boss, AdeptOver, Over }

        private static readonly int[][] AdeptReactorSites = { new[] { 963, 1300 }, new[] { 1129, 1190 }, new[] { 1327, 1316 }, new[] { 1057, 909 } };
        private static readonly int[] VeteranReactorSite = { 855, 150 };
        private static readonly int[][] AdeptSites =
        {
            new[] { 590, 1000, 0 }, new[] { 1771, 1166, 0 }, new[] { 1490, 1577, 0 }, new[] { 1057, 909, 1 }, new[] { 1129, 1190, 1 }, new[] { 1602, 1306, 1 },
            new[] { 963, 1300, 2 }, new[] { 1507, 1150, 2 }, new[] { 1959, 1752, 2 }, new[] { 1327, 1316, 3 }, new[] { 1790, 1438, 3 }, new[] { 1997, 958, 3 },
        };
        private static readonly int[][] VeteranSites =
        {
            new[] { 1239, 611, 0 }, new[] { 702, 358, 0 }, new[] { 1410, 478, 0 }, new[] { 670, 682, 1 }, new[] { 855, 150, 1 }, new[] { 1360, 399, 1 },
            new[] { 1769, 666, 2 }, new[] { 895, 620, 2 }, new[] { 1139, 415, 2 }, new[] { 408, 830, 3 }, new[] { 1500, 257, 3 }, new[] { 1511, 775, 3 },
        };
        private static readonly Dictionary<int, string> ReactorAsh = new Dictionary<int, string>
        {
            { 963 << 16 | 1300, "AI Alien Reactor ash 1" }, { 1327 << 16 | 1316, "AI Alien Reactor ash 1" },
            { 1129 << 16 | 1190, "AI Alien Reactor ash 2" }, { 1057 << 16 | 909, "AI Alien Reactor ash 2" },
        };
        private static readonly Tuple<string, float, float>[] ReactorCompany =
        {
            Tuple.Create("AI Alien Soldier", -8.4f, 1.2f), Tuple.Create("AI Alien Soldier", -2.5f, 5.8f),
            Tuple.Create("AI Alien Caster", 6.3f, 1.6f), Tuple.Create("AI Alien Caster", -7.6f, 10.7f),
            Tuple.Create("AI Alien Elite", -1.4f, 3.4f),
        };
        private const int ReactorBackMs = 5 * 60 * 1000;
        private const double InvasionChance = 0.15;
        private const double AdeptAt = 0.15, VeteranAt = 0.66, VeteranEarlyAt = 0.5;
        private const int WaveShare = 20;
        private const double WaveDone = 0.75;
        private const double StandInChance = 0.5;
        private const int BossWaitMs = 40700;

        private static readonly string[] AdeptLines =
        {
            "Atmosphere breach imminent, prepare all units to launch our next assault on this sector!",
            "Inhabitants have proven capable of retaliation! Send out the extermination units!",
            "Surrender now or be faced with extreme prejudice!",
            "Deploy punisher units for full elimination of life!",
            "Fine, I'll do it myself...",
        };
        private static readonly string[] VeteranLines =
        {
            "You will regret having made a fool of me! The members of the Calbrik Guard will grant you a slow and agonizing death!",
            "Release the Mech Squad! With their powers our victory will be definitive!",
            "Throw everything we have at them, even those creepy pods! We cannot lose this war!",
            "How can eliminating such simple humanoid creatures be this difficult?! Fight on, like the Empire depends on it!",
            "Bring out my secret weapon! I will descend once more and vaporize these worms in the name of the glorious Vylar Empire!!",
        };
        private const string UfoDownLine = "My ship... RUINED! Attention all units, leave that busted wormhole generator and regroup outside atmosphere immediately!";
        private static readonly string[] CalbrikDownLines =
        {
            "NOOO!! The experimental Neo Combat Suit is in ruins!! Emperor Nozrak will have my head for this!",
            "Attention to all survivors! Many unstable wormholes have formed on this planet! Escape this cursed rock at all cost!",
            "And YOU, vermins! You will curse yourselves for having challenged the Vylar Empire, the mightiest in all of the cosmos! The extinction of your planet is now inevitable!!",
        };
        private static readonly string[] Wormholes = { "AI Malogia Wormhole", "AI Untaris Wormhole", "AI Forax Wormhole", "AI Katalund Wormhole" };

        private Invasion invasion = Invasion.None;
        private bool invasionArmed, reactorsPlaced, veteranStage;
        private int wave;
        private Enemy invasionController;
        private readonly HashSet<int> waveUnits = new HashSet<int>();
        private int wavePlaced, waveKilled;
        private long bossAt = -1;
        private readonly Dictionary<int, Tuple<WmapTerrain, ushort>> standIns = new Dictionary<int, Tuple<WmapTerrain, ushort>>();
        private readonly List<Enemy> siteMarks = new List<Enemy>();
        private readonly List<Tuple<Portal, Enemy>> wormholeMarks = new List<Tuple<Portal, Enemy>>();
        private List<int> born;
        private readonly List<IntPoint> reactorSpots = new List<IntPoint>();
        private readonly List<Tuple<string, int, int, bool>> reactorsDown = new List<Tuple<string, int, int, bool>>();
        private List<Portal> adeptWormholes;

        public string InvasionState()
        {
            return string.Format("Alien Invasion: {0}{1}, wave {2}, {3} of {4} dead, armed {5}, reactors {6} ({9} Invincible), wormholes {7}, Neo {8}, stand-ins {10}", invasion,
                veteranStage ? " (Veteran)" : invasion == Invasion.None ? "" : " (Adept)", wave, waveKilled, wavePlaced, invasionArmed,
                world.Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("AI Alien Reactor")),
                WormholesStanding(false), WormholesStanding(true),
                world.Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("AI Alien Reactor") && e.HasConditionEffect(ConditionEffects.Invincible)),
                standIns.Count);
        }

        private string WormholesStanding(bool neo)
        {
            string id;
            var portals = world.StaticObjects.Values.Where(o => o is Portal)
                .Select(o => world.Manager.GameData.ObjectTypeToId.TryGetValue(o.ObjectType, out id) ? id : "").ToList();
            return string.Join(", ", Wormholes.Select(w => portals.Count(id => id == (neo ? w.Replace("AI ", "AI Neo ") : w)) + " " +
                w.Replace("AI ", "").Replace(" Wormhole", "")));
        }

        public string InvasionCommand(string what)
        {
            switch (what)
            {
                case "start":
                    if (invasion != Invasion.None) return "An invasion already came to this Realm.";
                    BeginStage(false);
                    return "The Adept invasion begins.";
                case "veteran":
                    if (invasion == Invasion.Waves || invasion == Invasion.Boss || veteranStage) return "Not now: " + InvasionState();
                    BeginStage(true);
                    return "The Veteran invasion begins.";
                case "clear":
                    foreach (Portal p in world.StaticObjects.Values.OfType<Portal>().Where(IsWormhole).ToList()) world.LeaveWorld(p);
                    return "The wormholes are closed: " + InvasionState();
                case "reset":
                    if (invasionController != null && invasionController.Owner != null) invasionController.Death(default(RealmTime));
                    invasionController = null;
                    foreach (int id in waveUnits.ToList())
                    {
                        Enemy u;
                        if (world.Enemies.TryGetValue(id, out u)) world.LeaveWorld(u);
                    }
                    waveUnits.Clear();
                    foreach (var kv in standIns.ToList())
                    {
                        Enemy u;
                        if (world.Enemies.TryGetValue(kv.Key, out u)) world.LeaveWorld(u);
                        Owe(kv.Value.Item1, kv.Value.Item2);
                    }
                    standIns.Clear();
                    ClearSiteMarks();
                    invasion = Invasion.None;
                    adeptWormholes = null;
                    ShieldReactors(false);
                    invasionArmed = veteranStage = false;
                    wave = wavePlaced = waveKilled = 0;
                    bossAt = -1;
                    foreach (Encounter e in events)
                        if (e.EventOnly) e.Spawned = 0;
                    return "The invasion is reset: " + InvasionState();
                case "next":
                    if (invasion != Invasion.Waves) return "No wave is running: " + InvasionState();
                    if (wave >= 4) return "The fourth wave only waits for its boss: " + InvasionState();
                    NextWave();
                    return "Wave " + wave + " now.";
                default:
                    return InvasionState();
            }
        }

        private void InvasionTick()
        {
            if (RealmMap.Configured == null || world.Manager == null) return;
            if (!reactorsPlaced)
            {
                reactorsPlaced = true;
                PlaceReactors();
                invasionArmed = rand.NextDouble() < InvasionChance;
            }
            for (int i = wormholeMarks.Count - 1; i >= 0; i--)
                if (wormholeMarks[i].Item1.Owner == null) { TakeMark(wormholeMarks[i].Item2); wormholeMarks.RemoveAt(i); }
            if (ClosingStarted) return;
            switch (invasion)
            {
                case Invasion.None:
                    if (invasionArmed && Score >= AdeptAt * ScoreGoal) BeginStage(false);
                    break;
                case Invasion.AdeptOver:
                    if (Score >= VeteranAt * ScoreGoal || Score >= VeteranEarlyAt * ScoreGoal && adeptWormholes != null &&
                        adeptWormholes.All(p => p.Owner == null)) BeginStage(true);
                    break;
                case Invasion.Waves:
                    if (wave < 4 && wavePlaced > 0 && waveKilled >= WaveDone * wavePlaced) NextWave();
                    else if (wave == 4 && bossAt >= 0 && Environment.TickCount64 - bossAt >= 0) BringBoss();
                    break;
            }
        }

        private void PlaceReactors()
        {
            var taken = RealmSetpieces.Footprints(world);
            foreach (int[] s in AdeptReactorSites)
                PlaceReactor("AI Alien Reactor Adept", s[0], s[1], taken, true);
            PlaceReactor("AI Alien Reactor Veteran", VeteranReactorSite[0], VeteranReactorSite[1], taken, false);
            log.InfoFormat("Alien Reactors: {0} placed", reactorSpots.Count);
        }

        private void StandReactors(bool veteran)
        {
            var taken = RealmSetpieces.Footprints(world);
            foreach (int[] s in veteran ? VeteranSites : AdeptSites)
                if (!reactorSpots.Any(p => p.X == s[0] && p.Y == s[1]))
                    PlaceReactor(veteran ? "AI Alien Reactor Veteran" : "AI Alien Reactor Adept", s[0], s[1], taken, !veteran);
            ClearSiteMarks();
            foreach (int[] s in veteran ? VeteranSites : AdeptSites)
                if (reactorSpots.Any(p => p.X == s[0] && p.Y == s[1]))
                {
                    Enemy mark = MarkSite(veteran ? "AI Reactor Indicator Veteran" : "AI Reactor Indicator Adept", s);
                    if (mark != null) siteMarks.Add(mark);
                }
        }

        private Enemy MarkSite(string kind, int[] site)
        {
            Enemy mark = Put(kind, site[0] + 0.5f, site[1] + 0.5f);
            if (mark != null) world.SeenEverywhere.Add(mark);
            return mark;
        }

        private void TakeMark(Enemy mark)
        {
            world.SeenEverywhere.Remove(mark);
            if (mark.Owner != null) world.LeaveWorld(mark);
        }

        private void ClearSiteMarks()
        {
            foreach (Enemy m in siteMarks) TakeMark(m);
            siteMarks.Clear();
        }

        public int StandIns(WmapTerrain terrain) { return standIns.Values.Count(s => s.Item1 == terrain); }

        private bool ComesNow(ObjectDesc d)
        {
            if (invasion != Invasion.Waves && invasion != Invasion.Boss || d == null || d.SpawnIfGlobalTag == null) return false;
            string stage = "AIInvasion" + (veteranStage ? "Veteran" : "Adept") + "Wave";
            int of;
            return d.SpawnIfGlobalTag.StartsWith(stage) && int.TryParse(d.SpawnIfGlobalTag.Substring(stage.Length), out of) && of <= wave;
        }

        private ObjectDesc StandIn(WmapTerrain terrain)
        {
            if (invasion != Invasion.Waves && invasion != Invasion.Boss || rand.NextDouble() >= StandInChance) return null;
            var kinds = world.Manager.GameData.ObjectDescs.Values.Where(d => ComesNow(d) && BiomesOf(d).Contains(terrain) &&
                (d.AliveMax <= 0 || world.Enemies.Count(e => e.Value.ObjectType == d.ObjectType) < d.AliveMax)).ToList();
            return kinds.Count == 0 ? null : kinds[rand.Next(kinds.Count)];
        }

        private int SpawnStandIns(ObjectDesc alien, ObjectDesc roster, WmapTerrain terrain, int want)
        {
            born = new List<int>();
            Spawn(alien, terrain, world.Map.Width, world.Map.Height, alien.Spawn == null || want < alien.Spawn.Max);
            var ids = born;
            born = null;
            foreach (int id in ids) standIns[id] = Tuple.Create(terrain, roster.ObjectType);
            return ids.Count;
        }

        private static List<WmapTerrain> BiomesOf(ObjectDesc d)
        {
            return (d.Terrain ?? "").Split(',').Select(b => b.Trim()).Where(ExaltBiomes.ContainsKey).Select(b => ExaltBiomes[b]).ToList();
        }

        private void PlaceReactor(string kind, int x, int y, List<RealmSetpieces.Footprint> taken, bool company)
        {
            if (x >= world.Map.Width || y >= world.Map.Height || !RealmSetpieces.Fits(world, taken, x - 4, y - 4, x + 4, y + 4)) return;
            RealmSetpieces.Reserve(taken, kind, x - 4, y - 4, x + 4, y + 4);
            reactorSpots.Add(new IntPoint(x, y));
            string ash;
            if (ReactorAsh.TryGetValue(x << 16 | y, out ash)) LayAsh(ash, x, y, taken);
            SpawnReactor(kind, x, y, company);
        }

        private void LayAsh(string name, int cx, int cy, List<RealmSetpieces.Footprint> taken)
        {
            var g = GroundOf(name);
            if (g == null) return;
            XmlData dat = world.Manager.GameData;
            int x0 = cx - g.half, y0 = cy - g.half;
            Func<int, int, bool> free = (wx, wy) =>
            {
                if (wx < 0 || wy < 0 || wx >= world.Map.Width || wy >= world.Map.Height) return false;
                if (Math.Abs(wx - cx) > 4 || Math.Abs(wy - cy) > 4)
                    lock (taken)
                        if (taken.Any(f => f.Overlaps(wx, wy, wx, wy))) return false;
                return RealmSetpieces.RoadTiles(world, wx, wy, wx, wy) == 0;
            };
            int laid = 0;
            for (int y = 0; y < g.rows.Length; y++)
                for (int x = 0; x < g.rows[y].Length; x++)
                {
                    string tileName;
                    ushort type;
                    int wx = x0 + x, wy = y0 + y;
                    if (g.rows[y][x] == '.' || !g.key.TryGetValue(g.rows[y][x].ToString(), out tileName) ||
                        !dat.IdToTileType.TryGetValue(tileName, out type) || !free(wx, wy))
                        continue;
                    WmapTile tile = world.Map[wx, wy].Clone();
                    tile.TileId = type;
                    tile.ObjType = 0;
                    world.Map[wx, wy] = tile;
                    laid++;
                }
            foreach (object[] o in g.objects ?? new object[0][])
            {
                ushort kind;
                double ox = x0 + Convert.ToDouble(o[1]), oy = y0 + Convert.ToDouble(o[2]);
                int wx = (int)ox, wy = (int)oy;
                if (!dat.IdToObjectType.TryGetValue((string)o[0], out kind) || !free(wx, wy)) continue;
                WmapTile tile = world.Map[wx, wy].Clone();
                tile.ObjType = kind;
                if (tile.ObjId == 0) tile.ObjId = world.GetNextEntityId();
                world.Map[wx, wy] = tile;
            }
            log.InfoFormat("Alien Reactor at {0},{1}: {2}, {3} squares", cx, cy, name, laid);
        }

        private void SpawnReactor(string kind, int x, int y, bool company)
        {
            Enemy reactor = Put(kind, x + 0.5f, y + 0.5f);
            if (reactor == null) return;
            if (invasion == Invasion.Waves || invasion == Invasion.Boss) Shield(reactor, true);
            if (!company) return;
            foreach (var c in ReactorCompany)
                if (world.IsPassable((int)(x + c.Item2), (int)(y + c.Item3))) Put(c.Item1, x + 0.5f + c.Item2, y + 0.5f + c.Item3);
        }

        private void ShieldReactors(bool on)
        {
            foreach (Enemy e in world.Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("AI Alien Reactor")).ToList())
                Shield(e, on);
            if (!on) return;
            var down = reactorsDown.ToList();
            reactorsDown.Clear();
            foreach (var r in down) SpawnReactor(r.Item1, r.Item2, r.Item3, r.Item4);
        }

        private static void Shield(Enemy reactor, bool on)
        {
            reactor.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invincible, DurationMS = on ? -1 : 0 });
        }

        private Enemy Put(string kind, float x, float y)
        {
            ushort t;
            if (!world.Manager.GameData.IdToObjectType.TryGetValue(kind, out t)) return null;
            var e = Entity.Resolve(world.Manager, t) as Enemy;
            if (e == null) return null;
            e.Move(x, y);
            world.EnterWorld(e);
            return e;
        }

        private void InvasionKill(Enemy enemy)
        {
            if (RealmMap.Configured == null || enemy.ObjectDesc == null) return;
            string id = enemy.ObjectDesc.ObjectId;
            if (waveUnits.Remove(enemy.Id) || invasion == Invasion.Waves && ComesNow(enemy.ObjectDesc)) waveKilled++;
            Tuple<WmapTerrain, ushort> stoodFor;
            if (standIns.TryGetValue(enemy.Id, out stoodFor))
            {
                standIns.Remove(enemy.Id);
                Owe(stoodFor.Item1, stoodFor.Item2);
            }
            if (id == "AI Alien Reactor Adept" || id == "AI Alien Reactor Veteran")
            {
                int x = (int)enemy.X, y = (int)enemy.Y;
                bool adept = id == "AI Alien Reactor Adept";
                var gone = Tuple.Create(id, x, y, adept);
                reactorsDown.Add(gone);
                world.Timers.Add(new WorldTimer(ReactorBackMs, (w, t) =>
                {
                    int i = reactorsDown.FindIndex(r => ReferenceEquals(r, gone));
                    if (i < 0) return;
                    reactorsDown.RemoveAt(i);
                    if (!ClosingStarted) SpawnReactor(id, x, y, adept);
                }));
                if (invasion == Invasion.None && !invasionArmed && rand.NextDouble() < InvasionChance)
                {
                    invasionArmed = true;
                    log.Info("Alien Invasion: a Reactor's fall armed it");
                }
            }
            else if (invasion == Invasion.Boss && (id == "AI Alien UFO" || id == "True Commander Calbrik"))
                BossDown(id == "True Commander Calbrik");
        }

        private void BeginStage(bool veteran)
        {
            Encounter boss = events.Find(e => e.Name == (veteran ? "True Commander Calbrik" : "AI Alien UFO"));
            var taken = RealmSetpieces.Footprints(world);
            IntPoint? spot = boss == null ? null : FindSpot(boss, rand, taken, false);
            if (spot == null)
            {
                log.Warn("Alien Invasion: no ground for its controller");
                invasion = veteran ? Invasion.Over : Invasion.AdeptOver;
                return;
            }
            int half = (boss.SetPiece.Size - 1) / 2;
            RealmSetpieces.Reserve(taken, FootprintName(boss), spot.Value.X, spot.Value.Y, spot.Value.X + boss.SetPiece.Size - 1, spot.Value.Y + boss.SetPiece.Size - 1);
            invasionController = Put("New AI Alien Invasion Controller", spot.Value.X + half + 0.5f, spot.Value.Y + half + 0.5f);
            veteranStage = veteran;
            invasion = Invasion.Waves;
            wave = 0;
            ShieldReactors(true);
            StandReactors(veteran);
            log.InfoFormat("Alien Invasion: the {0} stage at {1}, {2}", veteran ? "Veteran" : "Adept", spot.Value.X + half, spot.Value.Y + half);
            if (!veteran) BroadcastMsg(AlienInvasionNew[rand.Next(AlienInvasionNew.Length)]);
            NextWave();
        }

        private void NextWave()
        {
            wave++;
            waveUnits.Clear();
            wavePlaced = waveKilled = 0;
            string[] lines = veteranStage ? VeteranLines : AdeptLines;
            CalbrikSays(lines[wave - 1]);
            if (wave == 4)
            {
                bossAt = Environment.TickCount64 + BossWaitMs;
                return;
            }
            string tag = "AIInvasion" + (veteranStage ? "Veteran" : "Adept") + "Wave" + wave;
            foreach (ObjectDesc d in world.Manager.GameData.ObjectDescs.Values)
                if (d.SpawnIfGlobalTag == tag) PlaceWaveKind(d);
            log.InfoFormat("Alien Invasion: wave {0}, {1} placed", wave, wavePlaced);
        }

        private void PlaceWaveKind(ObjectDesc d)
        {
            var biomes = BiomesOf(d);
            if (biomes.Count == 0) return;
            int want = Math.Max(d.Spawn != null ? d.Spawn.Min : 1, d.AliveMax / WaveShare), made = 0;
            for (int guard = 0; made < want && guard < 50; guard++)
            {
                WmapTerrain biome = biomes[rand.Next(biomes.Count)];
                IntPoint pt;
                if (!PickSpawnPoint(biome, world.Map.Width, world.Map.Height, out pt)) continue;
                int group = d.Spawn == null ? 1 : Math.Max(d.Spawn.Min, Math.Min(d.Spawn.Max, (int)GetNormal(rand, d.Spawn.Mean, d.Spawn.StdDev)));
                for (int k = 0; k < group && made < want; k++)
                {
                    float gx = pt.X + 0.5f, gy = pt.Y + 0.5f;
                    for (int tries = 0; tries < 8; tries++)
                    {
                        float tx = pt.X + (float)(rand.NextDouble() * 2 - 1) * 5, ty = pt.Y + (float)(rand.NextDouble() * 2 - 1) * 5;
                        if (tx >= 0 && ty >= 0 && tx < world.Map.Width && ty < world.Map.Height && world.IsPassable((int)tx, (int)ty) &&
                            world.Map[(int)tx, (int)ty].Terrain == biome) { gx = tx; gy = ty; break; }
                    }
                    Enemy e = Put(d.ObjectId, gx, gy);
                    if (e == null) return;
                    waveUnits.Add(e.Id);
                    made++;
                    wavePlaced++;
                }
            }
        }

        private void BringBoss()
        {
            bossAt = -1;
            invasion = Invasion.Boss;
            Encounter boss = events.Find(e => e.Name == (veteranStage ? "True Commander Calbrik" : "AI Alien UFO"));
            string[] lines = veteranStage ? VeteranLines : AdeptLines;
            CalbrikSays(lines[4]);
            float x = invasionController != null ? invasionController.X : 0, y = invasionController != null ? invasionController.Y : 0;
            Enemy b = boss == null || invasionController == null ? null : Put(boss.Name, x, y);
            if (b == null)
            {
                invasion = veteranStage ? Invasion.Over : Invasion.AdeptOver;
                ShieldReactors(false);
                return;
            }
            boss.Spawned++;
            log.InfoFormat("Alien Invasion: {0} at {1}, {2}", boss.Name, (int)x, (int)y);
            var taunt = Taunts(boss.Name);
            if (taunt != null && taunt.Value.spawn != null) BroadcastMsg(taunt.Value.spawn[rand.Next(taunt.Value.spawn.Length)]);
        }

        private void BossDown(bool calbrik)
        {
            invasion = calbrik ? Invasion.Over : Invasion.AdeptOver;
            ShieldReactors(false);
            ClearSiteMarks();
            if (!calbrik)
                world.Timers.Add(new WorldTimer(200, (w, t) => CalbrikSays(UfoDownLine)));
            else
                for (int i = 0; i < CalbrikDownLines.Length; i++)
                {
                    string line = CalbrikDownLines[i];
                    world.Timers.Add(new WorldTimer(200 + 3000 * i, (w, t) => CalbrikSays(line)));
                }
            OpenWormholes(calbrik);
            Enemy done = invasionController;
            world.Timers.Add(new WorldTimer(200 + 3000 * CalbrikDownLines.Length, (w, t) =>
            {
                if (done != null && done.Owner != null) done.Death(t);
                if (invasionController == done) invasionController = null;
            }));
        }

        private void OpenWormholes(bool calbrik)
        {
            var opened = new List<Portal>();
            int first = calbrik ? 6000 : 200, last = calbrik ? 10500 : 10000;
            foreach (int[] s in calbrik ? VeteranSites : AdeptSites)
            {
                ushort t;
                if (!world.Manager.GameData.IdToObjectType.TryGetValue(Wormholes[s[2]], out t)) continue;
                var portal = Entity.Resolve(world.Manager, t) as Portal;
                if (portal == null) continue;
                portal.Move(s[0] + 0.5f, s[1] + 0.5f);
                world.Timers.Add(new WorldTimer(rand.Next(first, last), (w, _) =>
                {
                    w.EnterWorld(portal);
                    opened.Add(portal);
                    Enemy mark = MarkSite(Wormholes[s[2]] + " Generator", s);
                    if (mark != null) wormholeMarks.Add(Tuple.Create(portal, mark));
                }));
            }
            if (!calbrik) world.Timers.Add(new WorldTimer(last + 200, (w, t) => adeptWormholes = opened));
        }

        private bool IsWormhole(Portal p)
        {
            string id;
            return world.Manager.GameData.ObjectTypeToId.TryGetValue(p.ObjectType, out id) && Wormholes.Contains(id);
        }

        private void CalbrikSays(string text)
        {
            if (world.Manager == null) return;
            world.BroadcastPacket(new TextPacket
            {
                Name = "#Commander Calbrik",
                ObjectId = invasionController != null && invasionController.Owner != null ? invasionController.Id : -1,
                Stars = -1,
                BubbleTime = 5,
                Recipient = "",
                Text = text,
                CleanText = ""
            }, null);
            log.InfoFormat("[{0}({1})] <Commander Calbrik> {2}", world.Name, world.Id, text);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
