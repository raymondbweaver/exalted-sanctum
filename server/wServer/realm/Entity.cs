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
    public class Entity : IProjectileOwner, ICollidable<Entity>, IDisposable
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
            sharedLast = null;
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
            var stats = ExportStats(requester == this, requester);
            if (requester != null)
            {
                StatRecord old;
                if (requester.oldStats.TryGetValue(this, out old)) requester.FreeRecord(old);
                var prev = requester.NewRecord();
                prev.SentUpdate = count;
                prev.EnsureCapacity(stats.Stats.Length);
                foreach (var kv in stats.Stats) prev[kv.Key] = kv.Value;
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

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> switchOutsideSeen = new System.Collections.Concurrent.ConcurrentDictionary<string, byte>();

        public void SwitchToTree(State root)
        {
            if (!stateEntry && CurrentState != null)
                log.Warn("SwitchToTree after the first tick of " + (ObjectDesc != null ? ObjectDesc.ObjectId : GetType().Name));
            CurrentState = null;
            SwitchTo(root);
        }

        public void SwitchTo(State state)
        {
            State origState = CurrentState;
            var enemy = this as Enemy;
            if (enemy != null) enemy.HpAtSwitch = enemy.HP;

            CurrentState = state;
            EnterDeepestState();

            State common = State.CommonParent(origState, CurrentState);
            if (stateEntry) common = stateEntryCommonRoot == null ? null : State.CommonParent(stateEntryCommonRoot, CurrentState);
            if (common == null && origState != null && state != null && State.RootOf(origState) != State.RootOf(state))
            {
                string who = ObjectDesc != null ? ObjectDesc.ObjectId : GetType().Name;
                if (switchOutsideSeen.TryAdd(who + "|" + state.Name, 0))
                    log.Warn("SwitchTo state \"" + state.Name + "\" is outside the state tree of " + who + "; entered whole (logged once per kind)");
            }
            stateEntryCommonRoot = common;
            stateEntry = true;
        }

        private void EnterDeepestState()
        {
            if (CurrentState == null) return;
            while (CurrentState.States.Count > 0)
                CurrentState = CurrentState.States[0];
        }

        public void ExitState(RealmTime time)
        {
            State s = CurrentState;
            while (s != null && s != stateEntryCommonRoot)
            {
                foreach (Behavior i in s.Behaviors)
                    i.OnStateExit(this, time);
                s = s.Parent;
            }
        }

        private int headStartMs;
        private State headStartIn;
        internal bool HeadStarting { get; private set; }

        private void TickState(RealmTime time)
        {
            bool transited = TickStateOnce(time);
            if (headStartMs <= 0) return;
            int left = headStartMs;
            State within = headStartIn;
            headStartMs = 0;
            headStartIn = null;
            if (transited) return;
            var step = time;
            HeadStarting = true;
            try
            {
                while (left > 0 && Owner != null && CurrentState != null && CurrentState.Is(within))
                {
                    step.thisTickTimes = Math.Min(left, Math.Max(1, Manager.Logic.MsPT));
                    left -= step.thisTickTimes;
                    TickStateOnce(step);
                }
            }
            finally { HeadStarting = false; }
        }

        private bool TickStateOnce(RealmTime time)
        {
            if (stateEntry)
            {
                State s = CurrentState;
                while (s != null && s != stateEntryCommonRoot)
                {
                    foreach (Behavior i in s.Behaviors)
                    {
                        i.OnStateEntry(this, time);
                        if (!HeadStarting && i.HeadStartMs > 0) { headStartMs = i.HeadStartMs; headStartIn = s; }
                    }
                    foreach (Transition i in s.Transitions)
                        i.OnStateEntry(this, time);
                    s = s.Parent;
                }
                if (keptIntoEntry != null) DropKeptNotPutBack();
                stateEntryCommonRoot = null;
                stateEntry = false;
            }

            State origState = CurrentState;
            State state = CurrentState;
            bool transited = false;
            while (state != null)
            {
                foreach (Transition i in state.Transitions)
                    if (i.Tick(this, time))
                    {
                        transited = true;
                        break;
                    }

                foreach (Behavior i in state.Behaviors)
                {
                    if (Owner == null) break;
                    if (TickProfile.ByBehaviour)
                    {
                        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                        i.Tick(this, time);
                        TickProfile.BehaviourTicked(i.GetType(), System.Diagnostics.Stopwatch.GetTimestamp() - t0);
                    }
                    else i.Tick(this, time);
                }
                if (Owner == null) break;

                state = state.Parent;
            }
            if (transited)
            {
                State s = origState;
                exitingIntoEntry = true;
                try
                {
                    while (s != null && s != stateEntryCommonRoot)
                    {
                        foreach (Behavior i in s.Behaviors)
                            i.OnStateExit(this, time);
                        s = s.Parent;
                    }
                }
                finally { exitingIntoEntry = false; }
                PutOnEntryConditions();
            }
            return transited;
        }

        private void PutOnEntryConditions()
        {
            if (!stateEntry || Owner == null) return;
            for (State s = CurrentState; s != null && s != stateEntryCommonRoot; s = s.Parent)
                foreach (Behavior b in s.Behaviors)
                {
                    var c = b as logic.behaviors.ConditionalEffect;
                    if (c == null) continue;
                    c.PutOn(this);
                    if (keptIntoEntry == null) keptIntoEntry = new List<KeyValuePair<ConditionEffectIndex, bool>>(2);
                    keptIntoEntry.Add(new KeyValuePair<ConditionEffectIndex, bool>(c.Effect, c.IgnoreImmunity));
                }
        }

        private bool exitingIntoEntry;
        private List<KeyValuePair<ConditionEffectIndex, bool>> keptIntoEntry;

        internal bool KeepsIntoEntry(ConditionEffectIndex effect, bool forced)
        {
            if (!exitingIntoEntry || !stateEntry || !EntryPutsOn(effect, forced)) return false;
            if (keptIntoEntry == null) keptIntoEntry = new List<KeyValuePair<ConditionEffectIndex, bool>>(2);
            keptIntoEntry.Add(new KeyValuePair<ConditionEffectIndex, bool>(effect, forced));
            return true;
        }

        internal bool HeldByStayingState(ConditionEffectIndex effect, bool forced)
        {
            if (!exitingIntoEntry || !stateEntry) return false;
            for (State s = stateEntryCommonRoot; s != null; s = s.Parent)
                foreach (Behavior b in s.Behaviors)
                {
                    var c = b as logic.behaviors.ConditionalEffect;
                    if (c != null && c.PutsOn(effect, forced)) return true;
                }
            return false;
        }

        private bool EntryPutsOn(ConditionEffectIndex effect, bool forced)
        {
            for (State s = CurrentState; s != null && s != stateEntryCommonRoot; s = s.Parent)
                foreach (Behavior b in s.Behaviors)
                {
                    var c = b as logic.behaviors.ConditionalEffect;
                    if (c != null && c.PutsOn(effect, forced)) return true;
                }
            return false;
        }

        private void DropKeptNotPutBack()
        {
            var kept = keptIntoEntry;
            keptIntoEntry = null;
            foreach (var k in kept)
                if (!EntryPutsOn(k.Key, k.Value))
                    logic.behaviors.ConditionalEffect.TakeOff(this, k.Key, k.Value);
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

        internal const int ShotKeepMs = 5000;
        private struct RetiredShot { public Projectile Shot; public int At; public World World; }
        private static readonly Queue<RetiredShot> retiredShots = new Queue<RetiredShot>();

        internal static void RetireShot(Projectile shot, World world)
        {
            int now = Environment.TickCount;
            lock (retiredShots)
            {
                retiredShots.Enqueue(new RetiredShot { Shot = shot, At = now, World = world });
                while (retiredShots.Count > 0 && now - retiredShots.Peek().At >= ShotKeepMs)
                {
                    var old = retiredShots.Dequeue().Shot;
                    var owner = old.ProjectileOwner == null ? null : old.ProjectileOwner.Self;
                    if (owner != null) owner.ReleaseShot(old);
                }
            }
        }

        internal static void ForgetRetiredShots(World world)
        {
            lock (retiredShots)
                for (int n = retiredShots.Count; n > 0; n--)
                {
                    var old = retiredShots.Dequeue();
                    if (old.World != world) { retiredShots.Enqueue(old); continue; }
                    old.Shot.ProjectileOwner?.Self?.ReleaseShot(old.Shot);
                }
        }

        protected virtual void ReleaseShot(Projectile shot)
        {
            if (projectiles != null && projectiles[shot.ProjectileId] == shot) projectiles[shot.ProjectileId] = null;
        }

        internal virtual float ShotSpeedMult { get { return 1f; } }
        internal virtual float ShotLifeMult { get { return 1f; } }

        public Projectile CreateProjectile(ProjectileDesc desc, ushort container, int dmg, long time, Position pos,
            float angle, int slotId = -1)
        {
            var ret = new Projectile(Manager, desc)
            {
                ProjectileOwner = this,
                ProjectileId = projectileId++,
                SlotId = slotId,
                Container = container,
                Damage = dmg,
                BeginTime = time,
                BeginPos = pos,
                Angle = angle,
                X = pos.X,
                Y = pos.Y
            };
            if (ShotSpeedMult.CompareTo(1f) != 0 || ShotLifeMult.CompareTo(1f) != 0)
                ret.Boost(ShotSpeedMult, ShotLifeMult);
            if (projectiles == null) projectiles = new Projectile[256];
            if (projectiles[ret.ProjectileId] != null)
                projectiles[ret.ProjectileId].Destroy(true);
            projectiles[ret.ProjectileId] = ret;
            return ret;
        }

        public virtual bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            if (ObjectDesc == null)
                return true;
            return ObjectDesc.Enemy || ObjectDesc.Player;
        }

        public virtual void ProjectileHit(Projectile projectile, Entity target)
        {
        }

        private void ProcessConditionEffects(RealmTime time)
        {
            if (effects == null || !tickingEffects) return;

            ConditionEffects newEffects = 0;
            tickingEffects = false;
            for (int i = 0; i < effects.Length; i++)
                if (effects[i] > 0)
                {
                    effects[i] -= time.thisTickTimes;
                    if (effects[i] > 0)
                        newEffects |= ConditionEffect.Flag(i);
                    else
                        effects[i] = 0;
                    tickingEffects = true;
                }
                else if (effects[i] != 0)
                    newEffects |= ConditionEffect.Flag(i);
            if (newEffects != ConditionEffects)
            {
                ConditionEffects = newEffects;
                UpdateCount++;
            }
        }

        public bool HasConditionEffect(ConditionEffects eff)
        {
            return (ConditionEffects & eff) != 0;
        }

        public bool ImmuneTo(ConditionEffectIndex effect)
        {
            if (desc != null && desc.ImmuneTo(effect)) return true;
            switch (effect)
            {
                case ConditionEffectIndex.Stunned: return HasConditionEffect(ConditionEffects.StunImmune);
                case ConditionEffectIndex.Stasis: return HasConditionEffect(ConditionEffects.StasisImmune);
                case ConditionEffectIndex.Paralyzed: return HasConditionEffect(ConditionEffects.ParalyzedImmune);
                case ConditionEffectIndex.Slowed: return HasConditionEffect(ConditionEffects.SlowedImmune);
                case ConditionEffectIndex.Dazed: return HasConditionEffect(ConditionEffects.DazedImmune);
                case ConditionEffectIndex.Petrified: return HasConditionEffect(ConditionEffects.PetrifiedImmune);
                case ConditionEffectIndex.Curse: return HasConditionEffect(ConditionEffects.CurseImmune);
                case ConditionEffectIndex.ArmorBroken: return HasConditionEffect(ConditionEffects.ArmorBrokenImmune);
            }
            return false;
        }

        protected virtual bool RefusesCondition(ConditionEffectIndex effect) { return false; }

        public bool ForceConditions;

        bool GodRefuses(ConditionEffectIndex e)
        {
            if (ForceConditions || !(this is Player) || !HasConditionEffect(ConditionEffects.Invincible)) return false;
            switch (e)
            {
                case ConditionEffectIndex.Quiet: case ConditionEffectIndex.Weak: case ConditionEffectIndex.Slowed: case ConditionEffectIndex.Sick:
                case ConditionEffectIndex.Dazed: case ConditionEffectIndex.Stunned: case ConditionEffectIndex.Blind: case ConditionEffectIndex.Hallucinating:
                case ConditionEffectIndex.Drunk: case ConditionEffectIndex.Confused: case ConditionEffectIndex.Paralyzed: case ConditionEffectIndex.Bleeding:
                case ConditionEffectIndex.Stasis: case ConditionEffectIndex.ArmorBroken: case ConditionEffectIndex.Hexed: case ConditionEffectIndex.Unstable:
                case ConditionEffectIndex.Darkness: case ConditionEffectIndex.Petrified: case ConditionEffectIndex.Curse: case ConditionEffectIndex.Silenced:
                case ConditionEffectIndex.Exposed: case ConditionEffectIndex.Drought:
                    return true;
            }
            return e >= ConditionEffectIndex.HPDebuff && e <= ConditionEffectIndex.DexDebuff;
        }

        public void ApplyConditionEffect(params ConditionEffect[] effs)
        {
            foreach (ConditionEffect i in effs)
            {
                if (i.DurationMS != 0 && (ImmuneTo(i.Effect) || RefusesCondition(i.Effect) || GodRefuses(i.Effect)))
                    continue;
                if (effects != null) effects[(int) i.Effect] = i.DurationMS;
                if (i.DurationMS != 0)
                {
                    ConditionEffects |= ConditionEffect.Flag(i.Effect);
                    if (behaviourHost != this) ConditionLanded(i.Effect);
                }
                else ConditionEffects &= ~ConditionEffect.Flag(i.Effect);
            }
            tickingEffects = true;
            UpdateCount++;
        }

        [System.ThreadStatic] private static Entity behaviourHost;
        protected bool OwnBehaviourTicking => behaviourHost == this;

        protected virtual void ConditionLanded(ConditionEffectIndex effect) { }

        internal virtual int StasisMsLeft { get { return effects == null ? 0 : Math.Max(0, effects[(int)ConditionEffectIndex.Stasis]); } }

        protected void HoldConditionEffect(ConditionEffectIndex effect, bool on)
        {
            if (effects == null) return;
            effects[(int)effect] = on ? -1 : 0;
            var flag = ConditionEffect.Flag(effect);
            var next = on ? ConditionEffects | flag : ConditionEffects & ~flag;
            if (next == ConditionEffects) return;
            ConditionEffects = next;
            UpdateCount++;
        }

        public void ForceConditionEffect(ConditionEffectIndex effect, bool on)
        {
            HoldConditionEffect(effect, on);
        }

        public ObjectStats ExportStats(bool own = false, Player viewer = null)
        {
            var currentStats = scratchWhole ?? (scratchWhole = new Dictionary<StatsType, object>());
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

        [ThreadStatic] private static Dictionary<StatsType, object> scratchStats;
        [ThreadStatic] private static List<KeyValuePair<StatsType, object>> scratchSend;
        [ThreadStatic] private static Dictionary<StatsType, object> scratchOwn;
        [ThreadStatic] private static Dictionary<StatsType, object> scratchWhole;

        private static bool SameStat(object a, object b)
        {
            if (Equals(a, b)) return true;
            return a != null && b != null && a.GetType() != b.GetType() && a.ToString() == b.ToString();
        }

        private struct SharedSlot { public object Value; public int Seen; }
        private List<KeyValuePair<StatsType, object>> sharedStats;
        private Dictionary<StatsType, SharedSlot> sharedLast;
        private List<int> sharedChanged;
        private KeyValuePair<StatsType, object>[] sharedChangedStats;
        private int sharedVersion;
        private long sharedTick = -1;
        private int sharedUpdate;
        [ThreadStatic] private static List<KeyValuePair<StatsType, object>> scratchBuilt;
        [ThreadStatic] private static List<int> scratchChanged;
        private const bool FullCompare = false;

        protected virtual bool HasViewerStats { get { return false; } }

        private List<KeyValuePair<StatsType, object>> SharedStats(long tick)
        {
            if (sharedStats != null && sharedTick == tick && sharedUpdate == UpdateCount) return sharedStats;
            var stats = scratchStats ?? (scratchStats = new Dictionary<StatsType, object>());
            stats.Clear();
            ExportStats(stats);
            var last = sharedLast ?? (sharedLast = new Dictionary<StatsType, SharedSlot>());
            var built = scratchBuilt ?? (scratchBuilt = new List<KeyValuePair<StatsType, object>>());
            var changed = scratchChanged ?? (scratchChanged = new List<int>());
            built.Clear();
            changed.Clear();
            foreach (var i in stats)
            {
                SharedSlot s;
                object v = i.Value;
                bool had = last.TryGetValue(i.Key, out s);
                if (had && v != null && s.Value != null && v.GetType() == s.Value.GetType() && v.Equals(s.Value)) v = s.Value;
                if (!had || s.Seen != sharedVersion || !ReferenceEquals(v, s.Value)) changed.Add(built.Count);
                built.Add(new KeyValuePair<StatsType, object>(i.Key, v));
            }
            sharedTick = tick;
            sharedUpdate = UpdateCount;
            if (sharedStats != null && changed.Count == 0 && built.Count == sharedStats.Count) return sharedStats;
            int next = sharedVersion + 1;
            foreach (var kv in built) last[kv.Key] = new SharedSlot { Value = kv.Value, Seen = next };
            scratchBuilt = sharedStats ?? new List<KeyValuePair<StatsType, object>>();
            scratchChanged = sharedChanged ?? new List<int>();
            sharedStats = built;
            sharedChanged = changed;
            sharedChangedStats = changed.Count == 0 ? NoStats : new KeyValuePair<StatsType, object>[changed.Count];
            for (int c = 0; c < changed.Count; c++) sharedChangedStats[c] = built[changed[c]];
            sharedVersion = next;
            return sharedStats;
        }

        private static void Compare(KeyValuePair<StatsType, object> i, bool sendAll, Dictionary<StatsType, object> prev, List<KeyValuePair<StatsType, object>> send)
        {
            object old;
            if (sendAll || !prev.TryGetValue(i.Key, out old) || !SameStat(old, i.Value))
            {
                send.Add(i);
                prev[i.Key] = i.Value;
            }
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

        private object statsGate;

        internal static volatile bool ParallelStats;

        private ObjectStats ExportStatsCore(Player player, StatRecord prev)
        {
            var stats = scratchStats ?? (scratchStats = new Dictionary<StatsType, object>());
            var send = scratchSend ?? (scratchSend = new List<KeyValuePair<StatsType, object>>());
            send.Clear();
            var logic = Manager?.Logic;
            bool own = player == this || HasViewerStats || logic == null;
            Dictionary<StatsType, object> ownStats = null;
            if (player == this && !HasViewerStats && logic != null && !FullCompare)
            {
                ownStats = scratchOwn ?? (scratchOwn = new Dictionary<StatsType, object>());
                ownStats.Clear();
                ExportOwnStats(ownStats);
                ExportViewerStats(player, ownStats);
                SharedStats(logic.globalTime.tickCount);
                foreach (var k in ownStats.Keys)
                    if (sharedLast.ContainsKey(k)) { ownStats = null; break; }
                if (ownStats != null) own = false;
            }
            if (own)
            {
                stats.Clear();
                ExportStats(stats);
                if (player == this) ExportOwnStats(stats);
                ExportViewerStats(player, stats);
            }

            bool known = prev != null;
            if (!known)
            {
                prev = player.NewRecord();
                prev.SentUpdate = UpdateCount;
                player.oldStats.Add(this, prev);
            }
            bool sendAll = !known || !player.firstExport;
            player.firstExport = true;

            KeyValuePair<StatsType, object>[] whole = null;
            if (own)
            {
                foreach (var i in stats) Compare(i, sendAll, prev, send);
                prev.Version = StatRecord.Unknown;
                player.NtFull++; player.NtCompared += stats.Count;
            }
            else
            {
                var arr = SharedStats(logic.globalTime.tickCount);
                bool quick = !sendAll && !FullCompare;
                if (quick && prev.Version == sharedVersion) player.NtSame++;
                else if (quick && prev.Version == sharedVersion - 1)
                {
                    foreach (int k in sharedChanged) Compare(arr[k], false, prev, send);
                    if (send.Count == sharedChangedStats.Length) whole = sharedChangedStats;
                    player.NtChanged++; player.NtCompared += sharedChanged.Count;
                }
                else
                {
                    foreach (var i in arr) Compare(i, sendAll, prev, send);
                    player.NtFull++; player.NtCompared += arr.Count;
                }
                if (ownStats != null)
                {
                    foreach (var i in ownStats) Compare(i, sendAll, prev, send);
                    player.NtCompared += ownStats.Count;
                    whole = null;
                }
                prev.Version = sharedVersion;
            }

            return new ObjectStats
            {
                Id = Id,
                Position = new Position { X = X, Y = Y },
                Stats = whole ?? (send.Count == 0 ? NoStats : send.ToArray())
            };
        }

        private static readonly KeyValuePair<StatsType, object>[] NoStats = new KeyValuePair<StatsType, object>[0];
    }

    internal static class StatBox
    {
        private const int Min = -1, Max = 65535;
        private static readonly object[] boxes = new object[Max - Min + 1];
        public static object Int(int v)
        {
            if (v < Min || v > Max) return v;
            return boxes[v - Min] ?? (boxes[v - Min] = v);
        }
    }

    public class StatRecord : Dictionary<StatsType, object>
    {
        public const int Unknown = -1;
        public int Version = Unknown;
        public int SentUpdate;

        public void Reset()
        {
            Clear();
            Version = Unknown;
            SentUpdate = 0;
        }

        private static readonly Stack<StatRecord> shared = new Stack<StatRecord>();
        private const int SharedMax = 2048;

        public static StatRecord Rent()
        {
            lock (shared)
                if (shared.Count > 0) return shared.Pop();
            return new StatRecord();
        }

        public static void Return(StatRecord rec, bool isReset)
        {
            lock (shared)
            {
                if (shared.Count >= SharedMax) return;
                if (!isReset) rec.Reset();
                shared.Push(rec);
            }
        }

        public void Forget(StatsType key)
        {
            Remove(key);
            Version = Unknown;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
