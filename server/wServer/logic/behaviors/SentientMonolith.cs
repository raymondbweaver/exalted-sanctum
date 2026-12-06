using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal static class MonolithFire
    {
        [ThreadStatic] private static Random rand;

        public static Random Rand { get { return rand ?? (rand = new Random()); } }

        public static void Volley(Entity host, RealmTime time, int projectileId, Position pos, double angleDeg, int count, double gapDeg)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectileId);
            if (desc == null || host.Owner == null) return;
            int dmg = Enemy.ScaleShot(host, Rand.Next(desc.MinDamage, desc.MaxDamage));
            double a = angleDeg * Math.PI / 180, gap = gapDeg * Math.PI / 180;
            byte first = 0;
            for (int i = 0; i < count; i++)
            {
                Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(a + gap * i));
                host.Owner.EnterWorld(prj);
                if (i == 0) first = prj.ProjectileId;
            }
            host.Owner.BroadcastPacket(new MultiShootPacket
            {
                BulletId = first, OwnerId = host.Id, Position = pos, Angle = (float)a, Damage = (short)dmg,
                BulletType = (byte)desc.BulletType, AngleIncrement = (float)gap, NumShots = (byte)count
            }, null);
        }

        public static double AngleTo(Entity host, Entity e)
        {
            return Math.Atan2(e.Y - host.Y, e.X - host.X) * 180 / Math.PI;
        }

        public static bool PillarUp(Entity host, ushort kind, double range)
        {
            foreach (Entity e in host.GetNearestEntities(range, kind))
                if (!e.HasConditionEffect(ConditionEffects.Invulnerable)) return true;
            return false;
        }
    }

    internal class MonolithSpot
    {
        public int Id, Count;
        public double Turn, Forward, Across, Gap;

        public MonolithSpot(int id, double turn, double forward = 0, double across = 0, int count = 1, double gap = 0)
        {
            Id = id; Turn = turn; Forward = forward; Across = across; Count = count; Gap = gap;
        }
    }

    internal class MonolithShots : Behavior, IShootsProjectiles
    {
        public enum Aim { Fixed, Random, Player }

        private readonly MonolithSpot[] spots;
        private readonly int periodMs, offsetMs, volleys;
        private readonly double startDeg, stepDeg, range;
        private readonly Aim aim;

        private class S { public int Wait, Done; public double Base; }

        public MonolithShots(MonolithSpot[] spots, int periodMs, double startDeg = 0, double stepDeg = 0, Aim aim = Aim.Fixed,
            int offsetMs = 0, int volleys = 0, double range = 30)
        {
            this.spots = spots;
            this.periodMs = periodMs;
            this.offsetMs = offsetMs;
            this.volleys = volleys;
            this.startDeg = startDeg;
            this.stepDeg = stepDeg;
            this.aim = aim;
            this.range = range;
        }

        public IEnumerable<int> ProjectileIds { get { foreach (var s in spots) yield return s.Id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Wait = offsetMs, Base = aim == Aim.Random ? MonolithFire.Rand.NextDouble() * 360 : startDeg };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || (volleys > 0 && s.Done >= volleys)) return;
            s.Wait -= time.thisTickTimes;
            if (s.Wait > 0) return;
            s.Wait += periodMs;
            if (s.Wait <= 0) s.Wait = periodMs;
            Entity player = host.GetNearestEntity(range, null);
            if (player == null) return;
            double bas = aim == Aim.Player ? MonolithFire.AngleTo(host, player) + startDeg : s.Base + stepDeg * s.Done;
            s.Done++;
            foreach (MonolithSpot sp in spots)
            {
                double a = (bas + sp.Turn) * Math.PI / 180;
                var pos = new Position
                {
                    X = host.X + (float)(Math.Cos(a) * sp.Forward - Math.Sin(a) * sp.Across),
                    Y = host.Y + (float)(Math.Sin(a) * sp.Forward + Math.Cos(a) * sp.Across)
                };
                MonolithFire.Volley(host, time, sp.Id, pos, bas + sp.Turn, sp.Count, sp.Gap);
            }
        }

        public static MonolithSpot[] Ring(int id, double r, int count, int shots = 1, double gap = 0)
        {
            var list = new MonolithSpot[count];
            for (int i = 0; i < count; i++) list[i] = new MonolithSpot(id, 360.0 * i / count, r, 0, shots, gap);
            return list;
        }

        public static MonolithSpot[] Join(params MonolithSpot[][] parts)
        {
            var all = new List<MonolithSpot>();
            foreach (var p in parts) all.AddRange(p);
            return all.ToArray();
        }

        public static MonolithSpot[] Shotgun()
        {
            var list = new List<MonolithSpot>();
            for (int w = 0; w < 4; w++)
            {
                double t = 90 * w;
                list.Add(new MonolithSpot(5, t, 0, -1)); list.Add(new MonolithSpot(5, t)); list.Add(new MonolithSpot(5, t, 0, 1));
                list.Add(new MonolithSpot(6, t, 0, -0.5)); list.Add(new MonolithSpot(6, t, 0, 0.5));
                list.Add(new MonolithSpot(7, t));
            }
            return list.ToArray();
        }

        public static MonolithSpot[] StarArcs()
        {
            var list = new List<MonolithSpot>();
            for (int k = 0; k < 4; k++)
                for (int j = 0; j < 11; j++)
                    list.Add(new MonolithSpot(2, 90 * k + 5 * j, -22));
            return list.ToArray();
        }

        public static MonolithSpot[] StarWarnings()
        {
            var list = new MonolithSpot[24];
            for (int i = 0; i < 24; i++) list[i] = new MonolithSpot(14, 15 * i, -21.5);
            return list;
        }
    }

    internal class MonolithStarRain : Behavior, IShootsProjectiles
    {
        private static readonly double[] Turns = { -40, -10, 20 };
        private readonly int firstMs, rounds;
        private readonly MonolithSpot[] arcs = MonolithShots.StarArcs();

        private class S { public int Wait, Round, Second; public double Turn = double.NaN; }

        public MonolithStarRain(int firstMs, int rounds) { this.firstMs = firstMs; this.rounds = rounds; }

        public IEnumerable<int> ProjectileIds { get { yield return 2; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new S { Wait = firstMs }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || s.Round >= rounds) return;
            s.Wait -= time.thisTickTimes;
            if (s.Wait > 0) return;
            if (s.Second == 0)
            {
                double t;
                do t = Turns[MonolithFire.Rand.Next(Turns.Length)]; while (t == s.Turn);
                s.Turn = t;
            }
            if (host.GetNearestEntity(30, null) != null)
                foreach (MonolithSpot sp in arcs)
                {
                    double a = (s.Turn + sp.Turn) * Math.PI / 180;
                    var pos = new Position { X = host.X + (float)(Math.Cos(a) * sp.Forward), Y = host.Y + (float)(Math.Sin(a) * sp.Forward) };
                    MonolithFire.Volley(host, time, 2, pos, s.Turn + sp.Turn, 1, 0);
                }
            if (s.Second == 0) { s.Second = 1; s.Wait += 400; }
            else { s.Second = 0; s.Round++; s.Wait += 2630; }
        }
    }

    internal class MonolithLasers : Behavior, IShootsProjectiles
    {
        private enum Kind { Turning, Sweep, Aimed }

        private class S { public int Wait, Step, Lead = -1; public Kind Kind; public bool Gap = true; public double Base; }

        public IEnumerable<int> ProjectileIds { get { yield return 1; yield return 4; yield return 8; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new S { Wait = 1800 }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            if (s.Lead >= 0)
            {
                s.Lead -= time.thisTickTimes;
                if (s.Lead <= 0)
                {
                    Fire(host, time, 4, s.Base, s.Step % 2 == 1 ? 1 : 2);
                    s.Lead = -1;
                }
            }
            s.Wait -= time.thisTickTimes;
            if (s.Wait > 0) return;
            if (s.Gap)
            {
                s.Gap = false;
                s.Kind = (Kind)MonolithFire.Rand.Next(3);
                s.Step = 0;
                s.Base = MonolithFire.Rand.NextDouble() * 360;
            }
            Entity player = host.GetNearestEntity(30, null);
            switch (s.Kind)
            {
                case Kind.Turning:
                    if (player != null) Fire(host, time, 1, s.Base + 4 * s.Step, 2, 180);
                    Next(s, 41, 200);
                    break;
                case Kind.Sweep:
                    if (player != null) Fire(host, time, 4, s.Base + 11 * s.Step, 1);
                    Next(s, 21, 400);
                    break;
                case Kind.Aimed:
                    if (player != null)
                    {
                        int n = s.Step % 2 == 0 ? 1 : 2;
                        s.Base = MonolithFire.AngleTo(host, player) - (n == 2 ? 20 : 0);
                        Fire(host, time, 8, s.Base, n);
                        s.Lead = 600;
                    }
                    Next(s, 7, 1610);
                    break;
            }
        }

        private static void Next(S s, int steps, int periodMs)
        {
            s.Step++;
            if (s.Step < steps) { s.Wait += periodMs; return; }
            s.Gap = true;
            s.Wait += periodMs + 2000;
        }

        private static void Fire(Entity host, RealmTime time, int id, double angle, int count, double gap = 40)
        {
            MonolithFire.Volley(host, time, id, new Position { X = host.X, Y = host.Y }, angle, count, gap);
        }
    }

    internal class MonolithMeteorWaves : Behavior
    {
        private readonly ushort explosion;
        private readonly int firstMs, waves;

        private class S { public int Wait, Done; }

        public MonolithMeteorWaves(int firstMs, int waves)
        {
            explosion = BehaviorDb.InitGameData.IdToObjectType["Sentient Monolith Explosion"];
            this.firstMs = firstMs;
            this.waves = waves;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new S { Wait = firstMs }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || s.Done >= waves || host.Owner == null) return;
            s.Wait -= time.thisTickTimes;
            if (s.Wait > 0) return;
            s.Wait += 2630;
            bool b = s.Done++ % 2 == 1;
            var at = new List<double[]>
            {
                new[] { 4.0, b ? 135 : 45 }, new[] { 4.0, b ? 315 : 225 }
            };
            for (int i = 0; i < 4; i++) at.Add(new[] { 8.0, (b ? 45 : 0) + 90 * i });
            for (int i = 0; i < 8; i++) at.Add(new[] { 12.0, (b ? 22.5 : 0) + 45 * i });
            foreach (double[] p in at)
            {
                double a = p[1] * Math.PI / 180;
                Entity e = Entity.Resolve(host.Manager, explosion);
                e.Move(host.X + (float)(Math.Cos(a) * p[0]), host.Y + (float)(Math.Sin(a) * p[0]));
                host.Owner.EnterWorld(e);
            }
        }
    }

    internal class MonolithTether : Behavior
    {
        private readonly ushort[] kinds;
        private readonly uint colour;
        private readonly bool inward;

        public MonolithTether(uint colour, bool inward, params string[] kinds)
        {
            this.colour = colour;
            this.inward = inward;
            this.kinds = new ushort[kinds.Length];
            for (int i = 0; i < kinds.Length; i++) this.kinds[i] = BehaviorDb.InitGameData.IdToObjectType[kinds[i]];
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int wait = (state is int ? (int)state : 0) - time.thisTickTimes;
            if (wait > 0) { state = wait; return; }
            state = wait + 200 <= 0 ? 200 : wait + 200;
            if (host.Owner == null || host.GetNearestEntity(30, null) == null) return;
            foreach (ushort k in kinds)
            {
                Entity e = host.GetNearestEntity(30, k);
                if (e == null) continue;
                var me = new Position { X = host.X, Y = host.Y };
                var it = new Position { X = e.X, Y = e.Y };
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Stream, TargetId = 0, PosA = inward ? it : me, PosB = inward ? me : it, Color = new ARGB(colour)
                }, null);
            }
        }
    }

    internal class MonolithKeepCount : Behavior
    {
        private readonly ushort kind;
        private readonly int count, delayMs;
        private readonly double radius;

        public MonolithKeepCount(string kind, int count, double radius, int delayMs)
        {
            this.kind = BehaviorDb.InitGameData.IdToObjectType[kind];
            this.count = count;
            this.radius = radius;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            int have = Count(host);
            for (int i = have; i < count; i++) Make(host);
            state = delayMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int wait = (state is int ? (int)state : 0) - time.thisTickTimes;
            if (wait > 0) { state = wait; return; }
            state = delayMs;
            if (Count(host) < count) Make(host);
        }

        private int Count(Entity host)
        {
            int n = 0;
            foreach (Entity _ in host.GetNearestEntities(40, kind)) n++;
            return n;
        }

        private void Make(Entity host)
        {
            if (host.Owner == null) return;
            double a = MonolithFire.Rand.NextDouble() * Math.PI * 2;
            Entity e = Entity.Resolve(host.Manager, kind);
            e.Move(host.X + (float)(Math.Cos(a) * radius), host.Y + (float)(Math.Sin(a) * radius));
            host.Owner.EnterWorld(e);
        }
    }

    internal class MonolithPillarIs : ConditionalBehavior
    {
        private readonly ushort kind;
        private readonly bool up;

        public MonolithPillarIs(string kind, bool up = true)
        {
            this.kind = BehaviorDb.InitGameData.IdToObjectType[kind];
            this.up = up;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Result = MonolithFire.PillarUp(host, kind, 40) == up;
        }
    }

    internal class MonolithPillarTransition : Transition
    {
        private readonly ushort kind;
        private readonly bool up;

        public MonolithPillarTransition(string kind, bool up, string targetState)
            : base(targetState)
        {
            this.kind = BehaviorDb.InitGameData.IdToObjectType[kind];
            this.up = up;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return MonolithFire.PillarUp(host, kind, 40) == up;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
