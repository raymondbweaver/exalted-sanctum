using Mono.Game;
using System;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    public class ReturnToSpawn : CycleBehavior
    {

        private readonly float speed;
        private readonly bool once;

        public ReturnToSpawn(bool once = false, double speed = 2)
        {
            this.speed = (float)speed;
            this.once = once;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is bool))
            {
                if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
                var spd = host.GetSpeed(speed) * (time.thisTickTimes / 1000f);

                Position pos = (host as Enemy).SpawnPoint;
                var tx = pos.X;
                var ty = pos.Y;
                if (Math.Abs(tx - host.X) > 1 || Math.Abs(ty - host.Y) > 1)
                {
                    var x = host.X;
                    var y = host.Y;
                    Vector2 vect = new Vector2(tx, ty) - new Vector2(host.X, host.Y);
                    vect.Normalize();
                    vect *= spd;
                    host.Move(host.X + vect.X, host.Y + vect.Y);
                    host.UpdateCount++;
                }

                if (host.X.CompareTo(pos.X) == 0 && host.Y.CompareTo(pos.Y) == 0 && once)
                    state = true;
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
