using db;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using log4net;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;
using static wServer.networking.svrPackets.MapInfoPacket;

namespace wServer.realm
{
    public abstract partial class World: IDisposable
    {
        public const int TUT_ID = -1;
        public const int NEXUS_ID = -2;
        public const int RAND_REALM = -3;
        public const int VAULT_ID = -5;
        public const int TEST_ID = -6;
        public const int GUILD_ID = -7;
        public const int SHOP_ID = -8;

        public const int ABYSS = -11;
        public const int MARKET_ID = -12;
        public const int CLAND_ID = -19;
        public const int SHAITAN_ID = -32;
        public const int SHATTERS_ID = -33;
        public const int PET_YARD_ID = -36;
        public const int DAILY_QUEST_ID = -37;
        private static readonly ILog log = LogManager.GetLogger(typeof (World));
        public bool dungeon = false;
        private int entityInc;
        private RealmManager manager;
        public bool FloorFillSight = false;
        public bool LineSight = false;
        public bool KeepSentWalls = false;
        internal readonly ConcurrentDictionary<int, int> SightBlockers = new ConcurrentDictionary<int, int>();
        public int SightRadius = 15;
        public const int ExtendedSightRadius = 25;
        public const int MaxViewRadius = 38;
        public const int ActiveRadius = 30;
        protected virtual float ActiveReach { get { return ActiveRadius; } }
        private const int LargeWorld = 1024;
        internal float ActiveNear;
        internal int ActiveFull, ActiveSlow, ActiveViews;
        public bool RescanOnMapChange = false;
        public bool Petless = false;

        protected World()
        {
            ConMessage = "";
            Players = new ConcurrentDictionary<int, Player>();
            Enemies = new ConcurrentDictionary<int, Enemy>();
            Quests = new ConcurrentDictionary<int, Enemy>();
            BarBosses = new ConcurrentDictionary<int, Enemy>();
            Pets = new ConcurrentDictionary<int, Entity>();
            Projectiles = new ConcurrentDictionary<long, Projectile>();
            StaticObjects = new ConcurrentDictionary<int, StaticObject>();
            Timers = new List<WorldTimer>();
            ExtraXML = Empty<string>.Array;
            AllowTeleport = true;
            AllowNexus = true;
            AllowAbilityTeleport = true;
            ShowDisplays = true;
            SetMusic("Overworld");
        }

        public bool IsLimbo { get; protected set; }

        public virtual bool IsPrivate { get { return false; } }

        [ThreadStatic] internal static Player Opener;

        public virtual bool TakesModifiers { get { return !IsPrivate && !IsLimbo; } }

        internal virtual bool Advanced { get { return false; } }

        internal virtual void ChangeLoot(System.Collections.Generic.IList<wServer.logic.loot.LootDef> rows) { }

        protected virtual bool TakesPromotedMap { get { return true; } }

        internal virtual bool EventBossesOnMinimap { get { return false; } }

        protected virtual bool NeverDisposed { get { return IsLimbo; } }

        protected virtual bool QuarantinedOnTickError { get { return true; } }

        internal void TakeOpenersModifiers(Player opener)
        {
            if (opener == null || opener.Manager == null || Modifiers.Text.Length > 0 || !TakesModifiers) return;
            Modifiers = opener.Manager.TakeNextDungeonModifiers(opener.AccountId);
        }

        public RealmManager Manager
        {
            get { return manager; }
            internal set
            {
                manager = value;
                if (manager != null)
                {
                    TakeOpenersModifiers(Opener);
                    Init();
                }
            }
        }

        public int Id { get; internal set; }
        public volatile bool Building;
        public string Name { get; protected set; }
        public string ConMessage { get; protected set; }
        public DungeonModifiers Modifiers = DungeonModifiers.None;
        public string[] Music { get; set; }
        public Weather Weather { get; protected set; }
        public string[] DefaultMusic { get; set; }

