using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public partial class KogboldSteamworks : World
    {
        public const string MAP = "wServer.realm.worlds.kogbold.jm";

        internal float SpawnX = 390.5f, SpawnY = 278.5f;
        internal const int CowardiceMs = 15040;
        internal const float MachineX = 171.5f, MachineY = 191.5f, CoreX = 131.5f, CoreY = 191.5f;
        internal const int GateX = 166, GateTop = 189, GateBottom = 193, GateOpenMs = 200;
        internal const int ArenaLeft = 108, ArenaTop = 166, ArenaRight = 156, ArenaBottom = 216;
        internal const float MachineLeft = 168.7f, MachineRight = 190.1f, MachineTop = 182.5f, MachineBottom = 201.4f;
        internal const float MachineMiddleX = 178.5f, MachineMiddleY = 191.5f;
        internal const float HearRange = 20f;

        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(KogboldSteamworks));

        internal double Speed = 1;

        internal double LungeChance = logic.behaviors.KswStemwalkerLunge.Chance;

        public KogboldSteamworks() : this("Kogbold Steamworks") { }

        protected KogboldSteamworks(string name)
        {
            Name = name;
            SetMusic("Steamworks");
            Background = 0;
            AllowTeleport = false;
            RescanOnMapChange = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new KogboldSteamworks());
        }

        protected override void Init()
        {
            string laid = LayMap();
            MapName = "kogbold.jm laid " + string.Join(" ", RoomOrder);
            LoadMap(laid);
            KeepFloorBase();
            ushort gate = Manager.GameData.IdToObjectType["KSW Locked Wall 1"];
            for (int y = GateTop; y <= GateBottom; y++) BossObject(GateX, y, gate);
            foreach (var line in Spawns) AddSpawn(line, 0);
            foreach (var line in SoloSpawns) AddSpawn(line, 1);
            foreach (var line in A1Spawns) AddSpawn(line, 2);
            foreach (var line in A2Spawns) AddSpawn(line, 3);
            SetAims();
            cowardice = Add("Tomb Portal of Cowardice", SpawnX, SpawnY);
            machine = BossAdd("KSW Kogbold Flying Machine", MachineX, MachineY);
            controller = BossAdd("KSW Boss Controller", CoreX, CoreY);
            FindVents();
            FindWaves();
        }

        internal Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        internal void Remove(Entity e)
        {
            if (e != null && e.Owner == this) LeaveWorld(e);
        }

        private void PutObject(int x, int y, ushort type)
        {
            var next = Map[x, y].Clone();
            next.ObjType = type;
            if (type != 0 && next.ObjId == 0) next.ObjId = GetNextEntityId();
            Map[x, y] = next;
        }

        internal void SetGround(int x, int y, ushort ground)
        {
            if (Map[x, y].TileId == ground) return;
            var next = Map[x, y].Clone();
            next.TileId = ground;
            Map[x, y] = next;
        }

        internal void Say(Entity who, string text)
        {
            if (who == null) return;
            var line = new TextPacket
            {
                Name = "#" + (who.Name != null && who.Name.Length > 0 ? who.Name : who.ObjectDesc.DisplayId ?? who.ObjectDesc.ObjectId),
                ObjectId = who.Id, Stars = -1, BubbleTime = 10, Recipient = "", Text = text, CleanText = ""
            };
            foreach (var p in Players.Values)
                if ((p.X - who.X) * (p.X - who.X) + (p.Y - who.Y) * (p.Y - who.Y) <= HearRange * HearRange) p.Client.SendPacket(line);
        }

        internal static bool Inside(Entity e, int left, int top, int right, int bottom)
        {
            return e.X >= left && e.X <= right + 1 && e.Y >= top && e.Y <= bottom + 1;
        }

        internal bool AnyPlayerInArena()
        {
            return Players.Values.Any(p => p.Owner == this && InBoss(p, ArenaLeft, ArenaTop, ArenaRight, ArenaBottom));
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo || Players.Count == 0) return;
            try
            {
                Clock += time.thisTickTimes;
                if (cowardice != null && Clock >= CowardiceMs) { Remove(cowardice); cowardice = null; }
                StepVents();
                StepMachine(time);
                StepCore(time);
                StepPortal();
            }
            catch (Exception ex) { log.Error("Kogbold Steamworks tick", ex); }
        }

        internal const float BossBand = 50f;

        protected override float ActiveReach
        {
            get
            {
                bool fighting = machine != null && machine.Owner == this || core != null && !finished;
                if (!fighting) return base.ActiveReach;
                foreach (var p in Players.Values)
                    if (p.Owner == this && InBoss(p, ArenaLeft, ArenaTop, (int)MachineRight, ArenaBottom)) return BossBand;
                return base.ActiveReach;
            }
        }

        internal bool Maintenance { get { return Modifiers.Has("STEAMWORKS_MAINTENANCE"); } }

        internal double Clock;

        private Entity cowardice, machine, controller;

        internal sealed class Aim
        {
            public double Angle;
            public int Phase;
        }

        private readonly Dictionary<int, Aim> aims = new Dictionary<int, Aim>();

        internal Aim AimOf(Entity e)
        {
            Aim a;
            return aims.TryGetValue(e.Id, out a) ? a : null;
        }

        private readonly List<KeyValuePair<Entity, string[]>> unaimed = new List<KeyValuePair<Entity, string[]>>();

        private void AddSpawn(string line, int map)
        {
            var f = line.Split('|');
            var xy = f[1].Split(',');
            float x = float.Parse(xy[0], CultureInfo.InvariantCulture), y = float.Parse(xy[1], CultureInfo.InvariantCulture);
            if (!Moved(map, ref x, ref y)) return;
            var e = Add(f[0], x, y);
            if (f[2] == "-" && f[3] == "-" && !IsTimed(f[0])) return;
            unaimed.Add(new KeyValuePair<Entity, string[]>(e, f));
        }

        private static bool IsTimed(string name)
        {
            return name.Contains("Turret") || name.StartsWith("KSW Crusher");
        }

        private void SetAims()
        {
            foreach (var s in unaimed)
            {
                var e = s.Key;
                var f = s.Value;
                var a = new Aim();
                double angle;
                int phase;
                a.Angle = double.TryParse(f[2], NumberStyles.Float, CultureInfo.InvariantCulture, out angle) ? angle : LongestRun(e);
                if (int.TryParse(f[3], out phase)) a.Phase = phase;
                else
                {
                    var near = unaimed.Where(o => o.Value[0] == f[0] && o.Value[3] != "-")
                        .OrderBy(o => (o.Key.X - e.X) * (o.Key.X - e.X) + (o.Key.Y - e.Y) * (o.Key.Y - e.Y)).FirstOrDefault();
                    a.Phase = near.Key != null ? int.Parse(near.Value[3]) : 0;
                }
                aims[e.Id] = a;
            }
            unaimed.Clear();
        }

        private double LongestRun(Entity e)
        {
            int[][] ways = { new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 }, new[] { 0, -1 } };
            int best = 0, bestRun = -1;
            for (int i = 0; i < 4; i++)
            {
                int run = 0, x = (int)e.X, y = (int)e.Y;
                while (run < 30)
                {
                    x += ways[i][0];
                    y += ways[i][1];
                    if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || !IsPassable(x, y, false)) break;
                    run++;
                }
                if (run > bestRun) { bestRun = run; best = i; }
            }
            return best * 90;
        }

        private sealed class Vents
        {
            public ushort Off, On;
            public int PeriodMs, OnMs, OnAt;
            public readonly List<IntPoint> Tiles = new List<IntPoint>();
            public bool Lit, Started;
        }

        private static readonly int[][] VentGroups =
        {
            new[] { 243, 300, 0, 6000, 3000, 2310, -1 },
            new[] { 243, 318, 0, 6000, 3000, 3080, -1 },
            new[] { 243, 336, 0, 6000, 3000, 2490, -1 },
            new[] { 284, 226, 1, 4000, 2000, 3470, -1 },
            new[] { 284, 268, 1, 4000, 2000, 3350, -1 },
            new[] { 313, 228, 1, 8000, 2000, 3400, 0 },
            new[] { 313, 228, 1, 8000, 2000, 7400, 1 },
            new[] { 314, 268, 1, 8000, 2000, 3400, 0 },
            new[] { 314, 268, 1, 8000, 2000, 7400, 1 },
            new[] { 174, 310, 0, 6000, 3000, 1600, -1, 1, 172, 308, 176, 312 },
            new[] { 174, 314, 0, 6000, 3000, 1800, -1, 1, 172, 312, 176, 316 },
            new[] { 174, 348, 0, 6000, 3000, 1200, -1, 1, 172, 346, 176, 350 },
            new[] { 174, 352, 0, 6000, 3000, 1600, -1, 1, 172, 350, 176, 354 },
            new[] { 188, 310, 0, 6000, 3000, 1800, -1, 1, 186, 308, 190, 312 },
            new[] { 188, 314, 0, 6000, 3000, 1800, -1, 1, 186, 312, 190, 316 },
            new[] { 188, 348, 0, 6000, 3000, 1800, -1, 1, 186, 346, 190, 350 },
            new[] { 188, 352, 0, 6000, 3000, 1800, -1, 1, 186, 350, 190, 354 },
            new[] { 271, 259, 0, 6000, 3000, 3900, -1, 1, 269, 257, 273, 261 },
            new[] { 271, 277, 0, 6000, 3000, 3000, -1, 1, 269, 275, 273, 279 },
            new[] { 271, 295, 0, 6000, 3000, 3900, -1, 1, 269, 293, 273, 297 },
            new[] { 364, 259, 0, 6000, 3000, 1600, -1, 2, 362, 257, 366, 261 },
            new[] { 364, 263, 0, 6000, 3000, 1800, -1, 2, 362, 261, 366, 265 },
            new[] { 364, 297, 0, 6000, 3000, 1200, -1, 2, 362, 295, 366, 299 },
            new[] { 364, 301, 0, 6000, 3000, 1600, -1, 2, 362, 299, 366, 303 },
            new[] { 378, 259, 0, 6000, 3000, 1800, -1, 2, 376, 257, 380, 261 },
            new[] { 378, 263, 0, 6000, 3000, 1800, -1, 2, 376, 261, 380, 265 },
            new[] { 378, 297, 0, 6000, 3000, 1800, -1, 2, 376, 295, 380, 299 },
            new[] { 378, 301, 0, 6000, 3000, 1800, -1, 2, 376, 299, 380, 303 },
            new[] { 312, 226, 3, 4000, 2000, 3350, -1, 2, 311, 222, 313, 230 },
            new[] { 326, 226, 3, 4000, 2000, 3350, -1, 2, 325, 222, 327, 230 },
            new[] { 340, 226, 3, 4000, 2000, 3350, -1, 2, 339, 222, 341, 230 },
            new[] { 162, 214, 2, 6000, 3000, 4850, -1, 2, 141, 211, 182, 248 },
            new[] { 172, 219, 2, 6000, 3000, 4850, -1, 2, 141, 211, 182, 248 },
            new[] { 172, 229, 2, 6000, 3000, 4850, -1, 2, 141, 211, 182, 248 },
            new[] { 162, 209, 2, 6000, 2000, 2860, -1, 2, 141, 205, 182, 210 },
            new[] { 232, 206, 1, 4000, 2000, 3470, -1, 3, 220, 199, 245, 225 },
            new[] { 232, 248, 1, 4000, 2000, 3350, -1, 3, 220, 235, 245, 262 },
            new[] { 261, 208, 1, 8000, 2000, 3400, 0, 3, 252, 199, 276, 225 },
            new[] { 261, 208, 1, 8000, 2000, 7400, 1, 3, 252, 199, 276, 225 },
            new[] { 262, 248, 1, 8000, 2000, 3400, 0, 3, 252, 235, 276, 262 },
            new[] { 262, 248, 1, 8000, 2000, 7400, 1, 3, 252, 235, 276, 262 },
        };

        private static readonly int[][] WaveStrips =
        {
            new[] { 270, 1000, 1 },
            new[] { 277, 2200, 0 },
            new[] { 284, 1500, 1 },
        };
        private const int WaveLeft = 215, WaveRight = 231, WaveSeedX = 223;

        private sealed class Wave
        {
            public ushort Off, On;
            public int X0, Y0, OnAt;
            public bool East;
            public readonly bool[] Lit = new bool[WaveRight - WaveLeft + 1];
            public bool Started;
        }

        private readonly List<Wave> waves = new List<Wave>();

        private readonly List<Vents> vents = new List<Vents>();

        private void FindVents()
        {
            var types = Manager.GameData.IdToTileType;
            foreach (var g in VentGroups)
            {
                string[] offOn =
                {
                    "KSW Steam Vent", "KSW Steam Vent Active", "KSW Boss Steam Vent", "KSW Boss Steam Vent Active",
                    "KSW Boss Steam Vent", "KSW Steam Vent Active", "KSW Conveyor Left", "KSW Conveyor Right"
                };
                var v = new Vents
                {
                    Off = types[offOn[2 * g[2]]],
                    On = types[offOn[2 * g[2] + 1]],
                    PeriodMs = g[3], OnMs = g[4], OnAt = g[5]
                };
                float sx = g[0], sy = g[1];
                if (!Moved(g.Length > 7 ? g[7] : 0, ref sx, ref sy)) continue;
                int dx = (int)sx - g[0], dy = (int)sy - g[1];
                var seen = new HashSet<IntPoint> { new IntPoint((int)sx, (int)sy) };
                var queue = new Queue<IntPoint>(seen);
                while (queue.Count > 0)
                {
                    var p = queue.Dequeue();
                    ushort t = Map[p.X, p.Y].TileId;
                    if (t != v.Off && t != v.On) continue;
                    if (g.Length > 8 && (p.X - dx < g[8] || p.X - dx > g[10] || p.Y - dy < g[9] || p.Y - dy > g[11])) continue;
                    if (g[6] < 0 || ((p.X - dx + p.Y - dy) & 1) == g[6]) v.Tiles.Add(p);
                    foreach (var d in new[] { new IntPoint(1, 0), new IntPoint(-1, 0), new IntPoint(0, 1), new IntPoint(0, -1) })
                    {
                        var n = new IntPoint(p.X + d.X, p.Y + d.Y);
                        if (n.X >= 0 && n.Y >= 0 && n.X < Map.Width && n.Y < Map.Height && seen.Add(n)) queue.Enqueue(n);
                    }
                }
                if (v.Tiles.Count > 0) vents.Add(v);
                else log.Warn("Kogbold Steamworks: no vents at " + g[0] + "," + g[1]);
            }
        }

        private void FindWaves()
        {
            var types = Manager.GameData.IdToTileType;
            foreach (var s in WaveStrips)
            {
                float sx = WaveSeedX, sy = s[0];
                if (!Moved(1, ref sx, ref sy)) continue;
                waves.Add(new Wave
                {
                    Off = types["KSW Steam Vent"], On = types["KSW Steam Vent Active"], X0 = (int)sx - (WaveSeedX - WaveLeft), Y0 = (int)sy,
                    OnAt = s[1], East = s[2] == 1
                });
            }
        }

        internal int VentTiles { get { return vents.Sum(v => v.Tiles.Count) + waves.Count * (WaveRight - WaveLeft + 1) * 5; } }

        private void StepVents()
        {
            foreach (var v in vents)
            {
                bool lit = (((long)Clock - v.OnAt) % v.PeriodMs + v.PeriodMs) % v.PeriodMs < v.OnMs;
                if (v.Started && lit == v.Lit) continue;
                v.Started = true;
                v.Lit = lit;
                foreach (var p in v.Tiles) SetGround(p.X, p.Y, lit ? v.On : v.Off);
            }
            foreach (var w in waves)
                for (int c = 0; c < w.Lit.Length; c++)
                {
                    int x = WaveLeft + c;
                    bool lit = w.East
                        ? (((long)Clock - w.OnAt - 400 * (((x - 216) % 7 + 7) % 7)) % 2800 + 2800) % 2800 < 800
                        : (((long)Clock - w.OnAt - 400 * (WaveRight - x)) % 6800 + 6800) % 6800 < 400;
                    if (w.Started && lit == w.Lit[c]) continue;
                    w.Lit[c] = lit;
                    for (int y = w.Y0 - 2; y <= w.Y0 + 2; y++)
                    {
                        ushort g = Map[w.X0 + c, y].TileId;
                        if (g == w.Off || g == w.On) SetGround(w.X0 + c, y, lit ? w.On : w.Off);
                    }
                }
            foreach (var w in waves) w.Started = true;
        }

        internal int BareSpawns()
        {
            int n = 0;
            foreach (var line in Spawns.Select(l => new { l, m = 0 }).Concat(SoloSpawns.Select(l => new { l, m = 1 }))
                .Concat(A1Spawns.Select(l => new { l, m = 2 })).Concat(A2Spawns.Select(l => new { l, m = 3 })))
            {
                var xy = line.l.Split('|')[1].Split(',');
                float x = float.Parse(xy[0], CultureInfo.InvariantCulture), y = float.Parse(xy[1], CultureInfo.InvariantCulture);
                if (Moved(line.m, ref x, ref y) && Map[(int)x, (int)y].TileId == 0xff) n++;
            }
            return n;
        }

        internal string Reach()
        {
            float mx = MachineX, my = MachineY, cx = CoreX, cy = CoreY;
            ToWorld(ref mx, ref my);
            ToWorld(ref cx, ref cy);
            bool machineShut = Flood(false, mx, my), coreShut = Flood(false, cx, cy), coreOpen = Flood(true, cx, cy);
            return (machineShut ? "machine" : "!machine") + "," + (coreShut ? "core-shut" : "!core-shut") + "," + (coreOpen ? "core" : "!core");
        }

        private bool Flood(bool gateOpen, float toX, float toY)
        {
            ushort gate = Manager.GameData.IdToObjectType["KSW Locked Wall 1"];
            int w = Map.Width, h = Map.Height, tx = (int)toX, ty = (int)toY;
            var seen = new bool[w, h];
            var queue = new Queue<IntPoint>();
            queue.Enqueue(new IntPoint((int)SpawnX, (int)SpawnY));
            seen[(int)SpawnX, (int)SpawnY] = true;
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                if (p.X == tx && p.Y == ty) return true;
                foreach (var d in new[] { new IntPoint(1, 0), new IntPoint(-1, 0), new IntPoint(0, 1), new IntPoint(0, -1) })
                {
                    int x = p.X + d.X, y = p.Y + d.Y;
                    if (x < 0 || y < 0 || x >= w || y >= h || seen[x, y]) continue;
                    seen[x, y] = true;
                    if (Walkable(x, y, gateOpen, gate)) queue.Enqueue(new IntPoint(x, y));
                }
            }
            return false;
        }

        private bool Walkable(int x, int y, bool gateOpen, ushort gate)
        {
            var tile = Map[x, y];
            TileDesc td;
            if (!Manager.GameData.Tiles.TryGetValue(tile.TileId, out td) || td.NoWalk) return false;
            if (tile.ObjType == 0) return true;
            if (tile.ObjType == gate) return gateOpen;
            ObjectDesc desc;
            if (!Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out desc)) return true;
            if (desc.Enemy && desc.MaxHP > 0) return true;
            return !(desc.OccupySquare || desc.FullOccupy || desc.EnemyOccupySquare);
        }

        private double machineGoneAt = -1;

        internal bool MachineDead { get { return machineGoneAt >= 0; } }
        internal bool GateOpen { get; private set; }
        internal Entity Machine { get { return machine; } }

        private void StepMachine(RealmTime time)
        {
            if (machineGoneAt < 0)
            {
                if (machine == null || machine.Owner == this) return;
                machineGoneAt = Clock;
                AddCore();
            }
            if (!GateOpen && Clock >= machineGoneAt + GateOpenMs)
            {
                GateOpen = true;
                for (int y = GateTop; y <= GateBottom; y++)
                {
                    int gx = GateX, gy = y;
                    TileToWorld(ref gx, ref gy);
                    var open = Map[gx, gy].Clone();
                    open.ObjType = 0;
                    Map[gx, gy] = open;
                }
            }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
