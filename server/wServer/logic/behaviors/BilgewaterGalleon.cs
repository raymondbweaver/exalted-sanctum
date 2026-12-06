using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{

    internal static class GalleonShots
    {
        public const string HelperA = "Galleon Shoot Helper A", HelperB = "Galleon Shoot Helper B";

        public static void Cone(Entity host, double x, double y)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BlastWave,
                TargetId = host.Id,
                PosA = new Position { X = (float)x, Y = (float)y },
                PosB = new Position { X = 1.5f, Y = 0 },
                Color = new ARGB(0xFFFFFFFF)
            }, null);
        }

        public static Entity Mark(Entity host)
        {
            ushort b;
            Entity m = host.Manager.GameData.IdToObjectType.TryGetValue(HelperB, out b) ? host.GetNearestEntity(45, b) : null;
            return m ?? host.GetNearestEntity(25, null);
        }

        public static void Ring(Entity host, RealmTime time, int id, int count, double gap, double first)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null || host.Owner == null) return;
            int dmg = Enemy.ScaleShot(host, desc.MinDamage);
            ShotStart.Fire(host, desc, pos =>
            {
                byte prjId = 0;
                for (int i = 0; i < count; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(first + gap * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) prjId = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = prjId, OwnerId = host.Id, Position = pos, Angle = (float)first, Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType, AngleIncrement = (float)gap, NumShots = (byte)count
                }, null);
            });
        }

        public static bool AnyPlayer(Entity host) { return host.GetNearestEntity(40, null) != null; }
    }

    internal class GalleonRing : Behavior, IShootsProjectiles
    {
        private readonly int id, count, periodMs, firstMs;
        private readonly double gap, first, turn, jitter;
        private readonly bool cone;

        private sealed class RingState { public int Cool; public double Angle; }

        public GalleonRing(int id, int count, double gapDeg, double firstDeg, double turnDeg, int periodMs, int firstMs, double jitterDeg = 0, bool cone = true)
        {
            this.id = id;
            this.count = count;
            gap = gapDeg * Math.PI / 180;
            first = firstDeg * Math.PI / 180;
            turn = turnDeg * Math.PI / 180;
            jitter = jitterDeg * Math.PI / 180;
            this.periodMs = periodMs;
            this.firstMs = firstMs;
            this.cone = cone;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new RingState { Cool = Cooldown.OnEntry(firstMs, time), Angle = first };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (RingState)state;
            if (!Cooldown.Elapse(ref s.Cool, time)) return;
            if (GalleonShots.AnyPlayer(host))
            {
                double a = s.Angle + (jitter > 0 ? (Random.NextDouble() * 2 - 1) * jitter : 0);
                GalleonShots.Ring(host, time, id, count, gap, a);
                double mid = a + gap * (count / 2);
                if (cone) GalleonShots.Cone(host, host.X + 5 * Math.Cos(mid), host.Y + 5 * Math.Sin(mid));
            }
            s.Angle += turn;
            s.Cool = Cooldown.Rearm(s.Cool, periodMs, time);
        }
    }

    internal class GalleonBuster : Behavior, IShootsProjectiles
    {
        private static readonly double[][] Ring =
        {
            new[] { 0.6, 0.0 }, new[] { -0.6, 0.0 }, new[] { 0.0, 0.6 }, new[] { 0.0, -0.6 },
            new[] { 0.5, 0.5 }, new[] { -0.5, 0.5 }, new[] { 0.5, -0.5 }, new[] { -0.5, -0.5 }
        };
        private const int DelayMs = 400;
        private readonly int periodMs, firstMs;

        private sealed class BusterState { public int Cool, Hurt = -1; public double Angle; }

        public GalleonBuster(int periodMs, int firstMs)
        {
            this.periodMs = periodMs;
            this.firstMs = firstMs;
        }

        public IEnumerable<int> ProjectileIds { get { yield return 4; yield return 5; yield return 6; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new BusterState { Cool = Cooldown.OnEntry(firstMs, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (BusterState)state;
            if (s.Hurt >= 0 && Cooldown.Elapse(ref s.Hurt, time))
            {
                s.Hurt = -1;
                LeucoryxShots.Fire(host, time, 4, s.Angle, host.X, host.Y);
                double c = Math.Cos(s.Angle), n = Math.Sin(s.Angle);
                foreach (var o in Ring) LeucoryxShots.FireOffset(host, time, 5, s.Angle, o[0] * c - o[1] * n, o[0] * n + o[1] * c);
            }
            if (!Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, periodMs, time);
            Entity mark = GalleonShots.Mark(host);
            if (mark == null) return;
            LeucoryxShots.Place(host.Owner, "Galleon Cannon Target", mark.X, mark.Y);
            s.Angle = Math.Atan2(mark.Y - host.Y, mark.X - host.X);
            LeucoryxShots.Fire(host, time, 6, s.Angle, host.X, host.Y);
            s.Hurt = DelayMs;
        }
    }

    internal class GalleonFans : Behavior, IShootsProjectiles
    {
        private static readonly double[] Five = { 0, 35, -35, 70, -70 }, Four = { 17.5, -17.5, 52.5, -52.5 };
        private static readonly double[] Sides = { 0, 0.7, -0.7 };
        private readonly int periodMs, firstMs;

        private sealed class FanState { public int Cool, Volley; }

        public GalleonFans(int periodMs, int firstMs)
        {
            this.periodMs = periodMs;
            this.firstMs = firstMs;
        }

        public IEnumerable<int> ProjectileIds { get { yield return 0; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new FanState { Cool = Cooldown.OnEntry(firstMs, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (FanState)state;
            if (!Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, periodMs, time);
            Entity mark = GalleonShots.Mark(host);
            if (mark == null) return;
            double a = Math.Atan2(mark.Y - host.Y, mark.X - host.X), sx = -Math.Sin(a), sy = Math.Cos(a);
            foreach (double d in s.Volley++ % 2 == 0 ? Five : Four)
                foreach (double side in Sides)
                {
                    LeucoryxShots.FireOffset(host, time, 0, a + d * Math.PI / 180, side * sx, side * sy);
                    GalleonShots.Cone(host, mark.X, mark.Y);
                }
        }
    }

    internal class GalleonCarpetBomb : Behavior
    {
        private static readonly int[] PerTick = Enumerable.Repeat(1, 8).Concat(Enumerable.Repeat(2, 11)).Concat(Enumerable.Repeat(3, 19))
            .Concat(Enumerable.Repeat(4, 6)).Concat(Enumerable.Repeat(5, 6)).Concat(Enumerable.Repeat(6, 9)).Concat(Enumerable.Repeat(7, 2))
            .Concat(Enumerable.Repeat(8, 4)).ToArray();
        private const int FirstBurst = 31, FlightMs = 2000, StepMs = 200;
        private readonly int firstMs;

        private sealed class BombState { public int Cool; public bool Burst; }

        public GalleonCarpetBomb(int firstMs)
        {
            this.firstMs = firstMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new BombState { Cool = Cooldown.OnEntry(firstMs, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (BombState)state;
            if (!Cooldown.Elapse(ref s.Cool, time)) return;
            int n = s.Burst ? PerTick[Random.Next(PerTick.Length)] : FirstBurst;
            s.Cool = Cooldown.Rearm(s.Cool, s.Burst ? StepMs : 1000, time);
            s.Burst = true;
            if (!GalleonShots.AnyPlayer(host)) return;
            for (int i = 0; i < n; i++) Throw(host);
        }

        private static void Throw(Entity host)
        {
            double roll = Random.NextDouble() * 117.5, r = 5;
            for (int k = 0; k < 10; k++)
            {
                r = 5 + 1.5 * k;
                if ((roll -= r) <= 0) break;
            }
            double a = (15 + Random.NextDouble() * 150) * Math.PI / 180;
            var target = new Position { X = host.X + (float)(r * Math.Cos(a)), Y = host.Y + (float)(r * Math.Sin(a)) };
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xffff0000),
                TargetId = host.Id,
                PosA = target,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = FlightMs / 1000f
            }, null);
            host.Owner.Timers.Add(new WorldTimer(FlightMs, (world, t) =>
                SanctuaryBlast.Burst(world, target, 1.5f, 60, ConditionEffectIndex.Bleeding, 5000, host, look: Tuple.Create(0xFF0000, true))));
        }
    }

    internal class GalleonGoHome : Behavior
    {
        private readonly float speed, dx, dy;

        public GalleonGoHome(double tilesPerSecond, double dx = 0, double dy = 0)
        {
            speed = (float)tilesPerSecond;
            this.dx = (float)dx;
            this.dy = (float)dy;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null) return;
            float tx = e.SpawnPoint.X + dx, ty = e.SpawnPoint.Y + dy, ox = tx - host.X, oy = ty - host.Y;
            double d = Math.Sqrt(ox * ox + oy * oy), step = speed * time.thisTickTimes / 1000.0;
            if (d < 1e-3) return;
            if (d <= step) host.Move(tx, ty);
            else host.Move(host.X + (float)(ox / d * step), host.Y + (float)(oy / d * step));
            host.UpdateCount++;
        }
    }

    internal class GalleonScout : Behavior
    {
        private const float Speed = 15, Reach = 5, Leash = 30;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null || host.Owner == null) return;
            Position home = e.SpawnPoint;
            var target = state as Player;
            if (target == null || target.Owner != host.Owner || target.Dist(host) <= Reach || Far(target, home))
            {
                var pick = host.Owner.Players.Values.Where(p => p != target && p.IsVisibleToEnemy() && !Far(p, home) && p.Dist(host) > Reach).ToList();
                target = pick.Count > 0 ? pick[Random.Next(pick.Count)] : null;
                state = target;
            }
            if (target == null) return;
            float ox = target.X - host.X, oy = target.Y - host.Y;
            double d = Math.Sqrt(ox * ox + oy * oy), step = Speed * time.thisTickTimes / 1000.0;
            if (d < 1e-3) return;
            host.Move(host.X + (float)(ox / d * Math.Min(step, d)), host.Y + (float)(oy / d * Math.Min(step, d)));
            host.UpdateCount++;
        }

        private static bool Far(Entity p, Position home)
        {
            float x = p.X - home.X, y = p.Y - home.Y;
            return x * x + y * y > Leash * Leash;
        }
    }

    internal class GalleonTrail : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            ushort a;
            if (!host.Manager.GameData.IdToObjectType.TryGetValue(GalleonShots.HelperA, out a)) return;
            Entity lead = host.GetNearestEntity(70, a);
            if (lead == null) return;
            float ox = lead.X - host.X, oy = lead.Y - host.Y;
            double d = Math.Sqrt(ox * ox + oy * oy);
            double speed = d < 5 ? 0 : d < 7.3 ? 1.5 : d < 10 ? 4.5 : d < 12.9 ? 9 : 15;
            if (speed == 0) return;
            double step = Math.Min(d, speed * time.thisTickTimes / 1000.0);
            host.Move(host.X + (float)(ox / d * step), host.Y + (float)(oy / d * step));
            host.UpdateCount++;
        }
    }

    internal class BeachedCannonFire : Behavior, IShootsProjectiles
    {
        public IEnumerable<int> ProjectileIds { get { yield return 0; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            LeucoryxShots.Fire(host, time, 0, 1.5 * Math.PI, host.X, host.Y);
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing,
                PosA = new Position { X = 0.2f, Y = 1 },
                TargetId = host.Id,
                Color = new ARGB(0xff00ff00)
            }, null);
            GalleonShots.Cone(host, host.X, host.Y - 5);
            LeucoryxShots.Place(host.Owner, "Beached Cannon Ball", host.X, host.Y - 0.25f);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class BeachedCannonFlight : Behavior
    {
        private const float Speed = 10, Burst = 3;
        private const int LifeMs = 3000;
        private readonly int damage;

        private sealed class Flight { public double Angle; public int Left; }

        public BeachedCannonFlight(int damage)
        {
            this.damage = damage;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Flight { Angle = -Math.PI / 2, Left = LifeMs };
            var cannon = host.GetNearestEntity(1.5, host.Manager.GameData.IdToObjectType["Beached Cannon"]) as Enemy;
            Player hitter = cannon?.DamageCounter?.LastHitter;
            Entity ship = host.GetNearestEntity(40, host.Manager.GameData.IdToObjectType["Bilgewater's Galleon"]);
            if (cannon != null && hitter != null && hitter.Owner == host.Owner && hitter.Dist(cannon) > 0.01)
                f.Angle = Math.Atan2(cannon.Y - hitter.Y, cannon.X - hitter.X);
            else if (ship != null)
                f.Angle = Math.Atan2(ship.Y - host.Y, ship.X - host.X);
            state = f;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Flight;
            if (f == null || host.Owner == null) return;
            double step = Speed * time.thisTickTimes / 1000.0;
            host.Move(host.X + (float)(Math.Cos(f.Angle) * step), host.Y + (float)(Math.Sin(f.Angle) * step));
            host.UpdateCount++;
            var hit = (host.GetNearestEntity(Burst, host.Manager.GameData.IdToObjectType["Bilgewater's Galleon"])
                ?? host.GetNearestEntity(Burst, host.Manager.GameData.IdToObjectType["Galleon Parrot"])) as Enemy;
            f.Left -= time.thisTickTimes;
            if (hit == null && f.Left > 0) return;
            state = null;
            LeucoryxShots.Place(host.Owner, "Beached Cannon Explosion", host.X, host.Y);
            if (hit != null) DamageEnemy.Strike(host, hit, time, damage, true);
            (host as Enemy)?.Death(time);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