        public System.Collections.Generic.HashSet<string> EnteredWith { get; } = new System.Collections.Generic.HashSet<string>();
        public ConcurrentDictionary<int, Player> Players { get; private set; }
        internal int PlayersVersion;
        private int playerCount;
        public int PlayerCount { get { return Volatile.Read(ref playerCount); } }
        public ConcurrentDictionary<int, Enemy> Enemies { get; private set; }
        public int HeroesOfOryx { get { return Volatile.Read(ref heroesOfOryx); } }
        private int heroesOfOryx;
        public ConcurrentDictionary<int, Entity> Pets { get; private set; }
        public ConcurrentDictionary<long, Projectile> Projectiles { get; private set; }
        public static long ShotKey(int ownerId, byte bulletId) { return (long)ownerId << 8 | bulletId; }
        public ConcurrentDictionary<int, StaticObject> StaticObjects { get; private set; }
        public ConcurrentDictionary<int, StaticObject> AgingBags { get; } = new ConcurrentDictionary<int, StaticObject>();
        internal readonly ConcurrentDictionary<int, StaticObject> PlayerSideStatics = new ConcurrentDictionary<int, StaticObject>();
        public ConcurrentDictionary<int, TeleportBeacon> Beacons { get; } = new ConcurrentDictionary<int, TeleportBeacon>();
        public TeleportBeacon[] BeaconArray { get { return beaconArray; } }
        private volatile TeleportBeacon[] beaconArray = new TeleportBeacon[0];
        internal object RealmPlatforms;
        public readonly MoveBlockers Blockers = new MoveBlockers();
        private WorldMoveMap moveMap;
        public WorldMoveMap MoveMap { get { return moveMap ?? (moveMap = new WorldMoveMap(this)); } }
        public List<WorldTimer> Timers { get; private set; }
        public int Background { get; protected set; }
        public int Difficulty { get; protected set; }

        public CollisionMap<Entity> EnemiesCollision { get; private set; }
        public CollisionMap<Entity> PlayersCollision { get; private set; }
        public CollisionMap<Entity> PetsCollision { get; private set; }

        public bool AllowTeleport { get; protected set; }
        public bool ShowDisplays { get; protected set; }
        public string[] ExtraXML { get; protected set; }
        public bool AllowNexus { get; protected set; }
        public bool AllowAbilityTeleport { get; protected set; }

        public Wmap Map { get; private set; }
        public ConcurrentDictionary<int, Enemy> Quests { get; private set; }

        public ConcurrentDictionary<int, Enemy> BarBosses { get; private set; }

        public bool disposable { get; private set; }
        public int RemovalMS { get; private set; }
        public bool isDisposing { get; set; }

        public virtual World GetInstance(Client client)
        {
            return null;
        }

        public virtual object ReadInstance(db.Database db, Client client)
        {
            return null;
        }

        public const ushort PlayerBarrier = 0x987;

        public bool IsPassable(int x, int y, bool enemy = true, bool moving = false)
        {
            bool step = enemy && moving;
            if (step ? Blockers.EnemyOccupied(x, y) : Blockers.Occupied(x, y) || enemy && Blockers.EnemyOccupied(x, y)) return false;
            WmapTile tile = Map[x, y];
            ObjectDesc desc;
            bool hasObject = Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out desc);
            if (enemy && tile.ObjType == PlayerBarrier) hasObject = false;
            return Passability.Passable(Manager.GameData.Tiles[tile.TileId].NoWalk, hasObject, hasObject && desc.Static,
                hasObject && (step ? Passability.Occupies(desc.OccupySquare, desc.EnemyOccupySquare, desc.FullOccupy, desc.Class, desc.Enemy && desc.MaxHP > 0, true)
                    : desc.OccupySquare || desc.EnemyOccupySquare || desc.FullOccupy),
                hasObject && desc.BlockEnemyMovement, enemy);
        }

        public int GetNextEntityId()
        {
            return Interlocked.Increment(ref entityInc);
        }

        public void SwitchMusic(params string[] music)
        {
            if (music.Length == 0)
                Music = DefaultMusic;
            else
                Music = music;
            BroadcastPacket(new SwitchMusicPacket
            {
                Music = Music[new wRandom().Next(0, Music.Length)]
            }, null);
        }

        internal bool AwaitsLogin()
        {
            var m = Manager;
            if (m == null) return false;
            foreach (var c in m.Clients.Values)
                if (c.targetInstance == this && c.Player == null && c.Stage != ProtocalStage.Disconnected) return true;
            return false;
        }

        public void SetRemovalMS(int ms)
        {
            RemovalMS = ms;
        }

        public void SetMusic(params string[] music)
        {
            Music = music;
            DefaultMusic = music;
        }

