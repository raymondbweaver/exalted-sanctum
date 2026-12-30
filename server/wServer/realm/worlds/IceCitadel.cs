using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class IceCitadel : DungeonWorld
    {
        public const string MAP = "wServer.realm.worlds.icecitadel.jm";

        internal const float SpawnX = 111.5f, SpawnY = 237.5f;
        internal const float TeleportReach = 2f;
        internal const int HallLeft = 76, HallTop = 4, HallRight = 109, HallBottom = 36;
        internal static readonly int[] DoorXs = { 76, 108 };
        internal const int DoorTop = 18, DoorBottom = 21;

        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(IceCitadel));

        private readonly List<KeyValuePair<Entity, Entity>> stairs = new List<KeyValuePair<Entity, Entity>>();
        private readonly Dictionary<string, Entity> placed = new Dictionary<string, Entity>();
        internal const float HeatReach = 3f;
        internal const double WarmPerTick = 3.5;
        private static readonly double[][] Pillars = { new[] { 85.5, 13.5, 8.5 }, new[] { 99.5, 13.5, 8.5 }, new[] { 85.5, 27.5, 8.5 }, new[] { 99.5, 27.5, 5.5 } };
        private readonly List<Entity> brazzers = new List<Entity>(), glows = new List<Entity>();
        private bool doorsShut;

        internal bool BlizzardOver { get; private set; }

        private readonly int leftWing;
        private readonly bool leftOpen;

        public IceCitadel() : this(-1) { }

        internal IceCitadel(int leftWing)
        {
            leftOpen = leftWing >= 0;
            this.leftWing = leftWing >= 0 && leftWing < LeftWing.Length ? leftWing : wServer.logic.Behavior.Random.Next(LeftWing.Length);
            Name = "Ice Citadel";
            SetMusic("Long Time Cold");
            Background = 0;
            AllowTeleport = true;
            Weather = MapInfoPacket.Weather.Snowy;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            if (leftOpen) OpenLeftWing();
            LayIce(HallIce, wServer.logic.Behavior.Random.Next(HallIce.Length));
            LayIce(WingIce, leftWing);
            foreach (var line in Spawns) AddSpawn(line);
            foreach (var line in LeftWing[leftWing]) AddSpawn(line);
            Add("Portal of Cowardice", SpawnX, SpawnY);
            foreach (var kv in placed.Where(p => p.Key.Contains("Stair Case Teleporter") && !p.Key.Contains("Helper")))
            {
                Entity helper;
                string to = kv.Key.EndsWith(" F2") ? kv.Key.Substring(0, kv.Key.Length - 3) + " Helper F2" : kv.Key + " Helper";
                if (placed.TryGetValue(to, out helper)) stairs.Add(new KeyValuePair<Entity, Entity>(kv.Value, helper));
            }
        }

        private void OpenLeftWing()
        {
            for (int y = 212; y <= 213; y++) SetStatic(103, y, null);
            SetStatic(120, 215, "Ice Citadel Bricked Tunnel Wall B");
            SetStatic(120, 216, "Ice Citadel Bricked Tunnel Wall A");
        }

        private void SetStatic(int x, int y, string id)
        {
            var next = Map[x, y].Clone();
            next.ObjType = id == null ? (ushort)0 : Manager.GameData.IdToObjectType[id];
            next.ObjectDesc = id == null ? null : Manager.GameData.ObjectDescs[next.ObjType];
            if (id != null && next.ObjId == 0) next.ObjId = GetNextEntityId();
            Map[x, y] = next;
        }

        private void LayIce(string[] runs, int run)
        {
            ushort ice = Manager.GameData.IdToTileType["Ice Citadel Dark Ice"], wood = Manager.GameData.IdToTileType["Ice Citadel Dark Hardwood"];
            var iced = new HashSet<string>(runs[run].Split(' '));
            foreach (var square in runs.SelectMany(r => r.Split(' ')).Distinct())
            {
                var xy = square.Split(',');
                SetGround(int.Parse(xy[0], CultureInfo.InvariantCulture), int.Parse(xy[1], CultureInfo.InvariantCulture), iced.Contains(square) ? ice : wood);
            }
        }

        private void AddSpawn(string line)
        {
            var f = line.Split('|');
            var xy = f[1].Split(',');
            var e = Add(f[0], float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
            placed[f[0]] = e;
            if (f[0] == "Ice Citadel Large Brazzers") brazzers.Add(e);
            else if (f[0] == "ic boss heat glow") glows.Add(e);
        }

        public override void SpawnEntity(Entity entity)
        {
            if (entity is Player) entity.Move(SpawnX, SpawnY);
        }

        internal double WarmthPerTick(float x, float y)
        {
            double warm = 0;
            foreach (var b in brazzers) if (Near(b.X, b.Y, x, y)) warm += WarmPerTick;
            foreach (var p in Pillars) if (Near(p[0], p[1], x, y)) warm += p[2];
            return warm;
        }

        private static bool Near(double heatX, double heatY, float x, float y)
        {
            double dx = heatX - x, dy = heatY - y;
            return dx * dx + dy * dy < HeatReach * HeatReach;
        }

        internal void FellPillars()
        {
            ushort wall = Manager.GameData.IdToObjectType["Ice Citadel Plain Torch Wall Snow"];
            foreach (var p in Pillars)
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = (int)p[0] + dx, y = (int)p[1] + dy;
                        if (Map[x, y].ObjType != wall) continue;
                        var open = Map[x, y].Clone();
                        open.ObjType = 0;
                        open.ObjectDesc = null;
                        Map[x, y] = open;
                    }
        }

        internal List<Position> EndBlizzard()
        {
            BlizzardOver = true;
            var places = new List<Position>();
            foreach (var g in glows)
            {
                if (g.Owner != this) continue;
                places.Add(new Position { X = g.X, Y = g.Y });
                LeaveWorld(g);
            }
            return places;
        }

        internal static bool InHall(Entity e)
        {
            return e.X >= HallLeft && e.X <= HallRight + 1 && e.Y >= HallTop && e.Y <= HallBottom + 1;
        }

        internal void ShutDoors()
        {
            if (doorsShut) return;
            doorsShut = true;
            foreach (int x in DoorXs)
                for (int y = DoorTop; y <= DoorBottom; y++)
                    SetStatic(x, y, "Ice Citadel Blood Brick Wall " + ((y - DoorTop) % 2 == 0 ? "A" : "B"));
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo || Players.Count == 0) return;
            try { StepStairs(); }
            catch (Exception ex) { log.Error("Ice Citadel tick", ex); }
        }

        private void StepStairs()
        {
            foreach (var p in Players.Values.ToArray())
            {
                if (p.Owner != this) continue;
                foreach (var s in stairs)
                {
                    float dx = s.Key.X - p.X, dy = s.Key.Y - p.Y;
                    if (dx * dx + dy * dy > TeleportReach * TeleportReach) continue;
                    p.ServerTeleport(s.Value.X, s.Value.Y);
                    BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Teleport, TargetId = p.Id,
                        PosA = new Position { X = p.X, Y = p.Y }, Color = new ARGB(0xFFFFFFFF)
                    }, null);
                    break;
                }
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
