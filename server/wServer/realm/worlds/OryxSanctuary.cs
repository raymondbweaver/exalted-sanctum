using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.networking.svrPackets;
using wServer.logic.behaviors;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class OryxSanctuary : World
    {
        public const string SanctuaryMap = "wServer.realm.worlds.sanctuary.jm";
        public const float ArenaX = 311.5f, ArenaY = 256.5f;
        public const float RoomX = 418.5f, RoomY = 256.5f;
        private float roomX = RoomX, roomY = RoomY;
        private const float GateX = 399.5f;

        private Enemy beisa, oryx;
        private ushort bannerType, bigBannerType;
        private float oryxX, oryxY;
        private bool gateOpen, oryxDead;
        private Random rand => wServer.logic.Behavior.Random;
        private readonly List<Tuple<int, int, ushort>> gate = new List<Tuple<int, int, ushort>>();
        private bool gateClosed;

        public OryxSanctuary() : this(null) { }

        public OryxSanctuary(string wing)
        {
            Wing = PickWing(wing);
            Name = "Oryx's Sanctuary";
            Background = 0;
            AllowTeleport = false;
            SetMusic("Apostasy");
            RescanOnMapChange = true;
        }

        public bool GateOpen { get { return gateOpen; } }

        public bool OryxDead { get { return oryxDead; } }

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

        public bool RoomLight { get; private set; }
        public bool RoomVoid { get; private set; }

        private string LightTwin(string id)
        {
            var g = Manager.GameData;
            string light = id.Replace("O3 Dark ", "O3 Light ");
            if (light == id || g.IdToTileType.ContainsKey(light) || g.IdToObjectType.ContainsKey(light)) return light;
            if (light.EndsWith(" NW") && g.IdToTileType.ContainsKey(light.Substring(0, light.Length - 3))) return light.Substring(0, light.Length - 3);
            return light.StartsWith("O3 Light Tile") ? "O3 Light Tile" : light;
        }

        private void DarkRoom()
        {
            SwapRoom(n => n.Replace("O3 Light ", "O3 Dark ").Replace("O3 Cosmic Black", "O3 Dark Tile").Replace("O3 Cosmic Faint", "O3 Dark Tile")
                .Replace("O3 Cosmic Visible", "O3 Dark Tile").Replace("O3 Cosmic Stars", "O3 Dark Tile"), false);
        }

        private void SwapRoom(Func<string, string> map, bool live, float radius = float.MaxValue)
        {
            var g = Manager.GameData;
            var walls = new List<Tuple<int, int, ushort>>();
            for (int x = (int)roomX - 22; x <= (int)roomX + 22; x++)
                for (int y = (int)roomY - 22; y <= (int)roomY + 22; y++)
                {
                    if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height) continue;
                    float dx = x + 0.5f - roomX, dy = y + 0.5f - roomY;
                    if (dx * dx + dy * dy > radius * radius) continue;
                    var tile = Map[x, y];
                    var next = tile.Clone();
                    bool changed = false;
                    string id;
                    ushort to;
                    if (g.TileTypeToId.TryGetValue(tile.TileId, out id) && g.IdToTileType.TryGetValue(map(id), out to) && to != tile.TileId)
                    {
                        next.TileId = to;
                        changed = true;
                    }
                    if (tile.ObjType != 0 && g.ObjectTypeToId.TryGetValue(tile.ObjType, out id) && id.StartsWith("O3 ") &&
                        g.IdToObjectType.TryGetValue(map(id), out to) && to != tile.ObjType)
                    {
                        if (live) { walls.Add(Tuple.Create(x, y, to)); next.ObjType = 0; }
                        else { next.ObjType = to; next.ObjectDesc = g.ObjectDescs[to]; }
                        changed = true;
                    }
                    if (changed) Map[x, y] = next;
                }
            if (live) RoomLight = true;
            if (walls.Count > 0)
                Timers.Add(new WorldTimer(400, (w, t) => { if (w.Players != null) foreach (var c in walls) PutObject(c.Item1, c.Item2, c.Item3); }));
        }

        private void PutObject(int x, int y, ushort type)
        {
            var next = Map[x, y].Clone();
            next.ObjType = type;
            next.ObjId = GetNextEntityId();
            next.ObjectDesc = Manager.GameData.ObjectDescs[type];
            Map[x, y] = next;
        }

        private void CloseGate()
        {
            if (gateClosed) return;
            gateClosed = true;
            foreach (var d in gate) PutObject(d.Item1, d.Item2, d.Item3);
        }

        private void Void(Entity by)
        {
            var parts = new[] { "NW", "NE", "SW", "SE", "rug", "centre" };
            var at = new[] { 2600, 5000, 7400, 9800, 12200, 14600 };
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                var edge = Edge(part);
                Timers.Add(new WorldTimer(at[i] - 2600, (w, t) =>
                {
                    if (w.Players == null) return;
                    foreach (var c in edge) SanctuaryBeams.Strike(w, c.Item1 + 0.5f, c.Item2 + 0.5f, by);
                    if (part == "centre")
                        w.Timers.Add(new WorldTimer(2600, (w2, t2) => { if (w2.Players != null) SanctuaryBeams.Strike(w2, roomX, roomY, by); }));
                }));
                Timers.Add(new WorldTimer(at[i], (w, t) =>
                {
                    if (w.Players == null) return;
                    foreach (var c in Part(part).ToList()) ToVoid(c.Item1, c.Item2);
                    if (part == "centre")
                    {
                        RoomVoid = true;
                        ushort ptype;
                        foreach (var planet in new[] { Tuple.Create("O3 Planet A", 0, -8), Tuple.Create("O3 Planet B", -8, 0), Tuple.Create("O3 Planet C", 8, 0), Tuple.Create("O3 Moon", 0, 8) })
                            if (Manager.GameData.IdToObjectType.TryGetValue(planet.Item1, out ptype))
                            {
                                var e = new Enemy(Manager, ptype);
                                e.Move(roomX + planet.Item2, roomY + planet.Item3);
                                w.EnterWorld(e);
                            }
                    }
                }));
            }
        }

        private IEnumerable<Tuple<int, int>> Part(string part)
        {
            for (int x = (int)roomX - 22; x <= (int)roomX + 22; x++)
                for (int y = (int)roomY - 22; y <= (int)roomY + 22; y++)
                    if (PartOf(x, y) == part) yield return Tuple.Create(x, y);
        }

        private string PartOf(int x, int y)
        {
            string id;
            if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || !Manager.GameData.TileTypeToId.TryGetValue(Map[x, y].TileId, out id)) return null;
            bool rug = id.StartsWith("O3 Sanctuary Rug"), floor = id.StartsWith("O3 Light Tile") || id.StartsWith("O3 Dark Tile");
            if (!rug && !floor) return null;
            float dx = x + 0.5f - roomX, dy = y + 0.5f - roomY;
            if (rug) return dx * dx + dy * dy <= 8.5f * 8.5f ? "centre" : "rug";
            return (dy < 0 ? "N" : "S") + (dx < 0 ? "W" : "E");
        }

        private List<Tuple<int, int>> Edge(string part)
        {
            var edge = new List<Tuple<int, int>>();
            foreach (var c in Part(part))
            {
                float dx = c.Item1 + 0.5f - roomX, dy = c.Item2 + 0.5f - roomY;
                if (dx * dx + dy * dy > 18.5f * 18.5f) continue;
                foreach (var n in new[] { Tuple.Create(1, 0), Tuple.Create(-1, 0), Tuple.Create(0, 1), Tuple.Create(0, -1) })
                {
                    string other = PartOf(c.Item1 + n.Item1, c.Item2 + n.Item2);
                    if (other != part && !(part == "rug" && other == "centre")) { edge.Add(c); break; }
                }
            }
            return edge;
        }

        private void ToVoid(int x, int y)
        {
            var g = Manager.GameData;
            string id;
            if (!g.TileTypeToId.TryGetValue(Map[x, y].TileId, out id)) return;
            int roll = rand.Next(100);
            string kind = roll < 38 ? "Black" : roll < 64 ? "Faint" : roll < 88 ? "Visible" : "Stars";
            ushort to;
            if (!g.IdToTileType.TryGetValue("O3 Cosmic " + kind + (id.EndsWith(" NW") ? " NW" : ""), out to)) return;
            var next = Map[x, y].Clone();
            next.TileId = to;
            Map[x, y] = next;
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
// Last modified by raymond at 3:30 PM EST December 21st, 2026