        public string GetMusic(wRandom rand = null)
        {
            if (Music.Length == 0)
                return "null";
            if (rand == null)
                rand = new wRandom();
            return Music[rand.Next(0, Music.Length)];
        }

        private readonly object deleteLock = new object();

        public bool Delete()
        {
            lock (deleteLock)
            {
                if (Players.Count > 0) return false;
                Id = 0;
            }
            Map = null;
            Players = null;
            Enemies = null;
            Projectiles = null;
            StaticObjects = null;
            return true;
        }

        protected virtual void Init() { }

        public virtual void TileEvent(Player player, WmapTile tile) { }

        public string MapName { get; protected set; }

        protected void FromWorldMap(Stream dat)
        {
            var loadWatch = System.Diagnostics.Stopwatch.StartNew();
            if (dat == null) throw new InvalidOperationException(string.Format("{0}: map {1} not found (not embedded or misnamed)", Name, MapName ?? GetType().Name));
            Map = new Wmap(Manager.GameData);
            entityInc = 0;
            try { entityInc += Map.Load(dat, 0); }
            catch (KeyNotFoundException e) { throw new InvalidOperationException(string.Format("{0}: map {1}: {2}", Name, MapName ?? GetType().Name, e.Message), e); }

            int w = Map.Width, h = Map.Height;
            EnemiesCollision = new CollisionMap<Entity>(0, w, h);
            PlayersCollision = new CollisionMap<Entity>(1, w, h);
            PetsCollision = new CollisionMap<Entity>(1, w, h);

            Projectiles.Clear();
            StaticObjects.Clear();
            PlayerSideStatics.Clear();
            Blockers.Clear();
            Enemies.Clear();
            heroesOfOryx = 0;
            Players.Clear();
            PlayersVersion++;
            playerCount = 0;
            Pets.Clear();
            foreach (Entity i in Map.InstantiateEntities(Manager))
            {
                EnterWorld(i);
            }
            CheckDisposable();
            log.InfoFormat("World {0}({1}) {2} map '{3}' loaded: {4}x{5}, {6} enemies, {7} objects, {8} ms",
                Id, Name, GetType().Name, MapName ?? "?", w, h, Enemies.Count, StaticObjects.Count, loadWatch.ElapsedMilliseconds);
        }

        public static bool OnPlayerSide(Entity entity)
        {
            return entity is Decoy || entity is Creep;
        }

        private static readonly HashSet<string> seenEverywhereIds = new HashSet<string> { "Limon Element 1", "Limon Element 2", "Limon Element 3", "Limon Element 4" };
        private readonly List<Entity> seenEverywhere = new List<Entity>();
        public List<Entity> SeenEverywhere { get { return seenEverywhere; } }

        private const float FarThinkReach = 80;
        private static readonly HashSet<string> farThinkerIds = new HashSet<string>
        {
            "Towering Perfection", "Tower Top", "Tower Bottom", "Tower Red Cube", "Tower Yellow Cube", "Tower Green Cube", "Tower Blue Cube", "Tower Pattern",
            "AI Alien UFO", "AI Alien UFO Laser Spawner", "AI Alien UFO Bomb"
        };
        private readonly ConcurrentDictionary<int, Entity> farThinkers = new ConcurrentDictionary<int, Entity>();

        private bool PlayerWithinFarReach(Entity e)
        {
            foreach (var p in Players)
            {
                float dx = p.Value.X - e.X, dy = p.Value.Y - e.Y;
                if (dx * dx + dy * dy < FarThinkReach * FarThinkReach) return true;
            }
            return false;
        }

        internal virtual bool SeenPastFloorFill(Entity entity) { return false; }

