using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    partial class Player
    {
        private const int MaxChain = 15;
        private const int MinThrowMS = 100;

        private void ThrowPoison(ActivateEffect eff, Position target)
        {
            uint color = 0xff000000 | (eff.Color ?? 0xddff00);
            int flight = Math.Max(MinThrowMS, eff.ThrowTimeMS);
            SendThrow(color, target, eff.ThrowTimeMS);
            var spot = new Placeholder(Manager, flight + 1000);
            spot.Move(target.X, target.Y);
            Owner.EnterWorld(spot);
            var world = Owner;
            world.Timers.Add(new WorldTimer(flight, (w, t) =>
            {
                if (Owner != world) return;
                w.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.AreaBlast,
                    TargetId = spot.Id,
                    Color = new ARGB(color),
                    PosA = new Position { X = eff.Radius }
                }, null);
                int boostMS = eff.DurationMS > 0 ? eff.DurationMS : 3000;
                w.AOE(target, eff.Radius, false, e =>
                {
                    var enemy = e as Enemy;
                    if (enemy == null || enemy.Hidden || enemy.HasConditionEffect(ConditionEffects.Invincible)) return;
                    if (eff.ImpactDamage > 0) enemy.Damage(this, t, eff.ImpactDamage, false, false, null);
                    if (eff.TotalDamage > 0) PoisonEnemy(enemy, eff);
                    if (eff.ConditionEffect != null && eff.EffectDuration > 0)
                        enemy.ApplyConditionEffect(new ConditionEffect { Effect = eff.ConditionEffect.Value, DurationMS = (int)(eff.EffectDuration * 1000) });
                    enemy.Expose(eff.DamageBoost, boostMS);
                });
            }));
        }

        private void SendThrow(uint color, Position target, int throwTimeMS)
        {
            if (throwTimeMS <= 0) return;
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(color),
                TargetId = Id, PosB = new Position { X = X, Y = Y },
                PosA = target,
                Duration = throwTimeMS / 1000f
            }, p => this.Dist(p) < 25);
        }

        private void ThrowTrap(ActivateEffect eff, Position target)
        {
            SendThrow(0xff000000 | (eff.Color ?? 0x9000ff), target, eff.ThrowTimeMS);
            var world = Owner;
            world.Timers.Add(new WorldTimer(Math.Max(1, eff.ThrowTimeMS), (w, t) =>
            {
                if (Owner != world) return;
                var trap = new Trap(this, eff);
                trap.Move(target.X, target.Y);
                w.EnterWorld(trap);
            }));
        }

        private void AbilityLightning(RealmTime time, ActivateEffect eff, Position target)
        {
            double aim = Math.Atan2(target.Y - Y, target.X - X);
            double half = eff.ArcDegrees > 0 ? eff.ArcDegrees * Math.PI / 360 : Math.PI / 3;
            double diff = half;
            Enemy start = null;
            Owner.AOE(target, 6, false, e =>
            {
                if (!(e is Enemy en) || en.Hidden || e.HasConditionEffect(ConditionEffects.Invincible)) return;
                double off = Math.Abs(Math.IEEERemainder(Math.Atan2(e.Y - Y, e.X - X) - aim, Math.PI * 2));
                if (off < diff) { start = (Enemy)e; diff = off; }
            });
            if (start == null) return;
            var struck = new List<Enemy>();
            int count = Math.Min(MaxChain, eff.MaxTargets + eff.MaxTargetsBonus);
            for (Enemy cur = start; cur != null && struck.Count < count;)
            {
                struck.Add(cur);
                cur = cur.GetNearestEntity(8, false, e => e is Enemy && !struck.Contains(e) && !e.HasConditionEffect(ConditionEffects.Invincible)
                    && this.Dist(e) <= 6) as Enemy;
            }
            LightningStrike(time, eff, struck, 0xff0088);
        }

        private void LightningStrike(RealmTime time, ActivateEffect a, List<Enemy> struck, uint fallback, float size = 350)
        {
            uint color = 0xff000000 | (a.Color ?? fallback);
            var pkts = new List<Packet>();
            var spots = new List<Position>();
            Entity prev = this;
            for (int i = 0; i < struck.Count; i++)
            {
                var e = struck[i];
                spots.Add(new Position { X = e.X, Y = e.Y });
                int dmg = (int)Math.Max(0, a.TotalDamage - a.DecrDamage * i);
                if (dmg > 0) e.Damage(this, time, dmg, false, false, null);
                if (a.ConditionEffect != null && a.EffectDuration > 0)
                    e.ApplyConditionEffect(new ConditionEffect { Effect = a.ConditionEffect.Value, DurationMS = (int)(a.EffectDuration * 1000) });
                pkts.Add(new ShowEffectPacket
                {
                    EffectType = EffectType.Lightning,
                    TargetId = prev.Id,
                    Color = new ARGB(color),
                    PosA = spots[i],
                    PosB = new Position { X = size }
                });
                prev = e;
            }
            BroadcastSync(pkts, p => this.Dist(p) < 25);
            if (a.AoeDamage <= 0 || a.AoeRange <= 0) return;
            var world = Owner;
            for (int k = 1; k <= Math.Max(1, a.AoeActivationCount); k++)
                world.Timers.Add(new WorldTimer(Math.Max(1, a.AoeTimeMS * k), (w, t) =>
                {
                    if (Owner != world) return;
                    foreach (var spot in spots)
                    {
                        var hit = new List<Enemy>();
                        w.AOE(spot, a.AoeRange, false, e =>
                        {
                            if (e is Enemy en && !en.Hidden && !e.HasConditionEffect(ConditionEffects.Invincible)) hit.Add(en);
                        });
                        foreach (var e in hit.OrderBy(e => (e.X - spot.X) * (e.X - spot.X) + (e.Y - spot.Y) * (e.Y - spot.Y))
                            .Take(a.AoeMaxTargets > 0 ? a.AoeMaxTargets : int.MaxValue))
                        {
                            e.Damage(this, t, a.AoeDamage, a.AoeArmorPierce, false, null);
                            if (a.AoeCondition != null && a.EffectDuration > 0)
                                e.ApplyConditionEffect(new ConditionEffect { Effect = a.AoeCondition.Value, DurationMS = (int)(a.EffectDuration * 1000) });
                        }
                        w.BroadcastPacket(new ShowEffectPacket
                        {
                            EffectType = EffectType.Diffuse,
                            TargetId = Id,
                            Color = new ARGB(color),
                            PosA = spot,
                            PosB = new Position { X = spot.X + a.AoeRange, Y = spot.Y }
                        }, null);
                    }
                }));
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
