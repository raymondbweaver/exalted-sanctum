using System;
using System.Collections.Generic;
using db;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class CrystalCavern : World
    {
        internal const string Boss = "mc", Dwarf = "CC Drill Dwarf", Crystal = "CC Crystal", DrillWall = "CC Drill Wall",
            DrillObject = "CC Drill", Water = "Crystal Cave Deep Water", Portal = "Portal of Cowardice";

        internal readonly CrystalCavernLayout Layout;
        internal readonly int LayoutIndex;

        public CrystalCavern() : this(-1) { }

        internal CrystalCavern(int layout)
        {
            var all = CrystalCavernSpots.Layouts;
            LayoutIndex = layout >= 0 && layout < all.Length ? layout : (Guid.NewGuid().GetHashCode() & int.MaxValue) % all.Length;
            Layout = all[LayoutIndex];
            Name = "Crystal Cavern";
            SetMusic("Gemstone Buster");
            Background = 0;
            Difficulty = 7;
            AllowTeleport = false;
            SetRemovalMS(60 * 1000);
        }

        private readonly List<Entity> crystals = new List<Entity>();
        private Entity dwarf, drill, boss;

        protected override void Init()
        {
            LoadMap(Layout.Map, MapType.Json);
            Place(Portal, Layout.PortalX, Layout.PortalY);
            dwarf = Place(Dwarf, Layout.DwarfX, Layout.DwarfY);
            boss = Place(Boss, Layout.BossX, Layout.BossY);
            foreach (var c in Layout.Crystals) crystals.Add(Place(Crystal, c[0], c[1]));
            for (int i = 0; i < Layout.EnemyKinds.Length; i++)
                Place(Layout.EnemyKinds[i], Layout.EnemySpots[i][0], Layout.EnemySpots[i][1]);
            columns = Columns();
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new CrystalCavern(-1));
        }

        internal int CrystalsNeeded { get { return Math.Min(20, crystals.Count); } }
        internal static readonly string[] ChargeLines =
        {
            "Ho! I didn't expect to see any new faces down here! I don't suppose you have any more crystals on hand?",
            "My drill has been charged at 25%! It's something, aye?",
            "My drill has been charged at 50%! Seen any of my friends around? I sure haven't.",
            "My drill has been charged at 75%! You know, you could have thrown a rope down or something.",
            "My drill has been charged at 100%! Time to give that crystal a piece of my mind!"
        };
        internal const int GreetingMs = 2210;

        private int spoken = -1, checkMs, greetMs = -1, extraBroken;

        internal int Broken
        {
            get
            {
                int n = 0;
                foreach (var c in crystals) if (c.Owner != this) n++;
                return n + extraBroken;
            }
        }

        internal int Charge { get { return CrystalsNeeded == 0 ? 100 : Math.Min(100, Broken * 100 / CrystalsNeeded); } }

        public override int EnterWorld(Entity entity)
        {
            int id = base.EnterWorld(entity);
            if (entity is Player && greetMs < 0 && spoken < 0) greetMs = GreetingMs;
            return id;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (columns == null) return;
            int ms = time.thisTickTimes;
            if (greetMs > 0 && (greetMs -= ms) <= 0) Speak(0);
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

        internal void AddCharge(int crystalsBroken)
        {
            extraBroken += crystalsBroken;
            if (spoken < 0) Speak(0);
        }

        private void Speak(int line)
        {
            if (line <= spoken) return;
            spoken = line;
            if (dwarf == null || dwarf.Owner != this) return;
            BroadcastPacket(new TextPacket
            {
                Name = "#" + (dwarf.ObjectDesc.DisplayId ?? dwarf.ObjectDesc.ObjectId),
                ObjectId = dwarf.Id, Stars = -1, BubbleTime = 5, Recipient = "", Text = ChargeLines[line], CleanText = ""
            }, null);
        }

        internal const double StartReach = 8.0, DrillStartX = 7.0, DrillEndX = 14.15, DrillSpeed = 0.5;
        internal const int FirstStepMs = 2210, StepMs = 2000;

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
            drill = Place(DrillObject, dwarf.X - DrillStartX, dwarf.Y);
        }

        private void Drill(int ms)
        {
            drillMs += ms;
            double x = Math.Max(dwarf.X - DrillEndX, dwarf.X - DrillStartX - DrillSpeed * drillMs / 1000.0);
            if (drill != null && drill.Owner == this && Math.Abs(drill.X - x) > 0.0001)
            {
                drill.Move((float)x, drill.Y);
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
            foreach (var p in new List<Player>(Players.Values))
                if (Math.Sqrt(Math.Pow(p.X - Layout.BossX, 2) + Math.Pow(p.Y - Layout.BossY, 2)) <= MoveReach)
                    p.ServerTeleport(Layout.BossX, (float)(Layout.BossY + MoveBelow));
            ushort water = Manager.GameData.IdToTileType[Water];
            foreach (var s in Layout.Sink)
            {
                var t = Map[s[0], s[1]].Clone();
                t.TileId = water;
                Map[s[0], s[1]] = t;
                sunk++;
            }
        }

        internal bool BossDead { get; private set; }

        private void WatchBoss()
        {
            if (BossDead || boss == null || boss.Owner == this) return;
            BossDead = true;
            Place("Realm Portal", Layout.BossX, Layout.BossY);
        }

        internal bool PlayerNear(Entity host, double reach)
        {
            if (host == null || host.Owner != this) return false;
            foreach (var p in Players.Values)
                if (Math.Sqrt(Math.Pow(p.X - host.X, 2) + Math.Pow(p.Y - host.Y, 2)) <= reach) return true;
            return false;
        }

        private bool TileHas(int x, int y, string name)
        {
            ushort type;
            return Manager.GameData.IdToObjectType.TryGetValue(name, out type) && Map[x, y].ObjType == type;
        }

        private void RemoveAt(int x, int y, string name)
        {
            if (!TileHas(x, y, name)) return;
            var open = Map[x, y].Clone();
            open.ObjType = 0;
            open.ObjectDesc = null;
            Map[x, y] = open;
        }

        internal Entity Place(string name, double x, double y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move((float)x, (float)y);
            EnterWorld(e);
            return e;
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

        internal SortedDictionary<string, int> Alive()
        {
            var alive = new SortedDictionary<string, int>();
            foreach (var e in Enemies.Values)
            {
                if (e.ObjectDesc == null || e.ObjectDesc.Class == "Wall") continue;
                string id = e.ObjectDesc.ObjectId;
                int n;
                alive.TryGetValue(id, out n);
                alive[id] = n + 1;
            }
            return alive;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
