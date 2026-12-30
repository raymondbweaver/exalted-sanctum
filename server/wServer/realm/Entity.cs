using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Xml.Linq;
using log4net;
using wServer.logic;
using wServer.realm.entities;
using db;

namespace wServer.realm
{
    public partial class Entity : IProjectileOwner, ICollidable<Entity>, IDisposable
    {
        private const int EFFECT_COUNT = 64;
        private static readonly ILog log = LogManager.GetLogger(typeof (Entity));

        private readonly ObjectDesc desc;
        private readonly int[] effects;
        private Position[] posHistory;
        private bool hasHistory;
        private Projectile[] projectiles;
        private static readonly Projectile[] NoShots = new Projectile[256];
        private const int HistoryLength = 32;
        public bool isDead = false;
        private byte posIdx;
        protected byte projectileId;
        private bool stateEntry;
        private State stateEntryCommonRoot;
        private Dictionary<object, object> states;
        private bool tickingEffects;

        protected Entity(RealmManager manager, ushort objType)
        {
            ObjectType = objType;
            Name = "";
            Size = 100;
            Manager = manager;

            manager.GameData.ObjectDescs.TryGetValue(ObjectType, out desc);
            if (desc != null && desc.Class != "Wall" && desc.SizeStep == 0 && desc.MinSize <= 0) Size = desc.MinSize;
            if (desc != null && (desc.Player || desc.Enemy))
            {
                hasHistory = true;
                effects = new int[EFFECT_COUNT];
            }
            manager.Behaviors.ResolveBehavior(this);
        }

        public RealmManager Manager { get; private set; }

        public ObjectDesc ObjectDesc
        {
            get { return desc; }
        }

        public World Owner { get; internal set; }

        public int UpdateCount { get; set; }

        public ushort ObjectType { get; private set; }
        public int Id { get; internal set; }
        public string Name { get; set; }
        public int Size { get; set; }
        public ConditionEffects ConditionEffects { get; set; }
        public int ConditionWord2;

        public IDictionary<object, object> StateStorage
        {
            get
            {
                if (states == null) states = new Dictionary<object, object>();
                return states;
            }
        }

        public State CurrentState { get; private set; }
        public float X { get; private set; }
        public float Y { get; private set; }
        internal float AimX, AimY;
        internal long AimAt = -1000000;

        public CollisionNode<Entity> CollisionNode { get; set; }
        public CollisionMap<Entity> Parent { get; set; }

        Entity IProjectileOwner.Self
        {
            get { return this; }
        }

        Projectile[] IProjectileOwner.Projectiles
        {
            get { return projectiles ?? NoShots; }
        }

        public bool IsValid()
        {
            return (this != null && Owner != null);
        }

        public Entity Move(float x, float y)
        {
            if (HeadStarting) return this;
            if (Owner != null && !(this is Projectile) &&
                (!(this is StaticObject) || (this as StaticObject).Hittestable))
                (this is Pet ? Owner.PetsCollision :
                 this is Enemy || (this is StaticObject && !World.OnPlayerSide(this)) ? Owner.EnemiesCollision : Owner.PlayersCollision)
                    .Move(this, x, y);
            if (Owner != null && Manager?.Logic != null && !(this is Projectile))
            {
                long tick = Manager.Logic.globalTime.tickCount;
                if (movedTick != tick) { movedTick = tick; tickFromX = X; tickFromY = Y; }
            }
            X = x;
            Y = y;
            return this;
        }

