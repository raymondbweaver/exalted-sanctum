using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class IceCitadel : World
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
        internal const float BrazzerReach = 3f, GlowReach = 2f;
        internal const double WarmPerTick = 3.5;
        private readonly List<Entity> brazzers = new List<Entity>(), glows = new List<Entity>();
        private bool doorsShut;

        public IceCitadel()
        {
            Name = "Ice Citadel";
            SetMusic("Long Time Cold");
            Background = 0;
            AllowTeleport = true;
            Weather = MapInfoPacket.Weather.Snowy;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new IceCitadel());
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            foreach (var line in Spawns) AddSpawn(line);
            Add("Portal of Cowardice", SpawnX, SpawnY);
            foreach (var kv in placed.Where(p => p.Key.Contains("Stair Case Teleporter") && !p.Key.Contains("Helper")))
            {
                Entity helper;
                string to = kv.Key.EndsWith(" F2") ? kv.Key.Substring(0, kv.Key.Length - 3) + " Helper F2" : kv.Key + " Helper";
                if (placed.TryGetValue(to, out helper)) stairs.Add(new KeyValuePair<Entity, Entity>(kv.Value, helper));
            }
        }

        internal Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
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
            int n = 0;
            foreach (var b in brazzers) if (Near(b, x, y, BrazzerReach)) n++;
            foreach (var g in glows) if (Near(g, x, y, GlowReach)) n++;
            return n * WarmPerTick;
        }

        private static bool Near(Entity e, float x, float y, float r)
        {
            float dx = e.X - x, dy = e.Y - y;
            return dx * dx + dy * dy < r * r;
        }

        internal static bool InHall(Entity e)
        {
            return e.X >= HallLeft && e.X <= HallRight + 1 && e.Y >= HallTop && e.Y <= HallBottom + 1;
        }

        internal void ShutDoors()
        {
            if (doorsShut) return;
            doorsShut = true;
            ushort a = Manager.GameData.IdToObjectType["Ice Citadel Blood Brick Wall A"];
            ushort b = Manager.GameData.IdToObjectType["Ice Citadel Blood Brick Wall B"];
            foreach (int x in DoorXs)
                for (int y = DoorTop; y <= DoorBottom; y++)
                {
                    var next = Map[x, y].Clone();
                    next.ObjType = (y - DoorTop) % 2 == 0 ? a : b;
                    next.ObjectDesc = Manager.GameData.ObjectDescs[next.ObjType];
                    if (next.ObjId == 0) next.ObjId = GetNextEntityId();
                    Map[x, y] = next;
                }
        }

        internal bool DoorsShut { get { return doorsShut; } }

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
// Last modified by raymond at 6:35 PM EST December 17th, 2026
