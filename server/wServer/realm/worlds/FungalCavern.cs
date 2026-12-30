using System;
using System.Collections.Generic;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class FungalCavern : DrillCavern
    {
        private readonly int mapSeed;

        public FungalCavern() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal FungalCavern(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Fungal Cavern";
            SetMusic("Gemstone Buster");
            Background = 0;
            Difficulty = 7;
            AllowTeleport = false;
            SetRemovalMS(60 * 1000);
        }

        internal FungalCavernMapGenerator.Summary Layout { get; private set; }

        protected override void Init()
        {
            FungalCavernMapGenerator.Summary summary;
            var map = FungalCavernMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromGenerated(map);
            foreach (var t in summary.Things)
            {
                Entity e = Add(t.Name, t.X, t.Y);
                if (t.Name == FungalCavernMapGenerator.Dwarf) dwarf = e;
                if (t.Name == FungalCavernMapGenerator.DrillCharge) charge = e;
                if (t.Name == FungalCavernMapGenerator.Crystal) crystals.Add(e);
            }
            columns = Columns(summary.DrillWalls, summary.DrillDX, summary.DrillDY);
        }

        internal const int CrystalsNeeded = 20;
        protected override string[] Lines { get { return ChargeLines; } }
        private static readonly string[] ChargeLines =
        {
            "Adventurers, my drill has run out of power! Collect crystals to power it back on.",
            "My drill has been charged at 25%! That's a good start!",
            "My drill has been charged at 50%! I can smell the riches from here!",
            "My drill has been charged at 75%! I can hear some mushrooms behind that wall, we'll have to be careful.",
            "My drill has been charged at 100%! Come back here and I will start it up!"
        };
        internal const int GreetingMs = 10000;

        private Entity drill, charge;
        private int checkMs, openMs;

        internal int Charge { get { return Math.Min(100, Broken * 100 / CrystalsNeeded); } }

        internal Entity FirstCrystal()
        {
            Entity best = null;
            foreach (var c in crystals)
                if (c.Owner == this && (best == null || Math.Abs(c.X - Layout.SpawnX) + Math.Abs(c.Y - Layout.SpawnY) < Math.Abs(best.X - Layout.SpawnX) + Math.Abs(best.Y - Layout.SpawnY))) best = c;
            return best;
        }
        internal bool DrillStarted { get { return drillMs >= 0; } }
        internal bool DrillDone { get; private set; }
        internal int AmbushGroups { get; set; }
        internal int WallsLeft { get { int n = 0; foreach (var c in columns) foreach (var w in c.Walls) if (TileHas(w[0], w[1], FungalCavernMapGenerator.DrillWall)) n++; return n; } }
        internal double DrillX { get { return drill != null && drill.Owner == this ? Along(drill.X, drill.Y) : -1; } }

        private double Along(double x, double y) { return Layout.DrillDX * x + Layout.DrillDY * y; }

        private int Across(int[] w) { return Layout.DrillDX != 0 ? w[1] : w[0]; }

        internal Entity PlaceFromDwarf(string name, double ahead, double right)
        {
            int dx = Layout.DrillDX, dy = Layout.DrillDY;
            return Add(name, dwarf.X + dx * ahead - dy * right, dwarf.Y + dy * ahead + dx * right);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Layout == null) return;
            if (openMs < GreetingMs && (openMs += time.thisTickTimes) >= GreetingMs) Speak(0);
            if (chargedMs >= 0) chargedMs += time.thisTickTimes;
            if (drillMs >= 0) Drill(time.thisTickTimes);
            checkMs -= time.thisTickTimes;
            if (checkMs > 0) return;
            checkMs = 200;
            int quarter = Math.Min(4, Broken * 4 / CrystalsNeeded);
            for (int q = 1; q <= quarter; q++) Speak(q);
            if (quarter == 4 && chargedMs < 0) chargedMs = 0;
            if (chargedMs >= StartAfterMs && !DrillStarted && PlayerNear(dwarf, StartReach)) StartDrill();
            WatchMother();
        }

        internal const double StartReach = 16.0, DrillStartX = 1.0, DrillEndX = 20.17, DrillSpeed = 0.5;
        internal const int StartAfterMs = 1600, StepMs = 2000;
        internal const string DrillObject = "GC Drill";

        private sealed class Column
        {
            public readonly List<int[]> Walls = new List<int[]>();
            public int Top = int.MaxValue, Bottom = int.MinValue;
        }

        private List<Column> columns;
        private int drillMs = -1, chargedMs = -1, steps;
        private double drillStart, drillEnd;

        internal bool DrillMoving { get { return DrillStarted && !DrillDone; } }

        internal void StartDrill()
        {
            if (DrillStarted || dwarf == null || columns.Count == 0) return;
            drillMs = 0;
            drillStart = Along(dwarf.X, dwarf.Y) + DrillStartX;
            drillEnd = Along(dwarf.X, dwarf.Y) + DrillEndX;
            if (charge != null && charge.Owner == this) LeaveWorld(charge);
            drill = PlaceFromDwarf(DrillObject, DrillStartX, 0);
            wServer.logic.behaviors.FungalDrill.Started(this, drill, dwarf);
            Drill(0);
        }

        private void Drill(int ms)
        {
            if (DrillDone) return;
            drillMs = DrillClock(drill, drillMs, ms);
            double a = Math.Min(drillEnd, drillStart + DrillSpeed * drillMs / 1000.0);
            if (drill != null && drill.Owner == this && Math.Abs(DrillX - a) > 0.0001)
            {
                if (Layout.DrillDX != 0) drill.Move((float)(a * Layout.DrillDX), drill.Y); else drill.Move(drill.X, (float)(a * Layout.DrillDY));
                drill.UpdateCount++;
            }
            while (steps < columns.Count - 1 && drillMs >= steps * StepMs)
            {
                if (steps == 0) TakeColumn(0, true);
                TakeColumn(steps + 1, true);
                TakeColumn(steps + 2, false);
                wServer.logic.behaviors.FungalDrill.Step(this, dwarf, steps);
                steps++;
            }
            if (a >= drillEnd && steps >= columns.Count - 1 && !DrillDone)
            {
                DrillDone = true;
                wServer.logic.behaviors.FungalDrill.Finished(this, drill);
            }
        }

        private void TakeColumn(int index, bool edges)
        {
            if (index >= columns.Count) return;
            var c = columns[index];
            foreach (var w in c.Walls)
                if ((Across(w) == c.Top || Across(w) == c.Bottom) == edges) RemoveAt(w[0], w[1], FungalCavernMapGenerator.DrillWall);
        }

        private static List<Column> Columns(List<int[]> walls, int dx, int dy)
        {
            var byAt = new SortedDictionary<int, Column>();
            foreach (int[] w in walls)
            {
                int at = dx != 0 ? w[0] : w[1], across = dx != 0 ? w[1] : w[0];
                Column c;
                if (!byAt.TryGetValue((dx + dy) * at, out c)) byAt[(dx + dy) * at] = c = new Column();
                c.Walls.Add(w);
                c.Top = Math.Min(c.Top, across);
                c.Bottom = Math.Max(c.Bottom, across);
            }
            return new List<Column>(byAt.Values);
        }

        internal double BossCentreX { get { return Layout.BossBox == null ? Layout.BossX : (Layout.BossBox[0] + Layout.BossBox[2] + 1) / 2.0; } }
        internal double BossCentreY { get { return Layout.BossBox == null ? Layout.BossY : (Layout.BossBox[1] + Layout.BossBox[3] + 1) / 2.0; } }
        internal bool BossSealed { get; private set; }
        internal int GoopTiles { get; private set; }

        internal void SealBossRoom()
        {
            if (BossSealed || columns.Count == 0) return;
            BossSealed = true;
            int at = SealX;
            ushort wall = Manager.GameData.IdToObjectType[FungalCavernMapGenerator.Wall];
            for (int across = columns[0].Top; across <= columns[0].Bottom; across++)
            {
                int x = Layout.DrillDX != 0 ? at : across, y = Layout.DrillDX != 0 ? across : at;
                var t = Map[x, y].Clone();
                t.TileId = Manager.GameData.IdToTileType[FungalCavernMapGenerator.WallGround];
                t.ObjType = wall;
                if (t.ObjId == 0) t.ObjId = GetNextEntityId();
                t.ObjectDesc = Manager.GameData.ObjectDescs[wall];
                Map[x, y] = t;
            }
        }

        internal int SealX
        {
            get
            {
                double c = Layout.DrillDX != 0 ? BossCentreX : BossCentreY;
                return Layout.DrillDX + Layout.DrillDY > 0 ? (int)Math.Floor(c - 16.5) : (int)Math.Floor(c + 15.5);
            }
        }

        internal void Goop(double radius)
        {
            var box = Layout.BossBox;
            if (box == null) return;
            ushort floor = Manager.GameData.IdToTileType[FungalCavernMapGenerator.BossFloor], goop = Manager.GameData.IdToTileType["GC Worm Goop"];
            for (int y = box[1]; y <= box[3]; y++)
                for (int x = box[0]; x <= box[2]; x++)
                {
                    if (Map[x, y].TileId != floor) continue;
                    double d = Math.Sqrt(Math.Pow(x + 0.5 - BossCentreX, 2) + Math.Pow(y + 0.5 - BossCentreY, 2));
                    if (d < radius || d >= 15.5) continue;
                    var t = Map[x, y].Clone();
                    t.TileId = goop;
                    Map[x, y] = t;
                    GoopTiles++;
                }
        }

        private Entity mother;
        internal bool CavernPortal { get; private set; }
        internal const double CavernPortalNorth = 7;

        private void WatchMother()
        {
            if (mother == null)
            {
                foreach (var e in Enemies.Values) if (e.ObjectDesc?.ObjectId == FungalCavernMapGenerator.Boss) { mother = e; break; }
                return;
            }
            if (mother.Owner == this || CavernPortal) return;
            CavernPortal = true;
            Add("Realm Portal", BossCentreX, BossCentreY);
            Add("Crystal Cave Portal", BossCentreX, BossCentreY - CavernPortalNorth);
        }

        internal bool InBossRoom(Entity p)
        {
            var box = Layout?.BossBox;
            return box != null && p.X >= box[0] && p.X < box[2] + 1 && p.Y >= box[1] && p.Y < box[3] + 1;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
