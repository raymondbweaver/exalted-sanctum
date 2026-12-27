using System;
using System.Collections.Generic;
using db;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class CrystalCavern : DrillCavern
    {
        internal const string Boss = "mc", Dwarf = "CC Drill Dwarf", Crystal = "CC Crystal", DrillWall = "CC Drill Wall",
            DrillObject = "CC Drill", Water = "Crystal Cave Deep Water", Portal = "Portal of Cowardice";

        internal readonly int Seed;
        internal CrystalCavernMapGenerator.Summary Layout { get; private set; }

        public CrystalCavern() : this(Guid.NewGuid().GetHashCode()) { }

        internal CrystalCavern(int seed)
        {
            Seed = seed;
            Name = "Crystal Cavern";
            SetMusic("Gemstone Buster");
            Background = 0;
            Difficulty = 7;
            AllowTeleport = false;
            SetRemovalMS(60 * 1000);
        }

        private Entity drill, boss;

        protected override void Init()
        {
            CrystalCavernMapGenerator.Summary summary;
            var map = CrystalCavernMapGenerator.Generate(Seed, out summary);
            Layout = summary;
            FromGenerated(map);
            foreach (var t in summary.Things)
            {
                Entity e = Add(t.Name, t.X, t.Y);
                if (t.Name == Dwarf) dwarf = e;
                else if (t.Name == Boss) boss = e;
                else if (t.Name == Crystal) crystals.Add(e);
            }
            columns = Columns();
        }

        internal int CrystalsNeeded { get { return Math.Min(20, crystals.Count); } }
        protected override string[] Lines { get { return ChargeLines; } }
        private static readonly string[] ChargeLines =
        {
            "Ho! I didn't expect to see any new faces down here! I don't suppose you have any more crystals on hand?",
            "My drill has been charged at 25%! It's something, aye?",
            "My drill has been charged at 50%! Seen any of my friends around? I sure haven't.",
            "My drill has been charged at 75%! You know, you could have thrown a rope down or something.",
            "My drill has been charged at 100%! Time to give that crystal a piece of my mind!"
        };
        internal const int GreetingMs = 10000;

        private int checkMs, openMs;

        internal int Charge { get { return CrystalsNeeded == 0 ? 100 : Math.Min(100, Broken * 100 / CrystalsNeeded); } }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (columns == null) return;
            int ms = time.thisTickTimes;
            if (openMs < GreetingMs && (openMs += ms) >= GreetingMs) Speak(0);
            if (drillMs >= 0) Drill(ms);
            if (closingMs >= 0) Close(ms);
            checkMs -= ms;
            if (checkMs > 0) return;
            checkMs = 200;
            int quarter = Math.Min(4, Broken * 4 / Math.Max(1, CrystalsNeeded));
            for (int q = 1; q <= quarter; q++) Speak(q);
            if (quarter == 4 && !DrillStarted && PlayerNear(dwarf, StartReach)) StartDrill();
            if (closingMs < 0 && PlayerNear(boss, WakeReach)) closingMs = 0;
            WatchBoss();
        }

        internal const double StartReach = 8.0, DrillStartX = 1.0, DrillEndX = 14.15, DrillSpeed = 0.5, DrillDrift = 0.0227;
        internal const int FirstStepMs = 14050, StepMs = 2000;

        private List<List<int[]>> columns;
        private int drillMs = -1, steps;

        internal bool DrillStarted { get { return drillMs >= 0; } }
        internal bool DrillDone { get; private set; }
        internal int DrillWalls { get; private set; }
        internal int WallsLeft { get { int n = 0; foreach (var c in columns) foreach (var w in c) if (TileHas(w[0], w[1], DrillWall)) n++; return n; } }
        internal double DrillX { get { return drill != null && drill.Owner == this ? drill.X : -1; } }

        internal void StartDrill()
        {
            if (DrillStarted || dwarf == null) return;
            drillMs = 0;
            drill = Add(DrillObject, dwarf.X - DrillStartX, dwarf.Y);
        }

        private void Drill(int ms)
        {
            if (DrillDone) return;
            drillMs = DrillClock(drill, drillMs, ms);
            double x = Math.Max(dwarf.X - DrillEndX, dwarf.X - DrillStartX - DrillSpeed * drillMs / 1000.0);
            if (drill != null && drill.Owner == this && Math.Abs(drill.X - x) > 0.0001)
            {
                drill.Move((float)x, (float)(dwarf.Y + DrillDrift * (dwarf.X - DrillStartX - x)));
                drill.UpdateCount++;
            }
            while (steps < columns.Count && drillMs >= FirstStepMs + steps * StepMs)
            {
                foreach (var w in columns[steps]) RemoveAt(w[0], w[1], DrillWall);
                if (steps + 1 < columns.Count)
                    foreach (var w in columns[steps + 1]) if (w[1] == (int)Math.Floor(dwarf.Y)) RemoveAt(w[0], w[1], DrillWall);
                steps++;
            }
            if (steps >= columns.Count && x <= dwarf.X - DrillEndX + 0.0001) DrillDone = true;
        }

        private List<List<int[]>> Columns()
        {
            var byX = new SortedDictionary<int, List<int[]>>();
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(DrillWall, out type)) return new List<List<int[]>>();
            for (int y = 0; y < Map.Height; y++)
                for (int x = 0; x < Map.Width; x++)
                {
                    if (Map[x, y].ObjType != type) continue;
                    List<int[]> c;
                    if (!byX.TryGetValue(-x, out c)) byX[-x] = c = new List<int[]>();
                    c.Add(new[] { x, y });
                    DrillWalls++;
                }
            return new List<List<int[]>>(byX.Values);
        }

        internal const int MoveMs = 8220;
        internal const double MoveReach = 120, MoveBelow = 6, WakeReach = 12;

        private int closingMs = -1, sunk;
        internal bool Closing { get { return closingMs >= 0; } }
        internal bool Moved { get; private set; }
        internal bool Failed { get; private set; }
        internal int Sunk { get { return sunk; } }

        internal void StartClosing()
        {
            if (closingMs < 0) closingMs = 0;
        }

        private void Close(int ms)
        {
            closingMs += ms;
            if (Moved || closingMs < MoveMs) return;
            Moved = true;
            var room = BossRoom();
            var players = new List<Player>(Players.Values);
            Func<Player, int> tile = p => (int)p.X + (int)p.Y * Map.Width;
            var bridge = new HashSet<int>();
            foreach (var s in Layout.Sink) bridge.Add(s[0] + s[1] * Map.Width);
            var sinking = players.FindAll(p => bridge.Contains(tile(p)));
            Failed = !players.Exists(p => room.Contains(tile(p)));
            foreach (var p in players)
                if (!Failed && !sinking.Contains(p) &&
                    Math.Sqrt(Math.Pow(p.X - Layout.BossX, 2) + Math.Pow(p.Y - Layout.BossY, 2)) <= MoveReach)
                    p.ServerTeleport(Layout.BossX, (float)(Layout.BossY + MoveBelow));
            ushort water = Manager.GameData.IdToTileType[Water];
            foreach (var s in Layout.Sink)
            {
                var t = Map[s[0], s[1]].Clone();
                t.TileId = water;
                Map[s[0], s[1]] = t;
                sunk++;
            }
            foreach (var p in sinking) p.Client.Disconnect("on the Crystal Cavern's bridge as it sank");
        }

        private HashSet<int> BossRoom()
        {
            var seen = new HashSet<int>();
            foreach (var s in Layout.Sink) seen.Add(s[0] + s[1] * Map.Width);
            var room = new HashSet<int>();
            var open = new Queue<int>();
            open.Enqueue((int)Layout.BossX + (int)(Layout.BossY + MoveBelow) * Map.Width);
            while (open.Count > 0)
            {
                int i = open.Dequeue(), x = i % Map.Width, y = i / Map.Width;
                if (!seen.Add(i) || x < 1 || y < 1 || x >= Map.Width - 1 || y >= Map.Height - 1 || !MoveMap.Walkable(x, y)) continue;
                room.Add(i);
                open.Enqueue(i + 1);
                open.Enqueue(i - 1);
                open.Enqueue(i + Map.Width);
                open.Enqueue(i - Map.Width);
            }
            return room;
        }

        internal bool BossDead { get; private set; }

        private void WatchBoss()
        {
            if (BossDead || boss == null || boss.Owner == this) return;
            BossDead = true;
            Add("Realm Portal", Layout.BossX, Layout.BossY);
        }

        internal Entity FirstCrystal()
        {
            foreach (var c in crystals) if (c.Owner == this) return c;
            return null;
        }

        internal bool IslandReachable()
        {
            int sx = (int)Layout.PortalX, sy = (int)Layout.PortalY;
            int tx = (int)Layout.BossX, ty = (int)(Layout.BossY + MoveBelow);
            var seen = new bool[Map.Width, Map.Height];
            var open = new Queue<int[]>();
            open.Enqueue(new[] { sx, sy });
            seen[sx, sy] = true;
            int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
            while (open.Count > 0)
            {
                var p = open.Dequeue();
                if (p[0] == tx && p[1] == ty) return true;
                for (int k = 0; k < 4; k++)
                {
                    int x = p[0] + dx[k], y = p[1] + dy[k];
                    if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || seen[x, y] || !MoveMap.Walkable(x, y)) continue;
                    seen[x, y] = true;
                    open.Enqueue(new[] { x, y });
                }
            }
            return false;
        }

        internal string GroundAt(int x, int y)
        {
            ushort id = Map[x, y].TileId;
            TileDesc d;
            return Manager.GameData.Tiles.TryGetValue(id, out d) ? d.ObjectId : "none";
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
