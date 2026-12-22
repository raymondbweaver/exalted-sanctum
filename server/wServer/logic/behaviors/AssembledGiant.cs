using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class GiantParts : Behavior
    {
        private static readonly object MadeKey = new object();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null || host.StateStorage.ContainsKey(MadeKey)) return;
            host.StateStorage[MadeKey] = true;
            var taken = new List<double>();
            Place(host, "Assembled Giant Head", 5.15, 5.8, taken);
            Place(host, "Assembled Giant Arm", 6.2, 8.0, taken);
            Place(host, "Assembled Giant Arm", 6.2, 8.0, taken);
        }

        private static void Place(Entity host, string part, double near, double far, List<double> taken)
        {
            double a = 0;
            for (int i = 0; i < 24; i++)
            {
                a = Random.NextDouble() * 2 * Math.PI;
                if (taken.All(t => Math.Abs(Math.IEEERemainder(a - t, 2 * Math.PI)) >= Math.PI / 3)) break;
            }
            taken.Add(a);
            double r = near + Random.NextDouble() * (far - near);
            Entity e = Entity.Resolve(host.Manager, part);
            e.Move(host.X + (float) (r * Math.Cos(a)), host.Y + (float) (r * Math.Sin(a)));
            host.Owner.EnterWorld(e);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class GiantVolley : Behavior, IShootsProjectiles
    {
        private readonly double radius, gap;
        private readonly double? angle;
        private readonly int projectile, count, offset;
        private readonly Cooldown coolDown;

        public GiantVolley(double radius, int projectile, int count, double gap, double? angle, Cooldown coolDown, int offset = 0)
        {
            this.radius = radius;
            this.projectile = projectile;
            this.count = count;
            this.gap = gap;
            this.angle = angle;
            this.coolDown = coolDown.Normalize();
            this.offset = offset;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = offset;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                cool += coolDown.Next(Random);
                if (host.GetNearestEntity(radius, null) != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                    SpriteShots.Volley(host, projectile, host.X, host.Y, angle ?? Random.NextDouble() * 360, count, gap, time);
            }
            state = cool;
        }
    }

    internal class GiantCross : Behavior, IShootsProjectiles
    {
        private readonly double radius;

        public GiantCross(double radius)
        {
            this.radius = radius;
        }

        public IEnumerable<int> ProjectileIds { get { yield return 0; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new[] { 0, 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (int[]) state;
            s[1] -= time.thisTickTimes;
            while (s[1] <= 0)
            {
                if (host.GetNearestEntity(radius, null) != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                {
                    double axis = s[0] < 4 ? 90 : 0;
                    SpriteShots.Volley(host, 0, host.X, host.Y, axis, 3, 25, time);
                    SpriteShots.Volley(host, 0, host.X, host.Y, axis + 180, 3, 25, time);
                }
                s[1] += s[0] % 4 == 3 ? 200 : 600;
                s[0] = (s[0] + 1) % 8;
            }
        }
    }

    internal class GiantGathered : Transition
    {
        private readonly double dist;
        private readonly ushort arm, head;

        public GiantGathered(double dist, string targetState)
            : base(targetState)
        {
            this.dist = dist;
            arm = BehaviorDb.InitGameData.IdToObjectType["Assembled Giant Arm"];
            head = BehaviorDb.InitGameData.IdToObjectType["Assembled Giant Head"];
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return host.GetNearestEntities(dist, arm).Count() >= 2 && host.GetNearestEntity(dist, head) != null;
        }
    }

    internal class HealFull : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null || e.HP >= e.MaxHP) return;
            e.HP = e.MaxHP;
            e.UpdateCount++;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
