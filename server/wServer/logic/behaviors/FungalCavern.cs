using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal static class FungalFire
    {
        internal static void Aoe(Entity host, double x, double y, float radius, int damage, uint color, bool pierce = false)
        {
            World w = host.Owner;
            if (w == null) return;
            var at = new Position { X = (float)x, Y = (float)y };
            w.BroadcastPacket(new AOEPacket
            {
                Position = at, Radius = radius, Damage = (ushort)damage, OriginType = host.ObjectType, Color = (int)(color & 0xFFFFFF), ArmorPierce = pierce
            }, null);
            w.FoesAOE(at, radius, p => p.Damage(damage, host as Character, pierce));
        }

        internal static void Throw(Entity host, double x, double y, float radius, int damage, uint color, int flightMs, bool pierce = false)
        {
            World w = host.Owner;
            if (w == null) return;
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, Color = new ARGB(0xff000000 | color), TargetId = host.Id,
                PosA = new Position { X = (float)x, Y = (float)y }, PosB = new Position { X = host.X, Y = host.Y }, Duration = flightMs / 1000f
            }, null);
            w.Timers.Add(new WorldTimer(flightMs, (world, t) =>
            {
                if (world == null || host.Owner != world) return;
                Aoe(host, x, y, radius, damage, color, pierce);
            }));
        }

        internal static double Bearing(Entity from, double x, double y)
        {
            return Math.Atan2(y - from.Y, x - from.X) * 180 / Math.PI;
        }

        internal static double Distance(Entity a, double x, double y)
        {
            return Math.Sqrt((a.X - x) * (a.X - x) + (a.Y - y) * (a.Y - y));
        }

        internal static void Step(Entity host, RealmTime time, double heading, double speed)
        {
            double step = speed * time.thisTickTimes / 1000.0, a = heading * Math.PI / 180;
            host.ValidateAndMove((float)(host.X + Math.Cos(a) * step), (float)(host.Y + Math.Sin(a) * step));
            host.UpdateCount++;
        }

        internal static double Turn(double heading, double target, double maxTurn)
        {
            double d = target - heading;
            while (d > 180) d -= 360;
            while (d < -180) d += 360;
            return heading + Math.Max(-maxTurn, Math.Min(maxTurn, d));
        }

        internal static void Shield(Entity e, bool on)
        {
            if (e != null && e.Owner != null) e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, on);
        }

        internal static void HealFull(Entity e)
        {
            var en = e as Enemy;
            if (en == null || en.Owner == null || en.HP >= en.MaxHP) return;
            en.HP = en.MaxHP;
            en.UpdateCount++;
        }
    }

    internal sealed class FungalChain
    {
        private readonly List<double[]> path = new List<double[]>();
        private readonly double spacing, first, catchUp;
        private double headAt;
        private readonly Dictionary<Entity, double> at = new Dictionary<Entity, double>();
        internal readonly List<Entity> Pieces = new List<Entity>();
        internal double Heading;

        internal FungalChain(Entity head, double spacing, double first, double stackX, double stackY, double catchUp)
        {
            this.spacing = spacing;
            this.catchUp = catchUp;
            this.first = first;
            path.Add(new[] { stackX, stackY, 0.0 });
            double d = Math.Sqrt(Math.Pow(head.X - stackX, 2) + Math.Pow(head.Y - stackY, 2));
            path.Add(new[] { (double)head.X, (double)head.Y, d });
            headAt = d;
            Heading = Math.Atan2(head.Y - stackY, head.X - stackX) * 180 / Math.PI;
        }

        internal void Add(Entity piece)
        {
            Pieces.Add(piece);
            at[piece] = 0;
        }

        internal List<Entity> Alive()
        {
            var l = new List<Entity>();
            foreach (var p in Pieces) if (p.Owner != null && !(p is Enemy e && e.HP <= 0)) l.Add(p);
            return l;
        }

        internal void Follow(Entity head, RealmTime time)
        {
            var last = path[path.Count - 1];
            double dx = head.X - last[0], dy = head.Y - last[1], d = Math.Sqrt(dx * dx + dy * dy);
            double moved = 0;
            if (d > 0.001)
            {
                Heading = Math.Atan2(dy, dx) * 180 / Math.PI;
                headAt = last[2] + d;
                path.Add(new[] { (double)head.X, (double)head.Y, headAt });
                moved = d;
            }
            double extra = catchUp * time.thisTickTimes / 1000.0;
            int rank = 0;
            double min = headAt;
            foreach (var p in Alive())
            {
                double target = Math.Max(0, headAt - first - spacing * rank++);
                double now = at.TryGetValue(p, out double v) ? v : 0;
                now = Math.Min(target, now + Math.Max(0, Math.Min(target - now, moved + extra)));
                if (now < target - (moved + extra)) { }
                at[p] = now;
                Place(p, now);
                min = Math.Min(min, now);
            }
            int cut = 0;
            while (cut + 1 < path.Count - 1 && path[cut + 1][2] < min - 1) cut++;
            if (cut > 0) path.RemoveRange(0, cut);
        }

        private void Place(Entity p, double s)
        {
            double[] a = path[0], b = path[0];
            for (int i = 1; i < path.Count; i++)
            {
                b = path[i];
                if (b[2] >= s) { a = path[i - 1]; break; }
                a = b;
            }
            double t = b[2] - a[2] > 0.0001 ? (s - a[2]) / (b[2] - a[2]) : 0;
            t = Math.Max(0, Math.Min(1, t));
            float x = (float)(a[0] + (b[0] - a[0]) * t), y = (float)(a[1] + (b[1] - a[1]) * t);
            if (Math.Abs(x - p.X) < 0.0001 && Math.Abs(y - p.Y) < 0.0001) return;
            p.Move(x, y);
            p.UpdateCount++;
        }

        internal double HeadingOf(Entity p)
        {
            double s = at.TryGetValue(p, out double v) ? v : 0;
            for (int i = 1; i < path.Count; i++)
                if (path[i][2] >= s && path[i][2] - path[i - 1][2] > 0.0001)
                    return Math.Atan2(path[i][1] - path[i - 1][1], path[i][0] - path[i - 1][0]) * 180 / Math.PI;
            return Heading;
        }
    }

    internal class FungalSlam : Behavior
    {
        private readonly float radius;
        private readonly int damage, period, offset;
        private readonly uint color;
        private readonly double range;

        public FungalSlam(double radius, int damage, uint color, int period, int offset = 0, double range = 20)
        {
            this.radius = (float)radius;
            this.damage = damage;
            this.color = color;
            this.period = period;
            this.offset = offset;
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = offset; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                if (host.GetNearestEntity(range, null) != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                    FungalFire.Aoe(host, host.X, host.Y, radius, damage, color);
                cool += period;
            }
            state = cool;
        }
    }

    internal class FungalLob : Behavior
    {
        private readonly float radius;
        private readonly int damage, period, offset, flightMs;
        private readonly uint color;
        private readonly double side, shortBy, range;

        public FungalLob(double radius, int damage, uint color, double side, double shortBy, int period, int offset, int flightMs = 1000, double range = 10)
        {
            this.radius = (float)radius;
            this.damage = damage;
            this.color = color;
            this.side = side;
            this.shortBy = shortBy;
            this.period = period;
            this.offset = offset;
            this.flightMs = flightMs;
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = offset; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                cool += period;
                var p = host.GetNearestEntity(range, null);
                if (p != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                {
                    double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Max(0.01, Math.Sqrt(dx * dx + dy * dy));
                    double ux = dx / d, uy = dy / d;
                    FungalFire.Throw(host, p.X - uy * side - ux * shortBy, p.Y + ux * side - uy * shortBy, radius, damage, color, flightMs);
                }
            }
            state = cool;
        }
    }

    internal class FungalDash : Behavior
    {
        private readonly double speed, tiles, range;
        private readonly int period, offset;

        private sealed class S { public int Cool; public double Left, Heading; }

        public FungalDash(double speed, double tiles, int period, int offset = 0, double range = 10)
        {
            this.speed = speed;
            this.tiles = tiles;
            this.period = period;
            this.offset = offset;
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new S { Cool = offset }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed) || host.HasConditionEffect(ConditionEffects.Stunned)) { s.Left = 0; return; }
            if (s.Left > 0)
            {
                var p = host.GetNearestEntity(range + 4, null);
                if (p != null && FungalFire.Distance(host, p.X, p.Y) < 0.8) s.Left = 0;
                else
                {
                    double step = Math.Min(s.Left, speed * time.thisTickTimes / 1000.0);
                    FungalFire.Step(host, time, s.Heading, step * 1000.0 / time.thisTickTimes);
                    s.Left -= step;
                }
            }
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool += period;
            var target = host.GetNearestEntity(range, null);
            if (target == null) return;
            s.Heading = FungalFire.Bearing(host, target.X, target.Y);
            s.Left = Math.Min(tiles, FungalFire.Distance(host, target.X, target.Y) - 0.5);
        }
    }

    internal class FungalBurst : Behavior
    {
        private readonly int id, count, volleys, stepMs, period, offset;
        private readonly double gap, turn, range;
        private readonly bool bothWays;

        private sealed class S { public int Cool, Left, StepCool; public double Angle, Turn; }

        public FungalBurst(int id, int count, double gap, int volleys, int stepMs, double turn, int period, int offset = 0, double range = 10, bool bothWays = false)
        {
            this.id = id;
            this.count = count;
            this.gap = gap;
            this.volleys = volleys;
            this.stepMs = stepMs;
            this.turn = turn;
            this.period = period;
            this.offset = offset;
            this.range = range;
            this.bothWays = bothWays;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new S { Cool = offset }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            if (s.Left > 0)
            {
                s.StepCool -= time.thisTickTimes;
                if (s.StepCool <= 0)
                {
                    LibraryShots.Fire(host, id, host.X, host.Y, s.Angle, time, count, gap);
                    s.Angle += s.Turn;
                    s.Left--;
                    s.StepCool += stepMs;
                }
            }
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool += period;
            var p = host.GetNearestEntity(range, null);
            if (p == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            s.Angle = FungalFire.Bearing(host, p.X, p.Y);
            s.Turn = bothWays && NestFire.Rand.Next(2) == 0 ? -turn : turn;
            s.Left = volleys;
            s.StepCool = 0;
        }
    }

    internal class FungalSwing : Behavior
    {
        private readonly int id, count, period;
        private readonly double[] gaps;
        private readonly double range;

        public FungalSwing(int id, int count, double[] gaps, int period, double range = 16)
        {
            this.id = id;
            this.count = count;
            this.gaps = gaps;
            this.period = period;
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new[] { 0, 0 }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (int[])state;
            s[0] -= time.thisTickTimes;
            if (s[0] > 0) return;
            s[0] += period;
            var p = host.GetNearestEntity(range, null);
            if (p == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            double gap = gaps[s[1]++ % gaps.Length];
            LibraryShots.Fire(host, id, host.X, host.Y, FungalFire.Bearing(host, p.X, p.Y), time, gap <= 0 ? 1 : count, gap);
        }
    }

    internal class FungalLine : Behavior
    {
        private readonly int id, count, period, offset;
        private readonly double step, range;

        public FungalLine(int id, int count, double step, int period, int offset, double range = 12)
        {
            this.id = id;
            this.count = count;
            this.step = step;
            this.period = period;
            this.offset = offset;
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = offset; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                cool += period;
                var p = host.GetNearestEntity(range, null);
                if (p != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                {
                    double a = FungalFire.Bearing(host, p.X, p.Y), r = a * Math.PI / 180;
                    for (int i = 1; i <= count; i++)
                        LibraryShots.Fire(host, id, host.X + Math.Cos(r) * step * i, host.Y + Math.Sin(r) * step * i, a, time);
                }
            }
            state = cool;
        }
    }

    internal class FungalRing : Behavior
    {
        private readonly int id, count;
        private readonly double gap;
        private readonly double[] firsts;

        public FungalRing(int id, int count, double gap, params double[] firsts)
        {
            this.id = id;
            this.count = count;
            this.gap = gap;
            this.firsts = firsts;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            double first = firsts[NestFire.Rand.Next(firsts.Length)];
            LibraryShots.Fire(host, id, host.X, host.Y, first + gap * (count - 1) / 2, time, count, gap);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class FungalFlash : Behavior
    {
        private readonly uint color;
        private readonly double flashPeriod;
        private readonly int repeats, period, offset;

        public FungalFlash(uint color, double flashPeriod, int repeats, int period, int offset = 0)
        {
            this.color = color;
            this.flashPeriod = flashPeriod;
            this.repeats = repeats;
            this.period = period;
            this.offset = offset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = offset; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                cool += period;
                if (host.GetNearestEntity(14, null) != null) NestFire.Flash(host, color, flashPeriod, repeats);
            }
            state = cool;
        }
    }

    internal class FungalWorm : Behavior
    {
        internal enum Colour { Red, Blue, Yellow }

        private readonly Colour colour;
        private readonly int bodies;
        private readonly string body, tail;

        private sealed class S
        {
            public FungalChain Chain;
            public bool Awake, Alone;
            public int Ms, AloneMs, HeadCool, PieceCool, Slot, Ring;
            public double Heading, Orbit = 1;
        }

        public FungalWorm(Colour colour)
        {
            this.colour = colour;
            bodies = colour == Colour.Red ? 7 : colour == Colour.Blue ? 5 : 3;
            body = "GC " + colour + " Worm Body";
            tail = "GC " + colour + " Worm Tail";
        }

        internal const double WakeRange = 12;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var s = new S();
            s.Chain = new FungalChain(host, 1.2, 1.2, host.X - 1, host.Y, 2);
            for (int i = 0; i < bodies; i++) s.Chain.Add(NestFire.Make(host.Owner, body, host.X - 1, host.Y));
            s.Chain.Add(NestFire.Make(host.Owner, tail, host.X - 1, host.Y));
            s.Heading = 0;
            FungalFire.Shield(host, true);
            state = s;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            s.Ms += dt;
            var p = host.GetNearestEntity(20, null);
            if (!s.Awake && p != null && FungalFire.Distance(host, p.X, p.Y) <= WakeRange) s.Awake = true;
            var alive = s.Chain.Alive();
            if (!s.Alone && alive.Count == 0)
            {
                s.Alone = true;
                s.AloneMs = 0;
                host.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            }
            if (s.Alone)
            {
                s.AloneMs += dt;
                int armour = colour == Colour.Yellow ? 3000 : 4000;
                if (s.AloneMs >= 200 && s.AloneMs - dt < 200)
                {
                    host.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                    host.ForceConditionEffect(ConditionEffectIndex.Armored, true);
                }
                if (s.AloneMs >= 200 + armour && s.AloneMs - dt < 200 + armour) FungalFire.Shield(host, false);
            }
            bool stunned = host.HasConditionEffect(ConditionEffects.Stunned) || host.HasConditionEffect(ConditionEffects.Paralyzed);
            if (s.Awake && p != null && !stunned)
            {
                double toward = FungalFire.Bearing(host, p.X, p.Y), d = FungalFire.Distance(host, p.X, p.Y);
                if (s.Alone && colour == Colour.Red)
                {
                    if (s.AloneMs <= dt) s.Orbit = NestFire.Rand.Next(2) == 0 ? 1 : -1;
                    double a = Math.Atan2(host.Y - p.Y, host.X - p.X) + s.Orbit * 6.5 * dt / 1000.0 / 4.0;
                    double tx = p.X + Math.Cos(a) * 4.0, ty = p.Y + Math.Sin(a) * 4.0;
                    s.Heading = FungalFire.Bearing(host, tx, ty);
                    FungalFire.Step(host, time, s.Heading, Math.Min(6.5, FungalFire.Distance(host, tx, ty) * 1000.0 / dt));
                }
                else
                {
                    double speed = s.Alone && colour == Colour.Blue ? 2.0 : 4.0;
                    double keep = s.Alone && colour == Colour.Blue ? 3.0 : 0.4;
                    s.Heading = toward;
                    if (d > keep) FungalFire.Step(host, time, s.Heading, Math.Min(speed, (d - keep) * 1000.0 / dt));
                }
            }
            s.Chain.Follow(host, time);
            s.HeadCool -= dt;
            if (s.HeadCool <= 0 && !stunned)
            {
                double aim = p == null ? s.Heading : FungalFire.Bearing(host, p.X, p.Y);
                bool fired = true;
                switch (colour)
                {
                    case Colour.Red:
                        if (!s.Alone) { LibraryShots.Fire(host, 0, host.X, host.Y, s.Awake ? s.Heading : 0, time); s.HeadCool += 800; }
                        else if (p != null) { LibraryShots.Fire(host, 1, host.X, host.Y, aim, time); s.HeadCool += 200; }
                        else fired = false;
                        break;
                    case Colour.Blue:
                        if (!s.Alone) { LibraryShots.Fire(host, 0, host.X, host.Y, s.Awake ? s.Heading : 0, time, 5, 50); s.HeadCool += 1200; }
                        else if (p != null) { LibraryShots.Fire(host, 1, host.X, host.Y, aim, time, s.Ring++ % 2 == 0 ? 7 : 6, 50); s.HeadCool += 400; }
                        else fired = false;
                        break;
                    default:
                        if (!s.Alone)
                        {
                            LibraryShots.Fire(host, 0, host.X, host.Y, s.Awake && p != null ? aim : 0, time, 5, 15);
                            s.HeadCool += p != null && FungalFire.Distance(host, p.X, p.Y) < 3 ? 400 : 1000;
                        }
                        else if (p != null)
                        {
                            for (int k = 0; k < 3; k++) LibraryShots.Fire(host, 0, host.X, host.Y, aim + 120 * k, time, 5, 15);
                            s.HeadCool += 1200;
                        }
                        else fired = false;
                        break;
                }
                if (!fired) s.HeadCool = 200;
            }
            if (alive.Count == 0) return;
            s.PieceCool -= dt;
            if (s.PieceCool > 0) return;
            switch (colour)
            {
                case Colour.Red:
                    s.PieceCool += 200;
                    if (p != null)
                    {
                        var set = new List<Entity>();
                        for (int i = 0; i < alive.Count; i += 2) set.Add(alive[i]);
                        var e = set[s.Slot++ % set.Count];
                        LibraryShots.Fire(e, 0, e.X, e.Y, FungalFire.Bearing(e, p.X, p.Y), time);
                    }
                    break;
                case Colour.Blue:
                    s.PieceCool += 400;
                    {
                        var e = alive[s.Slot++ % alive.Count];
                        LibraryShots.Fire(e, 0, e.X, e.Y, s.Chain.HeadingOf(e), time, 2, 180);
                    }
                    break;
                default:
                    s.PieceCool += 600;
                    foreach (var e in alive) LibraryShots.Fire(e, 0, e.X, e.Y, s.Chain.HeadingOf(e), time, 2, 180);
                    break;
            }
        }
    }

    internal static class FungalDrill
    {
        internal static void Started(FungalCavern w, Entity drill, Entity dwarf)
        {
            w.PlaceFromDwarf("GC Mushroom Charger Leader", -2.8, 1.5);
            w.PlaceFromDwarf("GC Mushroom Circler Leader", 4.0, -4.3);
        }

        internal const int SlammerStep = 3;

        internal static void Step(FungalCavern w, Entity dwarf, int step)
        {
            if (step == SlammerStep) w.PlaceFromDwarf("GC Mushroom Slammer Leader", 10.8, 3.4);
        }

        internal static void Finished(FungalCavern w, Entity drill) { }

        internal static string PhaseOf(Entity mother)
        {
            var f = MotherFight.Of(mother);
            return f == null ? "?" : f.Phase.ToString();
        }
    }

    internal class MotherFight : Behavior
    {
        internal enum Phase { Idle, Weak, HeadOpen1, Bodies1, HeadOpen2, Father, Bodies2, HeadOpen3, Child, Bodies3, HeadOpen4, Rush, Tail, Last }

        internal const string Body = "GC Boss Body", Weakpoint = "GC Boss Body Weakpoint", TailId = "GC Boss Tail", Bomb = "GC Boss Body Bomb",
            Support = "GC Boss Support", ChildId = "GC Boss Child";
        internal const int MinWeakpoints = 1, MaxWeakpoints = 4;
        internal const int Segments = 15;
        internal const double Spacing = 1.80, First = 2.0, ChaseTurn = 13, FollowRange = 25;
        internal static readonly double[] GoopRings = { 14.6, 13.9, 13.0, 10.8, 8.9 };

        internal sealed class Fight
        {
            public Phase Phase = Phase.Idle;
            public int Ms, PhaseMs, InRoomMs, HeadCool, BodyCool, Slot, Offset, Deaths, Silent, BombCool, RedCool, BlueCool;
            public double CX, CY, Heading;
            public FungalChain Chain;
            public Entity Tail, Father, Child;
            public readonly List<Entity> Weak = new List<Entity>();
            public readonly HashSet<Entity> Counted = new HashSet<Entity>();
            public readonly Dictionary<Entity, int> ShieldUntil = new Dictionary<Entity, int>();
            public int TailCool, TailAoe, WeakDead, Need, Rings, RingTick = -1, RushStep;
            public bool Dashing;
        }

        private static readonly object Key = new object();

        internal static Fight Of(Entity host)
        {
            object st;
            return host.StateStorage.TryGetValue(Key, out st) ? st as Fight : null;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as FungalCavern;
            var f = new Fight();
            f.CX = w?.BossCentreX ?? host.X;
            f.CY = w?.BossCentreY ?? host.Y;
            f.Chain = new FungalChain(host, Spacing, First, f.CX, f.CY, 0.4);
            var places = new List<int>();
            for (int i = 1; i <= Segments; i++) places.Add(i);
            var weakAt = new HashSet<int>();
            for (int n = Random.Next(MinWeakpoints, MaxWeakpoints + 1); n > 0; n--)
            {
                int k = Random.Next(places.Count);
                weakAt.Add(places[k]);
                places.RemoveAt(k);
            }
            for (int i = 1; i <= Segments; i++)
            {
                bool weak = weakAt.Contains(i);
                var e = NestFire.Make(host.Owner, weak ? Weakpoint : Body, f.CX, f.CY);
                f.Chain.Add(e);
                if (weak) f.Weak.Add(e);
            }
            f.Tail = NestFire.Make(host.Owner, TailId, f.CX, f.CY);
            f.Chain.Add(f.Tail);
            f.Heading = FungalFire.Bearing(host, f.CX, f.CY) + 90;
            state = f;
            host.StateStorage[Key] = f;
            Vulnerable(f, host, head: false, bodies: false, weak: false, tail: false);
        }

        private static void Vulnerable(Fight f, Entity host, bool head, bool bodies, bool weak, bool tail)
        {
            FungalFire.Shield(host, !head);
            foreach (var e in f.Chain.Pieces)
            {
                if (e == f.Tail) FungalFire.Shield(e, !tail);
                else if (f.Weak.Contains(e)) FungalFire.Shield(e, !weak);
                else FungalFire.Shield(e, !bodies);
            }
        }

        private static void Enter(Fight f, Entity host, Phase phase)
        {
            f.Phase = phase;
            f.PhaseMs = 0;
            f.Deaths = 0;
            f.Slot = 0;
            f.Dashing = false;
            var e = host as Enemy;
            if (e != null) e.HpFloor = 0;
            NestFire.Log("Crystal Worm Mother " + phase + " at " + (NestFire.Share(host) * 100).ToString("0.0") + "%");
            switch (phase)
            {
                case Phase.Weak: Vulnerable(f, host, false, false, true, false); break;
                case Phase.HeadOpen1:
                    Vulnerable(f, host, true, false, false, false);
                    f.Dashing = true;
                    break;
                case Phase.Bodies1:
                case Phase.Bodies2:
                case Phase.Bodies3:
                    Vulnerable(f, host, false, true, true, false);
                    f.Need = Math.Min(phase == Phase.Bodies1 ? Math.Max(1, 4 - f.WeakDead) : 4, LiveSegments(f));
                    if (phase == Phase.Bodies1) Seal(host);
                    if (phase != Phase.Bodies1) f.Silent = 3000;
                    break;
                case Phase.HeadOpen2:
                case Phase.HeadOpen3:
                case Phase.HeadOpen4:
                    Vulnerable(f, host, true, false, false, false);
                    foreach (var b in f.Chain.Alive()) FungalFire.HealFull(b);
                    f.Dashing = phase != Phase.HeadOpen2;
                    break;
                case Phase.Father:
                    Vulnerable(f, host, false, false, false, false);
                    f.Father = NestFire.Make(host.Owner, Support, f.CX, f.CY);
                    break;
                case Phase.Child:
                    Vulnerable(f, host, false, false, false, false);
                    f.Child = NestFire.Make(host.Owner, ChildId, f.CX, f.CY);
                    break;
                case Phase.Rush:
                    Vulnerable(f, host, false, true, true, false);
                    f.Silent = 1200;
                    f.RushStep = 0;
                    break;
                case Phase.Tail:
                    Vulnerable(f, host, false, false, false, true);
                    f.Silent = 1200;
                    break;
                case Phase.Last:
                    Vulnerable(f, host, false, false, false, false);
                    f.Silent = 1200;
                    break;
            }
        }

        private static void Seal(Entity host)
        {
            (host.Owner as FungalCavern)?.SealBossRoom();
        }

        private static void Goop(Entity host, int ring, int delay)
        {
            host.Owner?.Timers.Add(new WorldTimer(delay, (w, t) => (w as FungalCavern)?.Goop(GoopRings[ring])));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            if (f == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.PhaseMs += dt;
            if (f.Silent > 0) f.Silent -= dt;
            var en = host as Enemy;
            double share = NestFire.Share(host);
            CountDeaths(f, host, time);
            foreach (var kv in new List<KeyValuePair<Entity, int>>(f.ShieldUntil))
                if (f.Ms >= kv.Value)
                {
                    f.ShieldUntil.Remove(kv.Key);
                    if (IsBodiesPhase(f.Phase) || f.Phase == Phase.Rush) FungalFire.Shield(kv.Key, false);
                }
            var w = host.Owner as FungalCavern;
            switch (f.Phase)
            {
                case Phase.Idle:
                    Orbit(f, host, time, 8.0, 10.0, 10.0);
                    bool inside = false;
                    foreach (var p in host.Owner.Players.Values) if (w == null || w.InBossRoom(p)) { inside = true; break; }
                    f.InRoomMs = inside ? f.InRoomMs + dt : 0;
                    if (f.InRoomMs >= 2600) Enter(f, host, Phase.Weak);
                    break;
                case Phase.Weak:
                    Chase(f, host, time, 2.20);
                    if (f.WeakDead >= Math.Min(2, f.Weak.Count)) Enter(f, host, Phase.HeadOpen1);
                    break;
                case Phase.HeadOpen1:
                    if (en != null) en.HpFloor = (int)(0.80 * en.MaxHP);
                    if (f.Dashing) Dash(f, host, time); else Chase(f, host, time, 2.21);
                    if (share <= 0.80) Enter(f, host, Phase.Bodies1);
                    break;
                case Phase.Bodies1:
                    Orbit(f, host, time, 10.0, 8.0, 8.0);
                    if (f.Deaths >= f.Need) Enter(f, host, Phase.HeadOpen2);
                    break;
                case Phase.HeadOpen2:
                    if (en != null) en.HpFloor = (int)(0.60 * en.MaxHP);
                    Chase(f, host, time, 2.30);
                    if (share <= 0.60) Enter(f, host, Phase.Father);
                    break;
                case Phase.Father:
                    Orbit(f, host, time, 11.76, 8.47, 10.0);
                    if (f.Father == null || f.Father.Owner == null || f.Father.HasConditionEffect(ConditionEffects.Invincible))
                    {
                        Goop(host, 4, 0);
                        Enter(f, host, Phase.Bodies2);
                    }
                    break;
                case Phase.Bodies2:
                case Phase.Bodies3:
                    if (f.Phase == Phase.Bodies2) Orbit(f, host, time, 8.6, 6.5, 6.5);
                    else Orbit(f, host, time, 7.7, 7.3, 7.3);
                    if (f.Deaths >= f.Need) Enter(f, host, f.Phase == Phase.Bodies2 ? Phase.HeadOpen3 : Phase.HeadOpen4);
                    break;
                case Phase.HeadOpen3:
                case Phase.HeadOpen4:
                    double floor = f.Phase == Phase.HeadOpen3 ? 0.40 : 0.20;
                    if (en != null) en.HpFloor = (int)(floor * en.MaxHP);
                    if (f.Dashing) Dash(f, host, time); else Chase(f, host, time, f.Phase == Phase.HeadOpen3 ? 2.41 : 2.51);
                    if (share <= floor) Enter(f, host, f.Phase == Phase.HeadOpen3 ? Phase.Child : Phase.Rush);
                    break;
                case Phase.Child:
                    Orbit(f, host, time, 11.76, 8.47, 10.0);
                    if (f.Child == null || f.Child.Owner == null) Enter(f, host, Phase.Bodies3);
                    break;
                case Phase.Rush:
                    Orbit(f, host, time, 7.0, 9.5, 9.5);
                    if (f.Chain.Alive().Count <= 1) Enter(f, host, Phase.Tail);
                    break;
                case Phase.Tail:
                    if (f.Silent <= 0) Chase(f, host, time, 2.51);
                    if (f.Tail == null || f.Tail.Owner == null) Enter(f, host, Phase.Last);
                    break;
                case Phase.Last:
                    if (f.Silent <= 0)
                    {
                        if (host.HasConditionEffect(ConditionEffects.Invulnerable)) FungalFire.Shield(host, false);
                        Chase(f, host, time, 2.51);
                    }
                    break;
            }
            f.Chain.Follow(host, time);
            Shoot(f, host, time);
            TailShots(f, time);
        }

        private static int LiveSegments(Fight f)
        {
            int n = 0;
            foreach (var e in f.Chain.Alive()) if (e != f.Tail) n++;
            return n;
        }

        internal static int Strike(Entity mother, Player from, RealmTime time, int n)
        {
            var f = Of(mother);
            if (f == null) return 0;
            int killed = 0;
            var order = f.Chain.Alive();
            if (order.Remove(f.Tail)) order.Add(f.Tail);
            foreach (var e in order)
            {
                if (killed >= n) break;
                var en = e as Enemy;
                if (en == null || en.HasConditionEffect(ConditionEffects.Invulnerable)) continue;
                en.Damage(from, time, en.HP + 1, true, false, null);
                if (en.HP <= 0 || en.Owner == null) killed++;
            }
            return killed;
        }

        internal static int Living(Entity mother)
        {
            var f = Of(mother);
            return f == null ? 0 : LiveSegments(f);
        }

        internal static int Weakpoints(Entity mother)
        {
            var f = Of(mother);
            return f == null ? 0 : f.Weak.Count;
        }

        private static bool IsBodiesPhase(Phase p)
        {
            return p == Phase.Bodies1 || p == Phase.Bodies2 || p == Phase.Bodies3;
        }

        private static void CountDeaths(Fight f, Entity host, RealmTime time)
        {
            foreach (var e in f.Chain.Pieces)
            {
                if (f.Counted.Contains(e) || e == f.Tail) continue;
                if (e.Owner != null && !(e is Enemy en && en.HP <= 0)) continue;
                f.Counted.Add(e);
                NestFire.Make(host.Owner, Bomb, e.X, e.Y);
                if (f.Weak.Contains(e) && f.Phase == Phase.Weak) f.WeakDead++;
                if ((f.Phase == Phase.Weak || f.Phase == Phase.Bodies1) && f.Rings < 4)
                {
                    Goop(host, f.Rings++, f.RingTick == f.Ms ? 2400 : 1000);
                    f.RingTick = f.Ms;
                }
                if (IsBodiesPhase(f.Phase) || f.Phase == Phase.Rush)
                {
                    f.Deaths++;
                    if (IsBodiesPhase(f.Phase) && f.Deaths < f.Need)
                        foreach (var b in f.Chain.Alive())
                        {
                            if (b == f.Tail || f.Weak.Contains(b)) continue;
                            FungalFire.Shield(b, true);
                            FungalFire.HealFull(b);
                            f.ShieldUntil[b] = f.Ms + 2000;
                        }
                }
            }
        }

        private static void Orbit(Fight f, Entity host, RealmTime time, double radius, double speed, double reach)
        {
            double a = Math.Atan2(host.Y - f.CY, host.X - f.CX), r = Math.Sqrt(Math.Pow(host.X - f.CX, 2) + Math.Pow(host.Y - f.CY, 2));
            double step = speed * time.thisTickTimes / 1000.0;
            double na = a - step / Math.Max(radius, 1);
            double tx = f.CX + Math.Cos(na) * radius, ty = f.CY + Math.Sin(na) * radius;
            double v = Math.Abs(r - radius) > 0.5 ? reach : speed;
            double d = FungalFire.Distance(host, tx, ty);
            f.Heading = FungalFire.Bearing(host, tx, ty);
            FungalFire.Step(host, time, f.Heading, Math.Min(v, d * 1000.0 / time.thisTickTimes));
        }

        private static void Chase(Fight f, Entity host, RealmTime time, double speed)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            var p = host.GetNearestEntity(FollowRange, null);
            if (p == null) return;
            f.Heading = FungalFire.Turn(f.Heading, FungalFire.Bearing(host, p.X, p.Y), ChaseTurn * time.thisTickTimes / 200.0);
            FungalFire.Step(host, time, f.Heading, speed);
        }

        private static void Dash(Fight f, Entity host, RealmTime time)
        {
            double d = FungalFire.Distance(host, f.CX, f.CY);
            if (d <= 1.4) { f.Dashing = false; return; }
            f.Heading = FungalFire.Turn(f.Heading, FungalFire.Bearing(host, f.CX, f.CY), 8 * time.thisTickTimes / 200.0);
            FungalFire.Step(host, time, f.Heading, Math.Min(6.3, (d - 1.2) * 1000.0 / time.thisTickTimes));
        }

        private static readonly double[] CentreOffsets = { 0, 8, 0, -8 };

        private static void Shoot(Fight f, Entity host, RealmTime time)
        {
            int dt = time.thisTickTimes;
            f.HeadCool -= dt;
            f.BodyCool -= dt;
            if (f.Silent > 0 || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            Phase ph = f.Phase;
            bool chase = ph == Phase.Weak || ph == Phase.HeadOpen1 || ph == Phase.HeadOpen2 || ph == Phase.HeadOpen3 || ph == Phase.HeadOpen4;
            if (f.HeadCool <= 0 && ph != Phase.Idle)
            {
                f.HeadCool += 600;
                if (chase && !f.Dashing) LibraryShots.Fire(host, 0, host.X, host.Y, f.Heading, time, 7, 30);
                else if (!chase && ph != Phase.Tail && ph != Phase.Last && ph != Phase.Rush)
                {
                    int n = ph == Phase.Bodies1 ? 1 : ph == Phase.Father || ph == Phase.Bodies2 ? 2 : 3;
                    LibraryShots.Fire(host, 1, host.X, host.Y, FungalFire.Bearing(host, f.CX, f.CY) + CentreOffsets[f.Offset++ % 4], time, n, 20);
                }
                else if (ph == Phase.Rush)
                {
                    f.HeadCool -= 200;
                    int k = f.RushStep++ % 12;
                    var at = host.ShotOrigin;
                    double mid = Math.Atan2(f.CY - at.Y, f.CX - at.X) * 180 / Math.PI;
                    if (k == 0 && f.RushStep > 1) LibraryShots.Fire(host, 2, at.X, at.Y, mid - 64, time);
                    LibraryShots.Fire(host, 2, at.X, at.Y, mid + 32 - 8 * k, time);
                }
            }
            if (ph == Phase.Tail || ph == Phase.Last) LastShots(f, host, time);
            if (f.BodyCool > 0) return;
            var alive = f.Chain.Alive();
            alive.Remove(f.Tail);
            if (alive.Count == 0) { f.BodyCool = 200; return; }
            bool wave = ph == Phase.Bodies2 || ph == Phase.Bodies3;
            f.BodyCool += wave ? 400 : 200;
            var set = new List<Entity>();
            if (wave || ph == Phase.Rush) { set.AddRange(alive); if (wave) set.Reverse(); }
            else for (int i = 0; i < alive.Count; i += 2) set.Add(alive[i]);
            var e = set[f.Slot++ % set.Count];
            double h = f.Chain.HeadingOf(e), centre = FungalFire.Bearing(e, f.CX, f.CY);
            switch (ph)
            {
                case Phase.Weak:
                case Phase.HeadOpen1:
                case Phase.HeadOpen2:
                case Phase.HeadOpen3:
                case Phase.HeadOpen4:
                    LibraryShots.Fire(e, 0, e.X, e.Y, h, time, 4, 90);
                    break;
                case Phase.Rush:
                    LibraryShots.Fire(e, 1, e.X, e.Y, centre, time, 5, 40);
                    LibraryShots.Fire(e, 1, e.X, e.Y, centre + 180, time, 5, 40);
                    break;
                case Phase.Bodies1:
                    LibraryShots.Fire(e, 0, e.X, e.Y, centre, time, 5, 40);
                    LibraryShots.Fire(e, 0, e.X, e.Y, centre + 180, time, 5, 40);
                    break;
                case Phase.Bodies2:
                case Phase.Bodies3:
                    LibraryShots.Fire(e, 1, e.X, e.Y, centre, time, 5, 40);
                    LibraryShots.Fire(e, 1, e.X, e.Y, centre + 180, time, 5, 40);
                    break;
                case Phase.Father:
                case Phase.Child:
                    if (!f.Weak.Contains(e)) LibraryShots.Fire(e, 2, e.X, e.Y, centre + 180, time, 5, 40);
                    break;
            }
        }

        private static void LastShots(Fight f, Entity host, RealmTime time)
        {
            int dt = time.thisTickTimes;
            var p = host.GetNearestEntity(20, null);
            f.BombCool -= dt;
            f.RedCool -= dt;
            f.BlueCool -= dt;
            if (p == null) return;
            double aim = FungalFire.Bearing(host, p.X, p.Y);
            bool last = f.Phase == Phase.Last;
            if (f.BombCool <= 0) { f.BombCool += last ? 1000 : 2000; FungalFire.Throw(host, p.X, p.Y, 4, 150, 0xFF0000, 2400, true); }
            if (f.RedCool <= 0)
            {
                f.RedCool += last ? 2000 : 1200;
                for (int id = 3; id <= 5; id++)
                    for (int k = -1; k <= 1; k++) LibraryShots.Fire(host, id, host.X, host.Y, aim + 20 * k, time, 3, 120);
            }
            if (last && f.BlueCool <= 0) { f.BlueCool += 400; LibraryShots.Fire(host, 0, host.X, host.Y, f.Heading, time, 7, 30); }
        }

        private static void TailShots(Fight f, RealmTime time)
        {
            var t = f.Tail;
            if (t == null || t.Owner == null) return;
            int dt = time.thisTickTimes;
            f.TailCool -= dt;
            f.TailAoe -= dt;
            if (f.TailCool <= 0) { f.TailCool += 800; LibraryShots.Fire(t, 0, t.X, t.Y, f.Chain.HeadingOf(t) + 180, time, 3, 25); }
            if (f.TailAoe <= 0) { f.TailAoe += f.Phase == Phase.Tail ? 400 : 600; FungalFire.Aoe(t, t.X, t.Y, 3, 150, 0xFF0000); }
        }
    }

    internal class ChildFight : Behavior
    {
        private readonly string body, tail;

        public ChildFight(string body = "GC Boss Child Body", string tail = "GC Boss Child Tail")
        {
            this.body = body;
            this.tail = tail;
        }

        private sealed class S
        {
            public FungalChain Chain;
            public bool Alone;
            public int AloneMs, HeadCool, BodyCool, Slot, BurstCool = 1800, BurstLeft, BurstStep;
            public double BurstAngle, Heading;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var s = new S { Chain = new FungalChain(host, 1.2, 1.2, host.X, host.Y, 2) };
            for (int i = 0; i < 5; i++) s.Chain.Add(NestFire.Make(host.Owner, body, host.X, host.Y));
            s.Chain.Add(NestFire.Make(host.Owner, tail, host.X, host.Y));
            FungalFire.Shield(host, true);
            state = s;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            var alive = s.Chain.Alive();
            if (!s.Alone && alive.Count == 0)
            {
                s.Alone = true;
                host.ForceConditionEffect(ConditionEffectIndex.Armored, true);
            }
            if (s.Alone)
            {
                s.AloneMs += dt;
                if (s.AloneMs >= 4000 && s.AloneMs - dt < 4000) FungalFire.Shield(host, false);
            }
            int dead = 6 - alive.Count;
            double speed = s.Alone ? 2.0 : dead >= 4 ? 5.0 : dead >= 3 ? 4.5 : 4.0;
            var p = host.GetNearestEntity(25, null);
            if (p != null && !host.HasConditionEffect(ConditionEffects.Paralyzed) && FungalFire.Distance(host, p.X, p.Y) > 0.5)
            {
                s.Heading = FungalFire.Bearing(host, p.X, p.Y);
                FungalFire.Step(host, time, s.Heading, speed);
            }
            s.Chain.Follow(host, time);
            if (host.HasConditionEffect(ConditionEffects.Stunned)) return;
            s.HeadCool -= dt;
            s.BodyCool -= dt;
            if (!s.Alone)
            {
                if (s.HeadCool <= 0 && p != null) { s.HeadCool += 900; LibraryShots.Fire(host, 0, host.X, host.Y, FungalFire.Bearing(host, p.X, p.Y), time, 3, 30); }
                if (s.BodyCool <= 0)
                {
                    s.BodyCool += 800;
                    var set = new List<Entity>();
                    for (int i = 0; i < alive.Count; i += 2) set.Add(alive[i]);
                    var e = set[s.Slot++ % set.Count];
                    LibraryShots.Fire(e, 0, e.X, e.Y, s.Chain.HeadingOf(e), time, 4, 90);
                }
                return;
            }
            s.BurstCool -= dt;
            if (s.BurstCool <= 0)
            {
                s.BurstCool += 4000;
                s.BurstLeft = 11;
                s.BurstStep = 0;
                s.BurstAngle = 190;
            }
            if (s.BurstLeft > 0)
            {
                s.BurstStep -= dt;
                if (s.BurstStep <= 0)
                {
                    s.BurstStep += 200;
                    LibraryShots.Fire(host, 1, host.X, host.Y, s.BurstAngle + 150, time, 6, 60, turning: true);
                    s.BurstAngle += 10;
                    s.BurstLeft--;
                }
            }
        }
    }

    internal class FungalDrillStyle : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as FungalCavern;
            bool moving = w != null && w.DrillMoving;
            bool alt = state is bool b && b;
            bool next = moving && !alt;
            if (next == alt) return;
            state = next;
            host.SetPresentationStyle(next ? "SetAlt1" : "", time);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
