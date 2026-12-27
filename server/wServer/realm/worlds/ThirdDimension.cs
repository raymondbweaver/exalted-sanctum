using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class ThirdDimension : World
    {
        private readonly int mapSeed;

        public ThirdDimension() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal ThirdDimension(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "The Third Dimension";
            SetMusic("Higher Plane");
            Background = 3;
            Difficulty = 6;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal int Seed { get { return mapSeed; } }
        internal ThirdDimensionMapGenerator.Summary Layout { get; private set; }
        internal Entity Defender { get; private set; }
        internal bool Hall1Closed { get; private set; }
        internal bool Hall2Closed { get; private set; }
        internal bool Boss1Down { get; private set; }
        internal bool Boss2Down { get; private set; }
        internal bool DefenderDown { get; set; }
        internal bool HeadFree { get; set; }
        internal int NextHeadAttack { get; set; } = -1;
        internal string GoddessFirst { get; set; }
        internal int[] DefenderSlots { get; set; }
        internal int[] GoddessLasers { get; set; }
        internal string[] MimicForms { get; set; }

        public const string PortalBack = "3D Portal 1st", PortalOn = "3D Portal 2nd", PortalLate = "3D Portal Active Boss";
        public const string Goddess = "3D Tesseract Goddess";
        internal const string TeleporterName = "Teleporter";
        internal const int PortalOnLoopMs = 600;

        protected override void Init()
        {
            ThirdDimensionMapGenerator.Summary summary;
            var map = ThirdDimensionMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            var gates = new List<Entity>();
            foreach (var o in summary.Objects)
            {
                Entity e = Place(o.Name, o.X, o.Y);
                if (e != null && o.Name == "3D Boss Defender") Defender = e;
                if (e != null && o.Name == Gate) gates.Add(e);
            }
            gate1 = Nearest(gates, Layout.Mouth1X + 0.5, Layout.Gate1Y + 0.5);
            gate2 = Nearest(gates, Layout.Mouth2X + 0.5, Layout.Gate2Y + 0.5);
            foreach (var g in gates) g.SetPresentationStyle(GateIdle, new RealmTime());
        }

        private static Entity Nearest(List<Entity> list, double x, double y)
        {
            Entity best = null;
            double bd = 25;
            foreach (var e in list)
            {
                double d = (e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y);
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new ThirdDimension());
        }

        internal Entity Place(string name, float x, float y)
        {
            ushort type;
            if (!Modifiers.Has("SQUARED") && name.EndsWith(" 2", StringComparison.Ordinal))
            {
                string plain = name.Substring(0, name.Length - 2);
                if (plain == "3D Trickster" || Array.IndexOf(logic.BehaviorDb.ThirdDimensionPlain, plain) >= 0) name = plain;
            }
            if (!Manager.GameData.IdToObjectType.TryGetValue(name, out type)) return null;
            Entity e = Entity.Resolve(Manager, type);
            if (name.StartsWith("3D Portal", StringComparison.Ordinal)) e.Name = TeleporterName;
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        internal bool Teleport(Entity portal, out float x, out float y)
        {
            x = y = 0;
            if (Layout == null || portal == null) return false;
            string id = portal.ObjectDesc?.ObjectId ?? IdOf(portal.ObjectType);
            if (id == PortalBack) { x = Layout.Boss1X + 0.5f; y = Layout.Boss1Y - 4 + 0.5f; return true; }
            if (id == PortalOn) { x = Layout.CronusX + 0.5f; y = Layout.CronusY + 0.5f; return true; }
            if (id == PortalLate)
            {
                bool second = Math.Abs(portal.Y - Layout.Gate2Y) < Math.Abs(portal.Y - Layout.Gate1Y) && Math.Abs(portal.X - Layout.Mouth2X) < 4;
                x = (second ? Layout.Mouth2X : Layout.Mouth1X) + 0.5f;
                y = (second ? Layout.Arena2Bottom : Layout.Arena1Bottom) - 4 + 0.5f;
                return true;
            }
            return false;
        }

        private string IdOf(ushort type)
        {
            string id;
            return Manager.GameData.ObjectTypeToId.TryGetValue(type, out id) ? id : null;
        }

        public const string Gate = "3D Tesseract Gate", GateIdle = "Invis";
        internal const int TelegraphMs = 4000;

        private Entity late1, late2, gate1, gate2;
        internal bool Hall1Warned { get; private set; }
        internal bool Hall2Warned { get; private set; }

        internal void WarnHall(int arena, RealmTime time)
        {
            if (Layout == null) return;
            if (arena == 1 ? Hall1Warned || Hall1Closed : Hall2Warned || Hall2Closed) return;
            if (arena == 1) Hall1Warned = true; else Hall2Warned = true;
            (arena == 1 ? gate1 : gate2)?.SetPresentationStyle(arena == 1 ? "Telegraph" : "Telegraph2", time);
            Timers.Add(new WorldTimer(TelegraphMs, (w, t) => { if (arena == 1 ? Boss1Down : Boss2Down) Restyle(arena == 1 ? gate1 : gate2, t); else CloseHall(arena, t); }));
        }

        internal void CloseHall(int arena, RealmTime time = default(RealmTime))
        {
            if (Layout == null) return;
            if (arena == 1 ? Hall1Closed : Hall2Closed) return;
            Restyle(arena == 1 ? gate1 : gate2, time);
            int mx = arena == 1 ? Layout.Mouth1X : Layout.Mouth2X;
            int my = arena == 1 ? Layout.Mouth1Y : Layout.Mouth2Y;
            int gate = arena == 1 ? Layout.Gate1Y : Layout.Gate2Y;
            int back = arena == 1 ? ThirdDimensionMapGenerator.PortalBack1 : ThirdDimensionMapGenerator.PortalBack2;
            string tall = arena == 1 ? "3D Purple Tall" : "3D Red Tall";
            for (int y = my; y < gate; y++)
                for (int x = mx - 2; x <= mx + 2; x++)
                    SetTile(x, y, ThirdDimensionMapGenerator.Void, null);
            if (arena == 1)
            {
                ushort hall = Manager.GameData.IdToTileType[ThirdDimensionMapGenerator.HallGround];
                for (int y = gate; y <= gate + 2; y++)
                    for (int x = mx - 1; x <= mx + 1; x++)
                        SetTile(x, y, Map[x, y].TileId == hall ? ThirdDimensionMapGenerator.HallAlt : ThirdDimensionMapGenerator.HallGround, null);
            }
            for (int x = mx - 2; x <= mx + 2; x++) SetTile(x, gate, null, tall);
            Entity late = Place(PortalLate, mx + 0.5f, gate + back + 0.5f);
            late?.SetPresentationStyle(arena == 1 ? "1st" : "2nd", time);
            if (arena == 1) { Hall1Closed = true; late1 = late; } else { Hall2Closed = true; late2 = late; }
        }

        internal void OpenHall(int arena, RealmTime time = default(RealmTime))
        {
            if (Layout == null) return;
            if (!(arena == 1 ? Hall1Closed : Hall2Closed)) return;
            int mx = arena == 1 ? Layout.Mouth1X : Layout.Mouth2X;
            int my = arena == 1 ? Layout.Mouth1Y : Layout.Mouth2Y;
            int gate = arena == 1 ? Layout.Gate1Y : Layout.Gate2Y;
            for (int y = my; y <= gate + 2; y++)
                for (int x = mx - 2; x <= mx + 2; x++)
                {
                    string g = x == mx - 2 ? ThirdDimensionMapGenerator.HallL : x == mx + 2 ? ThirdDimensionMapGenerator.HallR
                        : y == gate - 1 || y == gate + 1 ? ThirdDimensionMapGenerator.HallAlt : ThirdDimensionMapGenerator.HallGround;
                    SetTile(x, y, g, y <= gate ? "" : null);
                }
            Entity late = arena == 1 ? late1 : late2;
            if (late != null && late.Owner == this) ShrinkAway(late);
            if (arena == 1) { Hall1Closed = false; Hall1Warned = false; } else { Hall2Closed = false; Hall2Warned = false; }
            Restyle(arena == 1 ? gate1 : gate2, time);
        }

        private void ShrinkAway(Entity late)
        {
            for (int k = 1; k <= 11; k++)
            {
                int size = Math.Max(0, 100 - 11 * (k - 1)), step = k;
                Timers.Add(new WorldTimer(200 * k, (w, t) =>
                {
                    if (late.Owner != this) return;
                    late.Size = step == 11 ? 0 : size;
                    late.UpdateCount++;
                    if (step == 11) LeaveWorld(late);
                }));
            }
        }

        private static void Restyle(Entity gate, RealmTime time)
        {
            if (gate == null) return;
            gate.SetPresentationStyle("", time);
            gate.SetPresentationStyle(GateIdle, time);
        }

        internal string GateStyle(int arena)
        {
            return (arena == 1 ? gate1 : gate2)?.PresentationStyle ?? "";
        }

        internal void Boss1Dead()
        {
            if (Boss1Down || Layout == null) return;
            Boss1Down = true;
            OpenHall(1);
            Entity on = Place(PortalOn, Layout.Boss1X + 0.5f, Layout.Boss1Y + 0.5f);
            if (on != null)
            {
                on.SetPresentationStyle("Intro", Manager.Logic.globalTime);
                Timers.Add(new WorldTimer(PortalOnLoopMs, (w, t) => { if (on.Owner == this) on.SetPresentationStyle("Loop", t); }));
            }
            Timers.Add(new WorldTimer(400, (w, t) => Place(Goddess, Layout.Boss2X + 0.5f, Layout.Boss2Y + 0.5f)));
        }

        internal void Boss2Dead()
        {
            if (Boss2Down || Layout == null) return;
            Boss2Down = true;
            OpenHall(2);
            EtherOff();
        }

        private List<int[]> floor2;
        private readonly Dictionary<long, ushort> before = new Dictionary<long, ushort>();

        private static long Key(int x, int y) { return ((long)x << 32) | (uint)y; }

        internal List<int[]> Floor2()
        {
            if (floor2 != null || Layout == null) return floor2;
            floor2 = new List<int[]>();
            ushort voidType = Manager.GameData.IdToTileType[ThirdDimensionMapGenerator.Void];
            var b = Layout.Arena2Box;
            for (int y = b[1] + 1; y < b[3]; y++)
                for (int x = b[0] + 1; x < b[2]; x++)
                {
                    var t = Map[x, y];
                    if (t.TileId != voidType && t.TileId != 0xff && t.TileId != 0 && t.ObjType == 0) floor2.Add(new[] { x, y });
                }
            return floor2;
        }

        internal double LaserRow(double x, double wanted)
        {
            var floor = Floor2();
            if (floor == null) return wanted;
            int col = (int)x, row = (int)wanted;
            var rows = floor.FindAll(c => c[0] == col).ConvertAll(c => c[1]);
            if (rows.Count == 0 || rows.Contains(row)) return wanted;
            int best = rows[0];
            foreach (int r in rows)
                if (Math.Abs(r - row) < Math.Abs(best - row)) best = r;
            return best + 0.5;
        }

        internal void Ether(Func<int, int, bool> on)
        {
            var floor = Floor2();
            if (floor == null) return;
            ushort ether = Manager.GameData.IdToTileType["3D Ether"];
            foreach (int[] c in floor)
            {
                if (!on(c[0], c[1])) continue;
                long k = Key(c[0], c[1]);
                if (!before.ContainsKey(k)) before[k] = Map[c[0], c[1]].TileId;
                if (Map[c[0], c[1]].TileId == ether) continue;
                var tile = Map[c[0], c[1]].Clone();
                tile.TileId = ether;
                Map[c[0], c[1]] = tile;
            }
        }

        internal void EtherOff()
        {
            foreach (var kv in before)
            {
                int x = (int)(kv.Key >> 32), y = (int)(uint)kv.Key;
                if (Map[x, y].TileId == kv.Value) continue;
                var tile = Map[x, y].Clone();
                tile.TileId = kv.Value;
                Map[x, y] = tile;
            }
            before.Clear();
        }

        private void SetTile(int x, int y, string ground, string obj)
        {
            var next = Map[x, y].Clone();
            if (ground != null) next.TileId = Manager.GameData.IdToTileType[ground];
            if (obj != null)
            {
                ushort type = 0;
                if (obj.Length > 0) type = Manager.GameData.IdToObjectType[obj];
                if (type != next.ObjType)
                {
                    next.ObjType = type;
                    if (type != 0) next.ObjId = GetNextEntityId();
                    next.ObjectDesc = type != 0 ? Manager.GameData.ObjectDescs[type] : null;
                }
            }
            Map[x, y] = next;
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

        internal string Describe()
        {
            var s = Layout;
            if (s == null) return "no layout";
            return string.Format(CultureInfo.InvariantCulture,
                "seed {0}: {1} blue rooms, {2} red; spawn {3},{4}; Cronus {5},{6}; Shadow Cube {7},{8}; Goddess {9},{10}; ways {11} / {12}; halls closed {13}/{14}; bosses down {15}/{16}",
                mapSeed, s.BlueRooms, s.RedRooms, s.SpawnX, s.SpawnY, s.CronusX, s.CronusY, s.Boss1X, s.Boss1Y, s.Boss2X, s.Boss2Y,
                string.Join(">", s.WayBlue), string.Join(">", s.WayRed), Hall1Closed, Hall2Closed, Boss1Down, Boss2Down);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
