using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public partial class OryxSanctuary
    {
        public const string EastMap = "wServer.realm.worlds.sanctuary_east.jm";
        public const float EastRoomX = 78.5f, EastRoomY = 402.5f;
        public const float GemsbokX = 176.5f, GemsbokY = 402.5f;
        private const string GemsbokName = "Treasurer Gemsbok";
        public const int EastGateRow = 340;
        private const int EastGateLast = 353, EastGateLeft = 232, EastGateRight = 240;
        private const int VaultTop = 398, VaultBottom = 406;
        private const int EastSealX = 191, EastSealRight = 196;
        private const int EastExitX = 161;
        private const int EastHallX = 97, EastHallRight = 109;

        private static readonly Tuple<int, string, float, float>[] EastEnemies =
        {
            R(1, "Oryx Aristocrat", 344, 334), R(1, "Oryx Noble", 339, 339), R(1, "Oryx Noble", 337, 332), R(1, "Oryx Noble", 337, 327),
            R(1, "Oryx Patrician", 328, 332), R(1, "Oryx Aristocrat", 329, 333),

            R(2, "Oryx Aristocrat", 301, 335), R(2, "Oryx Aristocrat", 298, 326), R(2, "Oryx Patrician", 292, 330), R(2, "Oryx Sergeant", 275, 329),
            R(2, "Oryx Aristocrat", 271, 334), R(2, "Oryx Patrician", 255, 329), R(2, "Oryx Noble", 248, 329), R(2, "Oryx Aristocrat", 245, 331),
            R(2, "Oryx Noble", 242, 332), R(2, "Oryx Patrician", 239, 335), R(2, "Oryx Minister", 231, 334), R(2, "Oryx Major", 241, 325),

            R(3, "Oryx Aristocrat", 250, 375), R(3, "Oryx Patrician", 250, 371), R(3, "Oryx Noble", 255, 374), R(3, "Oryx Noble", 254, 374),
            R(3, "Oryx Cardinal", 264, 375), R(3, "Oryx Deacon", 271, 369), R(3, "Oryx Noble", 267, 378), R(3, "Oryx Noble", 270, 381),
            R(3, "Oryx Officer", 266, 388), R(3, "Oryx Patrician", 267, 393), R(3, "Oryx Noble", 266, 392), R(3, "Oryx Aristocrat", 265, 389),
            R(3, "Oryx Ambassador", 270, 392), R(3, "Oryx Noble", 263, 394), R(3, "Oryx Cleric", 267, 398), R(3, "Oryx Patrician", 267, 397),
        };

        private const string EastEntry = "I always knew some unclean wretches would wander from that filthy cellar someday...";
        private static readonly string[] EastLines =
        {
            "Ah, so these are the serfs Oryx prattles on about.",
            "Through the tax offices, are they? How I loathe their dirty presence near my vault...",
            "How utterly indignified of them to harass my cabinet like this! Their place will be made clear soon enough, I suppose."
        };

        private Enemy gemsbok;
        private bool eastSealed, eastTimed;
        private readonly List<Tuple<int, int, ushort>> eastGate = new List<Tuple<int, int, ushort>>();

        private bool East { get { return Wing == "east"; } }

        public bool GemsbokSealed { get { return eastSealed; } }

        private void InitEast()
        {
            roomX = EastRoomX;
            roomY = EastRoomY;
            var types = Manager.GameData.IdToObjectType;
            gemsbok = Enemies.Values.FirstOrDefault(e => e.ObjectType == types[GemsbokName]);
            ushort dc = types["Arena DC"];
            for (int y = EastGateRow; y <= EastGateLast; y++)
                for (int x = EastGateLeft; x <= EastGateRight; x++)
                    if (Open(x, y))
                    {
                        eastGate.Add(Tuple.Create(x, y, Map[x, y].ObjType));
                        PutObject(x, y, dc);
                    }
            for (int y = VaultTop; y <= VaultBottom; y++)
            {
                ObjectDesc desc;
                var t = Map[EastHallX, y];
                if (t.ObjType != 0 && Manager.GameData.ObjectDescs.TryGetValue(t.ObjType, out desc) && desc.ObjectId.StartsWith("Oryx Door"))
                {
                    gate.Add(Tuple.Create(EastHallX, y, t.ObjType));
                    Clear(EastHallX, y);
                }
                else if (t.TileId != 0xff && t.ObjType == 0) gate.Add(Tuple.Create(EastHallX, y, dc));
                for (int x = EastHallX + 1; x <= EastHallRight; x++)
                    if (Map[x, y].TileId != 0xff && Map[x, y].ObjType == 0) gate.Add(Tuple.Create(x, y, dc));
            }
            foreach (var e in EastEnemies)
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
                chest.Move(364.5f, 342.5f);
                EnterWorld(chest);
            }
        }

        private void EastTick()
        {
            if (!entrySaid)
            {
                entrySaid = true;
                GemsbokSays(EastEntry);
            }
            for (int r = 0; r < 3; r++)
            {
                if (roomCleared[r] || roomEnemies[r].Any(id => Enemies.ContainsKey(id))) continue;
                if (r > 0 && !roomCleared[r - 1]) continue;
                roomCleared[r] = true;
                if (r == 1)
                {
                    foreach (var c in eastGate)
                        if (c.Item3 != 0) PutObject(c.Item1, c.Item2, c.Item3);
                        else Clear(c.Item1, c.Item2);
                    for (int x = EastGateLeft; x <= EastGateRight; x++)
                    {
                        ObjectDesc desc;
                        var t = Map[x, EastGateRow];
                        if (t.ObjType != 0 && Manager.GameData.ObjectDescs.TryGetValue(t.ObjType, out desc) && desc.ObjectId.StartsWith("Oryx Door"))
                            Clear(x, EastGateRow);
                    }
                }
                GemsbokSays(EastLines[r]);
                if (r == 2) Wake(gemsbok, "Asleep", "Ready", 1000);
            }
            if (gemsbok == null || gateOpen) return;
            if (!Enemies.ContainsKey(gemsbok.Id)) { GemsbokDied(); return; }
            string s = gemsbok.CurrentState != null ? gemsbok.CurrentState.Name : "";
            if (!eastTimed && s != "Asleep" && s != "Ready")
            {
                eastTimed = true;
                SealLater(SealEast);
            }
        }

        private void SealEast()
        {
            eastSealed = true;
            var types = Manager.GameData.IdToObjectType;
            for (int y = VaultTop; y <= VaultBottom; y++)
                for (int x = EastSealX; x <= EastSealRight; x++)
                    if (Open(x, y) && !Players.Values.Any(p => (int)p.X == x && (int)p.Y == y))
                        PutObject(x, y, x == EastSealX ? types["Gemsbok oryx wall 0"] : types["Arena DC"]);
        }

        private void GemsbokDied()
        {
            gateOpen = true;
            GemsbokSays("I... ALREADY... WON!");
            var types = Manager.GameData.IdToObjectType;
            ushort wall = types["Gemsbok oryx wall 0"], dc = types["Arena DC"];
            for (int y = VaultTop; y <= VaultBottom; y++)
            {
                for (int x = EastSealX; x <= EastSealRight; x++)
                    if (Map[x, y].ObjType == wall || Map[x, y].ObjType == dc) Clear(x, y);
                if (Map[EastExitX, y].ObjType == wall) Clear(EastExitX, y);
            }
        }

        private void GemsbokSays(string line)
        {
            BroadcastPacket(new TextPacket
            {
                Name = "#" + GemsbokName,
                ObjectId = gemsbok != null && Enemies.ContainsKey(gemsbok.Id) ? gemsbok.Id : -1,
                Stars = -1,
                BubbleTime = 0,
                Recipient = "",
                Text = line,
                CleanText = ""
            }, null);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