        public virtual int EnterWorld(Entity entity)
        {
            entity.BornTurn = EntityTurn;
            if (entity is Player)
            {
                entity.Id = GetNextEntityId();
                entity.Init(this);
                if (Players.TryAdd(entity.Id, entity as Player)) Interlocked.Increment(ref playerCount);
                PlayersVersion++;
                PlayersCollision.Insert(entity);
                SpawnEntity(entity);
                if (entity.Owner.Petless)
                    (entity as Player).Client.SendPacket(new TypedNotificationPacket { Type = NoticeType.Error, Text = "Pets are not allowed in the current map." });
                log.InfoFormat("Entered: {0} ({1} players here)", (entity as Player).Client.Describe(), Players.Count);
            }
            else if (entity is Pet)
            {
                entity.Id = GetNextEntityId();
                entity.Init(this);
                Pets.TryAdd(entity.Id, entity);
                PetsCollision.Insert(entity);
            }
            else if (entity is Enemy)
            {
                entity.Id = GetNextEntityId();
                entity.Init(this);
                if (Enemies.TryAdd(entity.Id, entity as Enemy) && Oryx.IsHeroOfOryx(entity.ObjectDesc)) Interlocked.Increment(ref heroesOfOryx);
                EnemiesCollision.Insert(entity);
                BlockSight(entity, 1);
                if (farThinkerIds.Contains(entity.ObjectDesc.ObjectId)) farThinkers.TryAdd(entity.Id, entity);
                if (entity.ObjectDesc.Quest)
                    Quests.TryAdd(entity.Id, entity as Enemy);
                if (entity.ObjectDesc.HealthBarBoss)
                    BarBosses.TryAdd(entity.Id, entity as Enemy);
                if (seenEverywhereIds.Contains(entity.ObjectDesc.ObjectId)) seenEverywhere.Add(entity);
                else if (entity.ObjectDesc.Encounter && EventBossesOnMinimap)
                {
                    seenEverywhere.Add(entity);
                    log.InfoFormat("Event boss {0} ({1}) at {2},{3} is sent from anywhere", entity.ObjectDesc.ObjectId, entity.Id, (int)entity.X, (int)entity.Y);
                }
            }
            else if (entity is Projectile)
            {
                entity.Init(this);
                var prj = entity as Projectile;
                Projectiles[ShotKey(prj.ProjectileOwner.Self.Id, prj.ProjectileId)] = prj;
            }
            else if (entity is StaticObject)
            {
                entity.Id = GetNextEntityId();
                entity.Init(this);
                StaticObjects.TryAdd(entity.Id, entity as StaticObject);
                if (entity is Container && ((StaticObject)entity).Dying) AgingBags.TryAdd(entity.Id, (StaticObject)entity);
                if (entity is TeleportBeacon && Beacons.TryAdd(entity.Id, entity as TeleportBeacon)) beaconArray = Beacons.Values.ToArray();
                Blockers.Add(entity);
                BlockSight(entity, 1);
                if (OnPlayerSide(entity))
                {
                    PlayersCollision.Insert(entity);
                    PlayerSideStatics.TryAdd(entity.Id, (StaticObject)entity);
                }
                else
                    EnemiesCollision.Insert(entity);
            }
            RevealTreasure(entity);
            return entity.Id;
        }

        private void BlockSight(Entity entity, int add)
        {
            if (entity.ObjectDesc == null || !entity.ObjectDesc.BlocksSight) return;
            int key = (int)entity.X << 16 | (ushort)(int)entity.Y;
            int n = SightBlockers.AddOrUpdate(key, add, (k, v) => v + add);
            if (n <= 0) SightBlockers.TryRemove(key, out n);
        }

