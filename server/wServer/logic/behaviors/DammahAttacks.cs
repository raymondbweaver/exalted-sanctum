using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class DammahMove : Behavior
    {
        private readonly double degPerSec, radialSpeed, minR, maxR, pulse;
        private readonly int pulseMs;
        private readonly bool fromStart, wallDeath;
        private static ushort? boss;

        private class S { public double Angle, Radius, Base, Cx, Cy, RoomX, RoomY; public int Ms; public bool Started, Room; }

        private const double RoomHalf = 16.5;

        public DammahMove(double degPerSec, double radialSpeed = 0, double minR = 0, double maxR = 99, int pulseMs = 0, double pulse = 0,
            bool fromStart = false, bool wallDeath = false)
        {
            this.degPerSec = degPerSec;
            this.radialSpeed = radialSpeed;
            this.minR = minR;
            this.maxR = maxR;
            this.pulseMs = pulseMs;
            this.pulse = pulse;
            this.fromStart = fromStart;
            this.wallDeath = wallDeath;
        }

        public static Entity Boss(Entity host)
        {
            if (boss == null) boss = host.Manager.GameData.IdToObjectType["O3C Boss"];
            return host.GetNearestEntity(40, boss.Value);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            if (!s.Started)
            {
                var b = Boss(host);
                s.Cx = b != null ? b.X : host.X;
                s.Cy = b != null ? b.Y : host.Y;
                var e = b as Enemy;
                if (e != null) { s.RoomX = e.SpawnPoint.X; s.RoomY = e.SpawnPoint.Y; s.Room = true; }
                s.Radius = s.Base = Math.Sqrt((host.X - s.Cx) * (host.X - s.Cx) + (host.Y - s.Cy) * (host.Y - s.Cy));
                s.Angle = Math.Atan2(host.Y - s.Cy, host.X - s.Cx);
                s.Started = true;
            }
            else if (!fromStart)
            {
                var b = Boss(host);
                if (b != null) { s.Cx = b.X; s.Cy = b.Y; }
            }
            double dt = time.thisTickTimes / 1000.0;
            s.Ms += time.thisTickTimes;
            s.Angle += degPerSec * Math.PI / 180 * dt;
            s.Base = Math.Max(minR, Math.Min(maxR, s.Base + radialSpeed * dt));
            s.Radius = pulseMs > 0 ? s.Base * (1 + pulse * (1 - Math.Cos(2 * Math.PI * s.Ms / pulseMs)) / 2) : s.Base;
            double x = s.Cx + s.Radius * Math.Cos(s.Angle), y = s.Cy + s.Radius * Math.Sin(s.Angle);
            if (wallDeath && (x < 0 || y < 0 || x >= host.Owner.Map.Width || y >= host.Owner.Map.Height ||
                host.Owner.Map[(int)x, (int)y].TileId == 0xff || !host.Owner.IsPassable((int)x, (int)y) ||
                (s.Room && (Math.Abs(x - s.RoomX) > RoomHalf || Math.Abs(y - s.RoomY) > RoomHalf))))
            {
                host.Owner.LeaveWorld(host);
                return;
            }
            host.Move((float)x, (float)y);
            host.UpdateCount++;
        }
    }

    internal class DammahShoot : CycleBehavior, IShootsProjectiles
    {
        private const double RowStep = 0.75;

        private readonly int id, count, coolDownOffset, rows;
        private readonly double gap, rel, turn, range;
        private readonly bool toward, aim, rowsToBoss;
        private readonly Cooldown coolDown;

        private class S { public int Cool; public double Turned; }

        public DammahShoot(int id, int count, double gap, double rel, Cooldown coolDown, int coolDownOffset = 0, double turn = 0,
            bool toward = true, bool aim = false, double range = 25, int rows = 1, bool rowsToBoss = true)
        {
            this.range = range;
            this.rows = rows;
            this.rowsToBoss = rowsToBoss;
            this.id = id;
            this.count = count;
            this.gap = gap * Math.PI / 180;
            this.rel = rel * Math.PI / 180;
            this.turn = turn * Math.PI / 180;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            this.toward = toward;
            this.aim = aim;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Cool = Cooldown.OnEntry(coolDownOffset, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            if (host.Owner == null) return;
            var desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            double a = rel;
            if (aim)
            {
                var p = host.GetNearestEntity(range, null);
                if (p == null) return;
                a += Math.Atan2(p.Y - host.Y, p.X - host.X);
            }
            else if (toward)
            {
                var b = DammahMove.Boss(host);
                if (b == null) return;
                a += Math.Atan2(b.Y - host.Y, b.X - host.X);
            }
            if (rows <= 1)
                SanctuaryShots.Fire(host, desc, a + s.Turned, count, gap, time);
            else
                FireRows(host, time, a + s.Turned);
            s.Turned += turn;
            Status = CycleStatus.Completed;
        }

        private void FireRows(Entity host, RealmTime time, double centre)
        {
            double toBoss = 0;
            if (rowsToBoss)
            {
                var b = DammahMove.Boss(host);
                if (b == null) return;
                toBoss = Math.Atan2(b.Y - host.Y, b.X - host.X);
            }
            for (int i = 0; i < count; i++)
            {
                double shot = centre - gap * (count - 1) / 2 + gap * i, along = rowsToBoss ? toBoss : shot;
                for (int k = 0; k < rows; k++)
                {
                    double d = RowStep * (rowsToBoss ? k : k - (rows - 1) / 2.0);
                    LeucoryxShots.Fire(host, time, id, shot, (float)(host.X + d * Math.Cos(along)), (float)(host.Y + d * Math.Sin(along)));
                }
            }
        }
    }

    internal class OrderOnce : Behavior
    {
        private readonly ushort children;
        private readonly double range;
        private readonly string targetStateName;
        private State targetState;

        public OrderOnce(double range, string children, string targetState)
        {
            this.range = range;
            this.children = BehaviorDb.InitGameData.IdToObjectType[children];
            targetStateName = targetState;
        }

        private static State Find(State state, string name)
        {
            if (state.Name == name) return state;
            foreach (State i in state.States)
            {
                var found = Find(i, name);
                if (found != null) return found;
            }
            return null;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = false;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state is bool && (bool)state) return;
            state = true;
            if (targetState == null)
                targetState = Find(host.Manager.Behaviors.Definitions[children].Item1, targetStateName);
            foreach (Entity i in host.GetNearestEntities(range, children))
                if (!i.CurrentState.Is(targetState))
                {
                    i.ExitState(time);
                    i.SwitchTo(targetState);
                }
        }
    }

    internal class GiantBursts : Behavior, IShootsProjectiles
    {
        private static readonly int[] Volleys = { 0, 200, 400 };

        private readonly int id, period, offset;
        private readonly double start, drift, step1, step2, grow;

        private class S { public int Elapsed, Burst = -1, Volley; }

        public GiantBursts(int id, int period, int offset, double start, double drift, double step1, double step2, double grow)
        {
            this.id = id;
            this.period = period;
            this.offset = offset;
            this.start = start;
            this.drift = drift;
            this.step1 = step1;
            this.step2 = step2;
            this.grow = grow;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Elapsed += time.thisTickTimes;
            int t = s.Elapsed - offset;
            if (t < 0) return;
            int burst = t / period, into = t % period;
            if (burst != s.Burst) { s.Burst = burst; s.Volley = 0; }
            if (s.Volley >= Volleys.Length || into < Volleys[s.Volley]) return;
            double a = start + burst * drift;
            if (s.Volley >= 1) a += step1 + burst * grow;
            if (s.Volley >= 2) a += step2 + burst * grow;
            s.Volley++;
            var rad = a * Math.PI / 180;
            for (int pair = 0; pair < 2; pair++)
                for (int k = -1; k <= 1; k++)
                {
                    double shot = rad + pair * Math.PI, d = 0.75 * k;
                    LeucoryxShots.Fire(host, time, id, shot, (float)(host.X + d * Math.Cos(shot)), (float)(host.Y + d * Math.Sin(shot)));
                }
        }
    }

    internal class KnifeRows : Behavior, IShootsProjectiles
    {
        private static readonly int[] Gaps = { 1015, 1015, 1015, 1600 };
        private const int Holes = 2;

        private readonly int id, whiteId, half;
        private readonly double angle;

        private class S { public int Left, Row; public HashSet<int> Open; }

        public KnifeRows(int id, int whiteId, double angle, int half = 10)
        {
            this.id = id;
            this.whiteId = whiteId;
            this.angle = angle * Math.PI / 180;
            this.half = half;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; yield return whiteId; } }

        public static HashSet<int> RowGaps(int half, HashSet<int> previous)
        {
            return BehaviorMath.KnifeGaps(half, previous, Random);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Left -= time.thisTickTimes;
            if (s.Left > 0) return;
            var skip = s.Open = RowGaps(half, s.Open);
            s.Left += Gaps[s.Row++ % Gaps.Length];
            for (int dx = half; dx >= -half; dx--)
                if (!skip.Contains(dx))
                {
                    LeucoryxShots.Fire(host, time, whiteId, Math.PI / 2, host.X, host.Y);
                    LeucoryxShots.Fire(host, time, id, angle, host.X + dx, host.Y);
                }
        }
    }

    internal class PlaceAround : Behavior
    {
        private readonly string name;
        private readonly double[] offsets;
        private readonly int delayMs, periodMs;

        public PlaceAround(string name, int delayMs, params double[] offsets) : this(name, delayMs, 0, offsets) { }

        public PlaceAround(string name, int delayMs, int periodMs, double[] offsets)
        {
            this.name = name;
            this.offsets = offsets;
            this.delayMs = delayMs;
            this.periodMs = periodMs;
        }

        public static double[] Ring(int n, double r, double startDeg)
        {
            var o = new double[2 * n];
            for (int i = 0; i < n; i++)
            {
                double a = (startDeg + 360.0 * i / n) * Math.PI / 180;
                o[2 * i] = r * Math.Cos(a);
                o[2 * i + 1] = r * Math.Sin(a);
            }
            return o;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = delayMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int)) return;
            int left = (int)state - time.thisTickTimes;
            if (left > 0) { state = left; return; }
            state = periodMs > 0 ? (object)(left + periodMs) : null;
            for (int i = 0; i + 1 < offsets.Length; i += 2)
                Spawn(host.Owner, name, (float)(host.X + offsets[i]), (float)(host.Y + offsets[i + 1]));
        }

        public static Entity Spawn(World w, string id, float x, float y)
        {
            ushort type;
            if (w == null || !w.Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return null;
            var e = new Enemy(w.Manager, type);
            e.Move(x, y);
            w.EnterWorld(e);
            return e;
        }
    }

    internal class ArenaCondition : Behavior
    {
        private readonly ConditionEffectIndex effect;
        private readonly int ms;

        public ArenaCondition(ConditionEffectIndex effect, int ms)
        {
            this.effect = effect;
            this.ms = ms;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            foreach (var p in host.Owner.Players.Values.Where(p => Math.Abs(p.X - host.X) <= 17 && Math.Abs(p.Y - host.Y) <= 17).ToList())
                p.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = ms });
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class TimedEffect : Behavior
    {
        private readonly ConditionEffectIndex effect;
        private readonly int ms;

        public TimedEffect(ConditionEffectIndex effect, int ms)
        {
            this.effect = effect;
            this.ms = ms;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = ms });
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class PortalPairs : Behavior
    {
        private readonly string a, b;
        private readonly int periodMs, firstMs;
        private readonly double stepDeg, startDeg;

        private class S { public int Left, N; }

        public PortalPairs(string a, string b, int periodMs, int firstMs, double stepDeg, double startDeg)
        {
            this.a = a;
            this.b = b;
            this.periodMs = periodMs;
            this.firstMs = firstMs;
            this.stepDeg = stepDeg;
            this.startDeg = startDeg;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Left = firstMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            s.Left -= time.thisTickTimes;
            if (s.Left > 0) return;
            s.Left += periodMs;
            double ang = (startDeg + stepDeg * s.N) * Math.PI / 180;
            string name = s.N++ % 2 == 0 ? a : b;
            foreach (double side in new[] { 0, Math.PI })
                PlaceAround.Spawn(host.Owner, name, (float)(host.X + 0.4 * Math.Cos(ang + side)), (float)(host.Y + 0.4 * Math.Sin(ang + side)));
        }
    }

    internal class WingTaunt : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as OryxSanctuary;
            if (w == null) return;
            string who = w.Wing == "south" ? "archbishop" : w.Wing == "north" ? "chancellor" : w.Wing == "east" ? "treasurer" : "chief";
            w.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = 5, Recipient = "",
                Text = "So the " + who + " has fallen... No matter. He will return. YOU will not.", CleanText = ""
            }, null);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}

namespace wServer.logic.transitions
{
    internal class WingBossDeadTransition : Transition
    {
        public WingBossDeadTransition(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as OryxSanctuary;
            return w == null || w.GateOpen;
        }
    }

    internal class BossInTransition : Transition
    {
        private readonly string name;

        public BossInTransition(string name, string targetState) : base(targetState) { this.name = name; }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var b = wServer.logic.behaviors.DammahMove.Boss(host);
            for (var st = b == null ? null : b.CurrentState; st != null; st = st.Parent)
                if (st.Name == name) return true;
            return false;
        }
    }

    internal class HitTransition : Transition
    {
        public HitTransition(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null) return false;
            if (!(state is int)) state = e.HP;
            return e.HP < (int)state;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
