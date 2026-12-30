using System;
using System.Collections.Generic;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class MalphasFight : Behavior
    {
        internal enum Phase { Asleep, One, Two, Three, Four }

        internal const string Name = "Infernal Archdemon Malphas";
        internal const double WakeRange = 8;
        internal const double Ring = 7.5;

        private const int Shot = 0, Spear = 3, BashFast = 4, SpearFast = 5, BashSlow = 6, Spiral = 7, BashMid = 8, ShotHeavy = 9, LastSpear = 19;

        internal sealed class Fight
        {
            public Phase Phase = Phase.Asleep;
            public int Ms, PhaseMs, InvulnerableUntil;
            public char Variant;
#pragma warning disable CS0649
            public char Forced;
#pragma warning restore CS0649
            public double HomeX, HomeY;
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
            public double SpotX, SpotY;
            public bool Standing, Dashing;
            public double DashFromX, DashFromY, DashToX, DashToY, DashDir;
            public int DashMs;
        }

        private static readonly object Key = new object();

        internal static Fight Of(Entity host)
        {
            return Foe.Held<Fight>(host, Key);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var home = (host as Enemy)?.SpawnPoint ?? new Position { X = host.X, Y = host.Y };
            var f = new Fight { HomeX = home.X, HomeY = home.Y };
            state = f;
            host.StateStorage[Key] = f;
            host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            if (f == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.PhaseMs += dt;
            if (f.InvulnerableUntil > 0 && f.Ms >= f.InvulnerableUntil)
            {
                f.InvulnerableUntil = 0;
                host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
            }
            double share = Foe.Share(host);
            switch (f.Phase)
            {
                case Phase.Asleep:
                    if (NestFire.Nearest(host, WakeRange) != null) EnterOne(host, f, time);
                    return;
                case Phase.One:
                    Steps.Toward(host, time, f.HomeX, f.HomeY, 5);
                    if (share <= 0.75) EnterTwo(host, f, time);
                    break;
                case Phase.Two:
                    if (f.PhaseMs >= 1400) Circle(host, time, f, 5.5);
                    if (share <= 0.50) EnterThree(host, f, time);
                    break;
                case Phase.Three:
                    if (f.PhaseMs >= 1400)
                    {
                        if (f.Variant == 'A') Steps.Toward(host, time, f.HomeX, f.HomeY, 5);
                        else if (!f.Standing) Steps.Toward(host, time, f.SpotX, f.SpotY, 3.4);
                    }
                    if (share <= 0.25) EnterFour(host, f, time);
                    break;
                case Phase.Four:
                    if (f.Dashing) Dash(host, time, f);
                    else if (f.PhaseMs >= 1400) Circle(host, time, f, 7.5);
                    break;
            }
            for (int i = 0; i < f.Rhythms.Count; i++) f.Rhythms[i].Run(f.PhaseMs);
        }

        private static void Enter(Entity host, Fight f, Phase phase, int shieldMs)
        {
            f.Phase = phase;
            f.PhaseMs = 0;
            f.Rhythms.Clear();
            f.Variant = f.Forced != 0 ? f.Forced : NestFire.Rand.Next(2) == 0 ? 'A' : 'B';
            f.Dashing = f.Standing = false;
            host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
            f.InvulnerableUntil = f.Ms + shieldMs;
            NestFire.Log("Malphas phase " + phase + (phase == Phase.Two || phase == Phase.Three ? f.Variant.ToString() : "") + " at " +
                (Foe.Share(host) * 100).ToString("0.0") + "%");
        }

        private static void Grow(Entity host, Fight f, int to)
        {
            f.Rhythms.Add(new NestRhythm(200, 200, n =>
            {
                if (host.Size >= to) return;
                host.Size = Math.Min(to, host.Size + 11);
                host.UpdateCount++;
            }));
        }

        private static void EnterOne(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.One, 3200);
            Fx.Flash(host, 1.0, 1, 0xffff0000);
            f.Rhythms.Add(new NestRhythm(800, 0, n =>
            {
                for (int k = 0; k < 3; k++) Summon(host, f, "Infernal Malphas Protector", 6, 120 * k);
                for (int k = 0; k < 6; k++) Summon(host, f, "Infernal Far Malphas Protector", 12, 60 * k);
            }));
            f.Rhythms.Add(new NestRhythm(1200, 0, n => host.ForceConditionEffect(ConditionEffectIndex.Armored, true)));
            f.Rhythms.Add(new NestRhythm(1600, 600, n => Shots.First(host, time, BashFast, 300 + 60 * n, 3, 120)));
            f.Rhythms.Add(new NestRhythm(1800, 800, n => Shots.Aimed(host, time, Spear)));
            f.Rhythms.Add(new NestRhythm(1800, 1400, n => Shots.Aimed(host, time, SpearFast, 2, 9)));
        }

        private static void EnterTwo(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Two, 3200);
            host.ForceConditionEffect(ConditionEffectIndex.Armored, false);
            Grow(host, f, 140);
            if (f.Variant == 'A')
                f.Rhythms.Add(new NestRhythm(1600, 2000, n =>
                {
                    double a = Shots.Aimed(host, time, BashFast, 4, 20);
                    if (double.IsNaN(a)) return;
                    Shots.Fan(host, time, BashSlow, a, 4, 20);
                    Shots.Fan(host, time, BashMid, a, 4, 20);
                }));
            else
            {
                f.Rhythms.Add(new NestRhythm(1400, 400, n => Shots.First(host, time, Spear, 260 + 20 * n, 3, 120)));
                f.Rhythms.Add(new NestRhythm(1400, 800, n => Shots.First(host, time, Shot, 320 + 20 * n, 3, 120)));
            }
        }

        private static void EnterThree(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Three, 3200);
            host.ForceConditionEffect(ConditionEffectIndex.Armored, true);
            Grow(host, f, 180);
            f.Rhythms.Add(new NestRhythm(1000, 0, n =>
            {
                for (int k = 0; k < 3; k++) Bring.In(host.Owner, "Infernal Malphas Hound", host.X, host.Y);
            }));
            if (f.Variant == 'A')
            {
                f.Rhythms.Add(new NestRhythm(1000, 3000, n => Fx.Flash(host, 1.0, 1, 0xffff0000)));
                f.Rhythms.Add(new NestRhythm(2000, 3000, n => Shots.First(host, time, Spiral, 180, 16, 22.5)));
                f.Rhythms.Add(new NestRhythm(1600, 1000, n =>
                {
                    var p = NestFire.Nearest(host, 20);
                    double a = p == null ? NestFire.Rand.NextDouble() * 360 : Shots.Angle(host, p);
                    for (int k = 0; k < 4; k++) Shots.Fan(host, time, Spear, a + 90 * k, k % 2 == 0 ? 5 : 2, 15);
                }));
                return;
            }
            f.SpotX = host.X;
            f.SpotY = host.Y;
            f.Rhythms.Add(new NestRhythm(1000, 3600, n =>
            {
                Fx.Flash(host, 1.0, 1, 0xffff0000);
                double r = 4 * Math.Sqrt(NestFire.Rand.NextDouble()), t = NestFire.Rand.NextDouble() * 2 * Math.PI;
                f.SpotX = f.HomeX + r * Math.Cos(t);
                f.SpotY = f.HomeY + r * Math.Sin(t);
                f.Standing = false;
            }));
            f.Rhythms.Add(new NestRhythm(1200, 3600, n => host.ForceConditionEffect(ConditionEffectIndex.Armored, true)));
            f.Rhythms.Add(new NestRhythm(2800, 3600, n => host.ForceConditionEffect(ConditionEffectIndex.Armored, false)));
            f.Rhythms.Add(new NestRhythm(2600, 200, n =>
            {
                int i = n % 18;
                if (i > 10) return;
                f.Standing = i < 10;
                int count = i % 2 == 0 ? 3 : 2;
                for (int k = 0; k < 4; k++) Shots.First(host, time, ShotHeavy, 345 + 90 * k + (NestFire.Rand.NextDouble() * 9 - 4.5), count, 15);
            }));
        }

        private static void EnterFour(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Four, 1200);
            host.ForceConditionEffect(ConditionEffectIndex.Armored, true);
            Grow(host, f, 220);
            f.Rhythms.Add(new NestRhythm(3300, 4220, n =>
            {
                double dx = host.X - f.HomeX, dy = host.Y - f.HomeY, d = Math.Sqrt(dx * dx + dy * dy);
                double ux = d < 0.5 ? 1 : dx / d, uy = d < 0.5 ? 0 : dy / d;
                f.Dashing = true;
                f.DashMs = 0;
                f.DashFromX = host.X;
                f.DashFromY = host.Y;
                f.DashToX = f.HomeX - ux * 9.5;
                f.DashToY = f.HomeY - uy * 9.5;
                f.DashDir = Math.Atan2(f.DashToY - f.DashFromY, f.DashToX - f.DashFromX) * 180 / Math.PI;
            }));
        }

        private static void Dash(Entity host, RealmTime time, Fight f)
        {
            int before = f.DashMs;
            f.DashMs += time.thisTickTimes;
            for (int at = 0; at <= 2000; at += 200)
            {
                if (at < before || at >= f.DashMs && !(at == 0 && before == 0)) continue;
                int k = at / 200;
                if (k < 10) Shots.Fan(host, time, LastSpear - k, f.DashDir + (k % 2 == 0 ? 90 : -90));
                if (k % 2 == 0) Shots.Fan(host, time, BashMid, f.DashDir, 2, 180);
            }
            double s = Math.Min(1, f.DashMs / 2000.0);
            double x = f.DashFromX + (f.DashToX - f.DashFromX) * s, y = f.DashFromY + (f.DashToY - f.DashFromY) * s;
            host.ValidateAndMove((float)x, (float)y);
            host.UpdateCount++;
            if (f.DashMs >= 2000) f.Dashing = false;
        }

        private static void Circle(Entity host, RealmTime time, Fight f, double speed)
        {
            double dx = host.X - f.HomeX, dy = host.Y - f.HomeY;
            double a = dx == 0 && dy == 0 ? 0 : Math.Atan2(dy, dx);
            a -= speed / Ring * time.thisTickTimes / 1000.0;
            Steps.Toward(host, time, f.HomeX + Math.Cos(a) * Ring, f.HomeY + Math.Sin(a) * Ring, speed);
        }

        private static void Summon(Entity host, Fight f, string name, double r, double deg)
        {
            double a = deg * Math.PI / 180;
            var e = Bring.In(host.Owner, name, f.HomeX + r * Math.Cos(a), f.HomeY + r * Math.Sin(a));
            var en = e as Enemy;
            if (en != null) en.Home = new Position { X = (float)f.HomeX, Y = (float)f.HomeY };
        }

        internal static void Died(Entity host)
        {
            var f = Of(host);
            var w = host.Owner;
            if (w == null) return;
            double x = f != null ? f.HomeX : host.X, y = f != null ? f.HomeY : host.Y;
            (w as InfernalAbyss)?.Harden((int)Math.Floor(x), (int)Math.Floor(y));
            Bring.In(w, "Realm Portal", x, y);
            NestFire.Log("Malphas died");
        }
    }

    internal class MalphasDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => MalphasFight.Died(e.Host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class MalphasRing : CycleBehavior
    {
        private readonly double radius, turn, outSpeed;

        public MalphasRing(double radius, double degPerSec, double outSpeed)
        {
            this.radius = radius;
            turn = degPerSec * Math.PI / 180;
            this.outSpeed = outSpeed;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.InProgress;
            var home = (host as Enemy)?.SpawnPoint;
            if (home == null) return;
            double dx = host.X - home.Value.X, dy = host.Y - home.Value.Y, dt = time.thisTickTimes / 1000.0;
            double r = Math.Sqrt(dx * dx + dy * dy), a = Math.Atan2(dy, dx) - turn * dt;
            r = r < radius ? Math.Min(radius, r + outSpeed * dt) : Math.Max(radius, r - outSpeed * dt);
            host.ValidateAndMove((float)(home.Value.X + Math.Cos(a) * r), (float)(home.Value.Y + Math.Sin(a) * r));
            host.UpdateCount++;
        }
    }

    internal class MalphasProtectorFire : Behavior
    {
        private readonly bool far;

        public MalphasProtectorFire(bool far)
        {
            this.far = far;
        }

        private sealed class Clock
        {
            public int Ms, Drops, Shots;
            public double Angle;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Clock { Angle = NestFire.Rand.NextDouble() * 360 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Clock;
            if (c == null || host.Owner == null) return;
            c.Ms += time.thisTickTimes;
            while (c.Ms >= 200 * (c.Drops + 1))
            {
                c.Drops++;
                Shots.Fan(host, time, 1, 90);
            }
            int period = far ? 400 : 1000;
            while (c.Ms >= period * (c.Shots + 1))
            {
                c.Shots++;
                if (far)
                {
                    Shots.Fan(host, time, 0, c.Angle);
                    c.Angle -= 10;
                }
                else if (c.Shots % 2 == 1) Shots.Aimed(host, time, 0, 2, 30, 30);
                else Shots.Aimed(host, time, 0, range: 30);
            }
        }
    }

    internal class BerserkerBlock : Behavior
    {
        private readonly int id, period;

        public BerserkerBlock(int id, int period)
        {
            this.id = id;
            this.period = period;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                var p = NestFire.Nearest(host, 8);
                if (p == null) cool = 200;
                else
                {
                    double a = Math.Atan2(p.Y - host.Y, p.X - host.X), deg = a * 180 / Math.PI;
                    double ux = Math.Cos(a), uy = Math.Sin(a);
                    foreach (double along in new[] { -0.75, 0, 0.75 })
                        foreach (double across in new[] { -0.5, 0.5 })
                            Shots.At(host, time, id, host.X + ux * along - uy * across, host.Y + uy * along + ux * across, deg);
                    cool = period;
                }
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
