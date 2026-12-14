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
        private const int Pulse = 500;

        private readonly ActivateEffect eff;
        private readonly ConditionEffectIndex? effect;
        private readonly Player player;
        private readonly float radius;
        private readonly float trigger;
        private readonly int lifeMS;

        private int pulses;
        private int t;

        public Trap(Player player, ActivateEffect eff)
            : base(player.Manager, 0x0711, (eff.DurationMS > 0 ? eff.DurationMS : DefaultLifeMS) + 2000, true, true, false)
        {
            this.player = player;
            this.eff = eff;
            radius = eff.Radius;
            trigger = eff.Sensitivity > 0 ? eff.Radius * eff.Sensitivity : eff.Radius / 2;
            lifeMS = eff.DurationMS > 0 ? eff.DurationMS : DefaultLifeMS;
            effect = eff.TrapCondNone ? (ConditionEffectIndex?)null : eff.ConditionEffect ?? ConditionEffectIndex.Slowed;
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
            t += time.thisTickTimes;
            if (t >= lifeMS)
            {
                Explode(time);
                return;
            }

            if (t >= eff.ArmTimeMS)
            {
                bool monsterNearby = false;
                if (player.PvP)
                    this.AOE(trigger, true, enemy =>
                    {
                        var plr = (enemy as Player);
                        if (!plr.PvP || (plr.PvP && plr.Team != 0 && plr.Team == player.Team) || plr == player)
                            return;
                        monsterNearby = true;
                    });
                this.AOE(trigger, false, enemy => monsterNearby = true);
                if (monsterNearby && !HasConditionEffect(ConditionEffects.Invincible))
                {
                    Explode(time);
                    return;
                }
            }

            base.Tick(time);
        }

        private void Explode(RealmTime time)
        {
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
                e.Damage(player, time, eff.TotalDamage, false, false, null, effect == null ? new ConditionEffect[0] : new[]
                {
                    new ConditionEffect { Effect = effect.Value, DurationMS = (int)(eff.EffectDuration * 1000) }
                });
            });
            if (player.PvP)
            {
                this.AOE(radius, true, enemy =>
                {
                    var plr = (enemy as Player);
                    if (!plr.PvP || (plr.PvP && plr.Team != 0 && plr.Team == player.Team) || plr == player)
                        return;
                    plr.Damage(eff.TotalDamage, plr, false, true, 0.20f);
                    if (effect != null)
                        plr.ApplyConditionEffect(new ConditionEffect { Effect = effect.Value, DurationMS = (int)(eff.EffectDuration * 1000) });
                });
            }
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
// Last modified by raymond at 1:10 AM EST December 14th, 2026