        private long movedTick = -1;
        internal long BornTurn = -1;
        internal bool Still;
        private float tickFromX, tickFromY;
        public Position ShotOrigin
        {
            get
            {
                bool moved = Manager?.Logic != null && movedTick == Manager.Logic.globalTime.tickCount;
                return moved ? new Position { X = tickFromX, Y = tickFromY } : new Position { X = X, Y = Y };
            }
        }
        protected virtual void ExportStats(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.Name] = Name ?? "";
            stats[StatsType.Size] = StatBox.Int(Size);
            stats[StatsType.Effects] = StatBox.Int(ExaltedSanctum.Protocol.ConditionWords.Word0((ulong) ConditionEffects));
            stats[StatsType.Effects2] = StatBox.Int(ExaltedSanctum.Protocol.ConditionWords.Word1((ulong) ConditionEffects));
            stats[StatsType.Effects3] = StatBox.Int(ConditionWord2);
            if (PresentationStyle != null)
            {
                if (!ReferenceEquals(styleHashOf, PresentationStyle)) { styleHashOf = PresentationStyle; styleHash = StyleHash(PresentationStyle); }
                stats[StatsType.PresentationStyle] = styleHash;
                stats[StatsType.PresentationStyleTime] = StatBox.Int((int) PresentationStyleTime);
            }
        }

        public string PresentationStyle { get; private set; }
        private string styleHashOf; private object styleHash;
        public long PresentationStyleTime { get; private set; }

        public void SetPresentationStyle(string style, RealmTime time)
        {
            if (PresentationStyle == style) return;
            PresentationStyle = style;
            PresentationStyleTime = time.tickTimes;
            UpdateCount++;
        }

        public static int StyleHash(string id)
        {
            uint h = 2166136261;
            foreach (var b in System.Text.Encoding.UTF8.GetBytes(id ?? ""))
            {
                h ^= b;
                h *= 16777619;
            }
            return (int) h;
        }

        public virtual void Dispose()
        {
            Manager = null;
            Owner = null;
            Name = null;
            states = null;
            CurrentState = null;
            CollisionNode = null;
            Parent = null;
            projectiles = null;
            posHistory = null;
            hasHistory = false;
            sharedStats = null;
            sharedAt = null;
            sharedWhole = null;
            sharedChanged = null;
            sharedChangedStats = null;
        }

        protected virtual void ExportOwnStats(IDictionary<StatsType, object> stats)
        {
        }

        protected virtual void ExportViewerStats(Player viewer, IDictionary<StatsType, object> stats)
        {
        }

        public ObjectDef ToDefinition(Player requester = null)
        {
            int count = UpdateCount;
            bool shared = SendPhase && requester != null && requester != this && !HasViewerStats && Manager?.Logic != null;
            var stats = shared ? WholeShared(Manager.Logic.globalTime.tickCount) : ExportStats(requester == this, requester);
            if (requester != null)
            {
                StatRecord old;
                if (requester.oldStats.TryGetValue(this, out old)) requester.FreeRecord(old);
                var prev = requester.NewRecord();
                prev.SentUpdate = count;
                prev.EnsureCapacity(stats.Stats.Length);
                foreach (var kv in stats.Stats) prev[kv.Key] = kv.Value;
                if (shared) prev.Version = sharedVersion;
                requester.oldStats[this] = prev;
            }
            return new ObjectDef
            {
                ObjectType = ObjectType,
                Stats = stats
            };
        }

        public virtual void Init(World owner)
        {
            Owner = owner;
        }

        public virtual void Tick(RealmTime time)
        {
            if (this is Projectile || Owner == null) return;
            if (CurrentState != null && Owner != null
                && !HasConditionEffect(ConditionEffects.Stasis) && !HasConditionEffect(ConditionEffects.Petrified))
            {
                long b0 = System.Diagnostics.Stopwatch.GetTimestamp();
                var outer = behaviourHost;
                behaviourHost = this;
                try { TickState(time); }
                finally { behaviourHost = outer; }
                TickProfile.Behaviours += System.Diagnostics.Stopwatch.GetTimestamp() - b0;
            }
            if (hasHistory)
            {
                if (posHistory == null) posHistory = new Position[HistoryLength];
                posHistory[posIdx++ % HistoryLength] = new Position {X = X, Y = Y};
            }
            if (effects != null)
                ProcessConditionEffects(time);
        }

