using db;
using System;
using System.Collections.Generic;
using System.Linq;
using log4net;
using ExaltedSanctum.Protocol;
using wServer.logic;
using wServer.networking.svrPackets;
using wServer.realm.terrain;

namespace wServer.realm.entities
{
    public class Enemy : Character
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(Enemy));

        private DamageCounter counter;
        private readonly bool nonDamage;
        private readonly bool dummy;
        public bool CannotBeHurt => immune || Hidden || HasConditionEffect(ConditionEffects.Invincible);
        private readonly bool immune;
        public bool Hidden => ObjectDesc.Invincible && Size == 0;
        private readonly bool dps;
        private const int DummyHP = 1000000, DpsWindowMS = 5000;
        private const float DpsReach = 2f;
        private Player dpsBy;
        private int dpsEnds, dpsTaken;
        private float bleeding;
        private Position? pos;

        public Enemy(RealmManager manager, ushort objType)
            : base(manager, objType, new wRandom())
        {
            dps = ObjectDesc.Class == "InteractiveInfoObject";
            immune = ObjectDesc.Invincible && Array.IndexOf(ObjectDesc.Labels, "ENEMY") >= 0;
            hpScaleOnEntry = Array.IndexOf(ObjectDesc.Labels, "HPSCALEONENTRY") >= 0;
            dummy = ObjectDesc.Invincible && !immune;
            nonDamage = ObjectDesc.MaxHP == 0 && !ObjectDesc.Invincible;
            MaxHP = ObjectDesc.MaxHP > 0 ? ObjectDesc.MaxHP : ObjectDesc.Invincible ? BehaviorMath.InvincibleMaxHp(dps, DummyHP) : 0;
            if (ObjectDesc.Invincible) HP = MaxHP;
            Defense = ObjectDesc.Defense;
            counter = new DamageCounter(this);
        }

        public int Defense { get; set; }
        public int MaxHP { get; set; }

        public int BaseMaxHP { get { return DungeonModifiers.Stat(ObjectDesc.MaxHP, modHp); } }

        public int ModifiedHp(int hp) { return DungeonModifiers.Stat(hp, modHp); }

        private float modHp = 1f;
        private double modShot = 1;
        private bool modsTaken;

        internal void TakeDungeonModifiers(World owner)
        {
            if (modsTaken || owner == null || !owner.Modifiers.Any) return;
            modsTaken = true;
            float hp, def, dmg;
            owner.Modifiers.For(ObjectDesc.ObjectId, owner.Manager.GameData, out hp, out def, out dmg);
            modShot = Math.Round(dmg, 6);
            Defense = DungeonModifiers.Stat(Defense, def);
            if (ObjectDesc.Invincible || ObjectDesc.MaxHP <= 0 || MaxHP != ObjectDesc.MaxHP) return;
            modHp = hp;
            int max = BaseMaxHP;
            if (max == MaxHP) return;
            HP = HP >= MaxHP ? max : (int)Math.Max(1, (long)HP * max / MaxHP);
            MaxHP = max;
        }

        protected override bool RefusesCondition(ConditionEffectIndex effect)
        {
            return Hidden && !OwnBehaviourTicking && effect != ConditionEffectIndex.Invincible && effect != ConditionEffectIndex.Invulnerable;
        }
        public int HpAtSwitch { get; set; }
        public int HitsTaken { get; private set; }

        public DamageCounter DamageCounter
        {
            get { return counter; }
        }

        public WmapTerrain Terrain { get; set; }

        public int AltTextureIndex { get; set; }
        public string LootState { get; set; }

        public Position SpawnPoint
        {
            get { return pos ?? new Position {X = X, Y = Y}; }
        }

        public Position Home
        {
            set { pos = value; }
        }

        public Enemy Maker { get; set; }

        public string SpecialSpawnOf { get; set; }

        public Position LeashCentre
        {
            get
            {
                var m = Maker;
                return m != null && m.Owner != null && m.Owner == Owner ? new Position { X = m.X, Y = m.Y } : SpawnPoint;
            }
        }

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.AltTextureIndex] = StatBox.Int(AltTextureIndex);

            stats[StatsType.Defense] = StatBox.Int(Defense);
            stats[StatsType.HP] = StatBox.Int(HP);
            stats[StatsType.MaximumHP] = StatBox.Int(MaxHP);
            if (hexShown > 0 || hexSent)
            {
                stats[StatsType.HexStacks] = StatBox.Int(hexShown);
            }
            ConditionWord2 = hexShown > 0 ? ExaltedSanctum.Protocol.ConditionWords.HexStacksBit : 0;

            base.ExportStats(stats);
        }

        public override void Init(World owner)
        {
            base.Init(owner);
            TakeDungeonModifiers(owner);
            if (ObjectDesc.StasisImmune)
                ApplyConditionEffect(new ConditionEffect
                {
                    Effect = ConditionEffectIndex.StasisImmune,
                    DurationMS = -1
                });
        }

        protected override void ConditionLanded(ConditionEffectIndex effect)
        {
            switch (effect)
            {
                case ConditionEffectIndex.Paralyzed: case ConditionEffectIndex.Slowed: case ConditionEffectIndex.Dazed:
                case ConditionEffectIndex.Weak: case ConditionEffectIndex.Sick: case ConditionEffectIndex.Stunned:
                case ConditionEffectIndex.Petrified: case ConditionEffectIndex.ArmorBroken: case ConditionEffectIndex.Curse:
                case ConditionEffectIndex.Bleeding: case ConditionEffectIndex.Blind: case ConditionEffectIndex.Confused:
                case ConditionEffectIndex.Hexed: case ConditionEffectIndex.Exposed: case ConditionEffectIndex.Silenced:
                    if (Owner != null) Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.HitFlash, TargetId = Id }, null);
                    break;
            }
        }

        public void Death(RealmTime time)
        {
            if (isDead || Owner == null) return;
            isDead = true;
            var world = Owner;
            try
            {
                counter.Death(time);
                if (CurrentState != null)
                    CurrentState.OnDeath(new BehaviorEventArgs(this, time));
            }
            catch (Exception e)
            {
                log.Error("Death of " + ObjectDesc.ObjectId + " " + Id, e);
            }
            finally
            {
                if (Owner != null) Owner.LeaveWorld(this);
                else if (world != null) world.LeaveWorld(this);
            }
        }

        public void DeathWithoutDrops(RealmTime time, IEnumerable<Player> present)
        {
            if (isDead) return;
            isDead = true;
            var world = Owner;
            try
            {
                var near = DamageCounter.NearEnemy(this);
                foreach (var p in present)
                {
                    if (near.Contains(p)) continue;
                    int exp = counter.SoleShare(p);
                    if (exp <= 0) continue;
                    p.Experience += p.BoostedXp(exp);
                    p.UpdateCount++;
                    p.CheckLevelUp();
                }
                counter.Death(time);
            }
            catch (Exception e)
            {
                log.Error("Death of " + ObjectDesc.ObjectId + " " + Id, e);
            }
            finally
            {
                if (Owner != null) Owner.LeaveWorld(this);
                else if (world != null) world.LeaveWorld(this);
            }
        }

        public void SetDamageCounter(DamageCounter counter, Enemy enemy)
        {
            this.counter = counter;
            this.counter.UpdateEnemy(enemy);
        }

        public int Damage(Player from, RealmTime time, int dmg, bool noDef, bool fromProjectile, Projectile proj, params ConditionEffect[] effs)
        {
            return Damage(from, time, dmg, noDef, proj != null ? proj.Descriptor : null, proj, effs);
        }

        private float vulnerableMult = 1f;
        private int vulnerableUntil;

        public double ShotDamageMult = 1;

        internal static int ScaleShot(Entity host, int dmg)
        {
            var enemy = host as Enemy;
            if (enemy == null) return dmg;
            if (Math.Abs(enemy.modShot - 1) > 1e-9) dmg = DungeonModifiers.Shot(dmg, enemy.modShot);
            return (int)(dmg * enemy.ShotDamageMult);
        }

        internal float VulnerableMult
        {
            get { return Environment.TickCount - vulnerableUntil < 0 ? vulnerableMult : 1f; }
        }

        private void MakeVulnerable(ProjectileDesc shot)
        {
            if (shot == null || Math.Abs(shot.VulnerableMult - 1f) < 1e-6f || shot.VulnerableMS <= 0) return;
            int until = Environment.TickCount + shot.VulnerableMS;
            if (Math.Abs(VulnerableMult - 1f) < 1e-6f || shot.VulnerableMult > vulnerableMult) vulnerableMult = shot.VulnerableMult;
            if (until - vulnerableUntil > 0) vulnerableUntil = until;
        }

        internal void Expose(float mult, int ms)
        {
            if (mult <= 1f || ms <= 0) return;
            int until = Environment.TickCount + ms;
            if (Math.Abs(VulnerableMult - 1f) < 1e-6f || mult > vulnerableMult) vulnerableMult = mult;
            if (until - vulnerableUntil > 0) vulnerableUntil = until;
        }

        public int Damage(Player from, RealmTime time, int dmg, bool noDef, ProjectileDesc shot, Projectile proj, ConditionEffect[] effs,
            int ignoreDef = 0, float lethalFlat = 0f, float lethalPerc = 0f, Entity by = null, byte bulletId = 0)
        {
            if (isDead || Hidden) return 0;
            HitsTaken++;
            if (immune || HasConditionEffect(ConditionEffects.Invincible))
            {
                from?.Client?.SendPacket(new NotificationPacket { ObjectId = Id, Color = new ARGB(0xffff0000), Text = "Immune" });
                return 0;
            }
            if (nonDamage) return 0;
            if (!HasConditionEffect(ConditionEffects.Stasis))
            {
                var effDmg = (int)StatsManager.GetEnemyDamage(this, dmg, noDef ? 0 : Math.Max(0, Defense - ignoreDef), lethalFlat, lethalPerc);
                effDmg = ShotRoll.Taken(effDmg, HP, MaxHP, shot != null ? shot.CurrentHealthDamage : 0f,
                    shot != null ? shot.MaxHealthDamage : 0f, VulnerableMult);
                MakeVulnerable(shot);
                effDmg = KeepPositive(effDmg);

                if (!dummy) HP -= effDmg;
                if (dpsBy != null && from == dpsBy && Environment.TickCount - dpsEnds < 0) dpsTaken += effDmg;
                if (shot != null && shot.LeechLife > 0 && from != null) from.Leech(ShotRoll.Leech(effDmg, shot.LeechLife));
                ApplyConditionEffect(effs);
                Owner.BroadcastPacket(new DamagePacket
                {
                    TargetId = Id,
                    Effects = 0,
                    Damage = (ushort)effDmg,
                    Killed = HP <= 0,
                    ArmorPierce = StatsManager.Pierces(this, noDef),
                    BulletId = proj != null ? proj.ProjectileId : bulletId,
                    ObjectId = (by ?? from).Id
                }, null);

                if (from.IsValid()) counter.HitBy(from, time, proj, effDmg);

                if (HP <= 0 && Owner != null)
                {
                    Death(time);
                }

                UpdateCount++;
                return effDmg;
            }
            return 0;
        }

        public int HpFloor;

        int KeepPositive(int dmg)
        {
            if (HpFloor > 0 && HP - dmg < HpFloor) dmg = System.Math.Max(0, HP - HpFloor);
            if (!ObjectDesc.AlwaysPositiveHealth || dmg < HP) return dmg;
            return System.Math.Max(0, HP - 1);
        }

        public bool StartDps(Player player)
        {
            if (!dps || isDead || Owner == null) return false;
            if (dpsBy != null) return dpsBy == player;
            if (player.Owner != Owner || player.Dist(this) > DpsReach) return false;
            dpsBy = player;
            dpsTaken = 0;
            dpsEnds = Environment.TickCount + DpsWindowMS;
            HP = MaxHP;
            UpdateCount++;
            return true;
        }

        private void EndDps()
        {
            dpsBy = null;
            HP = MaxHP;
            UpdateCount++;
            Owner.BroadcastPacket(new NotificationPacket
            {
                ObjectId = Id,
                Text = "{\"key\":\"blank\",\"tokens\":{\"data\":\"+" + dpsTaken + "\"}}",
                Color = new ARGB(0xff00ff00)
            }, null);
        }

        public int DamageByEnemy(Entity source, RealmTime time, int dmg, bool armorPierce)
        {
            if (isDead || nonDamage || immune || Hidden || Owner == null || HasConditionEffect(ConditionEffects.Invincible)
                || HasConditionEffect(ConditionEffects.Stasis)) return 0;
            var effDmg = KeepPositive((int)StatsManager.GetEnemyDamage(this, dmg, armorPierce ? 0 : Defense));
            if (!dummy) HP -= effDmg;
            Owner.BroadcastPacket(new DamagePacket
            {
                TargetId = Id,
                Effects = 0,
                Damage = (ushort)effDmg,
                Killed = HP <= 0,
                ArmorPierce = StatsManager.Pierces(this, armorPierce),
                BulletId = 0,
                ObjectId = source != null ? source.Id : Id
            }, null);
            UpdateCount++;
            if (HP <= 0) Death(time);
            return effDmg;
        }

        public bool KilledByAdmin { get; private set; }

        public int AdminKill(Player from, RealmTime time)
        {
            if (nonDamage || isDead || Owner == null) return 0;

            if (from.IsValid()) counter.HitBy(from, time, null, MaxHP + 1);
            KilledByAdmin = true;
            Death(time);
            UpdateCount++;
            return MaxHP + 1;
        }

        public override bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            if (nonDamage || isDead || immune || Hidden) return false;
            if (HasConditionEffect(ConditionEffects.Invincible))
                return false;
            if (projectile.ProjectileOwner is Player &&
                !HasConditionEffect(ConditionEffects.Stasis))
            {
                int def = ObjectDesc.Defense;
                if (projectile.Descriptor.ArmorPiercing)
                    def = 0;
                var dmg = KeepPositive(projectile.Damage);
                if (!HasConditionEffect(ConditionEffects.Invulnerable) && !dummy)
                    HP -= dmg;
                ApplyConditionEffect(projectile.Descriptor.Effects);
                
                if (dmg > 0)
                Owner.BroadcastPacket(new DamagePacket
                {
                    TargetId = Id,
                    Effects = projectile.ConditionEffects,
                    Damage = (ushort) dmg,
                    Killed = HP < 0,
                    ArmorPierce = StatsManager.Pierces(this, projectile.Descriptor.ArmorPiercing),
                    BulletId = projectile.ProjectileId,
                    ObjectId = projectile.ProjectileOwner.Self.Id
                }, projectile.ProjectileOwner as Player);

                counter.HitBy(projectile.ProjectileOwner as Player, time, projectile, dmg);

                if (HP < 0 && Owner != null)
                {
                    Death(time);
                }
                UpdateCount++;
                return true;
            }
            return false;
        }

        public override void Tick(RealmTime time)
        {
            if (pos == null)
                pos = new Position {X = X, Y = Y};
            if (dpsBy != null && Environment.TickCount - dpsEnds >= 0) EndDps();
            if (isDead)
            {
                if (Owner != null) Owner.LeaveWorld(this);
                return;
            }

            if (!nonDamage && HasConditionEffect(ConditionEffects.Bleeding))
            {
                if (bleeding > 1)
                {
                    HP -= (int) bleeding;
                    bleeding -= (int) bleeding;
                    UpdateCount++;
                }
                bleeding += 20*(time.thisTickTimes/1000f);
            }
            int hex = Player.HexOn(this);
            if (hex != hexShown) { hexShown = hex; hexSent |= hex > 0; UpdateCount++; }
            base.Tick(time);
            if (hpScaleOnEntry) ScaleForPlayers();
            if (afterMove != null && afterMove.Count > 0) FireAfterMove();
        }

        private readonly bool hpScaleOnEntry;
        private int scaledFor;

        private void ScaleForPlayers()
        {
            if (Owner == null || Owner is realm.worlds.Nexus || Owner is realm.worlds.GameWorld || StateStorage.ContainsKey(logic.behaviors.HeroicHealthScale.Key)) return;
            int players = Math.Max(1, Owner.Players.Count);
            if (players == scaledFor) return;
            scaledFor = players;
            logic.behaviors.HeroicHealthScale.Scale(this, logic.behaviors.HeroicHealthScale.DungeonBossShare, players);
        }

        private List<Action> afterMove;

        internal bool? ShotsAfterMove;

        internal void AfterMove(Action fire)
        {
            (afterMove ?? (afterMove = new List<Action>())).Add(fire);
        }

        private void FireAfterMove()
        {
            var now = afterMove;
            afterMove = null;
            foreach (var fire in now)
            {
                if (Owner == null || isDead) break;
                fire();
            }
            now.Clear();
            if (afterMove == null) afterMove = now;
        }

        private int hexShown;
        internal Player.HexStacks Hex;
        private bool hexSent;
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
