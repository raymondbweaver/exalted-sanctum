using db;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using log4net;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;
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

        internal virtual string ArrivalRefusal(Player player, float x, float y) { return null; }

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

        public static bool OnPlayerSide(Entity entity)
        {
            return entity is Decoy || entity is Creep;
        }
        public void Dispose()
        {
            if (pluginPeaks != null) pluginPeaks.Tell();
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

        public IntPoint GetRandomTile(TileRegion region)
        {
            if (!Map.Regions.ContainsKey(region))
                return new IntPoint(0, 0);
            var rand = wServer.logic.Behavior.Random;
            List<IntPoint> tiles = Map.Regions[region];
            return tiles[rand.Next(0, tiles.Count)];
        }

        public void BroadcastPacket(Packet pkt, Player exclude)
        {
            var volley = pkt as MultiShootPacket;
            if (volley != null) { BroadcastShot(volley, exclude); return; }
            foreach (var i in Players)
                if (i.Value != exclude)
                    i.Value.Client.SendPacket(pkt);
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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
