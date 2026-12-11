using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private class HeroesCompany : Behavior
        {
            private readonly ushort kind;
            private readonly int count;
            private readonly double minR, maxR;

            public HeroesCompany(string kind, int count, double minR, double maxR)
            {
                this.kind = InitGameData.IdToObjectType[kind];
                this.count = count;
                this.minR = minR;
                this.maxR = maxR;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                if (host.Owner == null) return;
                int have = 0;
                foreach (Entity e in host.GetNearestEntities(maxR + 1, kind))
                    have++;
                for (int i = have; i < count; i++)
                {
                    double a = Random.NextDouble() * 2 * Math.PI, r = minR + Random.NextDouble() * (maxR - minR);
                    Entity e = Entity.Resolve(host.Manager, kind);
                    e.Move((float) (host.X + r * Math.Cos(a)), (float) (host.Y + r * Math.Sin(a)));
                    host.Owner.EnterWorld(e);
                }
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
            }
        }

        private class HeroesBrood : Behavior
        {
            private readonly ushort child;
            private readonly int count, period, total;

            private sealed class Brood
            {
                public readonly List<Entity> Live = new List<Entity>();
                public int Left, Made;
            }

            public HeroesBrood(string child, int count, int period, int total = 0)
            {
                this.child = InitGameData.IdToObjectType[child];
                this.count = count;
                this.period = period;
                this.total = total;
            }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                state = new Brood();
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                var b = state as Brood;
                if (b == null || host.Owner == null) return;
                b.Live.RemoveAll(e => e.Owner == null);
                b.Left -= time.thisTickTimes;
                if (b.Left > 0) return;
                b.Left += period;
                if (b.Left <= 0) b.Left = period;
                if (b.Live.Count >= count || (total > 0 && b.Made >= total)) return;
                Entity c = Entity.Resolve(host.Manager, child);
                c.Move(host.X, host.Y);
                host.Owner.EnterWorld(c);
                b.Live.Add(c);
                b.Made++;
            }
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
