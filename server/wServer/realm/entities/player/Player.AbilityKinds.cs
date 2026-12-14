using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.networking;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    partial class Player
    {
        private const int HexCap = 100;
        private const float PurifyRange = 4f;
        private const uint HexColor = 0x651fff;

        internal sealed class HexStacks { public int Count; public int Until; }

        private int procHex = -1;

        private float rangeSpeed = 1f, rangeLife = 1f;
        private int rangeUntil;

        private bool RangeBoosted { get { return Environment.TickCount - rangeUntil < 0; } }
        internal override float ShotSpeedMult { get { return (RangeBoosted ? rangeSpeed : 1f) * EnchantShotSpeed; } }
        internal override float ShotLifeMult { get { return (RangeBoosted ? rangeLife : 1f) * EnchantShotLife; } }

        private void ActivateKind(RealmTime time, Item item, int slot, ActivateEffect eff, Position target)
        {
            switch (eff.Effect)
            {
                case ActivateEffects.DamageMultAura:
                    ApplyDamageMult(eff.Mult, eff.DurationMS, eff.Range, eff.AuraSelf, eff.Color);
                    return;
                case ActivateEffects.DetonateHex:
                    DetonateHex(time, item, slot, eff, target);
                    return;
                case ActivateEffects.ClearConditionEffectSelf:
                    if (eff.ConditionEffect == null) return;
                    if (eff.CheckExistingEffect != null && !HasCondition(this, eff.CheckExistingEffect.Value)) return;
                    ApplyConditionEffect(new ConditionEffect { Effect = eff.ConditionEffect.Value, DurationMS = 0 });
                    return;
                case ActivateEffects.ClearConditionEffectAura:
                    Purify(eff.Range > 0 ? eff.Range : PurifyRange, eff.ConditionEffect, eff.Color);
                    return;
                case ActivateEffects.BoostRange:
                    ApplyRangeBoost(eff.SpeedBoost, eff.LifeBoost, eff.DurationMS, eff.SelfOnly ? 0 : eff.Radius, eff.Color);
                    return;
                case ActivateEffects.GenericActivate:
                    GenericActivate(eff, target);
                    return;
            }
        }

        private void RunHexBoostProc(RealmTime time, Item item, ProcEffect eff, Position origin, float angle, Entity target)
        {
            switch (eff.Name)
            {
                case "ApplyCondition":
                    {
                        var enemy = target as Enemy;
                        if (enemy == null || enemy.Owner == null) return;
                        if (eff.Hex) AddHex(enemy, eff.DurationMS);
                        else if (!enemy.HasConditionEffect(ConditionEffects.Invincible))
                            enemy.ApplyConditionEffect(new ConditionEffect { Effect = eff.Condition.Value, DurationMS = eff.DurationMS });
                    }
                    break;
                case "ConditionEffectAura":
                    this.AOE(eff.Range, true, e =>
                    {
                        var plr = e as Player;
                        if (plr == null || (PvP && (plr.Team == 0 || plr.Team != Team) && plr != this)) return;
                        plr.ApplyConditionEffect(new ConditionEffect { Effect = eff.Condition.Value, DurationMS = eff.DurationMS });
                    });
                    Blast(Id, eff.Range, eff.Color ?? 0xffffff);
                    break;
                case "BulletNova":
                    ProcBulletNova(time, eff, origin, angle);
                    break;
                case "BoostRange":
                    ApplyRangeBoost(eff.SpeedBoost, eff.LifeBoost, eff.DurationMS, eff.SelfOnly ? 0 : eff.Radius, eff.Color);
                    break;
                case "ClearConditionEffectAura":
                    Purify(eff.Range > 0 ? eff.Range : PurifyRange, eff.Condition, eff.Color);
                    break;
            }
        }

        private static bool HasCondition(Entity e, ConditionEffectIndex c)
        {
            return e.HasConditionEffect(ConditionEffect.Flag(c));
        }

        private void ApplyDamageMult(float mult, int durationMS, float range, bool self, uint? color)
        {
            var targets = new List<Player>();
            if (self || range <= 0) targets.Add(this);
            else
                this.AOE(range, true, e =>
                {
                    var plr = e as Player;
                    if (plr != null && !(PvP && (plr.Team == 0 || plr.Team != Team) && plr != this)) targets.Add(plr);
                });
            foreach (var plr in targets)
            {
                plr.damageTakenMult = mult;
                plr.damageMultUntil = Environment.TickCount + durationMS;
            }
            Blast(Id, Math.Max(1, range), color ?? DefaultColor);
        }

        internal static void AddHex(Enemy enemy, int durationMS)
        {
            var h = enemy.Hex;
            if (h == null)
            {
                System.Threading.Interlocked.CompareExchange(ref enemy.Hex, new HexStacks(), null);
                h = enemy.Hex;
            }
            lock (h)
            {
                int now = Environment.TickCount;
                if (now - h.Until >= 0) h.Count = 0;
                h.Count = Math.Min(HexCap, h.Count + 1);
                h.Until = now + durationMS;
            }
        }

        internal static int HexOn(Enemy enemy)
        {
            var h = enemy.Hex;
            if (h == null) return 0;
            lock (h) return Environment.TickCount - h.Until < 0 ? h.Count : 0;
        }

        private static int TakeHex(Enemy enemy)
        {
            var h = enemy.Hex;
            if (h == null) return 0;
            lock (h)
            {
                int n = Environment.TickCount - h.Until < 0 ? h.Count : 0;
                h.Count = 0;
                return n;
            }
        }

        private void DetonateHex(RealmTime time, Item item, int slot, ActivateEffect eff, Position target)
        {
            var hit = new List<KeyValuePair<Enemy, int>>();
            Owner.AOE(target, eff.Radius, false, e =>
            {
                var enemy = e as Enemy;
                if (enemy == null || enemy.HasConditionEffect(ConditionEffects.Invincible)) return;
                hit.Add(new KeyValuePair<Enemy, int>(enemy, TakeHex(enemy)));
            });
            uint color = ActivatesOf(item, slot).Where(a => a.Name == "EffectBlast" && a.Color != null).Select(a => a.Color).FirstOrDefault() ?? HexColor;
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = EffectType.Diffuse,
                TargetId = Id,
                Color = new ARGB(0xff000000 | color),
                PosA = target,
                PosB = new Position { X = target.X + eff.Radius, Y = target.Y }
            }, p => this.Dist(p) < 25);
            foreach (var kv in hit)
            {
                int stacks = kv.Value;
                int dmg = (int)((eff.BaseDamage + stacks * eff.StackDamage) * (1 + stacks * eff.StackMultiplier));
                if (dmg > 0 && kv.Key.Owner != null) kv.Key.Damage(this, time, dmg, false, false, null);
            }
            detonated.AddRange(hit.Where(h => h.Value > 0));
        }

        private readonly List<KeyValuePair<Enemy, int>> detonated = new List<KeyValuePair<Enemy, int>>();

        private void RunDetonations(RealmTime time)
        {
            if (detonated.Count == 0) return;
            var list = detonated.OrderBy(h => h.Value).ToList();
            detonated.Clear();
            foreach (var kv in list)
            {
                var enemy = kv.Key;
                if (enemy.Owner == null) continue;
                procHex = kv.Value;
                procAim = new Position { X = enemy.X, Y = enemy.Y };
                try { RunProcs(time, "OnDetonateHexActivate", procAim.Value, (float)Math.Atan2(enemy.Y - Y, enemy.X - X), enemy); }
                finally { procHex = -1; procAim = null; }
            }
        }

        private void ProcBulletNova(RealmTime time, ProcEffect eff, Position origin, float angle)
        {
            Item source;
            if (!Manager.GameData.Items.TryGetValue(eff.Type, out source) || source.Projectiles.Length == 0) return;
            ProjectileDesc desc = source.Projectiles[0];
            float over = eff.ScalingStat >= 0 ? Math.Max(0, ProcStatValue(eff.ScalingStat) - eff.ScalingMin) : 0;
            int shots = Math.Max(1, Math.Min(32, eff.NumShots + (int)(over * eff.ScalingShots)));
            var batch = new List<Packet>();
            for (int i = 0; i < shots; i++)
            {
                float a = (float)(angle + 2 * Math.PI * i / shots);
                projectileId = (byte)(224 + abilityShotCounter++ % 32);
                int dmg = (int)(statsMgr.GetAttackDamage(desc.MinDamage, desc.MaxDamage) + over * eff.ScalingDamage);
                Projectile proj = CreateProjectile(desc, source.ObjectType, dmg, time.tickTimes, origin, a, 1);
                procShots[proj.ProjectileId] = proj;
                Owner.EnterWorld(proj);
                fames.Shoot(proj);
                batch.Add(new ShootPacket
                {
                    BulletId = proj.ProjectileId,
                    OwnerId = Id,
                    ContainerType = source.ObjectType,
                    Position = origin,
                    Angle = proj.Angle,
                    Damage = (short)proj.Damage
                });
            }
            BroadcastSync(batch, p => this.Dist(p) < 25);
        }

        private void Purify(float range, ConditionEffectIndex? condition, uint? color)
        {
            this.AOE(range, true, e =>
            {
                var plr = e as Player;
                if (plr == null || (PvP && (plr.Team == 0 || plr.Team != Team) && plr != this)) return;
                if (condition != null) plr.ApplyConditionEffect(new ConditionEffect { Effect = condition.Value, DurationMS = 0 });
                else plr.ApplyConditionEffect(NegativeEffs);
            });
            Blast(Id, range, color ?? DefaultColor);
        }

        private void ApplyRangeBoost(float speed, float life, int durationMS, float radius, uint? color)
        {
            if (durationMS <= 0 || speed <= 0 || life <= 0) return;
            var targets = new List<Player>();
            if (radius <= 0) targets.Add(this);
            else
                this.AOE(radius, true, e =>
                {
                    var plr = e as Player;
                    if (plr != null && !(PvP && (plr.Team == 0 || plr.Team != Team) && plr != this)) targets.Add(plr);
                });
            foreach (var plr in targets) plr.SetRangeBoost(speed, life, durationMS);
            Blast(Id, Math.Max(1, radius), color ?? DefaultColor);
        }

        private void SetRangeBoost(float speed, float life, int durationMS)
        {
            int until = Environment.TickCount + durationMS;
            rangeSpeed = speed;
            rangeLife = life;
            rangeUntil = until;
            if (speed * life > 1)
                ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Inspired, DurationMS = durationMS });
            UpdateCount++;
            if (Owner == null) return;
            Owner.Timers.Add(new WorldTimer(durationMS, (w, t) =>
            {
                if (rangeUntil != until) return;
                rangeUntil = Environment.TickCount;
                UpdateCount++;
            }));
        }

        private void GenericActivate(ActivateEffect eff, Position target)
        {
            Position at = eff.Center == "mouse" ? target : new Position { X = X, Y = Y };
            float range = eff.UseWisMod ? WisMod(eff.Range) : eff.Range;
            int duration = eff.UseWisMod ? (int)(WisMod(eff.DurationMS / 1000f) * 1000) : eff.DurationMS;
            if (eff.ConditionEffect != null && duration > 0)
            {
                var cond = new ConditionEffect { Effect = eff.ConditionEffect.Value, DurationMS = duration };
                bool enemies = eff.Target == "enemy";
                if (!enemies && range < 1 && eff.Center != "mouse")
                    ApplyConditionEffect(cond);
                else
                    Owner.AOE(at, range, !enemies, e =>
                    {
                        if (enemies)
                        {
                            if (e is Enemy && !e.HasConditionEffect(ConditionEffects.Invincible)) e.ApplyConditionEffect(cond);
                            return;
                        }
                        var plr = e as Player;
                        if (plr == null || (PvP && (plr.Team == 0 || plr.Team != Team) && plr != this)) return;
                        plr.ApplyConditionEffect(cond);
                    });
                if (range >= 1)
                    BroadcastSync(new ShowEffectPacket
                    {
                        EffectType = eff.Center == "mouse" ? EffectType.Diffuse : EffectType.AreaBlast,
                        TargetId = Id,
                        Color = new ARGB(0xff000000 | (eff.Color ?? (enemies ? 0xffa500u : 0xffffffu))),
                        PosA = eff.Center == "mouse" ? at : new Position { X = range },
                        PosB = new Position { X = at.X + range, Y = at.Y }
                    }, p => this.Dist(p) < 25);
            }
            if (eff.VisualEffect > 0)
                BroadcastSync(new ShowEffectPacket
                {
                    EffectType = (EffectType)eff.VisualEffect,
                    TargetId = Id,
                    Color = new ARGB(0xff000000 | (eff.Color ?? DefaultColor)),
                    PosA = at
                }, p => this.Dist(p) < 25);
        }

        private float WisMod(float value)
        {
            int wis = ProcStatValue((int)StatsType.Wisdom);
            if (wis < 30) return value;
            return (float)(Math.Floor((value + value * wis / 150.0) * 10) / 10);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
