using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class OryxSanctuary
    {
        private const string BeisaName = "Chief Beisa";
        public static readonly int[] GateColumns = { 154, 202, 244 };
        private const int GateTop = 253, GateBottom = 259;
        private const int BeisaSealLeft = 284, BeisaSealX = 287;

        private static readonly Tuple<int, string, float, float>[] WingEnemies =
        {
            R(1, "Oryx Officer", 127, 251), R(1, "Oryx Officer", 127, 261), R(1, "Oryx Sergeant", 138, 251), R(1, "Oryx Sergeant", 138, 261),
            R(1, "Oryx Major", 132, 249), R(1, "Oryx Major", 132, 263),

            R(2, "Oryx Officer", 176, 249), R(2, "Oryx Officer", 176, 263), R(2, "Oryx Sergeant", 189, 249), R(2, "Oryx Sergeant", 189, 263),
            R(2, "Oryx Major", 182, 245), R(2, "Oryx Major", 182, 267), R(2, "Oryx Major", 191, 256),
            R(2, "Oryx Minister", 173, 256), R(2, "Oryx Ambassador", 182, 252), R(2, "Oryx Deacon", 182, 260),
            R(2, "Oryx Cleric", 172, 243), R(2, "Oryx Aristocrat", 192, 269),

            R(3, "Oryx Minister", 217, 254), R(3, "Oryx Deacon", 234, 238), R(3, "Oryx Patrician", 222, 238), R(3, "Oryx Cardinal", 238, 262),
            R(3, "Oryx Officer", 219, 243), R(3, "Oryx Officer", 228, 236), R(3, "Oryx Officer", 237, 243), R(3, "Oryx Officer", 218, 262),
            R(3, "Oryx Officer", 236, 252),
            R(3, "Oryx Sergeant", 224, 245), R(3, "Oryx Sergeant", 232, 245), R(3, "Oryx Sergeant", 216, 249), R(3, "Oryx Sergeant", 240, 256),
            R(3, "Oryx Sergeant", 220, 266),
            R(3, "Oryx Major", 228, 241), R(3, "Oryx Major", 217, 258),
        };

        private static Tuple<int, string, float, float> R(int room, string kind, float x, float y)
        {
            return Tuple.Create(room, kind, x + 0.5f, y + 0.5f);
        }

        private static readonly string[] RoomLines =
        {
            "Your kind perceives power in yourself for getting through the cannon fodder Oryx calls his castle minions.",
            "My subordinates are trained better than that. They know what it means to learn and improve, exalting themselves.",
            "Grumbling in my domain does not suit me. Come forward, face your challenge head on!"
        };

        private readonly List<int>[] roomEnemies = { new List<int>(), new List<int>(), new List<int>() };
        private readonly bool[] roomCleared = new bool[3];
        private bool entrySaid, beisaSealed;

        public int RoomLeft(int room) { return roomEnemies[room - 1].Count(id => Enemies.ContainsKey(id)); }
        public bool RoomOpen(int room) { return roomCleared[room - 1]; }
        public IEnumerable<Enemy> RoomFoes(int room) { return roomEnemies[room - 1].Where(id => Enemies.ContainsKey(id)).Select(id => Enemies[id]); }

        private void InitWing()
        {
            if (South) { InitSouth(); return; }
            if (North) { InitNorth(); return; }
            if (East) { InitEast(); return; }
            var types = Manager.GameData.IdToObjectType;
            ushort gate;
            if (types.TryGetValue("O3 Wall Gate", out gate))
                foreach (int gx in GateColumns)
                    for (int y = GateTop; y <= GateBottom; y++)
                        if (Open(gx, y)) PutObject(gx, y, gate);
            foreach (var e in WingEnemies)
            {
                var enemy = Entity.Resolve(Manager, e.Item2) as Enemy;
                if (enemy == null) continue;
                var at = Free(e.Item3, e.Item4);
                enemy.Move(at.X, at.Y);
                EnterWorld(enemy);
                roomEnemies[e.Item1 - 1].Add(enemy.Id);
            }
            var chest = Entity.Resolve(Manager, "O3 Potion Chest");
            if (chest != null)
            {
                chest.Move(100.5f, 256.5f);
                EnterWorld(chest);
            }
        }

        private Position Free(float x, float y)
        {
            for (int r = 0; r <= 3; r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int tx = (int)x + dx, ty = (int)y + dy;
                        if (Map[tx, ty].TileId != 0xff && IsPassable(tx, ty)) return new Position { X = tx + 0.5f, Y = ty + 0.5f };
                    }
            return new Position { X = x, Y = y };
        }

        private void WingTick()
        {
            if (!benefactorCame) { benefactorCame = true; BenefactorLeaves(); }
            if (South) { SouthTick(); return; }
            if (North) { NorthTick(); return; }
            if (East) { EastTick(); return; }
            if (!entrySaid)
            {
                entrySaid = true;
                BeisaSays("Overachieving weaklings. You are far out of your depth.");
            }
            for (int r = 0; r < 3; r++)
            {
                if (roomCleared[r] || roomEnemies[r].Any(id => Enemies.ContainsKey(id))) continue;
                if (r > 0 && !roomCleared[r - 1]) continue;
                roomCleared[r] = true;
                OpenRoomGate(GateColumns[r]);
                BeisaSays(RoomLines[r]);
            }
        }

        private void SealBeisa()
        {
            beisaSealed = true;
            var types = Manager.GameData.IdToObjectType;
            for (int y = GateTop; y <= GateBottom; y++)
                for (int x = BeisaSealLeft; x <= BeisaSealX; x++)
                    if (Open(x, y) && !Players.Values.Any(p => (int)p.X == x && (int)p.Y == y))
                        PutObject(x, y, x == BeisaSealX ? types["O3B High Wall 1"] : types["Arena DC"]);
        }

        private bool Open(int x, int y)
        {
            ObjectDesc desc;
            var t = Map[x, y];
            return t.TileId != 0xff && (t.ObjType == 0 || Manager.GameData.ObjectDescs.TryGetValue(t.ObjType, out desc) && !desc.OccupySquare && !desc.FullOccupy);
        }

        public bool BeisaSealed { get { return beisaSealed; } }

        private void OpenRoomGate(int gx)
        {
            ushort gate;
            if (!Manager.GameData.IdToObjectType.TryGetValue("O3 Wall Gate", out gate)) return;
            for (int y = GateTop; y <= GateBottom; y++)
            {
                if (Map[gx, y].ObjType != gate) continue;
                var open = Map[gx, y].Clone();
                open.ObjType = 0;
                Map[gx, y] = open;
            }
        }

        public int ClearRoom(int room, Player by, RealmTime time)
        {
            var left = RoomFoes(room).ToList();
            foreach (var e in left) e.AdminKill(by, time);
            return left.Count;
        }

        private void BeisaSays(string line)
        {
            var desc = beisa != null ? beisa.ObjectDesc : null;
            BroadcastPacket(new TextPacket
            {
                Name = "#" + (desc != null ? desc.DisplayId ?? desc.ObjectId : BeisaName),
                ObjectId = beisa != null ? beisa.Id : -1,
                Stars = -1,
                BubbleTime = 0,
                Recipient = "",
                Text = line,
                CleanText = ""
            }, null);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
