using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class HiveThrow : Behavior
    {
        private readonly ushort? child;
        private readonly int damage, flightMs;
        private readonly float radius;
        private readonly ConditionEffectIndex effect;
        private readonly int effectMs;
        private readonly double range;
        private readonly uint color;
        private readonly Cooldown coolDown;
        private readonly int coolDownOffset;

        public HiveThrow(double radius, int damage, ConditionEffectIndex effect, int effectMs, int flightMs, double range, Cooldown coolDown,
            int coolDownOffset = 0)
        {
            this.radius = (float) radius;
            this.damage = damage;
            this.effect = effect;
            this.effectMs = effectMs;
            this.flightMs = flightMs;
            this.range = range;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            color = 0xffff0000;
        }

        public HiveThrow(string child, int flightMs, double range, Cooldown coolDown, int coolDownOffset = 0)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.flightMs = flightMs;
            this.range = range;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            color = 0xffffc600;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDownOffset;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (Cooldown.Waiting(ref state, time, out int cool)) return;
            Entity player = host.GetNearestEntity(range, null);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || player == null)
            {
                state = 0;
                return;
            }
            World w = host.Owner;
            var target = new Position { X = player.X, Y = player.Y };
            Fx.Throw(w, host, target, flightMs / 1000f, color);
            ushort origin = host.ObjectType;
            Entity thrower = host;
            ushort? egg = child;
            w.Timers.Add(new WorldTimer(flightMs, (world, t) =>
            {
                if (world == null) return;
                if (egg != null)
                {
                    Bring.In(world, egg.Value, target.X, target.Y);
                    return;
                }
                Fx.Blast(world, target, radius, damage, thrower, origin, effect, effectMs);
            }));
            state = cool + coolDown.Next(Random);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
