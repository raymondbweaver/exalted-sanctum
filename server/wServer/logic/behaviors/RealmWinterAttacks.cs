using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class ThrowScatter : Behavior
    {
        private readonly int count, damage, flightMs, thrown, colour;
        private readonly double range, near, far;
        private readonly float radius;
        private readonly Cooldown coolDown;

        public ThrowScatter(int count, double near, double far, double radius, int damage, int flightMs, int thrown, int colour,
            Cooldown coolDown, double range = 30)
        {
            this.count = count;
            this.near = near;
            this.far = far;
            this.radius = (float)radius;
            this.damage = damage;
            this.flightMs = flightMs;
            this.thrown = thrown;
            this.colour = colour;
            this.coolDown = coolDown.Normalize();
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(0, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(range, null) == null)
                    cool = 200;
                else
                {
                    for (int i = 0; i < count; i++) Throw(host);
                    cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
                }
            }
            state = cool;
        }

        private void Throw(Entity host)
        {
            double a = Random.NextDouble() * 2 * Math.PI, d = near + Random.NextDouble() * (far - near);
            var at = new Position { X = host.X + (float)(d * Math.Cos(a)), Y = host.Y + (float)(d * Math.Sin(a)) };
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall,
                TargetId = host.Id, PosA = at, PosB = new Position { X = host.X, Y = host.Y },
                Color = new ARGB((uint)thrown), Duration = flightMs / 1000f
            }, null);
            host.Owner.Timers.Add(new WorldTimer(flightMs, (w, t) =>
            {
                if (w == null || w.Players == null) return;
                SanctuaryBlast.Burst(w, at, radius, damage, ConditionEffectIndex.Nothing, 0, host, 0, Tuple.Create(colour, false));
            }));
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
