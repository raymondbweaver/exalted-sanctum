using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.logic.behaviors;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class SecludedThicket : World, IXolotlRoom
    {
        public const string MAP = "wServer.realm.worlds.secludedthicket.jm";

        internal const float TezX = 64.5f, TezY = 96.5f, DoradoX = 64.5f, DoradoY = 69.5f, XolotlX = 64.5f, XolotlY = 36.5f;

        internal const int DoorLeft = 62, DoorRight = 66, SouthDoorRow = 79, SouthDoorBottom = 86, NorthDoorRow = 59, CorridorTop = 52,
            TezDoorRow = 86;
        internal const int TempleLeft = 50, TempleRight = 79, TempleTop = 59, TempleBottom = 79;

        internal static readonly KeyValuePair<string, Position>[] MaskShooters =
        {
            Spot("ST D1", 54.5f, 60.5f), Spot("ST D2", 59.5f, 60.5f), Spot("ST D3", 69.5f, 60.5f), Spot("ST D4", 74.5f, 60.5f),
            Spot("ST D5", 78.5f, 64.5f), Spot("ST D6", 78.5f, 74.5f), Spot("ST D7", 50.5f, 64.5f), Spot("ST D8", 50.5f, 74.5f),
            Spot("ST D9", 54.5f, 78.5f), Spot("ST D10", 59.5f, 78.5f), Spot("ST D11", 69.5f, 78.5f), Spot("ST D12", 74.5f, 78.5f),
            Spot("ST I1", 64.5f, 60.5f), Spot("ST I2", 50.5f, 69.5f), Spot("ST I3", 78.5f, 69.5f), Spot("ST I4", 64.5f, 78.5f),
            Spot("ST B1", 50.5f, 60.5f), Spot("ST B2", 78.5f, 60.5f), Spot("ST B3", 50.5f, 78.5f), Spot("ST B4", 78.5f, 78.5f)
        };

        private static KeyValuePair<string, Position> Spot(string name, float x, float y)
        {
            return new KeyValuePair<string, Position>(name, new Position { X = x, Y = y });
        }

        private readonly string startAt;

        public SecludedThicket() : this("") { }

        public SecludedThicket(string startAt)
        {
            this.startAt = startAt ?? "";
            Name = "Secluded Thicket";
            Background = 0;
            AllowTeleport = false;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal bool TezDead { get; private set; }
        internal bool DoradoDead { get; private set; }
        internal bool XolotlDead { get; private set; }
        internal bool SouthDoorShut { get; private set; }
        internal bool NorthDoorOpen { get; private set; }
        internal bool CorridorShut { get; private set; }

        public Position XolotlCentre
        {
            get { return new Position { X = XolotlX, Y = XolotlY }; }
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            XolotlRoom.Add(this, "Tezcacoatl the Great Basilisk", TezX, TezY);
            XolotlRoom.Add(this, "El Dorado", DoradoX, DoradoY);
            XolotlRoom.Add(this, "Xolotl the Lightning God", XolotlX, XolotlY);
            XolotlRoom.Add(this, "Storm Generator", XolotlX, XolotlY);
            XolotlRoom.Add(this, "Dialogue Controller", XolotlX, XolotlY);
            foreach (var s in MaskShooters) XolotlRoom.Add(this, s.Key, s.Value.X, s.Value.Y);
            if (startAt == "dorado" || startAt == "xolotl") Remove("Tezcacoatl the Great Basilisk", TezDied);
            if (startAt == "xolotl") Remove("El Dorado", () => DoradoDied(null));
        }

        private void Remove(string name, System.Action died)
        {
            foreach (var e in Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name).ToList()) LeaveWorld(e);
            died();
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new SecludedThicket());
        }

        internal bool TezDoorOpen { get; private set; }

        internal void TezDied()
        {
            TezDead = true;
            Timers.Add(new WorldTimer(200, (w, t) => OpenTezDoor()));
        }

        internal void OpenTezDoor()
        {
            if (TezDoorOpen) return;
            TezDoorOpen = true;
            ushort bricks = Manager.GameData.IdToObjectType["Jungle Temple Bricks"];
            for (int x = DoorLeft; x <= DoorRight; x++)
                if (Map[x, TezDoorRow].ObjType == bricks) Clear(x, TezDoorRow);
        }

        internal void DoradoWoke()
        {
            Timers.Add(new WorldTimer(12250, (w, t) => ShutSouthDoor()));
        }

        internal void ShutSouthDoor()
        {
            if (SouthDoorShut) return;
            SouthDoorShut = true;
            var types = Manager.GameData.IdToObjectType;
            for (int x = DoorLeft; x <= DoorRight; x++)
                for (int y = SouthDoorRow; y <= SouthDoorBottom; y++)
                    Raise(x, y, y == SouthDoorRow ? types["El Dorado Temple Bricks"] : types["Jungle Temple Bricks"]);
        }

        internal void DoradoDied(Entity dorado)
        {
            if (DoradoDead) return;
            DoradoDead = true;
            foreach (var e in new List<Entity>(Enemies.Values))
                if (e != dorado && e.ObjectDesc != null && DoradoHelpers.Contains(e.ObjectDesc.ObjectId)) LeaveWorld(e);
            foreach (var p in XolotlRoom.TotemSpots(XolotlCentre)) XolotlRoom.Add(this, "Lightning Totem", p.X, p.Y);
            Timers.Add(new WorldTimer(200, (w, t) => OpenNorthDoor()));
        }

        private static readonly HashSet<string> DoradoHelpers = new HashSet<string>
        {
            "Bird Tribesman", "Insect Tribesman", "Demon Tribesman", "El Dorado Spirit", "Jungle Flame", "Bird Mask", "Insect Mask", "Demon Mask",
            "ST D1", "ST D2", "ST D3", "ST D4", "ST D5", "ST D6", "ST D7", "ST D8", "ST D9", "ST D10", "ST D11", "ST D12",
            "ST I1", "ST I2", "ST I3", "ST I4", "ST B1", "ST B2", "ST B3", "ST B4"
        };

        internal void OpenNorthDoor()
        {
            if (NorthDoorOpen) return;
            NorthDoorOpen = true;
            ushort bricks = Manager.GameData.IdToObjectType["El Dorado Temple Bricks"];
            for (int x = DoorLeft; x <= DoorRight; x++)
                if (Map[x, NorthDoorRow].ObjType == bricks) Clear(x, NorthDoorRow);
        }

        public void XolotlChant()
        {
            if (CorridorShut) return;
            CorridorShut = true;
            ushort bricks = Manager.GameData.IdToObjectType["Jungle Temple Bricks"];
            for (int x = DoorLeft; x <= DoorRight; x++)
                for (int y = CorridorTop; y <= NorthDoorRow; y++)
                    Raise(x, y, bricks);
        }

        public void XolotlDied(Entity xolotl)
        {
            if (XolotlDead) return;
            XolotlDead = true;
            XolotlRoom.ClearHelpers(this, xolotl);
        }

        private void Raise(int x, int y, ushort type)
        {
            if (Players.Values.Any(p => (int)p.X == x && (int)p.Y == y)) return;
            var next = Map[x, y].Clone();
            next.ObjType = type;
            next.ObjId = GetNextEntityId();
            next.ObjectDesc = Manager.GameData.ObjectDescs[type];
            Map[x, y] = next;
        }

        private void Clear(int x, int y)
        {
            var open = Map[x, y].Clone();
            open.ObjType = 0;
            Map[x, y] = open;
        }

        private static System.Random Rng => wServer.logic.Behavior.Random;
        private readonly List<string> tribesLeft = new List<string> { "Bird", "Insect", "Demon" };
        internal string ActiveMasks { get; private set; }

        internal string NextTribe()
        {
            if (tribesLeft.Count == 0) return null;
            int i = Rng.Next(tribesLeft.Count);
            string t = tribesLeft[i];
            tribesLeft.RemoveAt(i);
            return t;
        }

        private IEnumerable<Entity> Shooters(string tribe)
        {
            string prefix = "ST " + tribe.Substring(0, 1);
            return Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith(prefix) &&
                MaskShooters.Any(s => s.Key == e.ObjectDesc.ObjectId)).ToList();
        }

        internal void TribesmanSpawned()
        {
            if (ActiveMasks == null || ActiveMasks == "Demon") return;
            string set = ActiveMasks;
            ActiveMasks = null;
            foreach (var e in Shooters(set)) LeaveWorld(e);
            Timers.Add(new WorldTimer(400, (w, t) => RemoveMasks(set)));
        }

        internal void TribesmanDied(string tribe)
        {
            ActiveMasks = tribe;
            foreach (var s in Shooters(tribe)) XolotlRoom.Add(this, tribe + " Mask", s.X, s.Y);
            if (tribe == "Demon") return;
            Timers.Add(new WorldTimer(800, (w, t) =>
            {
                if (ActiveMasks != tribe) return;
                foreach (var s in Shooters(tribe)) ThicketStates.Force(s, "fire", new RealmTime());
            }));
        }

        private void RemoveMasks(string tribe)
        {
            foreach (var e in Enemies.Values.Cast<Entity>().Concat(StaticObjects.Values.Cast<Entity>())
                .Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == tribe + " Mask").ToList())
                LeaveWorld(e);
        }

        internal void DemonGrid(int[] safe)
        {
            if (ActiveMasks != "Demon") return;
            foreach (var s in Shooters("Demon"))
            {
                bool inside = safe != null && s.X >= safe[0] && s.X <= safe[2] + 1 && s.Y >= safe[1] && s.Y <= safe[3] + 1;
                ThicketStates.Force(s, inside ? "fire" : "idle", new RealmTime());
            }
        }

        internal void MarkFloor(int x0, int y0, int x1, int y1, bool red)
        {
            var data = Manager.GameData;
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height) continue;
                    var key = new IntPoint(x, y);
                    var t = Map[x, y];
                    ushort to;
                    if (red)
                    {
                        string from, redName;
                        if (gold.ContainsKey(key) || !data.TileTypeToId.TryGetValue(t.TileId, out from) || !RedOf.TryGetValue(from, out redName)
                            || !data.IdToTileType.TryGetValue(redName, out to)) continue;
                        gold[key] = t.TileId;
                    }
                    else
                    {
                        if (!gold.TryGetValue(key, out to)) continue;
                        gold.Remove(key);
                    }
                    var next = t.Clone();
                    next.TileId = to;
                    Map[x, y] = next;
                }
        }

        private readonly Dictionary<IntPoint, ushort> gold = new Dictionary<IntPoint, ushort>(new IntPointComparer());

        private static readonly Dictionary<string, string> RedOf = new Dictionary<string, string>
        {
            { "Jungle Temple Floor Gold 1", "Jungle Temple Floor Red 1" }, { "Jungle Temple Floor Gold 2", "Jungle Temple Floor Red 2" },
            { "Jungle Temple Floor Gold 3", "Jungle Temple Floor Red 3" }, { "Jungle Temple Floor Gold Blue", "Jungle Temple Floor Red Blue" },
            { "Jungle Temple Floor Gold Green", "Jungle Temple Floor Red Green" }, { "Jungle Temple Floor BL", "Jungle Temple Floor Red Red" },
            { "Jungle Temple Floor TL", "Jungle Temple Floor Red Red" }
        };
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
