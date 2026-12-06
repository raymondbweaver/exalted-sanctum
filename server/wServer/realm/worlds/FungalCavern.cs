using System;
using System.Collections.Generic;
using System.IO;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class FungalCavern : World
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
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            foreach (var t in summary.Things)
            {
                Entity e = Place(t.Name, t.X, t.Y);
                if (t.Name == FungalCavernMapGenerator.Dwarf) dwarf = e;
                if (t.Name == FungalCavernMapGenerator.Crystal) crystals.Add(e);
            }
            columns = Columns(summary.DrillWalls);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new FungalCavern());
        }

        internal const int CrystalsNeeded = 20;
        internal static readonly string[] ChargeLines =
        {
            "Adventurers, my drill has run out of power! Collect crystals to power it back on.",
            "My drill has been charged at 25%! That's a good start!",
            "My drill has been charged at 50%! I can smell the riches from here!",
            "My drill has been charged at 75%! I can hear some mushrooms behind that wall, we'll have to be careful.",
            "My drill has been charged at 100%! Come back here and I will start it up!"
        };
        internal const int GreetingMs = 4260;

        private readonly List<Entity> crystals = new List<Entity>();
        private Entity dwarf, drill;
        private int spoken = -1, checkMs, greetMs = -1;

        internal int Broken
        {
            get
            {
                int n = 0;
                foreach (var c in crystals) if (c.Owner != this) n++;
                return n + extraBroken;
            }
        }

        private int extraBroken;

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
        internal int WallsLeft { get { int n = 0; foreach (var c in columns) foreach (var w in c.Walls) if (TileHas(w[0], w[1], FungalCavernMapGenerator.DrillWall)) n++; return n; } }
        internal double DrillX { get { return drill != null && drill.Owner == this ? drill.X : -1; } }

        public override int EnterWorld(Entity entity)
        {
            int id = base.EnterWorld(entity);
            if (entity is Player && greetMs < 0 && spoken < 0) greetMs = GreetingMs;
            return id;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Layout == null) return;
            if (greetMs > 0 && (greetMs -= time.thisTickTimes) <= 0) Speak(0);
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

        internal const double StartReach = 16.0, DrillStartX = 5.63, DrillSpeed = 0.5, DrillEndInto = 0.5;
        internal const int StartAfterMs = 11000, FirstStepMs = 600, StepMs = 2000, StandMs = 400;
        internal const string DrillObject = "GC Drill";

        private sealed class Column
        {
            public int X;
            public readonly List<int[]> Walls = new List<int[]>();
            public int Top = int.MaxValue, Bottom = int.MinValue;
        }

        private List<Column> columns;
        private int drillMs = -1, chargedMs = -1, steps;
        private double drillStart, drillEnd;

        internal bool DrillMoving { get { return drillMs >= StandMs && !DrillDone; } }

        internal void StartDrill()
        {
            if (DrillStarted || dwarf == null || columns.Count == 0) return;
            drillMs = 0;
            drillStart = dwarf.X + DrillStartX;
            drillEnd = columns[columns.Count - 1].X + DrillEndInto;
            drill = Place(DrillObject, drillStart, dwarf.Y);
            wServer.logic.behaviors.FungalDrill.Started(this, drill, dwarf);
        }

        private void Drill(int ms)
        {
            drillMs += ms;
            double x = Math.Min(drillEnd, drillStart + DrillSpeed * Math.Max(0, drillMs - StandMs) / 1000.0);
            if (drill != null && drill.Owner == this && Math.Abs(drill.X - x) > 0.0001) { drill.Move((float)x, drill.Y); drill.UpdateCount++; }
            while (steps < columns.Count && drillMs >= StandMs + FirstStepMs + steps * StepMs)
            {
                var edge = columns[steps];
                foreach (var w in edge.Walls) if (w[1] == edge.Top || w[1] == edge.Bottom) RemoveAt(w[0], w[1], FungalCavernMapGenerator.DrillWall);
                if (steps + 1 < columns.Count)
                {
                    var middle = columns[steps + 1];
                    foreach (var w in middle.Walls) if (w[1] != middle.Top && w[1] != middle.Bottom) RemoveAt(w[0], w[1], FungalCavernMapGenerator.DrillWall);
                }
                wServer.logic.behaviors.FungalDrill.Step(this, dwarf, steps);
                steps++;
            }
            if (x >= drillEnd && steps >= columns.Count && !DrillDone)
            {
                DrillDone = true;
                wServer.logic.behaviors.FungalDrill.Finished(this, drill);
            }
        }

        private static List<Column> Columns(List<int[]> walls)
        {
            var byX = new SortedDictionary<int, Column>();
            foreach (int[] w in walls)
            {
                Column c;
                if (!byX.TryGetValue(w[0], out c)) byX[w[0]] = c = new Column { X = w[0] };
                c.Walls.Add(w);
                c.Top = Math.Min(c.Top, w[1]);
                c.Bottom = Math.Max(c.Bottom, w[1]);
            }
            return new List<Column>(byX.Values);
        }

        internal double BossCentreX { get { return Layout.BossBox == null ? Layout.BossX : (Layout.BossBox[0] + Layout.BossBox[2] + 1) / 2.0; } }
        internal double BossCentreY { get { return Layout.BossBox == null ? Layout.BossY : (Layout.BossBox[1] + Layout.BossBox[3] + 1) / 2.0; } }
        internal bool BossSealed { get; private set; }
        internal int GoopTiles { get; private set; }

        internal void SealBossRoom()
        {
            if (BossSealed || columns.Count == 0) return;
            BossSealed = true;
            int x = (int)Math.Floor(BossCentreX - 16.5);
            ushort wall = Manager.GameData.IdToObjectType[FungalCavernMapGenerator.Wall];
            for (int y = columns[0].Top; y <= columns[0].Bottom; y++)
            {
                var t = Map[x, y].Clone();
                t.TileId = Manager.GameData.IdToTileType[FungalCavernMapGenerator.WallGround];
                t.ObjType = wall;
                t.ObjectDesc = Manager.GameData.ObjectDescs[wall];
                Map[x, y] = t;
            }
        }

        internal int SealX { get { return (int)Math.Floor(BossCentreX - 16.5); } }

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

        private void WatchMother()
        {
            if (mother == null)
            {
                foreach (var e in Enemies.Values) if (e.ObjectDesc?.ObjectId == FungalCavernMapGenerator.Boss) { mother = e; break; }
                return;
            }
            if (mother.Owner == this || CavernPortal) return;
            CavernPortal = true;
            Place("Crystal Cave Portal", BossCentreX, BossCentreY - 13);
        }

        internal bool PlayerNear(Entity host, double reach)
        {
            if (host == null || host.Owner != this) return false;
            foreach (var p in Players.Values)
                if (Math.Sqrt(Math.Pow(p.X - host.X, 2) + Math.Pow(p.Y - host.Y, 2)) <= reach) return true;
            return false;
        }

        internal bool InBossRoom(Entity p)
        {
            var box = Layout?.BossBox;
            return box != null && p.X >= box[0] && p.X < box[2] + 1 && p.Y >= box[1] && p.Y < box[3] + 1;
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
// Last modified by raymond at 12:52 AM EST December 6th, 2026
