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
            if (Cooldown.Waiting(ref state, time, out int cool)) return;
            Entity player = host.GetNearestEntity(range, null);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || player == null)
            {
                state = 0;
                return;
            }
            var target = new Position { X = player.X, Y = player.Y };
            Fx.Bomb(host, target, flightMs, 0xffffffff, radius, damage, colour: 0xFFFFFF);
            state = cool + coolDown;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
