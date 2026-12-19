using System;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class Nexus : World
    {
        public override bool TakesModifiers { get { return false; } }
        protected override bool QuarantinedOnTickError { get { return false; } }

        public const string EXALTNEXUSMAP = "wServer.realm.worlds.exaltnexus.jm";

        public static bool WinterLive { get { return Program.Settings.GetValue<bool>("winterNexus", "false") || Season.WinterActive; } }

        public Nexus()
        {
            Id = NEXUS_ID;
            Name = "Nexus";
            Background = 2;
            Difficulty = 0;
            SetMusic("Nexus");
            AllowNexus = false;
            PvP = false;
            SightRadius = ExtendedSightRadius;
        }

        private readonly bool chosen;
        private readonly byte[] chosenMap;
        private long retiredAt;
        private const int RetiredKeptMs = 60000;

        internal Nexus(byte[] wmap) : this()
        {
            chosen = true;
            chosenMap = wmap;
        }

        internal bool Retired { get { return retiredAt != 0; } }

        protected override bool LoadPromoted()
        {
            if (!chosen) return base.LoadPromoted();
            if (chosenMap == null) return false;
            FromWorldMap(new System.IO.MemoryStream(chosenMap));
            MapName = "the promoted Nexus";
            return true;
        }

        internal void Retire()
        {
            retiredAt = Environment.TickCount64;
            foreach (var p in Players.Values) p.SendInfo("The Nexus has changed: you are being moved to the new one.");
        }

        internal int TakeGroundFrom(Nexus old)
        {
            bool[] reach = null;
            int moved = 0;
            foreach (var kv in old.StaticObjects.ToArray())
            {
                var o = kv.Value;
                var bag = o as Container;
                var portal = o as Portal;
                bool isBag = bag != null && bag.IsLootBag && !bag.Permanent && bag.Dying;
                if (!isBag && (portal == null || !portal.Opened || portal.Closed)) continue;
                if (reach == null) reach = WalkableFromSpawn();
                int x = (int)o.X, y = (int)o.Y, tile = NearestReached(reach, x, y);
                if (tile < 0) continue;
                StaticObject copy = isBag ? (StaticObject)bag.CopyForSwap() : portal.CopyForSwap();
                old.LeaveWorld(o);
                if (tile % Map.Width == x && tile / Map.Width == y) copy.Move(o.X, o.Y);
                else copy.Move(tile % Map.Width + 0.5f, tile / Map.Width + 0.5f);
                EnterWorld(copy);
                moved++;
            }
            return moved;
        }

        private bool[] WalkableFromSpawn()
        {
            int w = Map.Width, h = Map.Height;
            var seen = new bool[w * h];
            var queue = new System.Collections.Generic.Queue<int>();
            System.Collections.Generic.List<IntPoint> spawn;
            if (!Map.Regions.TryGetValue(terrain.TileRegion.Spawn, out spawn)) return seen;
            foreach (var p in spawn)
                if (p.X >= 0 && p.Y >= 0 && p.X < w && p.Y < h && !seen[p.Y * w + p.X] && IsPassable(p.X, p.Y, false)) { seen[p.Y * w + p.X] = true; queue.Enqueue(p.Y * w + p.X); }
            int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
            while (queue.Count > 0)
            {
                int i = queue.Dequeue(), x = i % w, y = i / w;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + dx[d], ny = y + dy[d];
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || seen[ny * w + nx] || !IsPassable(nx, ny, false)) continue;
                    seen[ny * w + nx] = true;
                    queue.Enqueue(ny * w + nx);
                }
            }
            return seen;
        }

        private int NearestReached(bool[] reach, int x, int y)
        {
            int w = Map.Width, h = Map.Height, best = -1;
            long bestD = long.MaxValue;
            int maxR = Math.Max(Math.Max(x, w - 1 - x), Math.Max(y, h - 1 - y));
            for (int r = 0; r <= maxR && (long)r * r <= bestD; r++)
            {
                for (int ty = Math.Max(0, y - r); ty <= Math.Min(h - 1, y + r); ty++)
                {
                    int step = ty == y - r || ty == y + r ? 1 : Math.Max(1, 2 * r);
                    for (int tx = x - r; tx <= x + r; tx += step)
                    {
                        if (tx < 0 || tx >= w || !reach[ty * w + tx]) continue;
                        long d = (long)(tx - x) * (tx - x) + (long)(ty - y) * (ty - y);
                        if (d < bestD) { bestD = d; best = ty * w + tx; }
                    }
                }
            }
            return best;
        }

        private void MoveOn(RealmTime time)
        {
            if (time.tickCount % Manager.Logic.TicksFor(1000) != 0) return;
            foreach (var p in Players.Values)
            {
                var c = p.Client;
                if (c == null || c.IsReconnecting || c.Stage != ProtocalStage.Ready) continue;
                c.Reconnect(new ReconnectPacket { Host = "", Port = Program.Port, GameId = NEXUS_ID, Name = "Nexus", Key = Empty<byte>.Array });
            }
            if (PlayerCount > 0 || Environment.TickCount64 - retiredAt < RetiredKeptMs) return;
            foreach (var c in Manager.Clients.Values)
                if (c.targetInstance == this && c.Player == null && c.Stage != ProtocalStage.Disconnected) return;
            isDisposing = true;
            Manager.RemoveWorld(this);
        }

        protected override void Init()
        {
            var winter = WinterLive;
            LoadMap(winter ? WinterNexus.MAP : EXALTNEXUSMAP, MapType.Json);
            if (winter) SetMusic(WinterNexus.MUSIC);
            foreach (var pair in PillarFlames)
            {
                ushort pillar, flame;
                if (!Manager.GameData.IdToObjectType.TryGetValue(pair[0], out pillar) || !Manager.GameData.IdToObjectType.TryGetValue(pair[1], out flame)) continue;
                for (int y = 0; y < Map.Height; y++)
                    for (int x = 0; x < Map.Width; x++)
                    {
                        if (Map[x, y].ObjType != pillar) continue;
                        var e = Entity.Resolve(Manager, flame);
                        e.Move(x + 0.5f, y + 0.5f);
                        EnterWorld(e);
                    }
            }
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Retired)
            {
                MoveOn(time);
                return;
            }

            CheckDupers();
            UpdatePortals();
            HealAtFountains(time);
        }

        public const int FountainHp = 100, FountainPeriodMs = 1000;
        public const double FountainRadius = 5;
        private static readonly string[][] PillarFlames = { new[] { "HN Gt Plr HF", "HN Htd Fr" }, new[] { "Nexus Gt Plr HF Gold", "Nexus Htd Fr Magenta" } };
        private static readonly string[][] FountainKinds = { new[] { "Halloween Fountain", "91121c" }, new[] { "Nexus Fountain Purple", "b048f0" },
            new[] { "XN Bengal Light Yellow", "fce977" } };
        private System.Collections.Generic.Dictionary<ushort, uint> fountainColours;

        private void HealAtFountains(RealmTime time)
        {
            if (time.tickCount % Manager.Logic.TicksFor(FountainPeriodMs) != 0) return;
            if (fountainColours == null)
            {
                fountainColours = new System.Collections.Generic.Dictionary<ushort, uint>();
                foreach (var k in FountainKinds)
                {
                    ushort type;
                    if (Manager.GameData.IdToObjectType.TryGetValue(k[0], out type)) fountainColours[type] = 0xff000000 | Convert.ToUInt32(k[1], 16);
                }
            }
            foreach (var kv in StaticObjects)
            {
                var f = kv.Value;
                if (!fountainColours.ContainsKey(f.ObjectType)) continue;
                Player best = null; double bestD = FountainRadius * FountainRadius;
                foreach (var pk in Players)
                {
                    var p = pk.Value;
                    if (p.HP >= p.Stats[0] + p.Boost[0] || !p.CanBeHealed) continue;
                    double dx = p.X - f.X, dy = p.Y - f.Y, d = dx * dx + dy * dy;
                    if (d <= bestD) { best = p; bestD = d; }
                }
                if (best == null) continue;
                int before = best.HP;
                best.HP = Math.Min(best.Stats[0] + best.Boost[0], best.HP + FountainHp);
                best.UpdateCount++;
                var healer = f;
                best.BroadcastSync(new Packet[]
                {
                    new ShowEffectPacket { EffectType = EffectType.Trail, TargetId = best.Id, PosA = new Position { X = healer.X, Y = healer.Y }, Color = new ARGB(fountainColours[healer.ObjectType]) },
                    new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = best.Id, Color = new ARGB(0xffffffff) },
                    new NotificationPacket { ObjectId = best.Id, Text = "+" + (best.HP - before), Color = new ARGB(0xff00ff00) },
                }, p => p.Dist(healer) < 25);
            }
        }

        private readonly System.Collections.Generic.Dictionary<int, Player> dupeSeen = new System.Collections.Generic.Dictionary<int, Player>();

        private void CheckDupers()
        {
            dupeSeen.Clear();
            foreach (var w in Manager.Worlds)
            {
                if (w.Key == 0) continue;
                foreach (var y in w.Value.Players)
                {
                    var p = y.Value;
                    if (p.Client == null || p.Client.IsReconnecting) continue;
                    Player first;
                    if (!dupeSeen.TryGetValue(p.AccountId, out first)) { dupeSeen[p.AccountId] = p; continue; }
                    if (first == p) continue;
                    p.Client.Disconnect("dupe check: same character as conn " + first.Client.ConnId);
                    first.Client.Disconnect("dupe check: same character as conn " + p.Client.ConnId);
                }
            }
        }

        private void UpdatePortals()
        {
            foreach (var i in Manager.Monitor.portals)
            {
                if (i.Key is GameWorld)
                {
                    string label = i.Key.Name + " (" + i.Key.PlayerCount + "/" + RealmManager.MaxInRealm + ")";
                    if (i.Value.Name != label) { i.Value.Name = label; i.Value.UpdateCount++; }
                }
            }
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
