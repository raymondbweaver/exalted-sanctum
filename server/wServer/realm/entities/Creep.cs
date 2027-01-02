using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    internal class Creep : StaticObject, IPlayer
    {
        private const int AttackMS = 1000;
        private const float HitRadius = 0.5f;

        private readonly Player master;
        private readonly ProjectileDesc shot;
        private readonly float radius;
        private readonly bool orbits;
        private readonly int damageBonus;
        private readonly int[] scaleProjs;
        private Random rand => wServer.logic.Behavior.Random;
        private int nextAttack;
        private byte nextBullet;
        private int health;
        private bool dead;
        private RealmTime lastTime;
        private readonly float followSpeed;
        private Position? steerTo;
        private long steerHeldUntil;

        private const float SteerReach = 8;
        private const float SteerArrive = 0.3f;
        private const float SteerHeldStop = 0.5f;
        private const float SpeedUnit = 0.01f;
        private const int SteerHoldMS = 300;

        private const float SnapReach = 12.5f;
        private const float SnapDropSteer = 6f;
        private const float SeparationReach = 2.1f;
        private const float IdleWander = 0.15f;
        private const float OrbitSeparation = 0.7f, OrbitWander = 0.5f, OrbitLead = 5f;
        private const float SpeedUpCosLimit = -0.19f;
        private const int FrameMS = 16;
        private readonly float summonSpeed;
        private int orbitDir = 1;
        private readonly float speedUpCoef;
        private readonly float wanderX, wanderY, wanderRate;
        private float wanderClock;
        private bool blocked;
        private float lastMasterX = float.NaN, lastMasterY;

        public Creep(Player master, ushort type, int lifeMS, bool orbits = true, int damageBonus = 0, int[] scaleProjs = null)
            : base(master.Manager, type, lifeMS, false, true, true)
        {
            this.master = master;
            BornTick = master.Manager.Logic?.globalTime.tickCount ?? -1;
            this.orbits = orbits;
            this.damageBonus = damageBonus;
            this.scaleProjs = scaleProjs ?? new int[0];
            ObjectDesc desc;
            if (master.Manager.GameData.ObjectDescs.TryGetValue(type, out desc) && desc.Projectiles.Length > 0)
                shot = desc.Projectiles[0];
            if (desc != null)
            {
                MaxHealth = health = Math.Max(0, desc.MaxHP);
                Defense = desc.Defense;
            }
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            Func<XElement, string, float, float> num = (e, name, def) => e.Attribute(name) != null ? float.Parse(e.Attribute(name).Value, inv) : def;
            XElement node;
            float orbitSpeed = float.MaxValue;
            radius = 1.5f;
            if (master.Manager.GameData.ObjectTypeToElement.TryGetValue(type, out node) && node.Element("OrbitCreepMaster") != null)
            {
                var orbit = node.Element("OrbitCreepMaster");
                float min = num(orbit, "minRadius", 0), max = num(orbit, "maxRadius", 0);
                radius = Math.Max(0.001f, min + (max - min) * (float)rand.NextDouble());
                orbitDir = rand.NextDouble() >= num(orbit, "clockwiseProb", 0) ? 1 : -1;
                orbitSpeed = num(orbit, "speed", 0);
                speedUpCoef = num(orbit, "speedUpCoef", 0);
            }
            if (node != null && node.Element("FollowMouse") != null)
                followSpeed = num(node.Element("FollowMouse"), "speed", 1f);
            float least = Math.Min(followSpeed > 0 ? followSpeed : float.MaxValue, orbitSpeed);
            summonSpeed = least.CompareTo(float.MaxValue) == 0 ? 0.004f : least * SpeedUnit;
            wanderX = (float)(rand.NextDouble() * 20 - 10);
            wanderY = (float)(rand.NextDouble() * 20 - 10);
            wanderRate = (float)(0.85 + rand.NextDouble() * 0.65);
            nextAttack = 0;
        }

        public Player Master { get { return master; } }
        public ProjectileDesc Shot { get { return shot; } }
        public float Cost { get; set; }
        public bool LifeGiven { get; set; }
        public bool Kept { get; set; }
        public bool HasOwnAttack { get; set; }
        internal readonly long BornTick;
        public int MaxHealth { get; private set; }
        public int Defense { get; private set; }
        public bool Decoy { get; set; }
        public bool Reflects { get; set; }

        public Action<RealmTime> Expiring { get; set; }

        public void Expire(RealmTime time)
        {
            var last = Expiring;
            Expiring = null;
            if (last != null && Owner != null) last(time);
            if (Owner != null) Owner.LeaveWorld(this);
        }

        public bool FollowsMouse { get { return followSpeed > 0; } }
        public bool Steered { get { return steerTo != null; } }

        public void Steer(Position to)
        {
            float dx = to.X - master.X, dy = to.Y - master.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d > SteerReach) to = new Position { X = master.X + dx / d * SteerReach, Y = master.Y + dy / d * SteerReach };
            steerTo = to;
            steerHeldUntil = Environment.TickCount64 + SteerHoldMS;
        }

        private void SteerTick(RealmTime time)
        {
            var to = steerTo.Value;
            float dx = to.X - X, dy = to.Y - Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            bool held = Environment.TickCount64 - steerHeldUntil < 0;
            if (held ? dist < SteerHeldStop : dist < SteerArrive)
            {
                if (!held) steerTo = null;
                return;
            }
            float step = Math.Min(dist, followSpeed * SpeedUnit * Math.Min(1f, dist) * time.thisTickTimes);
            Move(X + dx / dist * step, Y + dy / dist * step);
            UpdateCount++;
        }

        public bool HeldStill { get; set; }

        public bool ClientMoved { get { return orbits || FollowsMouse; } }

        public void Wander(RealmTime time)
        {
            if (!FollowsMouse || steerTo != null) return;
            var near = Siblings();
            ClientSteps(time, dt =>
            {
                float wx, wy, sx, sy;
                WanderAt(out wx, out wy);
                Separation(near, out sx, out sy);
                float vx = IdleWander * wx + sx, vy = IdleWander * wy + sy, len = (float)Math.Sqrt(vx * vx + vy * vy);
                if (len > 1) { vx /= len; vy /= len; }
                wanderClock += dt * 0.002f;
                Step(vx, vy, dt, false);
            });
        }

        private void Orbit(RealmTime time)
        {
            float mvx = 0, mvy = 0;
            if (!float.IsNaN(lastMasterX)) { mvx = master.X - lastMasterX; mvy = master.Y - lastMasterY; }
            float mlen = (float)Math.Sqrt(mvx * mvx + mvy * mvy);
            bool boost = speedUpCoef != 0 && mlen * mlen >= 1e-10f;
            var near = Siblings();
            ClientSteps(time, dt =>
            {
                if (blocked) orbitDir = -orbitDir;
                double theta = Math.Atan2(Y - master.Y, X - master.X) - orbitDir * summonSpeed * dt * OrbitLead / radius;
                float vx = master.X + (float)(radius * Math.Cos(theta)) - X, vy = master.Y + (float)(radius * Math.Sin(theta)) - Y;
                Normalize(ref vx, ref vy);
                float sx, sy;
                Separation(near, out sx, out sy);
                vx += OrbitSeparation * sx; vy += OrbitSeparation * sy;
                if (!blocked)
                {
                    float wx, wy;
                    WanderAt(out wx, out wy);
                    vx += OrbitWander * wx; vy += OrbitWander * wy;
                }
                Normalize(ref vx, ref vy);
                if (boost) { vx += speedUpCoef * mvx / mlen; vy += speedUpCoef * mvy / mlen; }
                Step(vx, vy, dt, boost);
            });
        }

        private void Step(float vx, float vy, int dt, bool boosted)
        {
            float len = (float)Math.Sqrt(vx * vx + vy * vy);
            if (len < 0.01f) { blocked = false; return; }
            if (boosted)
            {
                float tx = master.X - X, ty = master.Y - Y, tl = (float)Math.Sqrt(tx * tx + ty * ty);
                if (tl > 0 && (vx * tx + vy * ty) / (len * tl) < SpeedUpCosLimit) { vx /= len; vy /= len; }
            }
            float step = dt * summonSpeed, gx = X + vx * step, gy = Y + vy * step;
            bool moved = this.ValidateAndMove(gx, gy);
            blocked = !moved || Math.Abs(X - gx) > 0.001f || Math.Abs(Y - gy) > 0.001f;
            UpdateCount++;
        }

        private void ClientSteps(RealmTime time, Action<int> frame)
        {
            int left = time.thisTickTimes, n = Math.Max(1, (left + FrameMS - 1) / FrameMS);
            for (int i = 0; i < n && Owner != null; i++)
            {
                int dt = left / (n - i);
                left -= dt;
                frame(dt);
            }
        }

        private List<Creep> Siblings()
        {
            var list = new List<Creep>();
            foreach (var c in master.Summons)
                if (c != this && c.ClientMoved && c.Dist(this) < SeparationReach + 3) list.Add(c);
            return list;
        }

        private void Separation(List<Creep> near, out float sx, out float sy)
        {
            sx = sy = 0;
            foreach (var c in near)
            {
                float dx = X - c.X, dy = Y - c.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d >= SeparationReach || d <= 0) continue;
                sx += dx / d * 2 * (SeparationReach - d);
                sy += dy / d * 2 * (SeparationReach - d);
            }
        }

        private void WanderAt(out float wx, out float wy)
        {
            float ft = wanderRate * wanderClock;
            wx = (Perlin.Noise01(wanderX, ft) - 0.5f) * 2;
            wy = (Perlin.Noise01(ft, wanderY) - 0.5f) * 2;
        }

        private static void Normalize(ref float x, ref float y)
        {
            float l = (float)Math.Sqrt(x * x + y * y);
            if (l > 1e-6f) { x /= l; y /= l; }
        }

        public int Health
        {
            get { return health; }
            set { health = Math.Max(0, Math.Min(MaxHealth, value)); UpdateCount++; }
        }

        public bool IsVisibleToEnemy()
        {
            return !dead && Owner != null && (health > 0 || Decoy);
        }

        public void Damage(int dmg, Entity chr, bool noDef)
        {
            TakeHit(dmg, noDef, chr, 0, null);
        }

        public override bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            if (dead || health <= 0) return false;
            lastTime = time;
            TakeHit(projectile.Damage, projectile.Descriptor.ArmorPiercing, projectile.ProjectileOwner.Self, projectile.ProjectileId,
                projectile.Descriptor.Effects);
            return true;
        }

        private void TakeHit(int dmg, bool noDef, Entity by, byte bulletId, ConditionEffect[] effs)
        {
            if (dead || health <= 0 || Owner == null || HasConditionEffect(ConditionEffects.Invincible)) return;
            float taken = StatsManager.DamageAfterDefense(this, dmg, noDef ? 0 : Defense);
            int lost = HasConditionEffect(ConditionEffects.Invulnerable) || dmg <= 0 ? 0 : (int)taken;
            health = Math.Max(0, health - lost);
            if (effs != null) ApplyConditionEffect(effs);
            UpdateCount++;
            Owner.BroadcastNear(new DamagePacket
            {
                TargetId = Id,
                Effects = 0,
                Damage = (ushort)lost,
                Killed = health <= 0,
                ArmorPierce = StatsManager.Pierces(this, noDef),
                BulletId = bulletId,
                ObjectId = by != null ? by.Id : -1
            }, X, Y);
            if (health <= 0)
            {
                dead = true;
                return;
            }
            var enemy = by as Enemy;
            if (Reflects && shot != null && enemy != null && enemy.Owner == Owner && master.Owner == Owner
                && !enemy.CannotBeHurt)
                Strike(lastTime, enemy, rand.Next(shot.MinDamage, Math.Max(shot.MinDamage, shot.MaxDamage) + 1) + BonusFor(0));
        }

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            base.ExportStats(stats);
            if (MaxHealth <= 0) return;
            stats[StatsType.MaximumHP] = StatBox.Int(MaxHealth);
            stats[StatsType.HP] = StatBox.Int(health);
            stats[StatsType.Defense] = StatBox.Int(Defense);
        }

        public ProjectileDesc Projectile(int kind)
        {
            ObjectDesc desc;
            if (!Manager.GameData.ObjectDescs.TryGetValue(ObjectType, out desc) || desc.Projectiles.Length == 0) return null;
            return Array.Find(desc.Projectiles, p => p.BulletType == kind)
                ?? (kind >= 0 && kind < desc.Projectiles.Length ? desc.Projectiles[kind] : null);
        }

        public static float Range(ProjectileDesc shot)
        {
            if (shot.Speed > 0 && shot.Acceleration < 0)
                return (shot.Speed * Math.Min(shot.LifetimeMS, shot.AccelerationDelay)
                    + shot.SpeedClamp * Math.Max(0, shot.LifetimeMS - shot.AccelerationDelay)) / 10000f;
            return Speed(shot) * Math.Max(0, shot.LifetimeMS - Delay(shot)) / 10000f;
        }

        private static float Speed(ProjectileDesc shot)
        {
            return shot.Speed > 0 || shot.Acceleration <= 0 ? shot.Speed : shot.SpeedClamp;
        }

        private static int Delay(ProjectileDesc shot)
        {
            return shot.Speed > 0 || shot.Acceleration <= 0 ? 0 : (int)shot.AccelerationDelay;
        }

        public int BonusFor(int projectile)
        {
            return scaleProjs.Length == 0 || scaleProjs.Contains(projectile) ? damageBonus : 0;
        }

        public override void Tick(RealmTime time)
        {
            lastTime = time;
            if (BornTick == time.tickCount) return;
            if (master.Owner != Owner || dead)
            {
                Owner.LeaveWorld(this);
                return;
            }
            if (ClientMoved && this.Dist(master) >= SnapReach)
            {
                Move(master.X, master.Y);
                UpdateCount++;
                if (steerTo != null && Math.Sqrt(Math.Pow(steerTo.Value.X - master.X, 2) + Math.Pow(steerTo.Value.Y - master.Y, 2)) > SnapDropSteer)
                    steerTo = null;
            }
            if (HeldStill) { }
            else if (steerTo != null)
                SteerTick(time);
            else if (orbits)
                Orbit(time);
            else if (FollowsMouse && CurrentState == null)
                Wander(time);
            lastMasterX = master.X;
            lastMasterY = master.Y;

            if (Expiring != null && HP - time.thisTickTimes <= 0)
            {
                var last = Expiring;
                Expiring = null;
                last(time);
                if (Owner == null) return;
            }
            base.Tick(time);
            if (Owner == null) return;

            nextAttack = Math.Max(0, nextAttack - time.thisTickTimes);
            if (shot != null && !HasOwnAttack && nextAttack <= 0)
            {
                var target = this.GetNearestEntity(Range(shot), false,
                    e => e is Enemy en && !en.CannotBeHurt) as Enemy;
                if (target != null)
                {
                    nextAttack = AttackMS;
                    Strike(time, target, rand.Next(shot.MinDamage, Math.Max(shot.MinDamage, shot.MaxDamage) + 1) + BonusFor(0));
                }
            }
        }

        public byte Fire(RealmTime time, int kind, float angle, int dmg, Enemy aimedAt = null, float reach = 0, Position? from = null,
            bool armorPierce = false, bool dealHits = true)
        {
            var desc = Projectile(kind);
            if (desc == null || Owner == null) return 0;
            byte id = nextBullet++;
            float x = from.HasValue ? from.Value.X : X, y = from.HasValue ? from.Value.Y : Y;
            Owner.BroadcastNear(new AllyShootPacket
            {
                BulletId = id,
                OwnerId = Id,
                ContainerType = ObjectType,
                Angle = angle,
                Damage = dmg,
                Kind = (byte)desc.BulletType,
                Position = new Position { X = x, Y = y }
            }, x, y);
            if (!dealHits) return id;

            float range = Math.Max(reach, Range(desc)), c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            var hits = new List<KeyValuePair<float, Enemy>>();
            Owner.AOE(new Position { X = x, Y = y }, range + HitRadius, false, e =>
            {
                var en = e as Enemy;
                if (en == null || en == aimedAt || en.CannotBeHurt) return;
                float dx = e.X - x, dy = e.Y - y, along = dx * c + dy * s;
                if (along >= 0 && along <= range && Math.Abs(dy * c - dx * s) <= HitRadius)
                    hits.Add(new KeyValuePair<float, Enemy>(along, en));
            });
            if (aimedAt != null && aimedAt.Owner == Owner) hits.Add(new KeyValuePair<float, Enemy>((float)this.Dist(aimedAt), aimedAt));
            hits.Sort((a, b) => a.Key.CompareTo(b.Key));
            float tilesPerMS = Math.Max(0.0001f, Speed(desc) / 10000f);
            bool pierce = desc.ArmorPiercing || armorPierce;
            var world = Owner;
            foreach (var hit in desc.MultiHit ? hits : hits.Take(1))
            {
                var target = hit.Value;
                world.Timers.Add(new WorldTimer(Delay(desc) + (int)(hit.Key / tilesPerMS), (w, t) =>
                {
                    if (target.Owner != w || master.Owner != w) return;
                    target.Damage(master, t, dmg, pierce, desc, null, desc.Effects, by: this, bulletId: id);
                }));
            }
            return id;
        }

        public void Strike(RealmTime time, Enemy target, int dmg)
        {
            if (shot != null)
            {
                Fire(time, shot.BulletType, (float)Math.Atan2(target.Y - Y, target.X - X), dmg, target, (float)this.Dist(target));
                return;
            }
            Owner.BroadcastNear(new ShowEffectPacket
            {
                EffectType = EffectType.Trail,
                TargetId = Id,
                Color = new ARGB(0xffadd8ff),
                PosA = new Position { X = target.X, Y = target.Y }
            }, X, Y);
            target.Damage(master, time, dmg, false, false, null);
        }

        private static class Perlin
        {
            private static readonly int[] P = Build();

            private static int[] Build()
            {
                int[] perm =
                {
                    151, 160, 137, 91, 90, 15, 131, 13, 201, 95, 96, 53, 194, 233, 7, 225, 140, 36, 103, 30, 69, 142, 8, 99, 37, 240, 21, 10,
                    23, 190, 6, 148, 247, 120, 234, 75, 0, 26, 197, 62, 94, 252, 219, 203, 117, 35, 11, 32, 57, 177, 33, 88, 237, 149, 56, 87,
                    174, 20, 125, 136, 171, 168, 68, 175, 74, 165, 71, 134, 139, 48, 27, 166, 77, 146, 158, 231, 83, 111, 229, 122, 60, 211,
                    133, 230, 220, 105, 92, 41, 55, 46, 245, 40, 244, 102, 143, 54, 65, 25, 63, 161, 1, 216, 80, 73, 209, 76, 132, 187, 208,
                    89, 18, 169, 200, 196, 135, 130, 116, 188, 159, 86, 164, 100, 109, 198, 173, 186, 3, 64, 52, 217, 226, 250, 124, 123, 5,
                    202, 38, 147, 118, 126, 255, 82, 85, 212, 207, 206, 59, 227, 47, 16, 58, 17, 182, 189, 28, 42, 223, 183, 170, 213, 119,
                    248, 152, 2, 44, 154, 163, 70, 221, 153, 101, 155, 167, 43, 172, 9, 129, 22, 39, 253, 19, 98, 108, 110, 79, 113, 224, 232,
                    178, 185, 112, 104, 218, 246, 97, 228, 251, 34, 242, 193, 238, 210, 144, 12, 191, 179, 162, 241, 81, 51, 145, 235, 249,
                    14, 239, 107, 49, 192, 214, 31, 181, 199, 106, 157, 184, 84, 204, 176, 115, 121, 50, 45, 127, 4, 150, 254, 138, 236, 205,
                    93, 222, 114, 67, 29, 24, 72, 243, 141, 128, 195, 78, 66, 215, 61, 156, 180
                };
                var p = new int[512];
                for (int i = 0; i < 512; i++) p[i] = perm[i & 255];
                return p;
            }

            private static double Fade(double t) { return t * t * t * (t * (t * 6 - 15) + 10); }

            private static double Grad(int hash, double x, double y)
            {
                switch (hash & 3)
                {
                    case 0: return x + y;
                    case 1: return -x + y;
                    case 2: return x - y;
                    default: return -x - y;
                }
            }

            public static float Noise01(float fx, float fy)
            {
                double x = fx, y = fy;
                int xi = (int)Math.Floor(x) & 255, yi = (int)Math.Floor(y) & 255;
                x -= Math.Floor(x);
                y -= Math.Floor(y);
                double u = Fade(x), v = Fade(y);
                int a = P[xi] + yi, b = P[xi + 1] + yi;
                double l1 = Grad(P[a], x, y) + u * (Grad(P[b], x - 1, y) - Grad(P[a], x, y));
                double l2 = Grad(P[a + 1], x, y - 1) + u * (Grad(P[b + 1], x - 1, y - 1) - Grad(P[a + 1], x, y - 1));
                double n = l1 + v * (l2 - l1);
                return (float)Math.Max(0, Math.Min(1, (n + 1) / 2));
            }
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
