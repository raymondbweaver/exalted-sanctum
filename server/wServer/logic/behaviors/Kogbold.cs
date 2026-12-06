using System;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal class KswTurret : Behavior
    {
        private readonly int periodMs, fireMs;

        public KswTurret(int periodMs, int fireMs)
        {
            this.periodMs = periodMs;
            this.fireMs = fireMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as KogboldSteamworks;
            var aim = w != null ? w.AimOf(host) : null;
            if (aim == null) return;
            double t = w.Clock - aim.Phase;
            long slot = (long)Math.Floor(t / 200);
            if (state != null && (long)state == slot) return;
            state = slot;
            if (((t % periodMs) + periodMs) % periodMs < fireMs)
                LibraryShots.Fire(host, 0, host.X, host.Y, aim.Angle, time);
        }
    }

    internal class KswCrusher : Behavior
    {
        internal const int PeriodMs = 3000;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as KogboldSteamworks;
            var aim = w != null ? w.AimOf(host) : null;
            if (aim == null) return;
            long slam = (long)Math.Floor((w.Clock - aim.Phase) / PeriodMs);
            if (state == null) { state = slam; return; }
            if ((long)state == slam) return;
            state = slam;
            IceSculptorFire.Blast(w, host, host.ObjectType, host.X, host.Y, 2.0f, 100, 0x808080);
        }
    }

    internal class KswBurst : Behavior
    {
        private readonly int id, count;
        private readonly double gap;

        public KswBurst(int id, int count, double gap)
        {
            this.id = id;
            this.count = count;
            this.gap = gap;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null || host.Owner == null) return;
            state = true;
            LibraryShots.Fire(host, id, host.X, host.Y, 0, time, count, gap);
        }
    }

    internal class KswStemwalkerBurst : Behavior
    {
        private sealed class Burst { public double Clock = -1, Aim; public long Slot = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var b = state as Burst ?? new Burst();
            state = b;
            var p = host.GetNearestEntity(12, null) as Player;
            if (b.Clock < 0)
            {
                if (p == null) return;
                b.Clock = 0;
                b.Slot = -1;
                b.Aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            }
            b.Clock += time.thisTickTimes;
            if (b.Clock >= 6100) { b.Clock = -1; return; }
            if (b.Clock > 2400) return;
            long slot = (long)(b.Clock / 200);
            if (slot == b.Slot) return;
            b.Slot = slot;
            LibraryShots.Fire(host, 0, host.X, host.Y, b.Aim + 25, time, 1, 0, true);
            LibraryShots.Fire(host, 1, host.X, host.Y, b.Aim - 25, time, 1, 0, true);
            if (slot % 2 == 0) LibraryShots.Fire(host, 4, host.X, host.Y, b.Aim + 180, time, 6, 30, true);
        }
    }

    internal class KswSerpentChain : Behavior
    {
        internal const string LeaderKey = "KswLeader";
        internal const double Spacing = 0.75;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null || host.Owner == null) return;
            state = true;
            Entity ahead = host;
            for (int i = 0; i < 6; i++)
            {
                var e = Entity.Resolve(host.Manager, i < 5 ? "KSW Steam Serpent Body 1" : "KSW Steam Serpent Tail");
                if (e == null) return;
                e.Move(host.X, host.Y);
                e.StateStorage[LeaderKey] = ahead;
                host.Owner.EnterWorld(e);
                ahead = e;
            }
        }
    }

    internal class KswSerpentSegment : Behavior
    {
        private readonly bool tail;
        private readonly int everyMs;

        public KswSerpentSegment(bool tail, int everyMs)
        {
            this.tail = tail;
            this.everyMs = everyMs;
        }

        private sealed class Seg { public double Heading; public int Cool = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Seg ?? new Seg();
            state = s;
            object o;
            var ahead = host.StateStorage.TryGetValue(KswSerpentChain.LeaderKey, out o) ? o as Entity : null;
            if (ahead != null && ahead.Owner == host.Owner)
            {
                double dx = ahead.X - host.X, dy = ahead.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > KswSerpentChain.Spacing)
                {
                    double k = (d - KswSerpentChain.Spacing) / d;
                    host.ValidateAndMove(host.X + (float)(dx * k), host.Y + (float)(dy * k));
                    host.UpdateCount++;
                    s.Heading = Math.Atan2(dy, dx) * 180 / Math.PI;
                }
            }
            if (s.Cool < 0) s.Cool = Random.Next(everyMs);
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool = everyMs;
            if (host.GetNearestEntity(12, null) == null) return;
            double middle = tail ? Random.Next(12) * 30 : s.Heading + 90;
            LibraryShots.Fire(host, 0, host.X, host.Y, middle, time, 2, 180);
        }
    }

    internal class KswMachine : Behavior
    {
        internal const int PhaseMs = 12300;
        internal static readonly string[] Lines = { "You think you can keep up with me?", "I'll run you down!", "Evasive Manuevers!", "I'll run you down!" };
        private static readonly int[] Modes = { 0, 1, 2, 1 };
        internal const double WakeRange = 12;

        private sealed class Run
        {
            public bool Awake;
            public int Step;
            public double Clock, Dx = -1, Dy = 0.35, Orbit = -1e9;
            public long Slot = -1;
            public int Volley;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as KogboldSteamworks;
            if (w == null) return;
            var r = state as Run ?? new Run();
            state = r;
            var p = host.GetNearestEntity(30, null) as Player;
            if (!r.Awake)
            {
                if (host.GetNearestEntity(WakeRange, null) == null) return;
                r.Awake = true;
                w.Say(host, Lines[0]);
            }
            int dt = time.thisTickTimes;
            r.Clock += dt;
            if (r.Clock >= PhaseMs)
            {
                r.Clock -= PhaseMs;
                r.Step = (r.Step + 1) % Lines.Length;
                r.Slot = -1;
                r.Orbit = -1e9;
                w.Say(host, Lines[r.Step]);
            }
            int mode = Modes[r.Step];
            float cx = (KogboldSteamworks.MachineLeft + KogboldSteamworks.MachineRight) / 2, cy = (KogboldSteamworks.MachineTop + KogboldSteamworks.MachineBottom) / 2;
            double aim = p != null ? Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI : 0;
            long slot = (long)(r.Clock / 200);
            bool beat = slot != r.Slot;
            r.Slot = slot;
            if (mode != 0)
            {
                double radius = mode == 1 ? 5 : 9, turn = (mode == 1 ? 5.6 : -6.3) * dt / 1000 / radius;
                if (r.Orbit < -1e8) r.Orbit = Math.Atan2(host.Y - cy, host.X - cx);
                r.Orbit += turn;
                double tx = cx + radius * Math.Cos(r.Orbit), ty = cy + radius * Math.Sin(r.Orbit);
                double ddx = tx - host.X, ddy = ty - host.Y, d = Math.Sqrt(ddx * ddx + ddy * ddy), step = 7.0 * dt / 1000;
                if (d > step) { ddx *= step / d; ddy *= step / d; }
                host.Move(host.X + (float)ddx, host.Y + (float)ddy);
                host.UpdateCount++;
            }
            switch (mode)
            {
                case 0:
                {
                    double v = 7.0 * dt / 1000, len = Math.Sqrt(r.Dx * r.Dx + r.Dy * r.Dy);
                    double nx = host.X + r.Dx / len * v, ny = host.Y + r.Dy / len * v;
                    if (nx < KogboldSteamworks.MachineLeft || nx > KogboldSteamworks.MachineRight || !w.IsPassable((int)nx, (int)host.Y, true, true)) { r.Dx = -r.Dx; nx = host.X; }
                    if (ny < KogboldSteamworks.MachineTop || ny > KogboldSteamworks.MachineBottom || !w.IsPassable((int)host.X, (int)ny, true, true)) { r.Dy = -r.Dy; ny = host.Y; }
                    host.Move((float)nx, (float)ny);
                    host.UpdateCount++;
                    if (!beat) break;
                    double heading = Math.Atan2(r.Dy, r.Dx) * 180 / Math.PI;
                    LibraryShots.Fire(host, 0, host.X, host.Y, heading + 90, time, 2, 180);
                    if (slot % 2 == 0)
                    {
                        LibraryShots.Fire(host, 5, host.X, host.Y, heading + 90, time, 2, 30);
                        LibraryShots.Fire(host, 5, host.X, host.Y, heading - 90, time, 2, 30);
                    }
                    w.Add("KSW Mini Flame", host.X, host.Y);
                    break;
                }
                case 1:
                {
                    if (!beat || p == null) break;
                    if (slot % 2 == 0) LibraryShots.Fire(host, 3, host.X, host.Y, aim, time, 1, 0, true);
                    if (slot % 5 == 0)
                    {
                        LibraryShots.Fire(host, 4, host.X, host.Y, aim, time, 5, 20, true);
                        LibraryShots.Fire(host, 4, host.X, host.Y, aim + 180, time, 5, 20, true);
                    }
                    break;
                }
                default:
                {
                    if (!beat || slot % 5 != 0 || p == null) break;
                    bool odd = r.Volley++ % 2 == 1;
                    LibraryShots.Fire(host, 1, host.X, host.Y, aim, time, odd ? 6 : 7, 45, true);
                    LibraryShots.Fire(host, 7, host.X, host.Y, aim, time, odd ? 5 : 6, 23, true);
                    break;
                }
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
