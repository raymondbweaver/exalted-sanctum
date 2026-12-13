using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{
    internal static class Machine
    {
        public static readonly Position Centre = new Position { X = TheMachine.CentreX, Y = TheMachine.CentreY };

        public static TheMachine World(Entity host)
        {
            return host.Owner as TheMachine;
        }

        public static void Flash(Entity host, uint rgb, float period, float cycles)
        {
            if (host.Owner == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = host.Id, PosA = new Position { X = period, Y = cycles }, Color = new ARGB(0xFF000000 | rgb)
            }, null);
        }

        public static void Sound(Entity host, int id)
        {
            host.Owner?.BroadcastPacket(new PlaySoundPacket { OwnerId = host.Id, SoundId = (byte)id }, null);
        }

        public static void Size(Entity host, int size)
        {
            if (host.Size == size) return;
            host.Size = size;
            host.UpdateCount++;
        }

        public static void Taunt(Entity host)
        {
            string id = host.ObjectDesc.ObjectId;
            string line = "We are The Servers! We " + (id.StartsWith("EU") || id == "Australia" ? "labour" : "labor") + " for the universe!";
            if (id == "Australia") line = new string(line.Reverse().ToArray());
            Interregnum.Say(host, line, 4);
        }

        public static double Dist(Entity a, float x, float y)
        {
            return Math.Sqrt((a.X - x) * (a.X - x) + (a.Y - y) * (a.Y - y));
        }

        public static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, double[]> Headings =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, double[]>();

        public static double Heading(Entity host)
        {
            double[] h;
            return Headings.TryGetValue(host, out h) ? h[0] : 0;
        }

        public static void SetHeading(Entity host, double deg)
        {
            Headings.GetValue(host, k => new double[1])[0] = deg;
        }

        public static double TurnToward(double from, double to, double maxTurn)
        {
            double d = ((to - from) % 360 + 540) % 360 - 180;
            return from + Math.Max(-maxTurn, Math.Min(maxTurn, d));
        }

        public static Entity Target(Entity host)
        {
            return host.GetNearestEntity(30, true, e => e is Player || e is Decoy || (e is Creep && ((Creep)e).Decoy));
        }

        public static Enemy Server(Entity host, string id)
        {
            return Interregnum.Alive(host, id).FirstOrDefault();
        }

        public static bool OnFloor(double x, double y)
        {
            return (x - Centre.X) * (x - Centre.X) + (y - Centre.Y) * (y - Centre.Y) < 16 * 16;
        }
    }

    internal class MachineSteer : Behavior
    {
        private readonly double speed, turnDeg, stopAt;
        private readonly Func<Entity, Entity> target;
        private readonly Func<Entity, double> turnOf;
        private readonly int delayMs;

        public MachineSteer(double tilesPerSecond, double turnDeg, Func<Entity, Entity> target, double stopAt = 0, int delayMs = 0,
            Func<Entity, double> turnOf = null)
        {
            speed = tilesPerSecond;
            this.turnDeg = turnDeg;
            this.target = target;
            this.stopAt = stopAt;
            this.delayMs = delayMs;
            this.turnOf = turnOf;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            var t = target(host);
            if (t != null) Machine.SetHeading(host, Interregnum.AngleTo(host, t));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (state is int ? (int)state : 0) + time.thisTickTimes;
            state = ms;
            if (ms <= delayMs) return;
            var t = target(host);
            if (t == null) return;
            double h = Machine.Heading(host);
            h = Machine.TurnToward(h, Interregnum.AngleTo(host, t), (turnOf != null ? turnOf(host) : turnDeg) * time.thisTickTimes / 200.0);
            Machine.SetHeading(host, h);
            if (stopAt > 0 && host.Dist(t) <= stopAt) return;
            double step = Interregnum.Speed(host, speed) * time.thisTickTimes / 1000.0;
            double nx = host.X + Math.Cos(h * Math.PI / 180) * step, ny = host.Y + Math.Sin(h * Math.PI / 180) * step;
            if (!Machine.OnFloor(nx, ny)) return;
            host.Move((float)nx, (float)ny);
            host.UpdateCount++;
        }
    }

    internal class MachineWander : Behavior
    {
        private readonly double speed, leash;
        private readonly Func<Entity, int, bool> active;

        private class S { public float Ox, Oy, Tx, Ty; public int Wait, Ms; public bool Walking; }

        public MachineWander(double tilesPerSecond, double leash, Func<Entity, int, bool> active = null)
        {
            speed = tilesPerSecond;
            this.leash = leash;
            this.active = active;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Ox = host.X, Oy = host.Y, Wait = 200 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            if (active != null && !active(host, s.Ms)) return;
            if (s.Walking)
            {
                if (Interregnum.StepTo(host, time, s.Tx, s.Ty, speed))
                {
                    s.Walking = false;
                    s.Wait = 1000 + Interregnum.Rand.Next(2001);
                }
                return;
            }
            s.Wait -= time.thisTickTimes;
            if (s.Wait > 0) return;
            for (int tries = 0; tries < 8; tries++)
            {
                double a = Interregnum.Rand.NextDouble() * Math.PI * 2, d = 1 + Interregnum.Rand.Next(3);
                float tx = (float)(host.X + Math.Cos(a) * d), ty = (float)(host.Y + Math.Sin(a) * d);
                if (Math.Sqrt((tx - s.Ox) * (tx - s.Ox) + (ty - s.Oy) * (ty - s.Oy)) > leash || !Machine.OnFloor(tx, ty)) continue;
                s.Tx = tx;
                s.Ty = ty;
                s.Walking = true;
                return;
            }
            s.Wait = 500;
        }
    }

    internal class MachineJitter : Behavior
    {
        private class S { public float Ax, Ay; public int Ms; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Ax = host.X, Ay = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            if (s.Ms >= 1200)
            {
                s.Ms -= 1200;
                var p = Machine.Target(host);
                if (p != null && host.Dist(p) > 1)
                {
                    double a = Math.Atan2(p.Y - s.Ay, p.X - s.Ax);
                    float nx = (float)(s.Ax + Math.Cos(a)), ny = (float)(s.Ay + Math.Sin(a));
                    if (Machine.OnFloor(nx, ny)) { s.Ax = nx; s.Ay = ny; }
                }
            }
            host.Move(s.Ax + 0.2f * (Interregnum.Rand.Next(3) - 1), s.Ay + 0.2f * (Interregnum.Rand.Next(3) - 1));
            host.UpdateCount++;
        }
    }

    internal class MachineOrbit : Behavior
    {
        private readonly double radius, speed;
        private readonly int delayMs, dir;

        public MachineOrbit(double radius, double tilesPerSecond, int delayMs = 0, int dir = 1)
        {
            this.radius = radius;
            speed = tilesPerSecond;
            this.delayMs = delayMs;
            this.dir = dir;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (state is int ? (int)state : 0) + time.thisTickTimes;
            state = ms;
            if (ms <= delayMs) return;
            Interregnum.OrbitStep(host, time, Machine.Centre.X, Machine.Centre.Y, radius, speed, dir);
        }
    }

    internal class MachineHopper : Behavior
    {
        private readonly double chaseSpeed, near, chargeSpeed;
        private readonly int chargeRestMs, delayMs;

        private class S { public int Ms, Window, Rest; public bool Charging, Hopping; public float Tx, Ty; public double HopSpeed; }

        public MachineHopper(double chaseSpeed, double near, double chargeSpeed = 0, int chargeRestMs = 0, int delayMs = 200)
        {
            this.chaseSpeed = chaseSpeed;
            this.near = near;
            this.chargeSpeed = chargeSpeed;
            this.chargeRestMs = chargeRestMs;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Rest = chargeRestMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            if (s.Ms <= delayMs) return;
            var p = Machine.Target(host);
            if (s.Charging)
            {
                if (Interregnum.StepTo(host, time, s.Tx, s.Ty, chargeSpeed)) { s.Charging = false; s.Rest = 0; s.Window = 0; }
                return;
            }
            if (chargeSpeed > 0 && p != null && s.Rest >= chargeRestMs)
            {
                s.Charging = true;
                s.Tx = p.X;
                s.Ty = p.Y;
                Interregnum.StepTo(host, time, s.Tx, s.Ty, chargeSpeed);
                return;
            }
            s.Rest += time.thisTickTimes;
            s.Window -= time.thisTickTimes;
            if (s.Window <= 0)
            {
                s.Window += 200;
                s.Hopping = p == null || host.Dist(p) <= near;
                if (s.Hopping)
                {
                    for (int tries = 0; tries < 8; tries++)
                    {
                        int d = Interregnum.Rand.Next(8);
                        int dx = new[] { 1, 1, 0, -1, -1, -1, 0, 1 }[d], dy = new[] { 0, 1, 1, 1, 0, -1, -1, -1 }[d];
                        float tx = host.X + 0.6f * dx, ty = host.Y + 0.6f * dy;
                        if (!Machine.OnFloor(tx, ty)) continue;
                        s.Tx = tx;
                        s.Ty = ty;
                        s.HopSpeed = Math.Sqrt(dx * dx + dy * dy) * 0.6 * 5;
                        break;
                    }
                }
            }
            if (s.Hopping) Interregnum.StepTo(host, time, s.Tx, s.Ty, s.HopSpeed);
            else if (p != null && Machine.OnFloor(host.X + (p.X - host.X) * 0.1, host.Y + (p.Y - host.Y) * 0.1)) Interregnum.StepTo(host, time, p.X, p.Y, chaseSpeed);
        }
    }

    internal class MachinePath : Behavior
    {
        private static readonly float[] Spots = { 0.00f, -7.00f, -1.51f, -6.83f, -2.97f, -7.23f, -4.47f, -7.44f, -5.97f, -7.36f, -7.42f, -6.94f, -8.70f, -6.13f, -9.65f, -4.97f,
            -10.15f, -3.55f, -10.15f, -2.02f, -9.65f, -0.59f, -8.74f, 0.61f, -7.52f, 1.53f, -6.12f, 2.09f, -4.63f, 2.32f, -3.12f, 2.23f,
            -1.74f, 1.88f, -1.03f, 1.59f, -0.63f, 1.36f, -0.37f, 1.35f, -0.03f, 1.58f, 0.59f, 1.94f, 1.58f, 2.22f, 2.90f, 2.18f,
            4.32f, 1.63f, 5.51f, 0.69f, 6.46f, -0.48f, 7.16f, -1.84f, 7.55f, -3.31f, 7.61f, -4.81f, 7.27f, -6.30f, 6.51f, -7.60f,
            5.34f, -8.58f, 3.93f, -9.10f, 2.40f, -9.11f, 0.96f, -8.62f, -0.26f, -7.73f, -1.20f, -6.53f, -1.80f, -5.14f, -2.08f, -3.67f,
            -2.05f, -2.16f, -1.80f, -0.93f, -1.56f, -0.27f, -1.41f, 0.09f, -1.49f, 0.35f, -1.80f, 0.71f, -2.23f, 1.36f, -2.56f, 2.42f,
            -2.54f, 3.81f, -2.01f, 5.23f, -1.13f, 6.46f, 0.00f, 7.47f, 1.32f, 8.23f, 2.76f, 8.69f, 4.25f, 8.81f, 5.75f, 8.51f,
            7.08f, 7.78f, 8.07f, 6.65f, 8.62f, 5.24f, 8.66f, 3.75f, 8.22f, 2.28f, 7.39f, 1.04f, 6.22f, 0.04f, 4.87f, -0.63f,
            3.40f, -0.99f, 1.89f, -1.04f, 0.80f, -0.89f, 0.19f, -0.72f, -0.14f, -0.64f, -0.39f, -0.79f, -0.76f, -1.17f, -1.45f, -1.67f,
            -2.53f, -2.06f, -3.99f, -2.09f, -5.42f, -1.62f, -6.68f, -0.80f, -7.74f, 0.25f, -8.58f, 1.50f, -9.13f, 2.91f, -9.33f, 4.40f,
            -9.11f, 5.91f, -8.44f, 7.25f, -7.36f, 8.30f, -5.96f, 8.91f, -4.43f, 9.02f, -2.98f, 8.65f, -1.69f, 7.88f, -0.64f, 6.78f,
            0.11f, 5.47f, 0.56f, 4.04f, 0.73f, 2.52f, 0.66f, 1.52f, 0.54f, 0.96f, 0.53f, 0.65f, 0.75f, 0.41f, 1.20f, 0.04f,
            1.77f, -0.68f, 2.22f, -1.81f, 2.29f, -3.31f, 1.85f, -4.77f, 1.08f, -6.07f, 0.05f, -7.19f, -1.17f, -8.08f, -2.55f, -8.68f,
            -4.03f, -8.93f, -5.53f, -8.74f, -6.91f, -8.08f, -7.97f, -6.98f, -8.58f, -5.60f, -8.71f, -4.09f, -8.36f, -2.62f, -7.61f, -1.29f,
            -6.54f, -0.22f, -5.26f, 0.57f, -3.84f, 1.08f, -2.36f, 1.30f, -1.54f, 1.30f, -1.04f, 1.22f, -0.77f, 1.27f, -0.54f, 1.56f,
            -0.15f, 2.08f };
        private const int LoopFrom = 96, LoopLength = 24;
        private const double LoopTurn = 98;

        public static int Count { get { return Spots.Length / 2; } }

        public static Position At(int i)
        {
            int n = Count;
            if (i < n) return new Position { X = Spots[2 * i], Y = Spots[2 * i + 1] };
            int j = LoopFrom + (i - n) % LoopLength, m = 1 + (i - n) / LoopLength;
            double a = LoopTurn * m * Math.PI / 180, x = Spots[2 * j], y = Spots[2 * j + 1];
            return new Position { X = (float)(x * Math.Cos(a) - y * Math.Sin(a)), Y = (float)(x * Math.Sin(a) + y * Math.Cos(a)) };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (state is int ? (int)state : 0) + time.thisTickTimes;
            state = ms;
            int i = ms / 200;
            Position a = At(i), b = At(i + 1);
            float f = ms % 200 / 200f;
            Interregnum.StepTo(host, time, Machine.Centre.X + a.X + (b.X - a.X) * f, Machine.Centre.Y + a.Y + (b.Y - a.Y) * f, 9);
        }
    }

    internal class MachineSpin : Behavior
    {
        private readonly double mid, amp, degPerSec, speed;
        private readonly int periodMs, delayMs;

        private class S { public int Ms; public double Angle; public bool Started; }

        public MachineSpin(double mid, double amp, int periodMs, double degPerSec, double tilesPerSecond, int delayMs)
        {
            this.mid = mid;
            this.amp = amp;
            this.periodMs = periodMs;
            this.degPerSec = degPerSec;
            speed = tilesPerSecond;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            if (s.Ms <= delayMs) return;
            if (!s.Started)
            {
                s.Started = true;
                s.Angle = Math.Atan2(host.Y - Machine.Centre.Y, host.X - Machine.Centre.X) * 180 / Math.PI;
            }
            s.Angle += degPerSec * time.thisTickTimes / 1000.0;
            double r = mid + amp * Math.Sin(2 * Math.PI * (s.Ms - delayMs) / periodMs), a = s.Angle * Math.PI / 180;
            Interregnum.StepTo(host, time, (float)(Machine.Centre.X + r * Math.Cos(a)), (float)(Machine.Centre.Y + r * Math.Sin(a)), speed);
        }
    }

    internal class MachineMoveTo : Behavior
    {
        private readonly Func<Entity, Position> to;
        private readonly double speed;
        private readonly int delayMs;

        public MachineMoveTo(Func<Entity, Position> to, double tilesPerSecond, int delayMs = 0)
        {
            this.to = to;
            speed = tilesPerSecond;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = state is int ? (int)state : 0;
            if (ms < 0) return;
            ms += time.thisTickTimes;
            state = ms;
            if (ms <= delayMs) return;
            var p = to(host);
            if (Interregnum.StepTo(host, time, p.X, p.Y, speed)) state = -1;
        }
    }

    internal class MachineGoTo : Behavior
    {
        private readonly Func<Entity, int, Position?> to;
        private readonly double speed;

        public MachineGoTo(Func<Entity, int, Position?> to, double tilesPerSecond)
        {
            this.to = to;
            speed = tilesPerSecond;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (state is int ? (int)state : 0) + time.thisTickTimes;
            state = ms;
            var p = to(host, ms);
            if (p.HasValue) Interregnum.StepTo(host, time, p.Value.X, p.Value.Y, speed);
        }
    }

    internal class MachineRiftWalk : Behavior
    {
        private static readonly float[] Hops = { 0.2f, 0.6f, 1.0f, 1.4f, 1.8f };

        private class S { public float Tx, Ty, Ox, Oy, Hop; public int Ms, Next; public bool Out; }

        private static int Dx(int dir) { return dir < 3 ? -1 : dir < 5 ? 0 : 1; }
        private static int Dy(int dir) { return new[] { -1, 0, 1, -1, 1, -1, 0, 1 }[dir]; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var s = new S { Hop = Hops[Interregnum.Rand.Next(Hops.Length)], Next = 200 };
            for (int tries = 0; tries < 8; tries++)
            {
                int dir = Interregnum.Rand.Next(8), d = 1 + Interregnum.Rand.Next(5);
                double len = Math.Sqrt(Dx(dir) * Dx(dir) + Dy(dir) * Dy(dir));
                s.Tx = (float)(host.X + Dx(dir) / len * d);
                s.Ty = (float)(host.Y + Dy(dir) / len * d);
                if (Machine.OnFloor(s.Tx, s.Ty)) break;
            }
            state = s;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            if (s.Ms <= 200) return;
            if (!s.Out)
            {
                if (!Interregnum.StepTo(host, time, s.Tx, s.Ty, 5)) return;
                s.Out = true;
                s.Next = -1;
                s.Tx = host.X;
                s.Ty = host.Y;
                return;
            }
            if (s.Next < 0) s.Next = s.Ms;
            double speed = Math.Sqrt((s.Tx - s.Ox) * (s.Tx - s.Ox) + (s.Ty - s.Oy) * (s.Ty - s.Oy)) * 5;
            if (s.Ms < s.Next)
            {
                Interregnum.StepTo(host, time, s.Tx, s.Ty, speed);
                return;
            }
            s.Next += 200;
            s.Ox = s.Tx;
            s.Oy = s.Ty;
            for (int tries = 0; tries < 8; tries++)
            {
                int dir = Interregnum.Rand.Next(8);
                float tx = s.Ox + Dx(dir) * s.Hop, ty = s.Oy + Dy(dir) * s.Hop;
                if (!Machine.OnFloor(tx, ty)) continue;
                s.Tx = tx;
                s.Ty = ty;
                break;
            }
            Interregnum.StepTo(host, time, s.Tx, s.Ty, Math.Sqrt((s.Tx - s.Ox) * (s.Tx - s.Ox) + (s.Ty - s.Oy) * (s.Ty - s.Oy)) * 5);
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
