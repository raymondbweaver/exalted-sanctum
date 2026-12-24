using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class Vanish : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World world = host.Owner;
            if (world == null) return;
            world.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.NovaNoAoe,
                Color = new ARGB(0xff00688b),
                TargetId = host.Id,
                PosA = new Position { X = 1, Y = 0 }
            }, null);
            world.Timers.Add(new WorldTimer(200, (w, t) =>
            {
                if (host.Owner == w) w.LeaveWorld(host);
            }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class KeepAlive : Behavior
    {
        private readonly ushort child;
        private readonly int max, everyMs;
        private readonly double radius;

        public KeepAlive(string child, int max, int everyMs, double radius = 30)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.max = max;
            this.everyMs = everyMs;
            this.radius = radius;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = everyMs;
            for (int i = 0; i < max; i++) PrisonerSpawn.At(host, child, host.X, host.Y);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                cool += everyMs;
                if (host.CountEntity(radius, child) < max) PrisonerSpawn.At(host, child, host.X, host.Y);
            }
            state = cool;
        }
    }

    internal class PrisonerClones : Behavior
    {
        private const int ThrowMs = 1600, LandMs = 1620;
        private static readonly float[][] Spots = { new[] { 5f, 0f }, new[] { -2.5f, -4.33f }, new[] { 3.5f, 6.06f }, new[] { 3.5f, -6.06f } };
        private readonly ushort child;
        private readonly int max;

        public PrisonerClones(string child, int max = 8)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.max = max;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World world = host.Owner;
            if (world == null) return;
            state = LandMs;
            for (int i = 0; i < 4; i++)
                world.Timers.Add(new WorldTimer(Math.Max(1, i*LogicTicker.ExaltTickMs), (w, t) =>
                {
                    if (host.Owner == w) PrisonerSpawn.At(host, child, host.X, host.Y);
                }));
            foreach (float[] s in Spots)
            {
                var spot = new Position { X = host.X + s[0], Y = host.Y + s[1] };
                world.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.BeachBall,
                    Color = new ARGB(0x7fd2),
                    TargetId = host.Id,
                    PosA = spot,
                    PosB = new Position { X = host.X, Y = host.Y },
                    Duration = ThrowMs/1000f
                }, null);
                world.Timers.Add(new WorldTimer(LandMs, (w, t) =>
                {
                    if (host.Owner == w) PrisonerSpawn.At(host, child, spot.X, spot.Y);
                }));
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int wait = state == null ? 0 : (int) state;
            if (wait > 0)
            {
                state = wait - time.thisTickTimes;
                return;
            }
            if (host.CountEntity(30, child) < max) PrisonerSpawn.At(host, child, host.X, host.Y);
        }
    }

    internal class PrisonerCircle : CycleBehavior
    {
        private readonly float speed, radius;

        public PrisonerCircle(double speed, double radius)
        {
            this.speed = (float) speed;
            this.radius = (float) radius;
        }

        private sealed class Circle { public float Cx, Cy; public double Angle; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Circle { Cx = host.X - radius, Cy = host.Y, Angle = 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            var c = state as Circle;
            if (c == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            c.Angle += host.GetSpeed(speed)/radius*(time.thisTickTimes/1000.0);
            host.ValidateAndMove(c.Cx + radius*(float) Math.Cos(c.Angle), c.Cy + radius*(float) Math.Sin(c.Angle));
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }

    internal static class PrisonerSpawn
    {
        public static void At(Entity host, ushort child, float x, float y)
        {
            World world = host.Owner;
            if (world == null) return;
            if (x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height || !world.IsPassable((int) x, (int) y))
            {
                x = host.X;
                y = host.Y;
            }
            Entity entity = Entity.Resolve(world.Manager, child);
            entity.Move(x, y);
            var maker = host as Enemy;
            var made = entity as Enemy;
            if (made != null) made.Home = new Position { X = x, Y = y };
            if (maker != null && made != null) made.Terrain = maker.Terrain;
            world.EnterWorld(entity);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