        public virtual void LeaveWorld(Entity entity)
        {
            if (entity == null) return;
            (entity as Enemy)?.FireBeforeLeaving();
            seenEverywhere.Remove(entity);
            Entity farGone;
            if (entity is Enemy) farThinkers.TryRemove(entity.Id, out farGone);
            HideTreasure(entity);

            if (entity is Player)
            {
                Player dummy;
                PlayersVersion++;
                if (Players.TryRemove(entity.Id, out dummy))
                {
                    Interlocked.Decrement(ref playerCount);
                    log.InfoFormat("Left: {0} ({1} players left); walk: {2}", dummy.Client?.Describe() ?? dummy.Name, Players.Count, dummy.WalkSummary);
                }
                PlayersCollision.Remove(entity);
            }
            else if (entity is Pet)
            {
                Entity dummy;
                Pets.TryRemove(entity.Id, out dummy);
                PetsCollision.Remove(entity);
            }
            else if (entity is Enemy)
            {
                Enemy dummy;
                if (Enemies.TryRemove(entity.Id, out dummy))
                {
                    BlockSight(entity, -1);
                    if (Oryx.IsHeroOfOryx(entity.ObjectDesc)) Interlocked.Decrement(ref heroesOfOryx);
                }
                EnemiesCollision.Remove(entity);
                if (entity.ObjectDesc.Quest)
                    Quests.TryRemove(entity.Id, out dummy);
                if (entity.ObjectDesc.HealthBarBoss)
                    BarBosses.TryRemove(entity.Id, out dummy);
            }
            else if (entity is Projectile)
            {
                var p = entity as Projectile;
                Projectiles.TryRemove(ShotKey(p.ProjectileOwner.Self.Id, p.ProjectileId), out p);
            }
            else if (entity is StaticObject)
            {
                StaticObject dummy;
                AgingBags.TryRemove(entity.Id, out dummy);
                if (StaticObjects.TryRemove(entity.Id, out dummy))
                {
                    Blockers.Remove(entity);
                    BlockSight(entity, -1);
                }
                TeleportBeacon beacon;
                if (Beacons.TryRemove(entity.Id, out beacon)) beaconArray = Beacons.Values.ToArray();
                if (OnPlayerSide(entity))
                {
                    PlayersCollision.Remove(entity);
                    PlayerSideStatics.TryRemove(entity.Id, out dummy);
                }
                else
                    EnemiesCollision.Remove(entity);
            }
            entity.Owner = null;
            entity.Dispose();
        }
        public void Dispose()
        {
            Players.Clear();
            PlayersVersion++;
            playerCount = 0;
            Enemies.Clear();
            heroesOfOryx = 0;
            Quests.Clear();
            BarBosses.Clear();
            Pets.Clear();
            Projectiles.Clear();
            Entity.ForgetRetiredShots(this);
            StaticObjects.Clear();
            PlayerSideStatics.Clear();
            Blockers.Clear();
            Timers.Clear();
        }

        public Entity GetEntity(int id)
        {
            Player ret1;
            if (Players.TryGetValue(id, out ret1)) return ret1;
            Enemy ret2;
            if (Enemies.TryGetValue(id, out ret2)) return ret2;
            StaticObject ret3;
            if (StaticObjects.TryGetValue(id, out ret3)) return ret3;
            return null;
        }

        public IntPoint GetRandomTile(TileRegion region)
        {
            if (!Map.Regions.ContainsKey(region))
                return new IntPoint(0, 0);
            var rand = wServer.logic.Behavior.Random;
            List<IntPoint> tiles = Map.Regions[region];
            return tiles[rand.Next(0, tiles.Count)];
        }

        public virtual void SpawnEntity(Entity entity)
        {
            IntPoint tile = GetRandomTile(TileRegion.Spawn);
            entity.Move(tile.X + 0.5f, tile.Y + 0.5f);
        }

        public virtual void RemoveEntity(Entity entity)
        {
            entity.Move(-1, -1);
        }

