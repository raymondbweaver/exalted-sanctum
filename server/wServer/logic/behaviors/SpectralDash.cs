using System;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class SpectralDash : CycleBehavior
    {
        private readonly float speed;
        private readonly ushort anchor;
        private readonly bool across;

        private sealed class DashState { public bool Set; public float X, Y; }

        public SpectralDash(double speed, string anchor, bool across = true)
        {
            this.across = across;
            this.speed = (float)speed;
            this.anchor = BehaviorDb.InitGameData.IdToObjectType[anchor];
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new DashState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (DashState)state;
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            if (!s.Set)
            {
                Entity a = host.GetNearestEntity(30, anchor);
                if (a == null) return;
                s.X = across ? 2 * a.X - host.X : a.X;
                s.Y = across ? 2 * a.Y - host.Y : a.Y;
                s.Set = true;
            }
            float dx = s.X - host.X, dy = s.Y - host.Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float step = host.GetSpeed(speed) * time.thisTickTimes / 1000f;
            if (dist <= step)
                host.ValidateAndMove(s.X, s.Y);
            else
                host.ValidateAndMove(host.X + dx / dist * step, host.Y + dy / dist * step);
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
