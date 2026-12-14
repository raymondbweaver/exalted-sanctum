using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class PulseAoe : Behavior
    {
        private readonly float radius;
        private readonly int damage;
        private readonly double sight;
        private readonly Cooldown coolDown;

        public PulseAoe(double radius, int damage, Cooldown coolDown, double sight = 20)
        {
            this.radius = (float) radius;
            this.damage = damage;
            this.sight = sight;
            this.coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDown.Next(Random);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                if (!host.HasConditionEffect(ConditionEffects.Stunned) && host.GetNearestEntity(sight, null) != null)
                    Lob.Blast(host.Owner, host, new Position {X = host.X, Y = host.Y}, radius, damage);
                cool += coolDown.Next(Random);
            }
            state = cool;
        }
    }

    internal class Lob : Behavior
    {
        private readonly float radius;
        private readonly int damage, flightMs, coolDownOffset;
        private readonly double range, spread, angle;
        private readonly bool aimed;
        private readonly Cooldown coolDown;

        public Lob(double radius, int damage, int flightMs, double range, Cooldown coolDown, bool aimed = true, double spread = 0,
            int coolDownOffset = 0, double angle = double.NaN)
        {
            this.radius = (float) radius;
            this.damage = damage;
            this.flightMs = flightMs;
            this.range = range;
            this.aimed = aimed;
            this.spread = spread;
            this.angle = angle*Math.PI/180;
            this.coolDown = coolDown.Normalize();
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
            double a = double.IsNaN(angle) ? Random.NextDouble()*2*Math.PI : angle;
            float cx = aimed ? player.X : host.X, cy = aimed ? player.Y : host.Y;
            var target = new Position {X = cx + (float) (spread*Math.Cos(a)), Y = cy + (float) (spread*Math.Sin(a))};
            Throw(host, target, flightMs, radius, damage);
            state = cool + coolDown.Next(Random);
        }

        internal static void Throw(Entity host, Position target, int flightMs, float radius, int damage)
        {
            World w = host.Owner;
            if (w == null) return;
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xffff0000),
                TargetId = host.Id,
                PosA = target,
                PosB = new Position {X = host.X, Y = host.Y},
                Duration = flightMs/1000f,
            }, null);
            ushort origin = host.ObjectType;
            Entity thrower = host;
            w.Timers.Add(new WorldTimer(flightMs, (world, t) => Blast(world, thrower, target, radius, damage, origin)));
        }

        internal static void Blast(World world, Entity host, Position at, float radius, int damage, ushort? origin = null)
        {
            if (world == null) return;
            world.BroadcastPacket(new AOEPacket
            {
                Position = at,
                Radius = radius,
                Damage = (ushort) damage,
                EffectDuration = 0,
                Effects = 0,
                OriginType = origin ?? host.ObjectType
            }, null);
            world.FoesAOE(at, radius, p => p.Damage(damage, host as Character, false));
        }
    }

    internal class ShootRandomDirection : Behavior
    {
        private readonly int directions, projectile;
        private readonly double sight;
        private readonly Cooldown coolDown;

        public ShootRandomDirection(int directions, int projectile, Cooldown coolDown, double sight = 20)
        {
            this.directions = directions;
            this.projectile = projectile;
            this.coolDown = coolDown.Normalize();
            this.sight = sight;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDown.Next(Random);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                if (!host.HasConditionEffect(ConditionEffects.Stunned) && host.GetNearestEntity(sight, null) != null)
                    ShootVolleys.Fire(host, time, new Position {X = host.X, Y = host.Y}, Random.Next(directions)*2*Math.PI/directions, projectile, 1, 0);
                cool += coolDown.Next(Random);
            }
            state = cool;
        }
    }

    internal class SnakeGrate : Behavior
    {
        private readonly ushort[] children;
        private readonly double playerRange, densityRadius;
        private readonly int max;
        private readonly Cooldown coolDown;

        public SnakeGrate(string[] children, Cooldown coolDown, double playerRange, int max, double densityRadius)
        {
            this.children = Array.ConvertAll(children, c => BehaviorDb.InitGameData.IdToObjectType[c]);
            this.coolDown = coolDown.Normalize();
            this.playerRange = playerRange;
            this.max = max;
            this.densityRadius = densityRadius;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDown.Next(Random);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                cool += coolDown.Next(Random);
                int near = 0;
                foreach (ushort c in children) near += host.CountEntity(densityRadius, c);
                if (near < max && host.GetNearestEntity(playerRange, null) != null)
                {
                    Entity snake = Entity.Resolve(host.Manager, children[Random.Next(children.Length)]);
                    snake.Move(host.X, host.Y);
                    host.Owner.EnterWorld(snake);
                }
            }
            state = cool;
        }
    }

    internal class SpawnAt : Behavior
    {
        private readonly ushort child;
        private readonly float dx, dy;

        public SpawnAt(string child, double dx, double dy)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.dx = (float) dx;
            this.dy = (float) dy;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Entity e = Entity.Resolve(host.Manager, child);
            e.Move(host.X + dx, host.Y + dy);
            host.Owner.EnterWorld(e);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class KeepChildren : Behavior
    {
        private readonly ushort child;
        private readonly int max;
        private readonly double radius;
        private readonly Cooldown coolDown;

        public KeepChildren(string child, int max, double radius, Cooldown coolDown)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.max = max;
            this.radius = radius;
            this.coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                if (host.CountEntity(radius, child) < max)
                {
                    Entity e = Entity.Resolve(host.Manager, child);
                    e.Move(host.X, host.Y);
                    host.Owner.EnterWorld(e);
                    cool += coolDown.Next(Random);
                }
                else cool = 0;
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
