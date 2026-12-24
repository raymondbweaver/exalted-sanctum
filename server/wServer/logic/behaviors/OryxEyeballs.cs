using System;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class ArtifactRing : Behavior
    {
        private readonly string child;
        private readonly int count, delayMs;
        private readonly double radius, stepDeg;

        public ArtifactRing(string child, int count, double stepDeg, double radius, int delayMs)
        {
            this.child = child;
            this.count = count;
            this.stepDeg = stepDeg;
            this.radius = radius;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(delayMs, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int)) return;
            int left = (int)state;
            if (!Cooldown.Elapse(ref left, time)) { state = left; return; }
            state = null;
            if (host.Owner == null) return;
            for (int i = 0; i < count; i++)
            {
                double a = stepDeg * i * Math.PI / 180;
                var e = Entity.Resolve(host.Manager, child);
                e.Move(host.X + (float)(radius * Math.Cos(a)), host.Y + (float)(radius * Math.Sin(a)));
                host.Owner.EnterWorld(e);
            }
        }
    }

    internal class ArtifactSpiral : Behavior
    {
        private readonly string child;
        private readonly double turnDeg;
        private readonly int delayMs;
        private readonly Cooldown coolDown;

        private sealed class SpiralState { public int Cool, Shot; }

        public ArtifactSpiral(string child, Cooldown coolDown, double turnDeg, int delayMs)
        {
            this.child = child;
            this.coolDown = coolDown.Normalize();
            this.turnDeg = turnDeg;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new SpiralState { Cool = Cooldown.OnEntry(delayMs, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as SpiralState;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            var e = Entity.Resolve(host.Manager, child);
            ArtifactBurst.Heading.Add(e, (turnDeg * (s.Shot / 2) + (s.Shot % 2 == 1 ? 180 : 0)) % 360);
            e.Move(host.X, host.Y);
            host.Owner.EnterWorld(e);
            s.Shot++;
        }
    }

    internal class PanicCycle : Behavior
    {
        private const int CycleMs = 3000, DashAtMs = 2400, DashMs = 800;
        private const double DashTilesPerSec = 10;
        private static readonly int[] NormalAt = { 0, 800, 1600 }, ExaltedAt = { 0, 400, 800, 1200, 1600, 2000 };
        private static readonly bool[] NormalDiag = { false, true, false }, ExaltedDiag = { false, false, true, true, false, false };

        private readonly string child;
        private readonly int firstMs;
        private readonly int[] at;
        private readonly bool[] diagonal;

        private sealed class PanicState { public int T, DashLeft; public double Dx, Dy; }

        public PanicCycle(string child, bool exalted, int firstMs)
        {
            this.child = child;
            this.firstMs = firstMs;
            at = exalted ? ExaltedAt : NormalAt;
            diagonal = exalted ? ExaltedDiag : NormalDiag;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new PanicState { T = -firstMs };
        }

        private static bool Crossed(int from, int to, int offset)
        {
            if (to < 0) return false;
            from = Math.Max(from, -1);
            return Math.Floor((double)(to - offset) / CycleMs) > Math.Floor((double)(from - offset) / CycleMs) && to >= offset;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as PanicState;
            if (s == null || host.Owner == null) return;
            int from = s.T;
            s.T += time.thisTickTimes;
            if (Crossed(from, s.T, DashAtMs))
            {
                var players = SanctuaryRooms.PlayersIn(host.Owner, SanctuaryRoom.Oryx).ToList();
                var p = players.Count > 0 ? players[Random.Next(players.Count)] : null;
                double dx = p == null ? 0 : p.X - host.X, dy = p == null ? 0 : p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > 0.01) { s.Dx = dx / d; s.Dy = dy / d; s.DashLeft = DashMs; }
            }
            if (s.DashLeft > 0 && !host.HasConditionEffect(ConditionEffects.Paralyzed))
            {
                double step = DashTilesPerSec * time.thisTickTimes / 1000.0;
                s.DashLeft -= time.thisTickTimes;
                if (host.ValidateAndMove(host.X + (float)(s.Dx * step), host.Y + (float)(s.Dy * step))) host.UpdateCount++;
                else s.DashLeft = 0;
            }
            if (host.HasConditionEffect(ConditionEffects.Stunned)) return;
            for (int i = 0; i < at.Length; i++)
                if (Crossed(from, s.T, at[i]))
                    for (int k = 0; k < 4; k++)
                    {
                        var e = Entity.Resolve(host.Manager, child);
                        ArtifactBurst.Heading.Add(e, (diagonal[i] ? 45.0 : 0.0) + 90 * k);
                        e.Move(host.X, host.Y);
                        host.Owner.EnterWorld(e);
                    }
        }
    }

    internal class EyeWalk : Behavior
    {
        private readonly double speed, range;
        private readonly int lifeMs;
        private readonly string openStyle;

        private sealed class WalkState { public double Flown; public int Age; public bool Stopped; public int Linger; }

        public EyeWalk(double tilesPerSec, double range, int lifeMs, string openStyle = "SetAlt1")
        {
            speed = tilesPerSec;
            this.range = range;
            this.lifeMs = lifeMs;
            this.openStyle = openStyle;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new WalkState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as WalkState;
            if (s == null || host.Owner == null) return;
            s.Age += time.thisTickTimes;
            if (s.Stopped) { s.Linger -= time.thisTickTimes; if (s.Linger <= 0) host.Owner.LeaveWorld(host); return; }
            if (s.Age >= lifeMs) { host.Owner.LeaveWorld(host); return; }
            double step = Math.Min(speed * time.thisTickTimes / 1000.0, range - s.Flown);
            if (step <= 0.001) return;
            object h;
            double heading = (ArtifactBurst.Heading.TryGetValue(host, out h) ? (double)h : 0) * Math.PI / 180;
            if (host.ValidateAndMove((float)(host.X + step * Math.Cos(heading)), (float)(host.Y + step * Math.Sin(heading))))
            {
                if (s.Flown == 0 && openStyle != null) host.SetPresentationStyle(openStyle, time);
                s.Flown += step;
                host.UpdateCount++;
            }
            else { s.Stopped = true; s.Linger = LogicTicker.ExaltTickMs; }
        }
    }

    internal class CircleParent : Behavior
    {
        private readonly ushort target;
        private readonly double degPerSec;

        private sealed class CircleState { public double Radius = -1; }

        public CircleParent(string target, double degPerSec)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.degPerSec = degPerSec;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new CircleState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as CircleState;
            var p = host.GetNearestEntity(30, target);
            if (s == null || p == null) return;
            double dx = host.X - p.X, dy = host.Y - p.Y;
            if (s.Radius < 0) s.Radius = Math.Sqrt(dx * dx + dy * dy);
            double a = Math.Atan2(dy, dx) + degPerSec * Math.PI / 180 * time.thisTickTimes / 1000.0;
            host.Move(p.X + (float)(s.Radius * Math.Cos(a)), p.Y + (float)(s.Radius * Math.Sin(a)));
            host.UpdateCount++;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
