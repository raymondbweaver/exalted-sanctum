using System;
using System.Collections.Generic;
using System.IO;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class TheNest : World
    {
        private readonly int mapSeed;

        public TheNest() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal TheNest(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "The Nest";
            SetMusic("Matriarchy");
            Background = 0;
            Difficulty = 7;
            AllowTeleport = false;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal TheNestMapGenerator.Summary Layout { get; private set; }
        internal bool LabOpen { get; private set; }
        internal bool Flooded { get; private set; }

        protected override void Init()
        {
            TheNestMapGenerator.Summary summary;
            var map = TheNestMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new TheNest());
        }

        private int checkMs;

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Layout == null) return;
            checkMs -= time.thisTickTimes;
            if (checkMs > 0) return;
            checkMs = 200;
            if (!LabOpen) WatchLab();
            WatchSeals();
        }

        private void WatchLab()
        {
            if (Layout.LabMouth.Count == 0) return;
            foreach (var p in Players.Values)
                foreach (int[] m in Layout.LabMouth)
                    if (Math.Abs(p.X - (m[0] + 0.5)) <= LabReach && Math.Abs(p.Y - (m[1] + 0.5)) <= LabReach &&
                        Math.Sqrt(Math.Pow(p.X - (m[0] + 0.5), 2) + Math.Pow(p.Y - (m[1] + 0.5), 2)) <= LabReach)
                    {
                        OpenLab();
                        return;
                    }
        }

        internal const double LabReach = 2.2;

        internal bool AnyoneInLab()
        {
            foreach (var p in Players.Values)
                if (InLab(p)) return true;
            return false;
        }

        private bool InLab(Player p)
        {
            var box = Layout?.LabBox;
            return box != null && p.X >= box[0] && p.X < box[2] + 1 && p.Y >= box[1] && p.Y < box[3] + 1;
        }

        internal void OpenLab()
        {
            if (LabOpen || Layout.KeeperX < 0) return;
            LabOpen = true;
            foreach (int[] m in Layout.LabMouth) RemoveAt(m[0], m[1], TheNestMapGenerator.SealEnd);
            Entity keeper = Entity.Resolve(Manager, TheNestMapGenerator.Keeper);
            keeper.Move(Layout.KeeperX + 0.5f, Layout.KeeperY + 0.5f);
            EnterWorld(keeper);
        }

        private readonly HashSet<int> openedRows = new HashSet<int>();

        private Dictionary<long, Entity> sealWalls;
        private List<int[]> sealsLeft;

        private static long Key(int x, int y) { return ((long)x << 32) | (uint)y; }

        private bool SealStands(int[] t)
        {
            Entity e;
            if (sealWalls.TryGetValue(Key(t[0], t[1]), out e)) return e.Owner == this;
            return TileHas(t[0], t[1], TheNestMapGenerator.Seal);
        }

        private void WatchSeals()
        {
            if (sealWalls == null)
            {
                sealWalls = new Dictionary<long, Entity>();
                var spots = new HashSet<long>();
                foreach (int[] t in Layout.SpawnSeals) spots.Add(Key(t[0], t[1]));
                foreach (var e in Enemies.Values)
                    if (e.ObjectDesc?.ObjectId == TheNestMapGenerator.Seal && spots.Contains(Key((int)e.X, (int)e.Y))) sealWalls[Key((int)e.X, (int)e.Y)] = e;
                foreach (var e in StaticObjects.Values)
                    if (e.ObjectDesc?.ObjectId == TheNestMapGenerator.Seal && spots.Contains(Key((int)e.X, (int)e.Y))) sealWalls[Key((int)e.X, (int)e.Y)] = e;
                sealsLeft = new List<int[]>(Layout.SpawnSeals);
            }
            for (int i = sealsLeft.Count - 1; i >= 0; i--)
                if (!SealStands(sealsLeft[i]))
                {
                    SetGround(sealsLeft[i][0], sealsLeft[i][1], TheNestMapGenerator.HallFloor);
                    sealsLeft.RemoveAt(i);
                }
            for (int row = 0; row < Layout.SealRows.Count; row++)
            {
                if (openedRows.Contains(row)) continue;
                bool any = false;
                foreach (int[] t in Layout.SealRows[row])
                    if (SealStands(t)) { any = true; break; }
                if (any) continue;
                openedRows.Add(row);
                foreach (int[] t in Layout.SealEnds[row]) RemoveAt(t[0], t[1], TheNestMapGenerator.SealEnd);
            }
        }

        internal void BreakSeal(int row)
        {
            if (row >= Layout.SealRows.Count) return;
            foreach (int[] t in Layout.SealRows[row]) RemoveAt(t[0], t[1], TheNestMapGenerator.Seal);
        }

        private bool TileHas(int x, int y, string name)
        {
            ushort type;
            return Manager.GameData.IdToObjectType.TryGetValue(name, out type) && Map[x, y].ObjType == type;
        }

        internal bool Has(int x, int y, string name)
        {
            return TileHas(x, y, name) || ObjectAt(x, y, name) != null;
        }

        internal Entity ObjectAt(int x, int y, string name)
        {
            foreach (var e in StaticObjects.Values)
                if ((int)e.X == x && (int)e.Y == y && e.ObjectDesc != null && e.ObjectDesc.ObjectId == name) return e;
            foreach (var e in Enemies.Values)
                if ((int)e.X == x && (int)e.Y == y && e.ObjectDesc != null && e.ObjectDesc.ObjectId == name) return e;
            return null;
        }

        private void RemoveAt(int x, int y, string name)
        {
            if (TileHas(x, y, name))
            {
                var open = Map[x, y].Clone();
                open.ObjType = 0;
                open.ObjectDesc = null;
                Map[x, y] = open;
                return;
            }
            Entity e = ObjectAt(x, y, name);
            if (e != null) LeaveWorld(e);
        }

        internal const int HardenStepMs = 200, RingClosesMs = 4600, RingClosedMs = 4400, OpenStepMs = 500, RingOpensMs = 400, RingAppearMs = 3400;

        internal void Seal(Entity boss)
        {
            if (Flooded || Layout.BossBox == null) return;
            Flooded = true;
            var box = Layout.BossBox;
            foreach (var p in new List<Player>(Players.Values))
                if (p.X < box[0] || p.X > box[2] + 1 || p.Y < box[1] || p.Y > box[3] + 1)
                    Bring(p, Layout.BossX + 0.5f, Layout.BossY + 7.5f);
            var columns = Columns(Layout.Bridge);
            wServer.logic.behaviors.NestFire.Log("sealing: " + columns.Count + " bridge columns from x " + (columns.Count > 0 ? columns[0][0][0] : -1) +
                " to " + (columns.Count > 0 ? columns[columns.Count - 1][0][0] : -1) + ", lane " + Layout.BridgeLane);
            for (int i = 0; i < columns.Count && i < TheNestMapGenerator.HardColumns; i++)
            {
                var column = columns[i];
                Timers.Add(new WorldTimer(i * HardenStepMs, (w, t) =>
                {
                    foreach (int[] c in column) SetGround(c[0], c[1], "EH Unwalkable Venom");
                }));
            }
            Timers.Add(new WorldTimer(RingClosesMs, (w, t) => CloseRing()));
        }

        private readonly List<Entity> closing = new List<Entity>();

        private void CloseRing()
        {
            foreach (int[] c in RingTiles())
            {
                RemoveAt(c[0], c[1], "EH Fake Partial Floor");
                closing.Add(Place("EH Closing Fake Partial Floor", c[0], c[1]));
            }
            Timers.Add(new WorldTimer(RingClosedMs, (w, t) =>
            {
                foreach (var e in closing) if (e.Owner == this) LeaveWorld(e);
                closing.Clear();
                if (Drained) return;
                foreach (int[] c in RingTiles()) SetGround(c[0], c[1], "EH Venom");
            }));
        }

        internal void Unseal()
        {
            Timers.Add(new WorldTimer(RingOpensMs, (w, t) => DrainRoom()));
            if (!Flooded) return;
            Timers.Add(new WorldTimer(RingOpensMs, (w, t) =>
            {
                var appearing = new List<Entity>();
                foreach (int[] c in RingTiles())
                {
                    SetGround(c[0], c[1], "EH UnderPartialFloor Venom");
                    appearing.Add(Place("EH Appearing Fake Partial Floor", c[0], c[1]));
                }
                Timers.Add(new WorldTimer(RingAppearMs, (w2, t2) =>
                {
                    foreach (var e in appearing)
                    {
                        if (e.Owner != this) continue;
                        int x = (int)e.X, y = (int)e.Y;
                        LeaveWorld(e);
                        Place("EH Fake Partial Floor", x, y);
                    }
                }));
            }));
            var columns = Columns(Layout.Bridge);
            for (int i = 0; i < columns.Count; i++)
            {
                var column = columns[i];
                Timers.Add(new WorldTimer(i * OpenStepMs, (w, t) =>
                {
                    foreach (int[] c in column) SetGround(c[0], c[1], TheNestMapGenerator.Floor);
                }));
            }
        }

        internal bool Drained { get; private set; }

        internal int HurtingHoney()
        {
            var box = Layout?.BossBox;
            if (box == null) return -1;
            ushort venom = Manager.GameData.IdToTileType["EH Venom"], sink = Manager.GameData.IdToTileType["EH BlendPriorityChange Venom"];
            int n = 0;
            for (int y = box[1]; y <= box[3]; y++)
                for (int x = box[0]; x <= box[2]; x++)
                    if (Map[x, y].TileId == venom || Map[x, y].TileId == sink) n++;
            return n;
        }

        private void DrainRoom()
        {
            var box = Layout?.BossBox;
            if (box == null) return;
            Drained = true;
            var hurts = new HashSet<ushort> { Manager.GameData.IdToTileType["EH Venom"], Manager.GameData.IdToTileType["EH BlendPriorityChange Venom"] };
            ushort deep = Manager.GameData.IdToTileType["EH Unwalkable Venom"];
            int drained = 0;
            for (int y = box[1]; y <= box[3]; y++)
                for (int x = box[0]; x <= box[2]; x++)
                {
                    ushort g = Map[x, y].TileId;
                    if (hurts.Contains(g)) { SetGround(x, y, "EH UnderPartialFloor Venom"); drained++; }
                    else if (g == deep) SetGround(x, y, TheNestMapGenerator.Floor);
                }
            wServer.logic.behaviors.NestFire.Log("drained " + drained + " honey squares in her room");
        }

        private List<int[]> ring;

        private List<int[]> RingTiles()
        {
            if (ring != null) return ring;
            ring = new List<int[]>();
            ushort honey = Manager.GameData.IdToTileType["EH UnderPartialFloor Venom"];
            foreach (int[] c in Layout.BossRing)
                if (Map[c[0], c[1]].TileId == honey || Map[c[0], c[1]].TileId == Manager.GameData.IdToTileType["EH Venom"]) ring.Add(c);
            return ring;
        }

        private static List<List<int[]>> Columns(List<int[]> tiles)
        {
            var columns = new List<List<int[]>>();
            int last = int.MinValue;
            foreach (int[] t in tiles)
            {
                if (t[0] != last) { columns.Add(new List<int[]>()); last = t[0]; }
                columns[columns.Count - 1].Add(t);
            }
            return columns;
        }

        private Entity Place(string name, int x, int y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x + 0.5f, y + 0.5f);
            EnterWorld(e);
            return e;
        }

        internal void SetGround(int x, int y, string ground)
        {
            var tile = Map[x, y].Clone();
            tile.TileId = Manager.GameData.IdToTileType[ground];
            Map[x, y] = tile;
        }

        private void Bring(Player p, float x, float y)
        {
            p.ServerTeleport(x, y);
        }

        private bool listening;
        private int wrong;

        internal void Computer()
        {
            if (Layout?.LabBox == null) return;
            Entity screen = null;
            foreach (var e in StaticObjects.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == "EH Computer") { screen = e; break; }
            Action<string> say = text => SayComputer(screen, text);
            say("Error! Signal to 'The Beekeeper' lost!");
            Timers.Add(new WorldTimer(2000, (w, t) => say("Log in to 'The Beekeeper'?")));
            Timers.Add(new WorldTimer(3600, (w, t) => { say("Password:"); listening = true; }));
        }

        internal void Hear(Player player, string text)
        {
            if (!listening || text == null || !InLab(player)) return;
            var b = new System.Text.StringBuilder();
            foreach (char c in text.ToLowerInvariant()) if (char.IsLetter(c)) b.Append(c);
            Entity screen = null;
            foreach (var e in StaticObjects.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == "EH Computer") { screen = e; break; }
            if (b.ToString() == "drterrible")
            {
                listening = false;
                SayComputer(screen, "Password Correct... loading Research Logs...");
                Timers.Add(new WorldTimer(1000, (w, t) => SayComputer(screen,
                    "Research log 9: 5/3/2017 -- It seems that the segregation between types is determined from birth. Today, I nearly hurt myself from being too close by an egg. Even the larvae are extremely aggressive!")));
                return;
            }
            if (++wrong == 1) SayComputer(screen, "Incorrect... Reminder hint: It's me.");
            else { listening = false; SayComputer(screen, "Error ! Intruders detected. Shutting down..."); }
        }

        private void SayComputer(Entity screen, string text)
        {
            BroadcastPacket(new TextPacket
            {
                Name = "#Computer", ObjectId = screen?.Id ?? -1, Stars = -1, BubbleTime = 10, Recipient = "", Text = text, CleanText = ""
            }, null);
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
// Last modified by raymond at 7:11 PM EST December 10th, 2026
