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
        private const double AdeptAt = 0.15, VeteranAt = 0.66;
        private const int WaveShare = 20;
        private const double WaveDone = 0.75;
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
        private int wavePlaced, waveKilled, bossAt = -1;
        private readonly List<IntPoint> reactorSpots = new List<IntPoint>();

        public string InvasionState()
        {
            return string.Format("Alien Invasion: {0}{1}, wave {2}, {3} of {4} dead, armed {5}, reactors {6}, wormholes {7}, Neo {8}", invasion,
                veteranStage ? " (Veteran)" : invasion == Invasion.None ? "" : " (Adept)", wave, waveKilled, wavePlaced, invasionArmed,
                world.Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("AI Alien Reactor")),
                WormholesStanding(false), WormholesStanding(true));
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
                case "reset":
                    if (invasionController != null && invasionController.Owner != null) invasionController.Death(default(RealmTime));
                    invasionController = null;
                    foreach (int id in waveUnits.ToList())
                    {
                        Enemy u;
                        if (world.Enemies.TryGetValue(id, out u)) world.LeaveWorld(u);
                    }
                    waveUnits.Clear();
                    invasion = Invasion.None;
                    invasionArmed = veteranStage = false;
                    wave = wavePlaced = waveKilled = 0;
                    bossAt = -1;
                    foreach (Encounter e in events)
                        if (e.EventOnly) e.Spawned = 0;
                    return "The invasion is reset: " + InvasionState();
                case "next":
                    if (invasion != Invasion.Waves) return "No wave is running: " + InvasionState();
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
            if (ClosingStarted) return;
            switch (invasion)
            {
                case Invasion.None:
                    if (invasionArmed && Score >= AdeptAt * ScoreGoal) BeginStage(false);
                    break;
                case Invasion.AdeptOver:
                    if (Score >= VeteranAt * ScoreGoal) BeginStage(true);
                    break;
                case Invasion.Waves:
                    if (wave < 4 && wavePlaced > 0 && waveKilled >= WaveDone * wavePlaced) NextWave();
                    else if (wave == 4 && bossAt >= 0 && Environment.TickCount - bossAt >= 0) BringBoss();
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
            if (reactor == null || !company) return;
            foreach (var c in ReactorCompany)
                if (world.IsPassable((int)(x + c.Item2), (int)(y + c.Item3))) Put(c.Item1, x + 0.5f + c.Item2, y + 0.5f + c.Item3);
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
            if (waveUnits.Remove(enemy.Id)) waveKilled++;
            if (id == "AI Alien Reactor Adept" || id == "AI Alien Reactor Veteran")
            {
                int x = (int)enemy.X, y = (int)enemy.Y;
                bool adept = id == "AI Alien Reactor Adept";
                world.Timers.Add(new WorldTimer(ReactorBackMs, (w, t) => { if (!ClosingStarted) SpawnReactor(id, x, y, adept); }));
                if (invasion == Invasion.None && !invasionArmed && rand.NextDouble() < InvasionChance)
                {
                    invasionArmed = true;
                    log.Info("Alien Invasion: a Reactor's fall armed it");
                }
            }
            else if (invasion == Invasion.Boss && (id == "AI Alien UFO" || id == "True Commander Calbrik"))
                BossDown(enemy, id == "True Commander Calbrik");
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
                bossAt = Environment.TickCount + BossWaitMs;
                return;
            }
            string tag = "AIInvasion" + (veteranStage ? "Veteran" : "Adept") + "Wave" + wave;
            foreach (ObjectDesc d in world.Manager.GameData.ObjectDescs.Values)
                if (d.SpawnIfGlobalTag == tag) PlaceWaveKind(d);
            log.InfoFormat("Alien Invasion: wave {0}, {1} placed", wave, wavePlaced);
        }

        private void PlaceWaveKind(ObjectDesc d)
        {
            var biomes = (d.Terrain ?? "").Split(',').Select(b => b.Trim()).Where(ExaltBiomes.ContainsKey).Select(b => ExaltBiomes[b]).ToList();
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
                return;
            }
            boss.Spawned++;
            log.InfoFormat("Alien Invasion: {0} at {1}, {2}", boss.Name, (int)x, (int)y);
            var taunt = Taunts(boss.Name);
            if (taunt != null && taunt.Value.spawn != null) BroadcastMsg(taunt.Value.spawn[rand.Next(taunt.Value.spawn.Length)]);
        }

        private void BossDown(Enemy boss, bool calbrik)
        {
            invasion = calbrik ? Invasion.Over : Invasion.AdeptOver;
            float bx = boss.X, by = boss.Y;
            if (!calbrik)
                world.Timers.Add(new WorldTimer(200, (w, t) => CalbrikSays(UfoDownLine)));
            else
                for (int i = 0; i < CalbrikDownLines.Length; i++)
                {
                    string line = CalbrikDownLines[i];
                    world.Timers.Add(new WorldTimer(200 + 3000 * i, (w, t) => CalbrikSays(line)));
                }
            string reactor = calbrik ? "AI Alien Reactor Veteran" : "AI Alien Reactor Adept";
            Enemy near = world.Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == reactor)
                .OrderBy(e => (e.X - bx) * (e.X - bx) + (e.Y - by) * (e.Y - by)).FirstOrDefault();
            float cx = bx, cy = by;
            if (near != null) { cx = near.X; cy = near.Y; }
            else if (reactorSpots.Count > 0)
            {
                IntPoint s = reactorSpots.OrderBy(p => (p.X - bx) * (p.X - bx) + (p.Y - by) * (p.Y - by)).First();
                cx = s.X + 0.5f; cy = s.Y + 0.5f;
            }
            world.Timers.Add(new WorldTimer(1000, (w, t) => OpenWormholes(cx, cy, calbrik)));
            Enemy done = invasionController;
            world.Timers.Add(new WorldTimer(200 + 3000 * CalbrikDownLines.Length, (w, t) =>
            {
                if (done != null && done.Owner != null) done.Death(t);
                if (invasionController == done) invasionController = null;
            }));
        }

        private void OpenWormholes(float cx, float cy, bool neo)
        {
            for (int i = 0; i < 12; i++)
            {
                string kind = Wormholes[i % 4];
                if (neo) kind = kind.Replace("AI ", "AI Neo ");
                ushort t;
                if (!world.Manager.GameData.IdToObjectType.TryGetValue(kind, out t)) continue;
                var portal = Entity.Resolve(world.Manager, t) as Portal;
                if (portal == null) continue;
                double a = i * Math.PI / 6;
                portal.Move(cx + (float)(4 * Math.Cos(a)), cy + (float)(4 * Math.Sin(a)));
                portal.Open(portal.Descriptor.TimeoutTime * 1000);
                world.EnterWorld(portal);
            }
            log.InfoFormat("Alien Invasion: 12 {0}wormholes at {1}, {2}", neo ? "Neo " : "", (int)cx, (int)cy);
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
// Last modified by raymond at 1:10 AM EST December 14th, 2026
