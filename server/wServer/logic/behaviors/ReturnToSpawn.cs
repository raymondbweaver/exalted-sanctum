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

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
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
                else if (once)
                    state = true;
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