        public Player GetUniqueNamedPlayer(string name)
        {
            foreach (var i in Players)
            {
                if (i.Value.NameChosen && i.Value.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase))
                    return i.Value;
            }
            return null;
        }

        public void BroadcastPacket(Packet pkt, Player exclude)
        {
            var volley = pkt as MultiShootPacket;
            if (volley != null) { BroadcastShot(volley, exclude); return; }
            foreach (var i in Players)
                if (i.Value != exclude)
                    i.Value.Client.SendPacket(pkt);
        }

        public void BroadcastPackets(IEnumerable<Packet> pkts, Player exclude)
        {
            foreach (var i in Players)
                if (i.Value != exclude)
                    i.Value.Client.SendPackets(pkts);
        }

        public void CheckDisposable()
        {
            if (NeverDisposed)
            {
                disposable = false;
                return;
            }
            switch (Id)
            {
                case TUT_ID:
                case NEXUS_ID:
                case RAND_REALM:
                case VAULT_ID:
                case PET_YARD_ID:
                case DAILY_QUEST_ID:
                case TEST_ID:
                case GUILD_ID:
                case SHOP_ID:
                case MARKET_ID:
                    disposable = false;
                    break;
                default:
                    disposable = true;
                    break;
            }
        }

        public static long TickedEntities;
        public static Dictionary<object, long[]> PerfTypes { get; } = new Dictionary<object, long[]>(ReferenceEqualityComparer.Instance);
        public static string PerfTypeName(object key) { return key is ObjectDesc d ? d.ObjectId : ((Type) key).Name; }
        private static void PerfByType(Entity e, long ticks)
        {
            object n = (object) e.ObjectDesc ?? e.GetType();
            long[] v;
            if (!PerfTypes.TryGetValue(n, out v)) PerfTypes[n] = v = new long[2];
            v[0] += ticks; v[1]++;
        }
        private readonly List<Entity> activeInner = new List<Entity>(), activeOuter = new List<Entity>();
        public static bool ActivateToView = true;
        private readonly List<CollisionMap<Entity>.ViewReach> viewReach = new List<CollisionMap<Entity>.ViewReach>();

        internal long EntityTurn;
        private bool Unborn(Entity e) { return e.BornTurn == EntityTurn; }

        private void TickEntity(Entity e, RealmTime time)
        {
            TickingEntity = e;
            try { e.Tick(time); }
            catch (Exception ex)
            {
                string n = e.ObjectDesc != null ? e.ObjectDesc.ObjectId : e.GetType().Name;
                RepeatedErrors.Error(log, "tick " + n + " in " + Name + "(" + Id + ")|" + ex.GetType().Name + "|" + ex.Message,
                    "Tick failed for " + n + " (object " + e.Id + ") in " + Name + "(" + Id + ")", ex);
            }
            TickingEntity = null;
        }
        public static long PerfPlayersMs, PerfEnemiesMs, PerfProjectilesMs, PerfProjectileCount;

        private long lastTimers, lastPlayers, lastEnemies, lastProjectiles, lastTopTicks, lastTopTimerTicks;
        private int lastTicked, lastProjectileCount;
        private Entity lastTop;
        private WorldTimer lastTopTimer;
        private void NoteTop(Entity e, long ticks) { if (ticks > lastTopTicks) { lastTopTicks = ticks; lastTop = e; } }
        internal string DescribeLastTick()
        {
            var top = lastTop;
            var timer = lastTopTimer;
            return string.Format("timers {0:F2}, players {1:F2}, enemies {2:F2} ({3} ticked), projectiles {4:F2} ({5}); costliest {6} {7:F2} ms{8}",
                TickProfile.Ms(lastTimers), TickProfile.Ms(lastPlayers), TickProfile.Ms(lastEnemies), lastTicked, TickProfile.Ms(lastProjectiles),
                lastProjectileCount, top == null ? "-" : (top.ObjectDesc != null ? top.ObjectDesc.ObjectId : top.GetType().Name), TickProfile.Ms(lastTopTicks),
                timer != null && TickProfile.Ms(lastTopTimerTicks) >= 1 ? string.Format("; slowest timer {0} {1:F2} ms", timer.What, TickProfile.Ms(lastTopTimerTicks)) : "");
        }

        partial void CheckStaticIds(RealmTime time);

        public virtual void Tick(RealmTime time)
        {
            if (IsLimbo || Quarantined) return;
            CheckStaticIds(time);
            long tTimers = System.Diagnostics.Stopwatch.GetTimestamp();
            lastTimers = lastPlayers = lastEnemies = lastProjectiles = lastTopTicks = lastTopTimerTicks = 0;
            lastTicked = lastProjectileCount = 0;
            lastTop = null;
            lastTopTimer = null;

            if (disposable)
            {
                if (PlayerCount <= 0 && !isDisposing)
                {
                    isDisposing = true;
                    if  (RemovalMS < 25000)
                    {
                        RemovalMS = 25000;
                    }
                    WorldTimer timer = new WorldTimer(RemovalMS, (w, t) =>
                    {
                        if (w.AwaitsLogin()) { w.isDisposing = false; return; }
                        manager.RemoveWorld(w);
                    });
                    Timers.Add(timer);
                }
                else if (isDisposing && PlayerCount >= 1)
                {
                    isDisposing = false;
                }
            }

            if (Timers != null && Timers.Count > 0)
            {
                int present = Timers.Count;
                for (int i = 0; i < present && i < Timers.Count; i++)
                {
                    var timer = Timers[i];
                    long w0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    bool fired;
                    try { fired = timer.Tick(this, time); }
                    catch (Exception ex)
                    {
                        fired = true;
                        RepeatedErrors.Error(log, "timer " + timer.What + " in " + Name + "|" + ex.GetType().Name + "|" + ex.Message,
                            "World timer " + timer.What + " threw in " + Name + "(" + Id + "); the timer is dropped and the world ticks on", ex);
                    }
                    long wd = System.Diagnostics.Stopwatch.GetTimestamp() - w0;
                    if (wd > lastTopTimerTicks) { lastTopTimerTicks = wd; lastTopTimer = timer; }
                    if (fired)
                    {
                        if (i >= Timers.Count) break;
                        Timers.RemoveAt(i);
                        i--; present--;
                    }
                }
            }

            try
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp(), a0 = TickJitter.Allocated();
                lastTimers = t0 - tTimers;
                viewReach.Clear();
                if (PlayerCount > 0)
                    foreach (var i in Players)
                    {
                        long p0 = System.Diagnostics.Stopwatch.GetTimestamp();
                        TickEntity(i.Value, time);
                        NoteTop(i.Value, System.Diagnostics.Stopwatch.GetTimestamp() - p0);
                        if (ActivateToView && i.Value.ViewRadius > SightRadius + 2 && i.Value.Owner == this)
                            viewReach.Add(new CollisionMap<Entity>.ViewReach { X = i.Value.X, Y = i.Value.Y, R = i.Value.ViewRadius });
                    }
                foreach (var i in Pets)
                    if (i.Value is Pet && !Unborn(i.Value)) TickEntity(i.Value, time);
                long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
                PerfPlayersMs += (t1 - t0);
                lastPlayers = t1 - t0;
                TickProfile.PlayerTicks += t1 - t0;
                long a1 = TickJitter.Allocated();
                TickProfile.AllocPlayers += a1 - a0;

                if (isDisposing) return;

                if (EnemiesCollision != null)
                {
                    activeInner.Clear(); activeOuter.Clear();
                    float near = Map != null && Math.Max(Map.Width, Map.Height) >= LargeWorld ? SightRadius + 2 : Math.Max(SightRadius + 2, ActiveReach);
                    for (int v = viewReach.Count - 1; v >= 0; v--)
                        if (viewReach[v].R <= near) viewReach.RemoveAt(v);
                    EnemiesCollision.CollectActive(PlayersCollision, activeInner, activeOuter, near, ExtendedSightRadius + 3, viewReach);
                    int stillInner = 0, stillOuter = 0;
                    for (int k = 0; k < activeInner.Count; k++)
                    {
                        if (activeInner[k].Still) { stillInner++; continue; }
                        if (Unborn(activeInner[k])) continue;
                        long q0 = System.Diagnostics.Stopwatch.GetTimestamp();
                        TickEntity(activeInner[k], time);
                        long qd = System.Diagnostics.Stopwatch.GetTimestamp() - q0;
                        PerfByType(activeInner[k], qd);
                        NoteTop(activeInner[k], qd);
                        lastTicked++;
                        TickedEntities++;
                    }
                    var slow = time;
                    slow.thisTickTimes *= 2; slow.thisTickCounts *= 2;
                    for (int k = 0; k < activeOuter.Count; k++)
                    {
                        var e = activeOuter[k];
                        if (e.Still) { stillOuter++; continue; }
                        if (((e.Id + time.tickCount) & 1) != 0 || Unborn(e)) continue;
                        long q1 = System.Diagnostics.Stopwatch.GetTimestamp();
                        TickEntity(e, slow);
                        long qd = System.Diagnostics.Stopwatch.GetTimestamp() - q1;
                        PerfByType(e, qd);
                        NoteTop(e, qd);
                        lastTicked++;
                        TickedEntities++;
                    }
                    foreach (var i in farThinkers)
                    {
                        var e = i.Value;
                        if (((e.Id + time.tickCount) & 1) != 0 || e.Owner != this || Unborn(e)) continue;
                        if (activeInner.Contains(e) || activeOuter.Contains(e) || !PlayerWithinFarReach(e)) continue;
                        TickEntity(e, slow);
                        lastTicked++;
                        TickedEntities++;
                    }
                    foreach (var i in PlayerSideStatics)
                        if (!Unborn(i.Value)) TickEntity(i.Value, time);
                    ActiveNear = near; ActiveFull = activeInner.Count - stillInner; ActiveSlow = activeOuter.Count - stillOuter; ActiveViews = viewReach.Count;
                }
                else
                {
                    foreach (var i in Enemies)
                        if (!Unborn(i.Value)) TickEntity(i.Value, time);
                    foreach (var i in StaticObjects)
                        if (!Unborn(i.Value)) TickEntity(i.Value, time);
                }
                foreach (var i in AgingBags) i.Value.AgeOutOfSight(time);
                EntityTurn++;
                long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
                PerfEnemiesMs += (t2 - t1);
                lastEnemies = t2 - t1;
                long a2 = TickJitter.Allocated();
                TickProfile.AllocEnemies += a2 - a1;
                foreach (var i in Projectiles)
                    TickEntity(i.Value, time);
                TickProfile.AllocShots += TickJitter.Allocated() - a2;
                lastProjectiles = System.Diagnostics.Stopwatch.GetTimestamp() - t2;
                PerfProjectilesMs += lastProjectiles;
                lastProjectileCount = Projectiles.Count;
                PerfProjectileCount += lastProjectileCount;
            }
            catch (Exception e)
            {
                if (!QuarantinedOnTickError)
                    RepeatedErrors.Error(log, "world tick " + Name + "(" + Id + ")|" + e.GetType().Name + "|" + e.Message,
                        "World tick failed in " + Name + "(" + Id + ")", e);
                else
                    Quarantine(time, e);
            }
            finally
            {
                long s0 = System.Diagnostics.Stopwatch.GetTimestamp();
                if (PlayerCount > 0)
                    foreach (var i in Players)
                    {
                        try { i.Value.Flush(); }
                        catch (Exception e)
                        {
                            RepeatedErrors.Error(log, "tick flush " + Name + "(" + Id + ")|" + e.GetType().Name + "|" + e.Message,
                                "Sending the tick's broadcasts failed in " + Name + "(" + Id + ")", e);
                        }
                    }
                bool parallel = ParallelNewTick.Use(this);
                if (PlayerCount > 0)
                    foreach (var i in Players)
                    {
                        i.Value.DeferNewTick = parallel;
                        try { i.Value.SendTickEnd(); }
                        catch (Exception e)
                        {
                            RepeatedErrors.Error(log, "tick end " + Name + "(" + Id + ")|" + e.GetType().Name + "|" + e.Message,
                                "Sending the tick failed in " + Name + "(" + Id + ")", e);
                        }
                    }
                if (parallel) ParallelNewTick.Run(this);
                networking.NetworkHandler.WorldTickSent();
                long sd = System.Diagnostics.Stopwatch.GetTimestamp() - s0;
                PerfPlayersMs += sd;
                lastPlayers += sd;
            }
        }

        protected void LoadMap(string embeddedResource, MapType type)
        {
            if (embeddedResource == null) return;
            if (MapName == null) MapName = embeddedResource.Replace("wServer.realm.worlds.", "");
            if (TakesPromotedMap && !FolderWorlds.CanBeReplaced(Name)) log.Warn(Name + " loads an embedded map but is not in FolderWorlds' list of replaceable worlds");
            if (LoadPromoted()) return;
            var stream = typeof(RealmManager).Assembly.GetManifestResourceStream(embeddedResource);
            if (stream == null) throw new InvalidOperationException(string.Format("{0}: map resource {1} not found in the wServer assembly (not embedded or misnamed)", Name, embeddedResource));

            switch (type)
            {
                case MapType.Wmap:
                    FromWorldMap(stream);
                    break;
                case MapType.Json:
                    FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, new StreamReader(stream).ReadToEnd())));
                    break;
                default:
                    throw new ArgumentException("Invalid MapType");
            }
        }
        protected virtual bool LoadPromoted()
        {
            if (!TakesPromotedMap || Manager == null) return false;
            var promoted = FolderWorlds.Replacing(Manager, Name);
            if (promoted == null) return false;
            try
            {
                FromWorldMap(new MemoryStream(promoted.Wmap));
                MapName = "maps\\editor\\live\\" + promoted.Map + ".jm";
                return true;
            }
            catch (Exception e)
            {
                log.Error(Name + ": the promoted map " + promoted.Map + " did not load, the built-in map stands in", e);
                return false;
            }
        }

        protected void LoadMap(string json)
        {
            if (MapName == null) MapName = "(json text)";
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, json)));
        }
        public enum MapType
        {
            Wmap,
            Json
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
