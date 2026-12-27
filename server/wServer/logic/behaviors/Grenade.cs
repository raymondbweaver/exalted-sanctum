using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class Grenade : Behavior
    {

        private readonly int damage;
        private readonly float radius;
        private readonly double range;
        private Cooldown coolDown;
        private double? fixedAngle;
        private readonly int flightMs;
        private readonly int count;
        private readonly double spread;
        private readonly ConditionEffectIndex effect;
        private readonly int effectMs, coolDownOffset;
        private readonly bool? armorPiercing;
        private readonly double evenShiftX;
        private readonly ushort? thrown;

        public Grenade(double radius, int damage, double range = 5,
            double? fixedAngle = null, Cooldown coolDown = new Cooldown(), int flightMs = 1500, int count = 1, double spread = 0,
            ConditionEffectIndex effect = ConditionEffectIndex.Dead, int effectMs = 0, int coolDownOffset = 0, bool? armorPiercing = null,
            string thrown = null, double evenShiftX = 0)
        {
            if (thrown != null) this.thrown = BehaviorDb.InitGameData.IdToObjectType[thrown];
            this.armorPiercing = armorPiercing;
            this.evenShiftX = evenShiftX;
            this.flightMs = flightMs;
            this.count = Math.Max(1, count);
            this.spread = spread;
            this.effect = effect;
            this.effectMs = effectMs;
            this.coolDownOffset = coolDownOffset;
            this.radius = (float) radius;
            this.damage = damage;
            this.range = range;
            this.fixedAngle = fixedAngle*Math.PI/180;
            this.coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var cool = (int) state;

            if (Cooldown.Elapse(ref cool, time))
            {
                if (host.HasConditionEffect(ConditionEffects.Stunned)) return;

                Entity player = host.GetNearestEntity(range, null);
                for (int n = 0; n < count && (player != null || fixedAngle != null); n++)
                {
                    Position target;
                    if (fixedAngle != null)
                        target = new Position
                        {
                            X = host.X + (float)(range * Math.Cos(fixedAngle.Value) + (evenShiftX != 0 && Random.Next(2) == 0 ? evenShiftX : 0)),
                            Y = host.Y + (float)(range * Math.Sin(fixedAngle.Value)),
                        };
                    else
                        target = new Position
                        {
                            X = player.X,
                            Y = player.Y,
                        };
                    if (spread > 0)
                    {
                        double a = Random.NextDouble() * 2 * Math.PI, d = spread * Math.Sqrt(Random.NextDouble());
                        target = new Position { X = target.X + (float)(d * Math.Cos(a)), Y = target.Y + (float)(d * Math.Sin(a)) };
                    }
                    if (thrown != null)
                        host.Owner.BroadcastPacket(new ShowEffectPacket
                        {
                            EffectType = EffectType.BeachBall,
                            Color = new ARGB(thrown.Value),
                            TargetId = host.Id,
                            PosA = target,
                            PosB = new Position { X = host.X, Y = host.Y },
                            Duration = flightMs / 1000f
                        }, null);
                    else
                        host.Owner.BroadcastPacket(new ShowEffectPacket
                        {
                            EffectType = EffectType.Throw,
                            Color = new ARGB(0xffff0000),
                            TargetId = host.Id,
                            PosA = target,
                            PosB = new Position { X = host.X, Y = host.Y },
                            Duration = flightMs != 1500 ? flightMs / 1000f : 0
                        }, null);
                    host.Owner.Timers.Add(new WorldTimer(flightMs, (world, t) =>
                    {
                        if (host != null && (player != null || fixedAngle != null))
                        {
                            try
                            {
                                var look = SanctuaryBlast.LookOf(world, host.ObjectType);
                                var pierce = armorPiercing ?? look.Item2;
                                world.BroadcastPacket(new AOEPacket
                                {
                                    Position = target,
                                    Radius = radius,
                                    Damage = (ushort)damage,
                                    EffectDuration = effectMs / 1000f,
                                    Effects = effectMs > 0 ? effect : (ConditionEffectIndex)0,
                                    OriginType = host.ObjectType,
                                    Color = look.Item1,
                                    ArmorPierce = pierce
                                }, null);
                                world.FoesAOE(target, radius, p =>
                                {
                                    p.Damage(damage, host as Character, pierce);
                                    if (effectMs > 0) (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
                                });
                            }
                            catch { }
                        }
                    }));
                }
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            }

            state = cool;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
