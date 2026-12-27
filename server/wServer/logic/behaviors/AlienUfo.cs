using System;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class UfoBombCross : Behavior
    {

        private sealed class Progress { public int Left; public float X, Y; }

        private readonly ushort child;
        private readonly double circleRadius, range;
        private readonly int firstMs, periodMs;

        public UfoBombCross(string child, double circleRadius, double range, int firstMs, int periodMs)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.circleRadius = circleRadius;
            this.range = range;
            this.firstMs = firstMs;
            this.periodMs = periodMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Progress { Left = firstMs, X = host.X + (float) circleRadius, Y = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = state as Progress;
            if (p == null) return;
            p.Left -= time.thisTickTimes;
            if (p.Left > 0) return;
            p.Left += periodMs;
            double turn = Random.Next(2) * Math.PI / 4;
            for (int i = 0; i < 4; i++)
            {
                double a = turn + i * Math.PI / 2;
                Entity bomb = Entity.Resolve(host.Manager, child);
                bomb.Move(p.X + (float) (range * Math.Cos(a)), p.Y + (float) (range * Math.Sin(a)));
                var enemy = bomb as Enemy;
                if (enemy != null && host is Enemy) enemy.Terrain = ((Enemy) host).Terrain;
                host.Owner.EnterWorld(bomb);
            }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