        public Position? TryGetHistory(long timeAgo)
        {
            if (posHistory == null) return null;
            long tickPast = Math.Max(1, timeAgo / Manager.Logic.MsPT);
            if (tickPast > HistoryLength - 2) return null;
            var p = posHistory[(byte) (posIdx - 1 - tickPast) % HistoryLength];
            return p.X == 0 && p.Y == 0 ? (Position?) null : p;
        }

        public static Entity Resolve(RealmManager manager, string name)
        {
            ushort id;
            if (!manager.GameData.IdToObjectType.TryGetValue(name, out id))
                return null;
            return Resolve(manager, id);
        }

        public static Entity Resolve(RealmManager manager, ushort id)
        {
            XElement node = manager.GameData.ObjectTypeToElement[id];
            string type = node.Element("Class").Value;
            switch (type)
            {
                case "Projectile":
                    throw new Exception("Projectile should not instantiated using Entity.Resolve");
                case "Sign":
                    return new Sign(manager, id);
                case "Beacon":
                    return new TeleportBeacon(manager, id);
                case "Wall":
                case "DoubleWall":
                    return new Wall(manager, id, node);
                case "ConnectedWall":
                case "CaveWall":
                    return new ConnectedObject(manager, id);
                case "GameObject":
                    if (node.Element("Crier") != null) return new Crier(manager, id);
                    if (node.Element("Enemy") != null && node.Element("Invincible") != null) return new Enemy(manager, id);
                    if (node.Element("Enemy") != null && node.Element("TrackLoot") != null) return new Enemy(manager, id);
                    return new StaticObject(manager, id, StaticObject.GetHP(node), true, false, true);
                case "MoneyChanger":
                case "NameChanger":
                case "BloodRitualSwitcher":
                case "SeasonalitySwitcher":
                case "YardUpgrader":
                case "ReskinVendor":
                case "PetUpgrader":
                case "QuestRewards":
                case "DailyLoginRewards":
                case "Stalagmite":
                    return new StaticObject(manager, id, StaticObject.GetHP(node), true, false, true);
                case "InformationBoard":
                case "MysteryBoxGround":
                case "MarketplaceGround":
                case "GuildRegister":
                case "GuildChronicle":
                case "GuildBoard":
                case "SpiderWeb":
                    return new StaticObject(manager, id, null, false, false, false);
                case "Container":
                case "VaultContainer":
                case "VaultGiftContainer":
                case "VaultForgeContainer":
                    return new Container(manager, id);
                case "Player":
                    throw new Exception("Player should not instantiated using Entity.Resolve");
                case "InteractiveInfoObject":
                    if (node.Element("Enemy") == null) return new StaticObject(manager, id, null, false, false, false);
                    return new Enemy(manager, id);
                case "Character":
                    return new Enemy(manager, id);
                case "Portal":
                case "GuildHallPortal":
                    return new Portal(manager, id, null);
                case "Merchant":
                    return new Merchant(manager, id);
                case "GuildMerchant":
                    return new GuildMerchant(manager, id);
                default:
                    log.WarnFormat("Not supported type: {0}", type);
                    return new Entity(manager, id);
            }
        }

        public ObjectStats ExportStats(bool own = false, Player viewer = null)
        {
            var currentStats = scratchWhole ?? (scratchWhole = new StatSheet());
            currentStats.Clear();
            ExportStats(currentStats);
            if (own) ExportOwnStats(currentStats);
            if (viewer != null) ExportViewerStats(viewer, currentStats);
            return new ObjectStats
            {
                Id = Id,
                Position = new Position { X = X, Y = Y },
                Stats = currentStats.ToArray()
            };
        }

        public ObjectStats ExportStats(Player player)
        {
            StatRecord prev;
            player.oldStats.TryGetValue(this, out prev);
            return ExportStats(player, prev);
        }

        internal ObjectStats ExportStats(Player player, StatRecord prev)
        {
            if (!ParallelStats) return ExportStatsCore(player, prev);
            lock (LazyInitializer.EnsureInitialized(ref statsGate)) return ExportStatsCore(player, prev);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
