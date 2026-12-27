using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal sealed class CourtyardRun
    {
        public Entity Host;
        public RealmTime Time;
        public int Tick;
        public int Loops;
        public bool Started, Done;
        public double Aim, Angle;
        public int Kind = -1;
        public int Sign = 1;

        public Random Dice => Behavior.Random;

        public void Fire(int id, double off = 0, int count = 1, double gap = 0)
        {
            LibraryShots.Fire(Host, id, Host.X, Host.Y, Aim + off, Time, count, gap);
        }

        public void FireAt(int id, double angle, int count = 1, double gap = 0)
        {
            LibraryShots.Fire(Host, id, Host.X, Host.Y, angle, Time, count, gap);
        }

        public void FireFrom(int id, double along, double across, double off = 0)
        {
            double a = Aim * Math.PI / 180;
            double x = Host.X + Math.Cos(a) * along - Math.Sin(a) * across, y = Host.Y + Math.Sin(a) * along + Math.Cos(a) * across;
            LibraryShots.Fire(Host, id, x, y, Aim + off, Time);
        }

        public void Flash(float period, float cycles, uint colour)
        {
            LibraryShots.Flash(Host, period, cycles, colour);
        }

        public void Condition(ConditionEffectIndex effect, int ms)
        {
            Host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = ms });
        }

        public void Throw(int objectType, double fromX, double fromY, float seconds)
        {
            Host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = (EffectType) 16, TargetId = Host.Id, PosA = new Position { X = Host.X, Y = Host.Y },
                PosB = new Position { X = (float) fromX, Y = (float) fromY }, Color = new ARGB((uint) objectType), Duration = seconds
            }, null);
        }

        private enum Feet { Still, Chase, Away, Line, Circle }
        private Feet feet = Feet.Still;
        private double speed, near, toX, toY, angle, turn;
        public Entity Player;

        public void Stand() { feet = Feet.Still; }

        public void Chase(double tilesPerSecond, double to = 1) { feet = Feet.Chase; speed = tilesPerSecond; near = to; }

        public void Away(double tilesPerSecond) { feet = Feet.Away; speed = tilesPerSecond; }

        public void Dash(double tilesPerSecond)
        {
            if (Player == null) return;
            feet = Feet.Line; speed = tilesPerSecond; toX = Player.X; toY = Player.Y;
        }

        public void DashAlong(double tiles, double tilesPerSecond)
        {
            double a = Aim * Math.PI / 180, d = Player == null ? tiles : Math.Min(tiles, Player.Dist(Host));
            feet = Feet.Line; speed = tilesPerSecond; toX = Host.X + Math.Cos(a) * d; toY = Host.Y + Math.Sin(a) * d;
        }

        public void Circle(double radius, int periodMs, double fromDeg)
        {
            angle = fromDeg * Math.PI / 180;
            feet = Feet.Circle; speed = radius; turn = 2 * Math.PI / periodMs;
            toX = Host.X - Math.Cos(angle) * radius; toY = Host.Y - Math.Sin(angle) * radius;
        }

        internal void Move()
        {
            int dt = Time.thisTickTimes;
            double step = speed * dt / 1000;
            switch (feet)
            {
                case Feet.Chase:
                case Feet.Away:
                    if (Player == null) return;
                    double dx = Player.X - Host.X, dy = Player.Y - Host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                    if (d < 0.01) return;
                    if (feet == Feet.Chase) step = Math.Min(step, d - near); else step = -step;
                    if (feet == Feet.Away || step > 0) Walk(Host, dx / d * step, dy / d * step);
                    return;
                case Feet.Line:
                    double lx = toX - Host.X, ly = toY - Host.Y, left = Math.Sqrt(lx * lx + ly * ly);
                    if (left <= step) feet = Feet.Still;
                    if (left > 0.01 && !Walk(Host, lx * Math.Min(1, step / left), ly * Math.Min(1, step / left))) feet = Feet.Still;
                    return;
                case Feet.Circle:
                    angle += turn * dt;
                    Walk(Host, toX + Math.Cos(angle) * speed - Host.X, toY + Math.Sin(angle) * speed - Host.Y);
                    return;
            }
        }

        internal static bool Walk(Entity host, double dx, double dy)
        {
            int n = Math.Max(1, (int) Math.Ceiling(Math.Sqrt(dx * dx + dy * dy) / 0.5));
            for (int i = 0; i < n; i++)
                if (!host.ValidateAndMove((float) (host.X + dx / n), (float) (host.Y + dy / n))) return false;
            host.UpdateCount++;
            return true;
        }
    }

    internal sealed class CourtyardStep
    {
        public readonly int Ms;
        public readonly Action<CourtyardRun> Act;

        public CourtyardStep(int ms, Action<CourtyardRun> act)
        {
            Ms = ms;
            Act = act;
        }
    }

    internal class CourtyardCycle : Behavior
    {
        private readonly double range, below;
        private readonly int loopMs;
        private readonly CourtyardStep[] steps;

        public CourtyardCycle(double range, int loopMs, double below, params CourtyardStep[] steps)
        {
            this.range = range;
            this.loopMs = loopMs;
            this.below = below;
            this.steps = steps;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = state as CourtyardRun ?? new CourtyardRun { Host = host };
            var r = (CourtyardRun) state;
            r.Tick = 0;
            r.Loops = 0;
            r.Started = false;
            r.Done = false;
            r.Stand();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as CourtyardRun;
            if (r == null || r.Done) return;
            Entity player = host.GetNearestEntity(range, null);
            if (!r.Started)
            {
                if (player == null) return;
                var enemy = host as Enemy;
                if (below > 0 && (enemy == null || enemy.MaxHP <= 0 || (double) enemy.HP / enemy.MaxHP >= below)) return;
                r.Started = true;
                r.Tick = 0;
            }
            else if (loopMs > 0 && player == null) return;
            else r.Tick++;

            LogicTicker logic = host.Manager.Logic;
            if (loopMs > 0 && r.Tick >= logic.TicksFor(loopMs))
            {
                r.Tick = 0;
                r.Loops++;
            }
            if (player != null) r.Aim = Math.Atan2(player.Y - host.Y, player.X - host.X) * 180 / Math.PI;
            r.Time = time;
            r.Player = player;
            int last = 0;
            foreach (CourtyardStep s in steps)
            {
                int at = s.Ms <= 0 ? 0 : logic.TicksFor(s.Ms);
                if (at > last) last = at;
                if (at == r.Tick) s.Act(r);
            }
            r.Move();
            if (loopMs <= 0 && r.Tick >= last && !Walks) r.Done = true;
        }

        public bool Walks { get; set; }
    }

    internal class DoorSwitchShove : Behavior
    {
        internal const string SwitchId = "SpecPen Door Switch";
        internal const double Reach = 3, Clear = 7.5;
        internal const int Ms = 2000;
        private const double Speed = 10;

        internal static Entity Nearest(Entity host, double tiles)
        {
            ushort type;
            return host.Manager.GameData.IdToObjectType.TryGetValue(SwitchId, out type) ? host.GetNearestEntity(tiles, type) : null;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Entity sw = Nearest(host, Clear);
            if (sw == null) return;
            double dx = host.X - sw.X, dy = host.Y - sw.Y, d = Math.Sqrt(dx * dx + dy * dy), step = Speed * time.thisTickTimes / 1000;
            if (d < 0.01) { dx = 0; dy = 1; d = 1; }
            CourtyardRun.Walk(host, dx / d * step, dy / d * step);
        }
    }
}

