using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    internal class Trap : StaticObject
    {
        private const int DefaultLifeMS = 10000;
        private const int Pulse = 1000;

        private const ushort LotusTrap = 0x1848, ConsecratedTrap = 0x0f0c;
        private const ushort BlacklightSnare = 0x5211;
        private const ushort LightningRod = 0x445a;
        private const ushort MimicryDecoy = 0x4b35;

        private readonly ActivateEffect eff;
        private readonly ConditionEffectIndex? effect;
        private readonly Player player;
        private readonly float radius;
        private readonly float trigger;
        private readonly int lifeMS;

        private Decoy decoy;
        private int stood;
        private int pulses;
        private int t;

        public Trap(Player player, ActivateEffect eff)
            : base(player.Manager, LookOf(player, eff), (eff.DurationMS > 0 ? eff.DurationMS : DefaultLifeMS) + 2000, true, true, false)
        {
            this.player = player;
            this.eff = eff;
            radius = eff.Radius;
            trigger = eff.Sensitivity > 0 ? eff.Radius * eff.Sensitivity : eff.Radius / 2;
            lifeMS = eff.DurationMS > 0 ? eff.DurationMS : DefaultLifeMS;
            effect = eff.TrapCondNone || eff.EffectDuration <= 0 ? (ConditionEffectIndex?)null : eff.ConditionEffect ?? ConditionEffectIndex.Slowed;
        }

        private static ushort LookOf(Player player, ActivateEffect eff)
        {
            return eff.TrapObject != 0 && eff.TrapObject != MimicryDecoy && player.Manager.GameData.ObjectDescs.ContainsKey(eff.TrapObject)
                ? eff.TrapObject : (ushort)0x0711;
        }

        public override void Tick(RealmTime time)
        {
            if (t / Pulse == pulses)
            {
                Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Trap,
                    Color = new ARGB(0xff000000 | (eff.Color ?? 0x9000ff)),
                    TargetId = Id,
                    PosA = new Position { X = trigger }
                }, null);
                pulses++;
            }
            Stand(time);
            t += time.thisTickTimes;
            if (t >= lifeMS)
            {
                Explode(time);
                return;
            }

            if (t >= eff.ArmTimeMS)
            {
                if (EnemyNear() && !HasConditionEffect(ConditionEffects.Invincible))
                {
                    Explode(time);
                    return;
                }
            }

            base.Tick(time);
        }

        private bool EnemyNear()
        {
            bool near = false;
            this.AOE(trigger, false, enemy => near = true);
            return near;
        }

        private void Stand(RealmTime time)
        {
            switch (eff.TrapObject)
            {
                case LotusTrap:
                case ConsecratedTrap:
                    if (t < stood * 500) return;
                    stood++;
                    this.AOE(4, true, p =>
                    {
                        p.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Healing, DurationMS = 1000 },
                            new ConditionEffect { Effect = ConditionEffectIndex.Berserk, DurationMS = 1000 });
                    });
                    break;
                case BlacklightSnare:
                    Zap(time, 400, 6, 225, true, null);
                    break;
                case LightningRod:
                    Zap(time, 200, radius, 250, false, new ConditionEffect { Effect = ConditionEffectIndex.Slowed, DurationMS = 2000 });
                    break;
                case MimicryDecoy:
                    if (decoy != null) return;
                    decoy = new Decoy(player, MimicryDecoy, lifeMS, 0, 0, 0, null, 0);
                    decoy.Move(X, Y);
                    Owner.EnterWorld(decoy);
                    break;
            }
        }

        private void Zap(RealmTime time, int everyMS, float range, int damage, bool pierces, ConditionEffect cond)
        {
            var effs = cond == null ? new ConditionEffect[0] : new[] { cond };
            for (; t >= stood * everyMS; stood++)
            {
                var near = new List<Enemy>();
                this.AOE(range, false, e => { if (e is Enemy hit) near.Add(hit); });
                foreach (var enemy in near) enemy.Damage(player, time, damage, pierces, false, null, effs);
            }
        }

        private void Explode(RealmTime time)
        {
            if (decoy != null && decoy.Owner != null) decoy.Owner.LeaveWorld(decoy);
            Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.AreaBlast,
                Color = new ARGB(0xff000000 | (eff.Color ?? 0x9000ff)),
                TargetId = Id,
                PosA = new Position { X = radius }
            }, null);
            var near = new List<Enemy>();
            this.AOE(radius, false, enemy =>
            {
                var e = enemy as Enemy;
                if (e == null) return;
                near.Add(e);
                e.Damage(player, time, eff.TotalDamage, eff.TrapPierces, false, null, effect == null ? new ConditionEffect[0] : new[]
                {
                    new ConditionEffect { Effect = effect.Value, DurationMS = (int)(eff.EffectDuration * 1000) }
                });
            });
            if (eff.BombDamage > 0 && eff.BombCount > 0 && near.Count > 0)
            {
                var world = Owner;
                var from = new Position { X = X, Y = Y };
                int rounds = Math.Max(1, eff.BombTriggerCount);
                for (int r = 0; r < rounds; r++)
                    world.Timers.Add(new WorldTimer(Math.Max(1, r * eff.BombTriggerPeriodMS), (w, tt) => DropBombs(w, from)));
            }
            Owner.LeaveWorld(this);
        }

        private void DropBombs(World world, Position from)
        {
            var near = new List<Enemy>();
            world.AOE(from, radius, false, e => { if (e is Enemy && !e.HasConditionEffect(ConditionEffects.Invincible)) near.Add((Enemy)e); });
            foreach (var enemy in near.OrderBy(e => (e.X - from.X) * (e.X - from.X) + (e.Y - from.Y) * (e.Y - from.Y)).Take(eff.BombCount))
            {
                var spot = new Position { X = enemy.X, Y = enemy.Y };
                var mark = new Placeholder(player.Manager, eff.BombDelayMS + 1500);
                mark.Move(spot.X, spot.Y);
                world.EnterWorld(mark);
                world.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Trap,
                    Color = new ARGB(0xff000000 | (eff.Color ?? 0x9000ff)),
                    TargetId = mark.Id,
                    PosA = new Position { X = 0.6f }
                }, null);
                world.Timers.Add(new WorldTimer(Math.Max(1, eff.BombDelayMS), (w, tt) =>
                {
                    w.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.AreaBlast,
                        Color = new ARGB(0xff000000 | (eff.Color ?? 0x9000ff)),
                        TargetId = mark.Id,
                        PosA = new Position { X = eff.BombRadius }
                    }, null);
                    ConditionEffect[] cond = eff.BombCondition == null || eff.BombCondDurationMS <= 0 ? new ConditionEffect[0]
                        : new[] { new ConditionEffect { Effect = eff.BombCondition.Value, DurationMS = eff.BombCondDurationMS } };
                    w.AOE(spot, eff.BombRadius, false, e =>
                    {
                        var hit = e as Enemy;
                        if (hit != null) hit.Damage(player, tt, eff.BombDamage, false, false, null, cond);
                    });
                }));
            }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
