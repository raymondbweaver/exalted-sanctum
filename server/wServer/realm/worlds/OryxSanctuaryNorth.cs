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
        public const string NorthMap = "wServer.realm.worlds.sanctuary_north.jm";
        public const float NorthRoomX = 232.5f, NorthRoomY = 398.5f;
        public const float DammahX = 232.5f, DammahY = 298.5f;
        private const string DammahName = "Chancellor Dammah";
        public static readonly int[] NorthGateRows = { 142, 185, 228 };
        private static readonly int[][] NorthGates =
        {
            new[] { 142, 143, 151, 298, 306 }, new[] { 185, 186, 193, 274, 282 }, new[] { 228, 229, 233, 228, 238 }
        };
        private const int EntryTop = 275, EntryBottom = 280, EntryVoidRow = 281, EntryLeft = 228, EntryRight = 236;
        private const int ExitRow = 315, HallTop = 367, NorthHallRow = 379;

        private static readonly Tuple<int, string, float, float>[] NorthEnemies =
        {
            R(1, "Oryx Ambassador", 282, 134), R(1, "Oryx Minister", 283, 135), R(1, "Oryx Minister", 298, 136), R(1, "Oryx Judge", 299, 135),
            R(1, "Oryx Ambassador", 310, 137), R(1, "Oryx Minister", 312, 138),

            R(2, "Oryx Minister", 308, 175), R(2, "Oryx Cardinal", 309, 174), R(2, "Oryx Judge", 311, 173), R(2, "Oryx Major", 307, 178),
            R(2, "Oryx Ambassador", 295, 182), R(2, "Oryx Officer", 294, 181), R(2, "Oryx Patrician", 284, 170), R(2, "Oryx Ambassador", 282, 169),
            R(2, "Oryx Aristocrat", 272, 175), R(2, "Oryx Minister", 269, 177), R(2, "Oryx Judge", 264, 174), R(2, "Oryx Deacon", 263, 176),

            R(3, "Oryx Judge", 278, 204), R(3, "Oryx Ambassador", 269, 210), R(3, "Oryx Noble", 272, 211), R(3, "Oryx Minister", 285, 216),
            R(3, "Oryx Minister", 268, 212), R(3, "Oryx Sergeant", 282, 218), R(3, "Oryx Ambassador", 283, 212), R(3, "Oryx Judge", 256, 218),
            R(3, "Oryx Judge", 255, 217), R(3, "Oryx Cleric", 247, 219), R(3, "Oryx Deacon", 255, 211), R(3, "Oryx Ambassador", 230, 218),
            R(3, "Oryx Judge", 230, 217), R(3, "Oryx Cardinal", 230, 212), R(3, "Oryx Aristocrat", 231, 212), R(3, "Oryx Minister", 226, 218),
        };

        private const string NorthEntry = "I see no reason for such common crooks to so much as step foot in my reception hall!";
        private static readonly string[] NorthLines =
        {
            "These minister offices are a place of law! The rebels of this administration have no place among it.",
            "To storm this government facility on your own volition and murder those who have done you no wrong... such self-righteous monsters...",
            "No more! A steep price is to be paid for this brazen insolence in the face of my own grandeur!"
        };

        private Enemy dammah;
        private bool entryTimed;
        private readonly List<Tuple<int, int>>[] northGates = { new List<Tuple<int, int>>(), new List<Tuple<int, int>>(), new List<Tuple<int, int>>() };
        private readonly List<Tuple<int, int, ushort>> entryRow = new List<Tuple<int, int, ushort>>();

        private bool North { get { return Wing == "north"; } }

        private void InitNorth()
        {
            var types = Manager.GameData.IdToObjectType;
            dammah = Enemies.Values.FirstOrDefault(e => e.ObjectType == types["O3C Boss"]);
            ushort dc = types["Arena DC"];
            for (int r = 0; r < 3; r++)
            {
                var g = NorthGates[r];
                for (int x = g[3]; x <= g[4]; x++) NorthGate(r, x, g[0], dc);
                for (int y = g[1]; y <= g[2]; y++)
                    for (int x = g[3]; x <= g[4]; x++) NorthGate(r, x, y, dc);
            }
            for (int x = EntryLeft; x <= EntryRight; x++)
            {
                var t = Map[x, NorthHallRow];
                ObjectDesc desc;
                if (t.ObjType != 0 && Manager.GameData.ObjectDescs.TryGetValue(t.ObjType, out desc) && desc.ObjectId.StartsWith("Oryx Door"))
                {
                    gate.Add(Tuple.Create(x, NorthHallRow, t.ObjType));
                    Clear(x, NorthHallRow);
                }
                else if (t.TileId != 0xff && t.ObjType == 0) gate.Add(Tuple.Create(x, NorthHallRow, dc));
            }
            for (int y = HallTop; y < NorthHallRow; y++)
                for (int x = EntryLeft; x <= EntryRight; x++)
                    if (Map[x, y].TileId != 0xff && Map[x, y].ObjType == 0) gate.Add(Tuple.Create(x, y, dc));
            foreach (var e in NorthEnemies)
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
                chest.Move(284.5f, 119.5f);
                EnterWorld(chest);
            }
        }

        private void NorthGate(int room, int x, int y, ushort type)
        {
            if (Map[x, y].TileId == 0xff || Map[x, y].ObjType != 0) return;
            PutObject(x, y, type);
            northGates[room].Add(Tuple.Create(x, y));
        }

        private void NorthTick()
        {
            if (!entrySaid)
            {
                entrySaid = true;
                DammahSays(NorthEntry);
            }
            for (int r = 0; r < 3; r++)
            {
                if (roomCleared[r] || roomEnemies[r].Any(id => Enemies.ContainsKey(id))) continue;
                if (r > 0 && !roomCleared[r - 1]) continue;
                roomCleared[r] = true;
                foreach (var c in northGates[r]) Clear(c.Item1, c.Item2);
                var g = NorthGates[r];
                for (int x = g[3]; x <= g[4]; x++)
                {
                    ObjectDesc desc;
                    var t = Map[x, g[0]];
                    if (t.ObjType != 0 && Manager.GameData.ObjectDescs.TryGetValue(t.ObjType, out desc) && desc.ObjectId.StartsWith("Oryx Door"))
                        Clear(x, g[0]);
                }
                DammahSays(NorthLines[r]);
                if (r == 2) Wake(dammah, "Asleep", "Ready", 3400);
            }
            if (!entryTimed && dammah != null && Enemies.ContainsKey(dammah.Id) && dammah.CurrentState != null &&
                dammah.CurrentState.Name != "Asleep" && dammah.CurrentState.Name != "Ready")
            {
                entryTimed = true;
                SealLater(CloseNorthEntry);
            }
        }

        private void CloseNorthEntry()
        {
            ushort dc = Manager.GameData.IdToObjectType["Arena DC"], space;
            for (int y = EntryTop; y <= EntryBottom; y++)
                for (int x = EntryLeft; x <= EntryRight; x++)
                    if (Map[x, y].ObjType == 0 && !Players.Values.Any(p => (int)p.X == x && (int)p.Y == y)) PutObject(x, y, dc);
            if (Manager.GameData.IdToTileType.TryGetValue("Space", out space))
                for (int x = EntryLeft; x <= EntryRight; x++)
                {
                    var t = Map[x, EntryVoidRow];
                    if (t.TileId == 0xff || t.ObjType != 0) continue;
                    entryRow.Add(Tuple.Create(x, EntryVoidRow, t.TileId));
                    var v = t.Clone();
                    v.TileId = space;
                    Map[x, EntryVoidRow] = v;
                    if (!Players.Values.Any(p => (int)p.X == x && (int)p.Y == EntryVoidRow))
                        PutObject(x, EntryVoidRow, Manager.GameData.IdToObjectType["O3C Wall Dammah Demonic Base"]);
                }
        }

        private void DammahDied()
        {
            gateOpen = true;
            DammahSays("YOUR NEXUS SHALL BURN FOR THIS INSOLENCE!");
            ushort dc = Manager.GameData.IdToObjectType["Arena DC"];
            for (int x = EntryLeft; x <= EntryRight; x++)
            {
                ObjectDesc desc;
                var t = Map[x, ExitRow];
                if (t.ObjType != 0 && Manager.GameData.ObjectDescs.TryGetValue(t.ObjType, out desc) && desc.ObjectId.StartsWith("O3C Wall")) Clear(x, ExitRow);
            }
            for (int y = EntryTop; y <= EntryBottom; y++)
                for (int x = EntryLeft; x <= EntryRight; x++)
                    if (Map[x, y].ObjType == dc) Clear(x, y);
            foreach (var c in entryRow)
            {
                var t = Map[c.Item1, c.Item2].Clone();
                t.TileId = c.Item3;
                t.ObjType = 0;
                Map[c.Item1, c.Item2] = t;
            }
            foreach (var e in Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("O3C Final Perimeter")).ToList())
                LeaveWorld(e);
        }

        private const int StragglerMs = 15000;

        private void SealLater(Action seal)
        {
            Timers.Add(new WorldTimer(StragglerMs, (w, t) => { if (w.Players != null && !gateOpen) seal(); }));
        }

        private void Wake(Enemy boss, string from, string to, int delayMs)
        {
            if (boss == null || !Enemies.ContainsKey(boss.Id)) return;
            var target = wServer.logic.behaviors.CallOrbs.Find(Manager.Behaviors.Definitions[boss.ObjectType].Item1, to);
            if (target == null) return;
            Timers.Add(new WorldTimer(delayMs, (w, t) =>
            {
                if (w.Players == null || !Enemies.ContainsKey(boss.Id) || boss.CurrentState == null || boss.CurrentState.Name != from) return;
                boss.ExitState(t);
                boss.SwitchTo(target);
            }));
        }

        private void DammahSays(string line)
        {
            BroadcastPacket(new TextPacket { Name = "#" + DammahName, ObjectId = -1, Stars = -1, BubbleTime = 0, Recipient = "", Text = line, CleanText = "" }, null);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
