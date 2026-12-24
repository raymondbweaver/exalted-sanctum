using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.networking.svrPackets;
using wServer.logic.behaviors;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class OryxSanctuary : OryxRoomWorld
    {
        public const string SanctuaryMap = "wServer.realm.worlds.sanctuary.jm";
        public const float ArenaX = 311.5f, ArenaY = 256.5f;
        public const float RoomX = 418.5f, RoomY = 256.5f;
        private const float GateX = 399.5f;

        private Enemy beisa, oryx;
        private ushort bannerType, bigBannerType;
        private float oryxX, oryxY;
        private bool gateOpen, oryxDead;
        private readonly List<Tuple<int, int, ushort>> gate = new List<Tuple<int, int, ushort>>();
        private bool gateClosed;

        public OryxSanctuary() : this(null) { }

        public OryxSanctuary(string wing)
        {
            Wing = PickWing(wing);
            roomX = RoomX;
            roomY = RoomY;
            Name = "Oryx's Sanctuary";
            Background = 0;
            AllowTeleport = false;
            SetMusic("Apostasy");
            RescanOnMapChange = true;
        }

        public bool GateOpen { get { return gateOpen; } }

        protected override void Init()
        {
            LoadMap(South ? SouthMap : North ? NorthMap : East ? EastMap : SanctuaryMap, MapType.Json);
            if (North) { roomX = NorthRoomX; roomY = NorthRoomY; }
            if (East) { roomX = EastRoomX; roomY = EastRoomY; }
            var types = Manager.GameData.IdToObjectType;
            beisa = Enemies.Values.FirstOrDefault(e => e.ObjectType == types["O3B Boss"]);
            oryx = Enemies.Values.FirstOrDefault(e => e.ObjectType == types["Oryx the Mad God 3"]);
            if (oryx != null) { oryxX = oryx.X; oryxY = oryx.Y; }
            bannerType = types["O3B Buff Banner"];
            DarkRoom();
            bigBannerType = types["O3B Big Buff Banner"];
            InitWing();
            InitArena();
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo || Enemies == null || Players == null || Players.Count == 0) return;
            WingTick();
            ArenaTick();
            if (South && leucoryx != null && !gateOpen && !Enemies.ContainsKey(leucoryx.Id)) LeucoryxDied();
            if (North && dammah != null && !gateOpen && !Enemies.ContainsKey(dammah.Id)) DammahDied();
            if (beisa != null && !gateOpen)
            {
                if (Enemies.ContainsKey(beisa.Id)) Banners(time);
                else OpenGate();
            }
            if (oryx != null && !oryxDead)
            {
                if (Enemies.ContainsKey(oryx.Id)) { oryxX = oryx.X; oryxY = oryx.Y; }
                else OryxDied();
            }
        }

        private const int ChainMs = 16440;
        private string beisaKey = "";
        private int chainIn = -1, bannerGroup = 1;

        private void Banners(RealmTime time)
        {
            var state = beisa.CurrentState;
            string key = state != null ? BeisaKey(state.Name) : "";
            if (key != beisaKey)
            {
                beisaKey = key;
                if (key.StartsWith("Falconers") || key.StartsWith("Together") || key.StartsWith("Surround") || key.StartsWith("P4") ||
                    key.EndsWith("Disrupt") || key.EndsWith("Dodge") || key.EndsWith("Covered")) bannerGroup = 2;
                else if (key.StartsWith("Assassins") || key.StartsWith("Steady") || key.StartsWith("Charge") || key.StartsWith("P6") ||
                    key.EndsWith("Outside") || key.EndsWith("Flank") || key.EndsWith("Contain")) bannerGroup = 3;
                else if (key != "Asleep" && key != "") bannerGroup = 1;
                if (key == "Arms") chainIn = 810;
                else if (key == "MoveIn" || key == "Surround" || key == "Charge") chainIn = 200;
                if (key == "Positions" || key == "Together" || key == "Steady") Throw(new List<Position> { new Position { X = ArenaX, Y = ArenaY } });
                if (key.EndsWith("Posture")) ThrowBig();
                if (chainIn < 0 && key != "Asleep" && key != "Rise" && key != "") chainIn = 810;
            }
            if (chainIn < 0) return;
            chainIn -= time.thisTickTimes;
            if (chainIn > 0) return;
            chainIn += ChainMs;
            var free = new List<Position>();
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++) free.Add(new Position { X = ArenaX + 10 * i, Y = ArenaY + 10 * j });
            var group = new List<Position>();
            for (int k = 0; k < bannerGroup && free.Count > 0; k++)
            {
                int pick = rand.Next(free.Count);
                group.Add(free[pick]);
                free.RemoveAt(pick);
            }
            Throw(group);
        }

        private static string BeisaKey(string name)
        {
            foreach (var part in new[] { "Pre", "Turn", "Go", "Shield", "Open", "StaggerDown", "StaggerUp" })
                if (name.EndsWith(part) && name.Length > part.Length) return name.Substring(0, name.Length - part.Length);
            return name;
        }

        private void Throw(List<Position> squares)
        {
            foreach (var at in squares)
            {
                BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw, TargetId = beisa.Id, Color = new ARGB(0xff00ff00),
                    PosA = at, PosB = new Position { X = beisa.X, Y = beisa.Y }, Duration = 1.6f
                }, null);
                var spot = at;
                Timers.Add(new WorldTimer(1600, (w, t) => { if (w.Players != null && !gateOpen) Place(bannerType, spot); }));
            }
        }

        private void ThrowBig()
        {
            var centre = new Position { X = ArenaX, Y = ArenaY };
            BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, TargetId = beisa.Id, Color = new ARGB(bigBannerType),
                PosA = centre, PosB = new Position { X = beisa.X, Y = beisa.Y }, Duration = 2.0f
            }, null);
            Timers.Add(new WorldTimer(2000, (w, t) =>
            {
                if (w.Players == null || gateOpen) return;
                foreach (var old in Enemies.Values.Where(e => e.ObjectType == bigBannerType).ToList()) LeaveWorld(old);
                Place(bigBannerType, centre);
            }));
        }

        private Entity Place(ushort type, Position at)
        {
            var e = Entity.Resolve(Manager, type);
            e.Move(at.X, at.Y);
            EnterWorld(e);
            if (type == bannerType) BannerEffects(e, at);
            return e;
        }

        private void BannerEffects(Entity banner, Position at)
        {
            ushort gen;
            if (!Manager.GameData.IdToObjectType.TryGetValue("O3B Buff Banner Effect Generator", out gen)) return;
            var generator = Entity.Resolve(Manager, gen);
            generator.Move(at.X, at.Y);
            EnterWorld(generator);
            Timers.Add(new WorldTimer(16200, (w, t) => { if (generator.Owner != null) w.LeaveWorld(generator); }));
            for (int n = 1; n <= 7; n++)
                for (int k = 0; k < 3; k++)
                {
                    ushort type;
                    if (!Manager.GameData.IdToObjectType.TryGetValue("O3B Buff Banner Effect " + n, out type)) continue;
                    Timers.Add(new WorldTimer(2200 * (n - 1) + 800 * k, (w, t) =>
                    {
                        if (w.Players == null || gateOpen || banner.Owner == null) return;
                        var e = Entity.Resolve(Manager, type);
                        e.Move(at.X, at.Y);
                        w.EnterWorld(e);
                        w.Timers.Add(new WorldTimer(3200, (w2, t2) => { if (e.Owner != null) w2.LeaveWorld(e); }));
                    }));
                }
        }

        private void OpenGate()
        {
            gateOpen = true;
            int gx = (int) GateX;
            for (int y = 0; y < Map.Height; y++)
            {
                var tile = Map[gx, y];
                ObjectDesc desc;
                if (tile.ObjType == 0 || !Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out desc) || !desc.ObjectId.StartsWith("Oryx Door")) continue;
                gate.Add(Tuple.Create(gx, y, tile.ObjType));
                var open = tile.Clone();
                open.ObjType = 0;
                Map[gx, y] = open;
            }
            foreach (var e in Enemies.Values.Where(e => e.ObjectType == bannerType || e.ObjectType == bigBannerType).ToList())
                LeaveWorld(e);
        }

        public void OnFightEvent(string name, Entity by)
        {
            switch (name)
            {
                case "CloseGate": Timers.Add(new WorldTimer(18700, (w, t) => { if (w.Players != null) CloseGate(); })); break;
                case "Exalt": LightUp(); break;
                case "DanceEnd":
                    foreach (var e in Enemies.Values.Where(e => e.ObjectDesc != null && (e.ObjectDesc.ObjectId == "O3 Bomb Artifact 1" || e.ObjectDesc.ObjectId == "O3 Bomb Artifact 2")).ToList())
                        LeaveWorld(e);
                    break;
                case "Void": Void(by); break;
                case "Chaos": ChaosWindows(); break;
            }
        }

        public static void RoomCentre(World w, out float x, out float y)
        {
            var s = w as OryxSanctuary;
            x = s != null ? s.roomX : RoomX;
            y = s != null ? s.roomY : RoomY;
        }
        private void DarkRoom()
        {
            SwapRoom(n => n.Replace("O3 Light ", "O3 Dark ").Replace("O3 Cosmic Black", "O3 Dark Tile").Replace("O3 Cosmic Faint", "O3 Dark Tile")
                .Replace("O3 Cosmic Visible", "O3 Dark Tile").Replace("O3 Cosmic Stars", "O3 Dark Tile"), false);
        }

        private void CloseGate()
        {
            if (gateClosed) return;
            gateClosed = true;
            foreach (var d in gate) PutObject(d.Item1, d.Item2, d.Item3);
        }

        private void OryxDied()
        {
            oryxDead = true;
            var top = oryx.DamageCounter.GetPlayerData().OrderByDescending(d => d.Item2).FirstOrDefault();
            var lines = new List<string>();
            if (top != null)
                lines.Add(string.Format("{0} has vanquished the Exalted Mad God with {1} ({2:0.00}%) damage!", top.Item1.Name, top.Item2,
                    100.0 * top.Item2 / oryx.MaxHP));
            lines.Add("THE REALMS ARE FOREVER MINE!");
            foreach (var line in lines)
                BroadcastPacket(new TextPacket { Name = "#Oryx the Mad God", ObjectId = -1, Stars = -1, BubbleTime = 0, Recipient = "", Text = line, CleanText = "" }, null);
            var portal = Entity.Resolve(Manager, "Portal to Nexus");
            portal.Move(oryxX, oryxY);
            EnterWorld(portal);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
