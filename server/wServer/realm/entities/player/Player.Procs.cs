using db;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        private static System.Random procRandom => wServer.logic.Behavior.Random;

        private readonly Dictionary<int, long> procReady = new Dictionary<int, long>();
        private readonly Projectile[] procShots = new Projectile[256];
        private int lastShootProcTime = int.MinValue;

        public void ShootProcs(RealmTime time, int shotTime, Position origin, float angle)
        {
            if (shotTime == lastShootProcTime) return;
            lastShootProcTime = shotTime;
            ShotEndsSneak();
            RunProcs(time, "OnPlayerShootActivate", origin, angle, null);
        }

        protected override void ReleaseShot(Projectile shot)
        {
            base.ReleaseShot(shot);
            if (procShots[shot.ProjectileId] == shot) procShots[shot.ProjectileId] = null;
        }

        public void EnemyHitProcs(RealmTime time, Enemy enemy, Projectile prj)
        {
            if (prj == null || procShots[prj.ProjectileId] == prj) return;
            bool weaponShot = Inventory[0] != null && prj.Container == Inventory[0].ObjectType;
            RunProcs(time, "OnEnemyHitActivate", new Position { X = X, Y = Y }, prj.Angle, enemy, weaponShot);
        }

        public void RunProcs(RealmTime time, string family, Position origin, float angle, Entity target, bool weaponShot = true)
        {
            if (Owner == null) return;
            for (int slot = 0; slot < 4; slot++)
            {
                Item item = Inventory[slot];
                if (item == null || item.Procs == null) continue;
                foreach (ProcEffect eff in ProcsOf(item, slot))
                {
                    if (eff.Family != family) continue;
                    if (eff.AttackType == "weapon" && !weaponShot) continue;
                    TryProc(time, item, slot, eff, origin, angle, target);
                }
            }
            RunEnchantProcs(time, family, origin, angle, target);
        }

        internal static int ProcKey(Item item, ProcEffect eff)
        {
            return item.SharedCooldown > 0 ? 1 << 30 | (item.SharedCooldown & 0x3fffff) << 8 | eff.Index : item.ObjectType << 8 | eff.Index;
        }

        private void TryProc(RealmTime time, Item item, int slot, ProcEffect eff, Position origin, float angle, Entity target)
        {
            if (!eff.Runs || !ProcAllowed(eff)) return;
            int key = ProcKey(item, eff);
            long ready;
            if (procReady.TryGetValue(key, out ready) && time.tickTimes < ready) return;
            if (eff.MinimumMeter > 0 && MeterOf(slot) < eff.MinimumMeter) return;
            bool roll = eff.Proc >= 1 || procRandom.NextDouble() < eff.Proc;
            if (!roll) return;
            procReady[key] = time.tickTimes + eff.CooldownMS;
            if (eff.MeterCost > 0) SpendMeter(slot, eff.MeterCost);
            if (eff.ManaCost > 0) { MP -= eff.ManaCost; UpdateCount++; }
            if (eff.HpCost > 0) { HP -= eff.HpCost; UpdateCount++; }
            else if (eff.HpCost < 0) { HP = Math.Max(HP, Math.Min(HP - eff.HpCost, Stats[0] + Boost[0])); UpdateCount++; }
            RunProc(time, item, eff, origin, angle, target);
        }

        private bool WearAllowed(ProcEffect eff)
        {
            Func<ushort, bool> worn = t => Inventory[0]?.ObjectType == t || Inventory[1]?.ObjectType == t || Inventory[2]?.ObjectType == t || Inventory[3]?.ObjectType == t;
            if (!eff.MustWear.All(worn)) return false;
            if (eff.MustNotWear.Length > 0 && eff.MustNotWear.All(worn)) return false;
            return !eff.MustNotWearAny.Any(worn);
        }

        private bool ProcAllowed(ProcEffect eff)
        {
            if (!WearAllowed(eff)) return false;
            if (eff.RequiredConditions.Any(c => !HasConditionEffect(ConditionEffect.Flag(c)))) return false;
            if (eff.ForbiddenConditions.Any(c => HasConditionEffect(ConditionEffect.Flag(c)))) return false;
            if (eff.RequiredStatStates.Any(st => !HasStatState(st.Key, st.Value))) return false;
            int maxHp = Stats[0] + Boost[0], maxMp = Stats[1] + Boost[1];
            if (eff.HpBelow > 0 && HP >= eff.HpBelow * maxHp) return false;
            if (eff.HpAbove > 0 && HP < eff.HpAbove * maxHp) return false;
            if (eff.HpAtMost > 0 && HP > eff.HpAtMost * maxHp) return false;
            if (eff.MpBelow > 0 && MP >= eff.MpBelow * maxMp) return false;
            if (MP < Math.Max(eff.ManaCost, eff.ManaRequired)) return false;
            if ((eff.HpCost > 0 || eff.HpRequired > 0) && HP <= Math.Max(eff.HpCost, eff.HpRequired)) return false;
            if (eff.HpBelowPoints > 0 && HP >= eff.HpBelowPoints) return false;
            if (eff.DamageThreshold > 0 && procDamage < eff.DamageThreshold) return false;
            if (eff.HealThreshold > 0 && procHeal < eff.HealThreshold) return false;
            if (eff.EndedCondition != null && procEnded != eff.EndedCondition) return false;
            if (eff.ForClass != 0 && eff.ForClass != ObjectType) return false;
            if ((eff.MinHex > 0 || eff.MaxHex > 0) && (procHex < eff.MinHex || procHex > eff.MaxHex)) return false;
            return true;
        }

        private void RunProc(RealmTime time, Item item, ProcEffect eff, Position origin, float angle, Entity target)
        {
            switch (eff.Name)
            {
                case "BulletCreate":
                    ProcBulletCreate(time, eff, procHex >= 0 ? origin : new Position { X = X, Y = Y }, angle);
                    break;
                case "Heal":
                    {
                        var pkts = new List<Packet>();
                        ActivateHealHp(this, eff.Amount, pkts);
                        BroadcastSync(pkts, p => this.Dist(p) < 25);
                    }
                    break;
                case "Magic":
                    {
                        var pkts = new List<Packet>();
                        ActivateHealMp(this, eff.Amount, pkts);
                        BroadcastSync(pkts, p => this.Dist(p) < 25);
                    }
                    break;
                case "StatBoostSelf":
                    ProcStatBoost(item, eff);
                    break;
                case "ConditionEffectSelf":
                    ApplyConditionEffect(new ConditionEffect { Effect = eff.Condition.Value, DurationMS = eff.DurationMS });
                    BroadcastSync(new ShowEffectPacket
                    {
                        EffectType = EffectType.AreaBlast,
                        TargetId = Id,
                        Color = new ARGB(0xffffffff),
                        PosA = new Position { X = 1 }
                    }, p => this.Dist(p) < 25);
                    break;
                case "PoisonGrenade":
                    ProcPoison(eff, eff.TargetMouseOff ? new Position { X = X, Y = Y }
                        : target != null ? new Position { X = target.X, Y = target.Y }
                        : procAim ?? PointAt(origin, angle, eff.MaxDistance > 0 ? eff.MaxDistance : 4));
                    break;
                case "Trap":
                    ThrowTrap(eff.Activate.ScaledFor(ScalingStatValue(eff.Activate)), new Position { X = X, Y = Y });
                    break;
                case "GenericActivate":
                case "Decoy":
                case "SpawnCreep":
                case "SelfTransform":
                    RunHitProc(eff, target);
                    break;
                case "Pet":
                    SpawnFollower(eff);
                    break;
                case "ObjectToss":
                case "EffectBlast":
                case "DamageMultAura":
                case "StatBoostAura":
                case "Lightning":
                case "RaiseDead":
                    RunKindProc(time, item, eff, origin, angle, target);
                    break;
                case "DamageNova":
                case "HealNova":
                    ProcNova(eff);
                    break;
                case "ApplyCondition":
                case "ConditionEffectAura":
                case "BulletNova":
                case "BoostRange":
                case "ClearConditionEffectAura":
                    RunHexBoostProc(time, eff, origin, angle, target);
                    break;
                case "FillMeter":
                    ProcFillMeter(item, eff);
                    break;
                case "VampireBlast":
                    ProcVampireBlast(time, eff);
                    break;
                case "Sneak":
                case "LethalStrike":
                    RunSneakProc(eff);
                    break;
            }
        }

        private static Position PointAt(Position from, double angle, double dist)
        {
            return new Position { X = (float)(from.X + dist * Math.Cos(angle)), Y = (float)(from.Y + dist * Math.Sin(angle)) };
        }

        private int ProcStatValue(int statsType)
        {
            int idx = BoostIndex(statsType);
            return idx < 0 ? 0 : Stats[idx] + Boost[idx];
        }

        private static int BoostIndex(int statsType)
        {
            switch ((StatsType)statsType)
            {
                case StatsType.MaximumHP: return 0;
                case StatsType.MaximumMP: return 1;
                case StatsType.Attack: return 2;
                case StatsType.Defense: return 3;
                case StatsType.Speed: return 4;
                case StatsType.Vitality: return 5;
                case StatsType.Wisdom: return 6;
                case StatsType.Dexterity: return 7;
            }
            return -1;
        }

        internal static Position BulletCreateShot(Position from, double aim, float reach, ProcEffect bc, int i, int shots, float back, out double angle)
        {
            double rad = Math.PI / 180, k = i - (shots - 1) / 2.0;
            if (bc.HasDistance) reach = Math.Max(Math.Min(bc.MinDistance, bc.MaxDistance), Math.Min(Math.Max(bc.MinDistance, bc.MaxDistance), reach));
            double line = aim + bc.OffsetAngle * rad;
            angle = line + bc.ArcGap * k * rad;
            Position target = PointAt(from, aim, reach);
            return PointAt(PointAt(target, line, -back), line + bc.GapAngle * rad, bc.GapTiles * k);
        }

        internal static float HalfFlight(ProjectileDesc desc)
        {
            return desc.Speed / 10f * desc.LifetimeMS / 1000f / 2f;
        }

        private void ProcBulletCreate(RealmTime time, ProcEffect eff, Position origin, float angle)
        {
            Item source;
            if (!Manager.GameData.Items.TryGetValue(eff.Type, out source) || source.Projectiles.Length == 0) return;
            ProjectileDesc desc = source.Projectiles[0];
            float over = eff.ScalingStat >= 0 ? Math.Max(0, ProcStatValue(eff.ScalingStat) - eff.ScalingMin) : 0;
            int shots = Math.Min(32, eff.NumShots + (int)(over * eff.ScalingShots));
            float reach = eff.MaxDistance;
            if (eff.TargetMouse && procAim != null)
            {
                float dx = procAim.Value.X - origin.X, dy = procAim.Value.Y - origin.Y;
                reach = (float)Math.Sqrt(dx * dx + dy * dy);
            }
            var batch = new List<Packet>();
            for (int i = 0; i < shots; i++)
            {
                double a;
                Position start = BulletCreateShot(origin, angle, reach, eff, i, shots, HalfFlight(desc), out a);
                projectileId = (byte)(224 + abilityShotCounter++ % 32);
                int dmg = eff.FixedDamage > 0 ? eff.FixedDamage : (int)(statsMgr.GetAttackDamage(desc.MinDamage, desc.MaxDamage) + over * eff.ScalingDamage);
                Projectile proj = CreateProjectile(desc, source.ObjectType, dmg, time.tickTimes, start, (float)a, 1);
                procShots[proj.ProjectileId] = proj;
                Owner.EnterWorld(proj);
                fames.Shoot(proj);
                batch.Add(new ShootPacket
                {
                    BulletId = proj.ProjectileId,
                    OwnerId = Id,
                    ContainerType = source.ObjectType,
                    Position = start,
                    Angle = proj.Angle,
                    Damage = (short)proj.Damage
                });
            }
            BroadcastSync(batch, p => this.Dist(p) < 25);
        }

        private void ProcStatBoost(Item item, ProcEffect eff)
        {
            if (!AddTimedBoost(item.ObjectType, eff.Channel, BoostIndex(eff.Stat), eff.Amount, eff.DurationMS)) return;
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = EffectType.Potion,
                TargetId = Id,
                Color = new ARGB(0xffffffff)
            }, null);
        }

        private void ProcPoison(ProcEffect eff, Position target)
        {
            ThrowPoison(eff.Activate.ScaledFor(ScalingStatValue(eff.Activate)).WisFor(ProcStatValue((int)StatsType.Wisdom)), target);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
