using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class Revolve : Behavior
    {
        private readonly ushort target;
        private readonly double degPerSec, range;

        public Revolve(string target, double degPerSec, double range = 20)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.degPerSec = degPerSec;
            this.range = range;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Entity at = host.GetNearestEntity(range, target);
            if (at == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double dx = host.X - at.X, dy = host.Y - at.Y;
            double r = Math.Sqrt(dx * dx + dy * dy);
            if (r < 0.01) return;
            double a = Math.Atan2(dy, dx) + degPerSec * Math.PI / 180 * time.thisTickTimes / 1000.0;
            host.ValidateAndMove(at.X + (float)(r * Math.Cos(a)), at.Y + (float)(r * Math.Sin(a)));
            host.UpdateCount++;
        }
    }

    internal class InvulnerableWhileAreaEmpty : Behavior
    {
        private readonly ushort target;
        private readonly double radius;

        public InvulnerableWhileAreaEmpty(string target, double radius)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.radius = radius;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = false;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Entity at = host.GetNearestEntity(40, target);
            bool empty = at != null && at.GetNearestEntity(radius, null) == null;
            if (state is bool && (bool)state == empty) return;
            Set(host, empty);
            state = empty;
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            if (state is bool && (bool)state) Set(host, false);
        }

        private static void Set(Entity host, bool on)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = on ? -1 : 0 });
        }
    }

    internal class ThrowAt : Behavior
    {
        private readonly ushort child;
        private readonly double[][] spots;
        private readonly int flightMs;
        private readonly uint colour;

        public ThrowAt(string child, double[][] spots, int flightMs = 1400, uint colour = 0xD80A0A)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.spots = spots;
            this.flightMs = flightMs;
            this.colour = colour;
        }

        public static double[][] Ring(double r, bool diagonal)
        {
            double d = diagonal ? r / Math.Sqrt(2) : r;
            return diagonal
                ? new[] { new[] { d, d }, new[] { -d, d }, new[] { -d, -d }, new[] { d, -d } }
                : new[] { new[] { r, 0.0 }, new[] { 0.0, r }, new[] { -r, 0.0 }, new[] { 0.0, -r } };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var from = new Position { X = host.X, Y = host.Y };
            foreach (var s in spots)
            {
                var to = new Position { X = host.X + (float)s[0], Y = host.Y + (float)s[1] };
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw, TargetId = host.Id, PosA = to, PosB = from,
                    Color = new ARGB(0xff000000 | colour), Duration = flightMs / 1000f
                }, null);
                var enemy = host as Enemy;
                host.Owner.Timers.Add(new WorldTimer(flightMs, (world, t) =>
                {
                    if (world.Enemies == null) return;
                    Entity e = Entity.Resolve(world.Manager, child);
                    e.Move(to.X, to.Y);
                    if (e is Enemy && enemy != null) (e as Enemy).Terrain = enemy.Terrain;
                    world.EnterWorld(e);
                }));
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class HopToPoint : Behavior
    {
        private readonly ushort point;
        private readonly double range;

        public HopToPoint(string point, double range = 20)
        {
            this.point = BehaviorDb.InitGameData.IdToObjectType[point];
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var spots = new System.Collections.Generic.List<Entity>();
            foreach (var e in host.GetNearestEntities(range, point))
                if ((e.X - host.X) * (e.X - host.X) + (e.Y - host.Y) * (e.Y - host.Y) > 1) spots.Add(e);
            if (spots.Count == 0) return;
            var to = spots[Random.Next(spots.Count)];
            host.Move(to.X, to.Y);
            host.UpdateCount++;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class PatrolCorners : Behavior
    {
        private readonly ushort centre;
        private readonly double half, speed;
        private readonly int dwellMs;

        private sealed class S { public int Corner = -1; public int Wait, StepLeft; public double StepAngle; }
        private const double DwellSpeed = 1.2, DwellReach = 1.5;

        public PatrolCorners(string centre, double half, double speed, int dwellMs)
        {
            this.centre = BehaviorDb.InitGameData.IdToObjectType[centre];
            this.half = half;
            this.speed = speed;
            this.dwellMs = dwellMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Corner = Random.Next(4) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            Entity at = s == null ? null : host.GetNearestEntity(40, centre);
            if (at == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double tx = at.X + (s.Corner % 2 == 0 ? half : -half), ty = at.Y + (s.Corner < 2 ? half : -half);
            if (s.Wait > 0)
            {
                s.Wait -= time.thisTickTimes;
                if (s.Wait <= 0) { s.Corner = (s.Corner + 1 + Random.Next(3)) % 4; return; }
                s.StepLeft -= time.thisTickTimes;
                if (s.StepLeft <= 0)
                {
                    s.StepLeft = LogicTicker.ExaltTickMs;
                    double ox = host.X - tx, oy = host.Y - ty;
                    s.StepAngle = ox * ox + oy * oy > DwellReach * DwellReach ? Math.Atan2(-oy, -ox) : Random.NextDouble() * 2 * Math.PI;
                }
                double jog = DwellSpeed * time.thisTickTimes / 1000.0;
                host.ValidateAndMove(host.X + (float)(Math.Cos(s.StepAngle) * jog), host.Y + (float)(Math.Sin(s.StepAngle) * jog));
                host.UpdateCount++;
                return;
            }
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = host.GetSpeed((float)speed) * time.thisTickTimes / 1000.0;
            if (d <= step)
            {
                host.ValidateAndMove((float)tx, (float)ty);
                s.Wait = dwellMs;
            }
            else host.ValidateAndMove(host.X + (float)(dx / d * step), host.Y + (float)(dy / d * step));
            host.UpdateCount++;
        }
    }

    internal class EffectOnEntry : Behavior
    {
        private readonly EffectType type;
        private readonly float x, y;
        private readonly uint colour;
        private readonly bool atSelf;

        public EffectOnEntry(EffectType type, double x, double y = 0, uint colour = 0, bool atSelf = false)
        {
            this.colour = colour;
            this.atSelf = atSelf;
            this.type = type;
            this.x = (float)x;
            this.y = (float)y;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var at = atSelf ? new Position { X = host.X, Y = host.Y } : new Position { X = x, Y = y };
            host.Owner?.BroadcastPacket(new ShowEffectPacket { EffectType = type, TargetId = host.Id, PosA = at, Color = new ARGB(colour == 0 ? 0 : 0xff000000 | colour) }, null);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class WalkLoop : Behavior
    {
        private readonly ushort centre;
        private readonly double[][] points;
        private readonly double speed;
        private readonly bool loop;

        public WalkLoop(string centre, double[][] points, double speed, bool loop = true)
        {
            this.centre = BehaviorDb.InitGameData.IdToObjectType[centre];
            this.points = points;
            this.speed = speed;
            this.loop = loop;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int i = state is int ? (int)state : 0;
            Entity at = host.GetNearestEntity(40, centre);
            if (at == null || i >= points.Length || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double step = host.GetSpeed((float)speed) * time.thisTickTimes / 1000.0;
            while (step > 1e-4 && i < points.Length)
            {
                double tx = at.X + points[i][0], ty = at.Y + points[i][1];
                double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > step)
                {
                    host.ValidateAndMove(host.X + (float)(dx / d * step), host.Y + (float)(dy / d * step));
                    break;
                }
                host.ValidateAndMove((float)tx, (float)ty);
                step -= d;
                i++;
                if (i >= points.Length && loop) i = 0;
            }
            host.UpdateCount++;
            state = i;
        }
    }

    internal class MarchFile : Behavior
    {
        private readonly ushort follower;
        private readonly double gap, range;

        private sealed class Trail { public List<float[]> Points = new List<float[]>(); public HashSet<int> File; }

        public MarchFile(string follower, double gap, double range = 8)
        {
            this.follower = BehaviorDb.InitGameData.IdToObjectType[follower];
            this.gap = gap;
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (!(state is Trail)) state = new Trail();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var t = state as Trail;
            if (t == null) return;
            var pts = t.Points;
            if (pts.Count == 0 || Dist(pts[0][0], pts[0][1], host.X, host.Y) > 0.05) pts.Insert(0, new[] { host.X, host.Y });
            var file = new List<Entity>(host.GetNearestEntities(range, follower));
            if (t.File == null)
            {
                if (file.Count == 0) return;
                t.File = new HashSet<int>();
                foreach (var e in file) t.File.Add(e.Id);
            }
            file.RemoveAll(e => !t.File.Contains(e.Id));
            if (file.Count == 0) return;
            file.Sort((a, b) => a.Id.CompareTo(b.Id));
            double need = gap * file.Count, run = 0;
            for (int i = 1; i < pts.Count; i++)
            {
                run += Dist(pts[i - 1][0], pts[i - 1][1], pts[i][0], pts[i][1]);
                if (run > need + 1) { pts.RemoveRange(i + 1, pts.Count - i - 1); break; }
            }
            for (int k = 0; k < file.Count; k++)
            {
                double want = gap * (k + 1), walked = 0;
                for (int i = 1; i < pts.Count; i++)
                {
                    double seg = Dist(pts[i - 1][0], pts[i - 1][1], pts[i][0], pts[i][1]);
                    if (walked + seg >= want)
                    {
                        double f = seg < 1e-6 ? 0 : (want - walked) / seg;
                        var e = file[k];
                        e.Move(pts[i - 1][0] + (float)((pts[i][0] - pts[i - 1][0]) * f), pts[i - 1][1] + (float)((pts[i][1] - pts[i - 1][1]) * f));
                        e.UpdateCount++;
                        break;
                    }
                    walked += seg;
                }
            }
        }

        private static double Dist(float ax, float ay, float bx, float by)
        {
            return Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
        }
    }

    internal class CirclePoints : Behavior
    {
        private readonly ushort point;
        private readonly double speed, radius;
        private readonly int circleMs;

        private sealed class S { public Entity Point; public int Left = -1; }

        public CirclePoints(string point, double speed, double radius, int circleMs)
        {
            this.point = BehaviorDb.InitGameData.IdToObjectType[point];
            this.speed = speed;
            this.radius = radius;
            this.circleMs = circleMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            if (s.Point == null || s.Point.Owner == null || s.Left == 0)
            {
                var all = new List<Entity>(host.GetNearestEntities(40, point));
                if (s.Point != null) all.Remove(s.Point);
                if (all.Count == 0) return;
                s.Point = all[Random.Next(all.Count)];
                s.Left = -1;
            }
            double step = host.GetSpeed((float)speed) * time.thisTickTimes / 1000.0;
            double dx = host.X - s.Point.X, dy = host.Y - s.Point.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (s.Left < 0 && d > radius + step)
                host.ValidateAndMove(host.X - (float)(dx / d * step), host.Y - (float)(dy / d * step));
            else
            {
                if (s.Left < 0) s.Left = circleMs;
                double a = Math.Atan2(dy, dx) + step / radius;
                host.ValidateAndMove(s.Point.X + (float)(radius * Math.Cos(a)), s.Point.Y + (float)(radius * Math.Sin(a)));
                s.Left = Math.Max(0, s.Left - time.thisTickTimes);
            }
            host.UpdateCount++;
        }
    }

    internal class ThrowSelfTo : Behavior
    {
        private readonly ushort target;
        private readonly int flightMs;

        public ThrowSelfTo(string target, int flightMs)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.flightMs = flightMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Entity at = host.GetNearestEntity(40, target);
            if (at == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall,
                TargetId = host.Id, PosA = new Position { X = at.X, Y = at.Y },
                PosB = new Position { X = host.X, Y = host.Y }, Color = new ARGB(host.ObjectType), Duration = flightMs / 1000f
            }, null);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