namespace wServer.logic.transitions
{
    internal class DoorSwitchNear : Transition
    {
        private readonly double sight;

        public DoorSwitchNear(double sight, string targetState) : base(targetState) { this.sight = sight; }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return behaviors.DoorSwitchShove.Nearest(host, behaviors.DoorSwitchShove.Reach) != null && host.GetNearestEntity(sight, null) != null;
        }
    }

    internal class CourtMark : Transition
    {
        private sealed class Mark { public bool Armed; public int Ms; }
        private readonly double mark;
        private readonly int fromEntryMs;

        public CourtMark(double mark, string targetState, int fromEntryMs = 0) : base(targetState)
        {
            this.mark = mark;
            this.fromEntryMs = fromEntryMs;
        }

        private static double Share(Entity host)
        {
            var e = host as realm.entities.Enemy;
            return e == null || e.MaxHP <= 0 ? 1 : (double) e.HP / e.MaxHP;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Mark { Armed = fromEntryMs > 0 || Share(host) >= mark };
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var m = state as Mark;
            if (m == null) return false;
            m.Ms += time.thisTickTimes;
            return m.Armed && m.Ms > fromEntryMs && Share(host) < mark;
        }
    }

    internal class CourtWake : PlayerWithinTransition
    {
        private readonly string[] names;
        private State[] targets;

        public CourtWake(double dist, params string[] targetStates) : base(dist, targetStates[0]) { names = targetStates; }

        internal override void Resolve(System.Collections.Generic.IDictionary<string, State> states)
        {
            base.Resolve(states);
            targets = Array.ConvertAll(names, n => states[n]);
        }

        protected override State Next() { return targets[Random.Next(targets.Length)]; }
    }

    internal class CourtWait : Transition
    {
        private readonly int least, most;

        public CourtWait(int least, int most, string targetState) : base(targetState)
        {
            this.least = least;
            this.most = most;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Random.Next(least, most + 1);
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int)) return false;
            int left = (int) state;
            state = left - time.thisTickTimes;
            return left <= host.Manager.Logic.MsPT;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
