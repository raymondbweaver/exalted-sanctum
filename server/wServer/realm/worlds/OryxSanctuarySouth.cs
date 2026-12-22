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
        public const string SouthMap = "wServer.realm.worlds.sanctuary_south.jm";
        private const string LeucoryxName = "Archbishop Leucoryx";
        private const int CorridorLeft = 414, CorridorRight = 422;
        public static readonly int[] SouthGateRows = { 537, 488, 423 };
        private const int ArenaGateTop = 376, ArenaGateBottom = 379;
        private const string ArenaWall = "Wall Leucoryx column tall skull A";
        private const int HallDoorRow = 275, HallBottom = 281;
        private const int CathedralExitRow = 341, CathedralExitLeft = 417, CathedralExitRight = 419;

        private static readonly Tuple<int, string, float, float>[] SouthEnemies =
        {
            R(1, "Oryx Deacon", 427, 553), R(1, "Oryx Deacon", 409, 546), R(1, "Oryx Deacon", 418, 559), R(1, "Oryx Cleric", 406, 551),
            R(1, "Oryx Cleric", 424, 551), R(1, "Oryx Cardinal", 417, 543),

            R(2, "Oryx Cleric", 419, 513), R(2, "Oryx Deacon", 412, 505), R(2, "Oryx Deacon", 425, 504), R(2, "Oryx Aristocrat", 420, 504),
            R(2, "Oryx Major", 402, 499), R(2, "Oryx Ambassador", 430, 499), R(2, "Oryx Cardinal", 411, 498), R(2, "Oryx Cardinal", 425, 497),
            R(2, "Oryx Deacon", 416, 497), R(2, "Oryx Cleric", 409, 495), R(2, "Oryx Cleric", 431, 495), R(2, "Oryx Deacon", 425, 494),

            R(3, "Oryx Deacon", 413, 462), R(3, "Oryx Sergeant", 411, 462), R(3, "Oryx Deacon", 427, 460), R(3, "Oryx Deacon", 425, 460),
            R(3, "Oryx Sergeant", 430, 460), R(3, "Oryx Deacon", 407, 459), R(3, "Oryx Judge", 410, 455), R(3, "Oryx Patrician", 430, 451),
            R(3, "Oryx Cleric", 406, 448), R(3, "Oryx Cleric", 430, 447), R(3, "Oryx Patrician", 428, 444), R(3, "Oryx Judge", 407, 443),
            R(3, "Oryx Cleric", 414, 436), R(3, "Oryx Cleric", 423, 435), R(3, "Oryx Deacon", 419, 433), R(3, "Oryx Cardinal", 416, 431),
        };

        private const string SouthEntry = "A sinful aura in my church? Surely this is what I have been tasked to purify!";
        private static readonly string[] SouthLines =
        {
            "I had hoped the tortured souls would stop easily in the narthex, but I believe the confessional chamber will set them right.",
            "Lord Oryx, hear my prayer! As they work through the nave, lead these mistaken sinners to your light!",
            "I regret that they are marching toward this cathedral. But if this is your will, Oryx, I must trust your guidance..."
        };

        private Enemy leucoryx;
        private bool arenaTimed;
        private readonly List<Tuple<int, int>>[] southGates = { new List<Tuple<int, int>>(), new List<Tuple<int, int>>(), new List<Tuple<int, int>>() };

        public string Wing { get; private set; }
        private bool South { get { return Wing == "south"; } }

        public static string NextWing;

        private static string PickWing(string wing)
        {
            wing = wing ?? NextWing;
            if (IsWing(wing)) return wing;
            return new[] { "west", "south", "north", "east" }[wServer.logic.Behavior.Random.Next(4)];
        }

        public static bool IsWing(string wing)
        {
            return wing == "west" || wing == "south" || wing == "north" || wing == "east";
        }

        private void InitSouth()
        {
            var types = Manager.GameData.IdToObjectType;
            leucoryx = Enemies.Values.FirstOrDefault(e => e.ObjectType == types[LeucoryxName]);
            ushort dc = types["Arena DC"];
            for (int r = 0; r < 3; r++)
            {
                int door = SouthGateRows[r];
                if (r == 0 && Map[416, door].ObjType == 0)
                {
                    PutObject(416, door, types["Oryx Door 0"]);
                    PutObject(420, door, types["Oryx Door 180"]);
                }
                foreach (int x in new[] { 415, 417, 418, 419, 421 }) Gate(r, x, door, dc);
                for (int y = door - 8; y < door; y++)
                    for (int x = CorridorLeft; x <= CorridorRight; x++) Gate(r, x, y, dc);
            }
            foreach (int x in new[] { 415, 417, 418, 419, 421 }) HallGate(x, HallDoorRow, dc);
            for (int y = HallDoorRow + 1; y <= HallBottom; y++)
                for (int x = CorridorLeft; x <= CorridorRight; x++) HallGate(x, y, dc);
            foreach (var e in SouthEnemies)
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
                chest.Move(418.5f, 586.5f);
                EnterWorld(chest);
            }
        }

        private void Gate(int room, int x, int y, ushort type)
        {
            if (Map[x, y].TileId == 0xff || Map[x, y].ObjType != 0) return;
            PutObject(x, y, type);
            southGates[room].Add(Tuple.Create(x, y));
        }

        private void HallGate(int x, int y, ushort type)
        {
            if (Map[x, y].TileId == 0xff || Map[x, y].ObjType != 0) return;
            PutObject(x, y, type);
            gate.Add(Tuple.Create(x, y, type));
        }

        private void SouthTick()
        {
            if (!entrySaid)
            {
                entrySaid = true;
                LeucoryxSays(SouthEntry, false);
            }
            for (int r = 0; r < 3; r++)
            {
                if (roomCleared[r] || roomEnemies[r].Any(id => Enemies.ContainsKey(id))) continue;
                if (r > 0 && !roomCleared[r - 1]) continue;
                roomCleared[r] = true;
                foreach (var c in southGates[r]) Clear(c.Item1, c.Item2);
                for (int x = CorridorLeft; x <= CorridorRight; x++)
                {
                    ObjectDesc desc;
                    var t = Map[x, SouthGateRows[r]];
                    if (t.ObjType != 0 && Manager.GameData.ObjectDescs.TryGetValue(t.ObjType, out desc) && desc.ObjectId.StartsWith("Oryx Door"))
                        Clear(x, SouthGateRows[r]);
                }
                LeucoryxSays(SouthLines[r], false);
                if (r == 2) WakeLeucoryx();
            }
            if (!arenaTimed && leucoryx != null && Enemies.ContainsKey(leucoryx.Id) && leucoryx.CurrentState != null &&
                !new[] { "Asleep", "Waking", "Ready" }.Contains(leucoryx.CurrentState.Name))
            {
                arenaTimed = true;
                SealLater(CloseSouthArena);
            }
        }

        private void CloseSouthArena()
        {
            ushort dc = Manager.GameData.IdToObjectType["Arena DC"], wall = Manager.GameData.IdToObjectType[ArenaWall];
            for (int y = ArenaGateTop; y <= ArenaGateBottom; y++)
                for (int x = CorridorLeft; x <= CorridorRight; x++)
                    if (Map[x, y].ObjType == 0 && !Players.Values.Any(p => (int)p.X == x && (int)p.Y == y)) PutObject(x, y, dc);
            for (int x = CorridorLeft; x <= CorridorRight; x++)
                if (Map[x, ArenaGateTop - 1].ObjType == 0 && !Players.Values.Any(p => (int)p.X == x && (int)p.Y == ArenaGateTop - 1)) PutObject(x, ArenaGateTop - 1, wall);
        }

        private void LeucoryxDied()
        {
            gateOpen = true;
            ObjectDesc desc;
            for (int x = CorridorLeft; x <= CorridorRight; x++)
            {
                var d = Map[x, HallDoorRow];
                if (d.ObjType != 0 && Manager.GameData.ObjectDescs.TryGetValue(d.ObjType, out desc) && desc.ObjectId.StartsWith("Oryx Door"))
                    gate.Add(Tuple.Create(x, HallDoorRow, d.ObjType));
            }
            foreach (var c in gate) Clear(c.Item1, c.Item2);
            for (int x = CathedralExitLeft; x <= CathedralExitRight; x++)
                if (Map[x, CathedralExitRow].ObjType != 0) Clear(x, CathedralExitRow);
            for (int y = ArenaGateTop; y <= ArenaGateBottom; y++)
                for (int x = CorridorLeft; x <= CorridorRight; x++)
                    if (Map[x, y].ObjType == Manager.GameData.IdToObjectType["Arena DC"]) Clear(x, y);
            for (int x = CorridorLeft; x <= CorridorRight; x++)
                if (Map[x, ArenaGateTop - 1].ObjType == Manager.GameData.IdToObjectType[ArenaWall]) Clear(x, ArenaGateTop - 1);
            Timers.Add(new WorldTimer(3300, (w, t) => { if (w.Players != null) LeucoryxSays("Only the sword can save you now...", false); }));
        }

        private void WakeLeucoryx()
        {
            if (leucoryx == null || !Enemies.ContainsKey(leucoryx.Id)) return;
            var waking = wServer.logic.behaviors.CallOrbs.Find(Manager.Behaviors.Definitions[leucoryx.ObjectType].Item1, "Waking");
            if (waking == null || leucoryx.CurrentState == null || leucoryx.CurrentState.Name != "Asleep") return;
            Timers.Add(new WorldTimer(1100, (w, t) =>
            {
                if (w.Players == null || !Enemies.ContainsKey(leucoryx.Id) || leucoryx.CurrentState.Name != "Asleep") return;
                leucoryx.ExitState(t);
                leucoryx.SwitchTo(waking);
            }));
        }

        private void ChaosWindows()
        {
            var swaps = new List<Tuple<int, int, ushort>>();
            using (var s = typeof(OryxSanctuary).Assembly.GetManifestResourceStream("wServer.realm.worlds.sanctuary_south_chaos.txt"))
            {
                if (s == null) return;
                using (var r = new System.IO.StreamReader(s))
                {
                    string line;
                    while ((line = r.ReadLine()) != null)
                    {
                        if (line.StartsWith("#") || line.Trim().Length == 0) continue;
                        var parts = line.Split(new[] { ' ' }, 3);
                        ushort type;
                        if (parts.Length == 3 && Manager.GameData.IdToObjectType.TryGetValue(parts[2].Trim(), out type))
                            swaps.Add(Tuple.Create(int.Parse(parts[0]), int.Parse(parts[1]), type));
                    }
                }
            }
            foreach (var c in swaps) Clear(c.Item1, c.Item2);
            Timers.Add(new WorldTimer(400, (w, t) => { if (w.Players != null) foreach (var c in swaps) PutObject(c.Item1, c.Item2, c.Item3); }));
        }

        private void Clear(int x, int y)
        {
            var open = Map[x, y].Clone();
            open.ObjType = 0;
            Map[x, y] = open;
        }

        private void LeucoryxSays(string line, bool fromHim)
        {
            BroadcastPacket(new TextPacket
            {
                Name = "#" + LeucoryxName,
                ObjectId = fromHim && leucoryx != null ? leucoryx.Id : -1,
                Stars = -1,
                BubbleTime = 0,
                Recipient = "",
                Text = line,
                CleanText = ""
            }, null);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
