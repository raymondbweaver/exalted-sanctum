using Mono.Game;
using System;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    public class MoveTo : CycleBehavior
    {
        private readonly float speed;
        private readonly float baseX;
        private readonly float baseY;
        private readonly bool isMapPosition;
        private readonly bool instant;
        private readonly bool once;

        private sealed class Walk { public float X, Y; public bool Done; }

        public MoveTo(float X, float Y, double speed = 2, bool once = false, bool isMapPosition = false, bool instant = false)
        {
            this.isMapPosition = isMapPosition;
            this.speed = (float)speed;
            this.once = once;
            this.instant = instant;
            baseX = X;
            baseY = Y;
        }

        private Walk Begin(Entity host)
        {
            var w = new Walk();
            if (!isMapPosition)
            {
                w.X = baseX + host.X;
                w.Y = baseY + host.Y;
            }
            else
            {
                w.X = baseX;
                w.Y = baseY;
            }
            return w;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = Begin(host);
            state = w;
            if (instant)
            {
                host.Move(w.X, w.Y);
                host.UpdateCount++;
                w.Done = true;
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (instant)
                return;
            var w = state as Walk;
            if (w == null) { w = Begin(host); state = w; }
            if (w.Done)
                return;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed))
                return;
            var spd = host.GetSpeed(speed) * (time.thisTickTimes / 1000f);

            if (Math.Abs(w.X - host.X) > 0.001 || Math.Abs(w.Y - host.Y) > 0.001)
            {
                Vector2 vect = new Vector2(w.X, w.Y) - new Vector2(host.X, host.Y);
                float left = vect.Length();
                vect.Normalize();
                vect *= System.Math.Min(spd, left);
                host.Move(host.X + vect.X, host.Y + vect.Y);
                host.UpdateCount++;
            }
            else if (once)
                w.Done = true;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
