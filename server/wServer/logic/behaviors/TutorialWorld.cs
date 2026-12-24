using wServer.networking.svrPackets;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class HallwayRows : CycleBehavior
    {
        private const int VolleyGapMs = 200;
        private readonly double angle;
        private readonly int volleys, everyMs;
        private readonly bool allRows;

        public HallwayRows(double angle, int volleys, int everyMs, bool allRows)
        {
            this.angle = angle;
            this.volleys = volleys;
            this.everyMs = everyMs;
            this.allRows = allRows;
        }

        private sealed class Clock { public int Left; public int Fired; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Clock { Left = 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = (Clock)state;
            Status = CycleStatus.InProgress;
            if (!Cooldown.Elapse(ref c.Left, time)) return;
            if (allRows)
                for (int row = -1; row <= 1; row++) LibraryShots.Fire(host, 0, host.X, host.Y + row, angle, time);
            else
                LibraryShots.Fire(host, 0, host.X, host.Y + Random.Next(-1, 2), angle, time);
            c.Fired++;
            if (c.Fired < volleys)
                c.Left = Cooldown.Rearm(c.Left, VolleyGapMs, time);
            else
            {
                c.Fired = 0;
                c.Left = Cooldown.Rearm(c.Left, everyMs - (volleys - 1) * VolleyGapMs, time);
            }
        }
    }

    internal class ShootAwayFrom : Behavior
    {
        private readonly string centre;
        private readonly int everyMs;

        public ShootAwayFrom(string centre, int everyMs)
        {
            this.centre = centre;
            this.everyMs = everyMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (int)state;
            if (Cooldown.Elapse(ref left, time))
            {
                Entity c = host.GetNearestEntity(2, host.Manager.GameData.IdToObjectType[centre]);
                if (c != null)
                {
                    double angle = System.Math.Atan2(host.Y - c.Y, host.X - c.X) * 180 / System.Math.PI;
                    LibraryShots.Fire(host, 0, host.X, host.Y, angle, time);
                }
                left = Cooldown.Rearm(left, everyMs, time);
            }
            state = left;
        }
    }

    internal class ChickenRemnants : Behavior
    {
        private static readonly float[] ThrowSeconds = { 1.2f, 1.4f, 2.0f };
        private readonly int thrown;
        private readonly double poolChance;

        public ChickenRemnants(int thrown, double poolChance)
        {
            this.thrown = thrown;
            this.poolChance = poolChance;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                World world = e.Host.Owner;
                if (world == null) return;
                float x = e.Host.X, y = e.Host.Y;
                Leave(world, "Evil Chicken Remnant", x, y);
                if (Random.NextDouble() < poolChance) Leave(world, "Pool of Blood", x, y);
                for (int i = 0; i < thrown; i++)
                {
                    double a = Random.NextDouble() * 2 * System.Math.PI, r = 0.5 + Random.NextDouble() * 1.5;
                    var to = new Position { X = x + (float)(r * System.Math.Cos(a)), Y = y + (float)(r * System.Math.Sin(a)) };
                    float s = ThrowSeconds[Random.Next(ThrowSeconds.Length)];
                    string picture = i % 2 == 0 ? "Evil Chicken Remnant" : "Evil Chicken Remnant AltTexture";
                    world.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.BeachBall,
                        Color = new ARGB(world.Manager.GameData.IdToObjectType[picture]),
                        TargetId = e.Host.Id,
                        PosA = to,
                        PosB = new Position { X = x, Y = y },
                        Duration = s
                    }, null);
                    world.Timers.Add(new WorldTimer((int)(s * 1000), (w, t) => Leave(w, "Evil Chicken Remnant", to.X, to.Y)));
                }
            };
        }

        private static void Leave(World world, string name, float x, float y)
        {
            Entity entity = Entity.Resolve(world.Manager, name);
            entity.Move(x, y);
            world.EnterWorld(entity);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
