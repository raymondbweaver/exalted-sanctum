using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class LairBomb : Behavior
    {
        private readonly float radius;
        private readonly int damage, flightMs, coolDown, coolDownOffset;
        private readonly double range;

        public LairBomb(double radius, int damage, int flightMs, double range, int coolDown, int coolDownOffset = 0)
        {
            this.radius = (float) radius;
            this.damage = damage;
            this.flightMs = flightMs;
            this.range = range;
            this.coolDown = coolDown;
            this.coolDownOffset = coolDownOffset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDownOffset;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            Entity player = host.GetNearestEntity(range, null);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || player == null)
            {
                state = 0;
                return;
            }
            var target = new Position { X = player.X, Y = player.Y };
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xffffffff),
                TargetId = host.Id,
                PosA = target,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = flightMs / 1000f,
            }, null);
            ushort origin = host.ObjectType;
            Entity thrower = host;
            host.Owner.Timers.Add(new WorldTimer(flightMs, (world, t) =>
            {
                if (world == null) return;
                world.BroadcastPacket(new AOEPacket
                {
                    Position = target,
                    Radius = radius,
                    Damage = (ushort) damage,
                    OriginType = origin,
                    Color = 0xFFFFFF
                }, null);
                world.FoesAOE(target, radius, p => p.Damage(damage, thrower as Character, false));
            }));
            state = cool + coolDown;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
