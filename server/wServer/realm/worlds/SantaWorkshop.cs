using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class SantaWorkshop : World
    {
        public const string MAP = "wServer.realm.worlds.santaworkshop.jm";
        internal const string Elf = "SW Elf", Screen = "SW Screen Changer", Craig = "Strange Voice", Boss = "SW Gift Boss",
            ClockOne = "SW Clock", ClockTwo = "SW Clock 2", FakeWall = "SW Fake Wall", Exit = "Portal to Nexus";
        internal static readonly string[] Helpers = { "SW Tree Helper 1", "SW Tree Helper 2", "SW Tree Helper 3" };
        internal static readonly string[] Guards = { "SW Door GuardTutorial", "SW Door Guard1", "SW Door Guard2" };
        internal static readonly string[] Doors = { "SW Lights Door L", "SW Lights Door R" };
        internal static readonly string[] RoomNames = { "tuto", "r1", "r2", "r3" };

        internal const double WelcomeReach = 7, ScanReach = 3;
        internal const int ScanMs = 3000;
        internal const double HelperReach = 5.5;
        internal const int UnlockMs = 1200;
        internal static readonly int[][] RedLine = { new[] { 64, 51 }, new[] { 65, 51 }, new[] { 66, 51 }, new[] { 67, 51 } };
        internal static readonly int[][] Gate = { new[] { 65, 50 }, new[] { 66, 50 } };
        internal const int TpLeft = 62, TpRight = 71, TpTop = 19, TpBottom = 25;
        internal const double DoorReach = 6;
        internal static readonly int[] BriefingMs = { 0, 200, 3200, 6200, 6400, 7400 };
        internal const int ProtocolMs = 120000;

        internal enum Stage { Outside, Welcomed, Scanning, Tutorial, Teleporter, Briefing, Protocol, Shielded }

        public SantaWorkshop()
        {
            Name = "Santa Workshop";
            Background = 0;
            Difficulty = 0;
            Petless = true;
            SetRemovalMS(60 * 1000);
        }

        internal Stage Phase { get; private set; }
        internal int NowMs { get; private set; }
        private readonly List<Enemy>[] rooms = { new List<Enemy>(), new List<Enemy>(), new List<Enemy>(), new List<Enemy>() };
        private readonly List<Enemy>[] rows = { new List<Enemy>(), new List<Enemy>(), new List<Enemy>() };
        private readonly bool[] opened = new bool[4], rowOpen = new bool[3];
        private readonly int[] clearedAt = { -1, -1, -1, -1 };
        private Entity elf, screen, craig, clock1, clock2, portal;
        private readonly Entity[] helpers = new Entity[3], guards = new Entity[3];
        private int scanAt = -1, briefAt = -1, briefed, timerAt = -1, clockLine;
        private RealmTime lastTime;

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            foreach (var e in Enemies.Values.ToList())
            {
                string id = e.ObjectDesc.ObjectId;
                int room = RoomOf(id);
                if (room >= 0)
                {
                    rooms[room].Add(e);
                    e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                    if (room == 0) rows[id[id.Length - 1] - '1'].Add(e);
                }
                else if (id == Elf) elf = e;
                else if (id == Screen) screen = e;
                else if (id == Craig) craig = e;
                else if (Array.IndexOf(Helpers, id) >= 0) helpers[Array.IndexOf(Helpers, id)] = e;
                else if (Array.IndexOf(Guards, id) >= 0) guards[Array.IndexOf(Guards, id)] = e;
            }
            if (craig != null)
            {
                clock1 = Place(ClockOne, craig.X, craig.Y);
                clock2 = Place(ClockTwo, craig.X, craig.Y);
            }
        }

        internal static int RoomOf(string id)
        {
            if (id == Boss) return 3;
            if (!id.StartsWith("SW Gift ", StringComparison.Ordinal)) return -1;
            if (id.Contains(" Tuto")) return 0;
            if (id.Contains(" R1T")) return 1;
            if (id.Contains(" R2T")) return 2;
            if (id.Contains(" R3T")) return 3;
            return -1;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new SantaWorkshop());
        }

        internal Entity Place(string name, double x, double y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move((float)x, (float)y);
            EnterWorld(e);
            return e;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (rooms[0].Count == 0 && rooms[1].Count == 0) return;
            lastTime = time;
            NowMs += time.thisTickTimes;
            switch (Phase)
            {
                case Stage.Outside:
                    if (PlayerNear(elf, WelcomeReach))
                    {
                        Say(elf, "Welcome to the workshop! Please step on the red line for identity scan.", 4);
                        Phase = Stage.Welcomed;
                    }
                    break;
                case Stage.Welcomed:
                    if (PlayerNear(elf, ScanReach))
                    {
                        Say(elf, "Please wait... Identification in progress...", 3);
                        scanAt = NowMs;
                        Phase = Stage.Scanning;
                    }
                    break;
                case Stage.Scanning:
                    if (NowMs - scanAt >= ScanMs) Grant(time);
                    break;
            }
            if (Phase >= Stage.Tutorial) Helpers_();
            Rooms();
            if (Phase == Stage.Teleporter) Teleporter();
            if (Phase == Stage.Briefing) Briefing();
            if (Phase == Stage.Protocol) Clock();
        }

        internal void Grant(RealmTime time)
        {
            if (Phase >= Stage.Tutorial) return;
            Say(elf, "Oryx the Mad God, ruler of the realm! Access granted!", 4);
            ushort green = Manager.GameData.IdToTileType["SW Light Wood Green"];
            foreach (var t in RedLine)
            {
                var tile = Map[t[0], t[1]].Clone();
                tile.TileId = green;
                Map[t[0], t[1]] = tile;
            }
            foreach (var g in Gate) ClearObject(g[0], g[1]);
            screen?.SetPresentationStyle("SetAlt1", time);
            Phase = Stage.Tutorial;
        }

        private static readonly string[] HelperLines =
        {
            "Presents for Oryx from loyal minions!", "Better gifts for Oryx from realm encounters!", "The best gifts for Oryx from dungeon bosses!"
        };

        private void Helpers_()
        {
            for (int i = 0; i < 3; i++)
                if (!rowOpen[i] && PlayerNear(helpers[i], HelperReach)) OpenRow(i);
        }

        internal void OpenRow(int i)
        {
            if (rowOpen[i]) return;
            rowOpen[i] = true;
            Say(helpers[i], HelperLines[i], 3);
            foreach (var g in rows[i]) g.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
        }

        internal int Alive(int room) { return rooms[room].Count(e => e.Owner == this); }

        internal int Total(int room) { return rooms[room].Count; }

        internal bool Opened(int room) { return opened[room]; }

        internal int Invulnerable { get { return rooms.Sum(r => r.Count(e => e.Owner == this && e.HasConditionEffect(ConditionEffects.Invulnerable))); } }

        private static readonly string[] GuardLines =
        {
            "More gifts from your loyal minions await you in the next room!", "More gifts from realm encounters await you in the next room!",
            "More gifts from dungeon bosses await you in the next room!"
        };

        private void Rooms()
        {
            if (Phase == Stage.Shielded) return;
            for (int r = 0; r < 3; r++)
            {
                if (clearedAt[r] >= 0 || Alive(r) > 0 || (r == 0 ? !rowOpen.All(o => o) : !opened[r])) continue;
                clearedAt[r] = NowMs;
            }
            for (int r = 0; r < 3; r++)
                if (clearedAt[r] >= 0 && NowMs - clearedAt[r] >= UnlockMs && !DoorOpen(r)) OpenDoor(r);
        }

        private readonly bool[] doorOpen = new bool[3];

        internal bool DoorOpen(int r) { return doorOpen[r]; }

        internal void OpenDoor(int r)
        {
            if (doorOpen[r]) return;
            doorOpen[r] = true;
            var guard = guards[r];
            Say(guard, GuardLines[r], 4);
            if (guard != null)
                for (int x = (int)(guard.X - DoorReach); x <= (int)(guard.X + DoorReach); x++)
                    for (int y = (int)(guard.Y - DoorReach); y <= (int)(guard.Y + DoorReach); y++)
                    {
                        if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height) continue;
                        if (Math.Sqrt((x + 0.5 - guard.X) * (x + 0.5 - guard.X) + (y + 0.5 - guard.Y) * (y + 0.5 - guard.Y)) > DoorReach) continue;
                        var desc = Map[x, y].ObjectDesc;
                        if (desc != null && (desc.ObjectId == FakeWall || Array.IndexOf(Doors, desc.ObjectId) >= 0)) ClearObject(x, y);
                    }
            if (r == 0) { if (Phase < Stage.Teleporter) Phase = Stage.Teleporter; }
            else OpenRoom(r + 1);
        }

        internal void OpenRoom(int room)
        {
            if (opened[room]) return;
            opened[room] = true;
            if (Phase == Stage.Shielded) return;
            foreach (var g in rooms[room]) g.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
        }

        private void Teleporter()
        {
            foreach (var p in Players.Values)
                if (p.X >= TpLeft && p.X < TpRight + 1 && p.Y >= TpTop && p.Y < TpBottom + 1)
                {
                    Teleport(p);
                    return;
                }
        }

        internal void Teleport(Player p)
        {
            if (craig == null || craig.Owner != this) return;
            p.ServerTeleport(craig.X, craig.Y);
            OpenRoom(1);
            if (Phase < Stage.Briefing)
            {
                Phase = Stage.Briefing;
                briefAt = NowMs;
            }
        }

        private void Briefing()
        {
            while (briefed < BriefingMs.Length && NowMs - briefAt >= BriefingMs[briefed])
            {
                switch (briefed)
                {
                    case 0: Say(craig, "The teleporter is ready for you, Master.", 0); break;
                    case 1: Say(craig, "Oh geez, you aren't Oryx! How did this happen?!", 3); break;
                    case 2: Say(craig, "I swear I set Dr. Terrible's system to recognize Oryx by the portrait I found!", 3); break;
                    case 3: Say(craig, "Alright, don't touch anything here! Nutcrackers, initiate the Presents Protection Extraction protocol!", 4); break;
                    case 4: Say(guards[0], "Protocol activated. All presents will be invincible in 120 seconds.", 0); break;
                    case 5: StartProtocol(); break;
                }
                briefed++;
            }
        }

        internal void StartProtocol()
        {
            if (Phase == Stage.Protocol || Phase == Stage.Shielded) return;
            Phase = Stage.Protocol;
            timerAt = NowMs;
            clockLine = 0;
            Clock();
        }

        internal void Skip(int s) { if (timerAt >= 0) timerAt -= s * 1000; }

        internal int SecondsLeft { get { return Phase < Stage.Protocol ? -1 : Math.Max(0, (ProtocolMs - (NowMs - timerAt) + 999) / 1000); } }

        private static readonly int[] ClockAt = { 120, 90, 60, 50, 40, 30, 20, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0 };

        private void Clock()
        {
            int elapsed = NowMs - timerAt;
            while (clockLine < ClockAt.Length && elapsed >= (120 - ClockAt[clockLine]) * 1000)
            {
                int left = ClockAt[clockLine++];
                var who = left >= 60 ? clock1 : clock2;
                if (left == 0) { Say(who, "Shields activated!", 0); Shields(); return; }
                Say(who, left >= 20 ? left + " seconds remaining before activating the shields." : left == 1 ? "1 second..." : left + " seconds...", 0);
            }
        }

        internal void Shields()
        {
            if (Phase == Stage.Shielded) return;
            Phase = Stage.Shielded;
            foreach (var room in rooms)
                foreach (var g in room)
                    if (g.Owner == this)
                    {
                        g.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                        g.HP = g.MaxHP;
                        g.UpdateCount++;
                    }
            Say(craig, "Oh for the love of Oryx, you've ruined everything! Here's a portal for you, could you please just leave?", 3);
            if (craig != null && craig.Owner == this && portal == null) portal = Place(Exit, craig.X, craig.Y);
        }

        internal bool PortalOpen { get { return portal != null && portal.Owner == this; } }

        private bool PlayerNear(Entity host, double reach)
        {
            if (host == null || host.Owner != this) return false;
            foreach (var p in Players.Values)
                if (Math.Sqrt((p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y)) <= reach) return true;
            return false;
        }

        private void ClearObject(int x, int y)
        {
            if (Map[x, y].ObjType == 0) return;
            var open = Map[x, y].Clone();
            open.ObjType = 0;
            open.ObjectDesc = null;
            Map[x, y] = open;
        }

        private void Say(Entity who, string text, byte bubble)
        {
            if (who == null || who.Owner != this) return;
            BroadcastPacket(new TextPacket
            {
                Name = "#" + (who.ObjectDesc.DisplayId ?? who.ObjectDesc.ObjectId), ObjectId = who.Id, Stars = -1, BubbleTime = bubble,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        internal string Info()
        {
            var parts = new List<string> { "SANTA phase=" + Phase.ToString().ToLowerInvariant(), "left=" + SecondsLeft };
            for (int r = 0; r < 4; r++)
                parts.Add(RoomNames[r] + "=" + Alive(r) + "/" + Total(r) + (r == 0 ? "" : opened[r] ? ":open" : ":shut"));
            parts.Add("rows=" + string.Join("", rowOpen.Select(o => o ? "1" : "0")));
            parts.Add("doors=" + string.Join("", doorOpen.Select(o => o ? "1" : "0")));
            parts.Add("invuln=" + Invulnerable);
            parts.Add("fakewalls=" + CountObjects(FakeWall));
            parts.Add("portal=" + (PortalOpen ? string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.0},{1:0.0}", portal.X, portal.Y) : "none"));
            parts.Add("craig=" + (craig != null && craig.Owner == this ? string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.0},{1:0.0}", craig.X, craig.Y) : "none"));
            parts.Add("pets=" + Pets.Count);
            return string.Join(" ", parts);
        }

        internal int CountObjects(string id)
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return -1;
            int n = 0;
            for (int x = 0; x < Map.Width; x++)
                for (int y = 0; y < Map.Height; y++)
                    if (Map[x, y].ObjType == type) n++;
            return n;
        }

        internal string GroundAt(int x, int y)
        {
            string id;
            return Manager.GameData.TileTypeToId.TryGetValue(Map[x, y].TileId, out id) ? id : "?";
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
