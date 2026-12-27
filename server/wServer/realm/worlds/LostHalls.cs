using System;
using System.Collections.Generic;
using System.IO;
using wServer.logic.behaviors;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class LostHalls : World
    {
        public const int FlamesNeeded = 3, AbsorbMs = 50000, FlameFlightMs = 3000;
        private const int ShrinkFromMs = 200, ShrinkPerSecond = 80, WarnMs = 45100, LineBubble = 10;
        private const string TitanName = "LH Agonized Titan";
        public static readonly double[] FlameRadius = { 3.1, 5.4, 5.5 };
        private readonly int mapSeed;

        public LostHalls() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal LostHalls(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Lost Halls";
            SetMusic("Lost_Halls");
            Background = 0;
            AllowTeleport = false;
            FloorFillSight = true;
            KeepSentWalls = true;
            SetRemovalMS(60 * 1000);
        }

        internal LostHallsMapGenerator.Summary Layout { get; private set; }
        internal int Flames { get; private set; }
        internal long ThirdFlameAt = -1;
        internal bool CultOpen { get; private set; }
        internal readonly HashSet<Entity> SealWalls = new HashSet<Entity>();
        internal readonly Dictionary<int, double> FlameOrbits = new Dictionary<int, double>();
        private readonly Dictionary<Entity, Flight> flights = new Dictionary<Entity, Flight>();
        private readonly List<Entity> circling = new List<Entity>();
        private long clock;
        private bool warned, taken;

        private sealed class Flight
        {
            public long At;
            public int Size;
            public bool Sounded;
        }

        internal static Action<LostHalls> PlaceBossFights = DefaultBossFights;

        protected override void Init()
        {
            LostHallsMapGenerator.Summary summary;
            var map = LostHallsMapGenerator.Generate(mapSeed, out summary, HauntedSentries());
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            PlaceBossFights(this);
        }

        private double HauntedSentries()
        {
            return Modifiers.Has("HAUNTEDHALLS") ? 0.15 : Modifiers.Has("HAUNTEDHALLS_2") ? 0.10 : Modifiers.Has("HAUNTEDHALLS_1") ? 0.05 : 0;
        }

        private static void DefaultBossFights(LostHalls world)
        {
            var s = world.Layout;
            world.Place(LostHallsMapGenerator.Defender, s.DefenderX + .5, s.DefenderY + .5);
            foreach (int[] p in s.Statues) world.Place(LostHallsMapGenerator.Statue, p[0] + .5, p[1] + .5);
            world.Place(LostHallsMapGenerator.Colossus, s.ColossusX + .5, s.ColossusY + .5);
        }

        internal Entity Place(string name, double x, double y)
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(name, out type)) return null;
            var e = Entity.Resolve(Manager, type);
            e.Move((float)x, (float)y);
            EnterWorld(e);
            return e;
        }

        internal void OpenSpawnSide(char side)
        {
            List<int[]> walls;
            if (Layout == null || !Layout.SpawnWalls.TryGetValue(side, out walls)) return;
            foreach (int[] w in walls) ClearTile(w[0], w[1]);
            Layout.SpawnWalls.Remove(side);
        }

        internal char PillarSide(double x, double y)
        {
            char best = ' ';
            double d = double.MaxValue;
            foreach (int[] p in Layout.SpawnPillars)
            {
                double e = (p[0] + .5 - x) * (p[0] + .5 - x) + (p[1] + .5 - y) * (p[1] + .5 - y);
                if (e < d) { d = e; best = (char)p[2]; }
            }
            return best;
        }

        public void OpenBossDoor()
        {
            if (Layout == null) return;
            foreach (int[] w in Layout.BossDoor) ClearTile(w[0], w[1]);
            Layout.BossDoor.Clear();
        }

        private void ClearTile(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || Map[x, y].ObjType == 0) return;
            var open = Map[x, y].Clone();
            open.ObjType = 0;
            open.ObjectDesc = null;
            Map[x, y] = open;
        }

        internal override bool SeenPastFloorFill(Entity entity) { return SealWalls.Contains(entity); }

        public override int EnterWorld(Entity entity)
        {
            int id = base.EnterWorld(entity);
            if (entity.ObjectDesc != null && entity.ObjectDesc.ObjectId == "LH Evil Spirit 2")
            {
                flights[entity] = new Flight { At = clock, Size = entity.Size };
                SeenEverywhere.Add(entity);
            }
            return id;
        }

        public override void Tick(RealmTime time)
        {
            clock = time.tickTimes;
            base.Tick(time);
            if (flights.Count > 0) Fly(time.tickTimes);
            if (ThirdFlameAt >= 0) TitanClock(time.tickTimes);
        }

        private void Fly(long now)
        {
            foreach (var kv in new List<KeyValuePair<Entity, Flight>>(flights))
            {
                Entity e = kv.Key;
                Flight f = kv.Value;
                if (e.Owner != this)
                {
                    flights.Remove(e);
                    SeenEverywhere.Remove(e);
                    continue;
                }
                if (!f.Sounded)
                {
                    f.Sounded = true;
                    foreach (var p in Players.Values)
                        if ((p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y) <= SightRadius * SightRadius)
                            p.Client.SendPacket(new PlaySoundPacket { OwnerId = e.Id, SoundId = 0 });
                }
                long age = now - f.At;
                if (age >= FlameFlightMs)
                {
                    flights.Remove(e);
                    SeenEverywhere.Remove(e);
                    LeaveWorld(e);
                    FlameArrives(now);
                    continue;
                }
                int size = age <= ShrinkFromMs ? f.Size : Math.Max(0, (int)(f.Size - f.Size * ShrinkPerSecond / 100.0 * (age - ShrinkFromMs) / 1000));
                if (size != e.Size)
                {
                    e.Size = size;
                    e.UpdateCount++;
                }
            }
        }

        private void TitanClock(long now)
        {
            long since = now - ThirdFlameAt;
            if (!warned && since >= WarnMs)
            {
                warned = true;
                Entity t = Titan();
                if (t != null) Cult.Say(t, "I will not allow you to bring this calamity onto the world!", LineBubble);
            }
            if (!taken && since >= AbsorbMs)
            {
                taken = true;
                foreach (var e in circling)
                {
                    SeenEverywhere.Remove(e);
                    if (e.Owner == this) LeaveWorld(e);
                }
                circling.Clear();
            }
        }

        private Entity Titan()
        {
            foreach (var e in Enemies.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == TitanName) return e;
            return null;
        }

        internal void FlameArrives(long now)
        {
            if (Layout == null || Flames >= FlamesNeeded) return;
            var flame = Place("LH Evil Spirit 3", Layout.TitanX + .5, Layout.TitanY + .5);
            if (flame != null)
            {
                FlameOrbits[flame.Id] = FlameRadius[Flames];
                SeenEverywhere.Add(flame);
                circling.Add(flame);
            }
            Flames++;
            if (Flames == FlamesNeeded)
            {
                ThirdFlameAt = now;
                Place("AgnoziedMarker", Layout.TitanX + .5, Layout.TitanY + .5);
                Entity t = Titan();
                if (t != null) Cult.Say(t, "I..", LineBubble);
            }
        }

        internal void TitanDied()
        {
            if (CultOpen || Layout == null) return;
            CultOpen = true;
            ushort locked;
            if (Manager.GameData.IdToObjectType.TryGetValue(LostHallsMapGenerator.CultLocked, out locked))
                foreach (var e in new List<Entity>(StaticObjects.Values))
                    if (e.ObjectType == locked) LeaveWorld(e);
            foreach (var e in new List<Entity>(Enemies.Values))
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == "AgnoziedMarker") LeaveWorld(e);
            Place(LostHallsMapGenerator.CultOpen, Layout.CultX + .5, Layout.CultY + .5);
        }

        internal SortedDictionary<string, int> Alive()
        {
            var alive = new SortedDictionary<string, int>();
            foreach (var e in Enemies.Values)
            {
                if (e.ObjectDesc == null) continue;
                int n;
                alive.TryGetValue(e.ObjectDesc.ObjectId, out n);
                alive[e.ObjectDesc.ObjectId] = n + 1;
            }
            return alive;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new LostHalls());
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
