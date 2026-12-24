using System;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{

    internal class CrystalCall : Behavior
    {
        private readonly string[] choices;

        public CrystalCall(params string[] choices) { this.choices = choices; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            Entity e = Entity.Resolve(host.Manager, choices[Random.Next(choices.Length)]);
            e.Move(host.X, host.Y);
            host.Owner.EnterWorld(e);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class CrystalFractal : Behavior
    {
        private sealed class S { public int T; public double A; public bool Done; }

        private static readonly int[][] Steps = { new[] { 0 }, new[] { 1, 7 }, new[] { 2, 6 }, new[] { 3, 5 }, new[] { 4 } };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { T = 0, A = 90 * Random.Next(4) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || s.Done) return;
            int before = s.T;
            s.T += time.thisTickTimes;
            Func<int, bool> at = ms => before < ms && s.T >= ms;
            double a = s.A, rad = a * Math.PI / 180;
            double ex = host.X + 5 * Math.Cos(rad), ey = host.Y + 5 * Math.Sin(rad);
            if (at(1)) LibraryShots.Fire(host, 8, host.X, host.Y, a, time);
            if (at(600)) LibraryShots.Fire(host, 8, host.X, host.Y, a, time);
            if (at(1200)) LibraryShots.Fire(host, 8, host.X, host.Y, a, time);
            if (at(1800)) LibraryShots.Fire(host, 9, host.X, host.Y, a, time);
            if (at(2600)) LibraryShots.Fire(host, 4, host.X, host.Y, a, time);
            if (at(3600)) LibraryShots.Fire(host, 5, ex, ey, 180, time, 8, 45);
            for (int k = 0; k < Steps.Length; k++)
            {
                if (at(4200 + 200 * k)) Rings(host, 6, ex, ey, a, Steps[k], time);
                if (at(5200 + 200 * k)) Rings(host, 7, ex, ey, a, Steps[Steps.Length - 1 - k], time);
            }
            if (s.T >= 6200) s.Done = true;
        }

        private static void Rings(Entity host, int id, double ex, double ey, double a, int[] js, RealmTime time)
        {
            foreach (int j in js)
            {
                double r = (a + 180 + 45 * j) * Math.PI / 180;
                LibraryShots.Fire(host, id, ex + 3 * Math.Cos(r), ey + 3 * Math.Sin(r), 180, time, 8, 45);
            }
        }
    }

    internal class CyclopsDash : Behavior
    {
        private static readonly double[][] Points = { new[] { 0.0, -8 }, new[] { 5.7, 5.7 }, new[] { -5.7, 5.7 } };
        private const double Speed = 15;
        private const string Turn = "CyclopsDash";

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            object had;
            int k = host.StateStorage.TryGetValue(Turn, out had) ? (int)had : 0;
            host.StateStorage[Turn] = (k + 1) % Points.Length;
            var boss = host.GetNearestEntity(40, host.Manager.GameData.IdToObjectType["mc"]);
            double bx = boss != null ? boss.X : host.X, by = boss != null ? boss.Y : host.Y + 8;
            state = new[] { bx + Points[k][0], by + Points[k][1] };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var to = state as double[];
            if (to == null || host.Owner == null) return;
            if (FungalFire.Distance(host, to[0], to[1]) > Speed * time.thisTickTimes / 1000.0)
                FungalFire.Step(host, time, FungalFire.Bearing(host, to[0], to[1]), Speed);
            else
            {
                host.Move((float)to[0], (float)to[1]);
                host.UpdateCount++;
                state = null;
            }
        }
    }

    internal class CyclopsBarrage : Behavior
    {
        private sealed class S { public int T; public double Axis; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var boss = host.GetNearestEntity(40, host.Manager.GameData.IdToObjectType["mc"]);
            double bx = boss != null ? boss.X : host.X - 1, by = boss != null ? boss.Y : host.Y;
            state = new S { T = 0, Axis = Math.Atan2(host.Y - by, host.X - bx) * 180 / Math.PI };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            int before = s.T;
            s.T += time.thisTickTimes;
            if (before / 200 == s.T / 200 && before != 0) return;
            int beat = s.T / 200;
            int swing = beat % 10 < 5 ? beat % 10 : 10 - beat % 10;
            double off = 15 + 15 * swing;
            LibraryShots.Fire(host, 1, host.X, host.Y, s.Axis + off, time, 5, 9);
            LibraryShots.Fire(host, 2, host.X, host.Y, s.Axis - off, time, 5, 9);
            double toward = s.Axis + 180;
            if (beat % 4 == 2)
            {
                double half = 45 - 15 * ((beat / 4) % 3);
                for (int id = 3; id <= 7; id++)
                {
                    LibraryShots.Fire(host, id, host.X, host.Y, toward - half, time);
                    LibraryShots.Fire(host, id, host.X, host.Y, toward + half, time);
                }
            }
            if (beat % 4 == 1)
            {
                double line = toward + ((beat / 4) % 2 == 0 ? 45 : -45);
                double r = line * Math.PI / 180;
                for (int k = 0; k < 5; k++)
                {
                    double d = 2.4 + 3.6 * k;
                    LibraryShots.Fire(host, 8, host.X + d * Math.Cos(r), host.Y + d * Math.Sin(r), line, time, 4, 90);
                }
            }
        }
    }

    internal class CrystalBlink : Behavior
    {
        private readonly double maxTiles;

        public CrystalBlink(double maxTiles) { this.maxTiles = maxTiles; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Entity p = host.GetNearestEntity(20, true);
            if (p == null || host.Owner == null) return;
            double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.5) return;
            double step = Math.Min(maxTiles, d - 1);
            if (step <= 0) return;
            float nx = (float) (host.X + dx / d * step), ny = (float) (host.Y + dy / d * step);
            if (!host.Owner.IsPassable((int) nx, (int) ny)) return;
            host.Move(nx, ny);
            host.UpdateCount++;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class LizardDance : Behavior
    {
        private static readonly double[][] Points = { new[] { 0.0, -7 }, new[] { 9.0, -2 }, new[] { 5.0, 7 }, new[] { -5.0, 7 }, new[] { -9.0, -2 } };
        private const double Speed = 12;
        private const int Lead = 2400, OpenMs = 5000, MoveAt = 7600, Walls = 11;

        private sealed class S { public double Bx, By; public int Point = -1, T = -Lead, MovingMs; public bool Moving; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var boss = host.GetNearestEntity(40, host.Manager.GameData.IdToObjectType["mc"]);
            state = new S { Bx = boss != null ? boss.X : host.X, By = boss != null ? boss.Y : host.Y };
            FungalFire.Shield(host, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            int before = s.T;
            s.T += time.thisTickTimes;
            if (s.Moving)
            {
                double[] p = Points[s.Point];
                double tx = s.Bx + p[0], ty = s.By + p[1], d = FungalFire.Distance(host, tx, ty);
                double step = Speed * time.thisTickTimes / 1000.0;
                s.MovingMs += time.thisTickTimes;
                if (d > step && s.MovingMs < 3000)
                {
                    FungalFire.Step(host, time, FungalFire.Bearing(host, tx, ty), Speed);
                    return;
                }
                host.Move((float)tx, (float)ty);
                host.UpdateCount++;
                s.Moving = false;
                s.T = 0;
                FungalFire.Shield(host, false);
                before = -1;
            }
            Func<int, bool> at = ms => before < ms && s.T >= ms;
            if (s.Point < 0 ? at(0) : at(MoveAt))
            {
                s.Point = s.Point < 0 ? 0 : (s.Point + 2) % Points.Length;
                s.Moving = true;
                s.MovingMs = 0;
                return;
            }
            if (s.Point < 0 || s.T < 0) return;
            for (int k = 0; k < 3; k++)
                if (at(2000 * k)) LibraryShots.Fire(host, 1, host.X, host.Y, FungalFire.Bearing(host, s.Bx, s.By) - 30, time, 5, 15);
            for (int k = 0; k < Walls; k++)
                if (at(200 * k))
                    foreach (int side in new[] { -1, 1 })
                    {
                        double[] a = Points[s.Point], b = Points[(s.Point + side + Points.Length) % Points.Length];
                        double dx = b[0] - a[0], dy = b[1] - a[1], len = Math.Sqrt(dx * dx + dy * dy);
                        double wx = s.Bx + a[0] + dx / len * k, wy = s.By + a[1] + dy / len * k;
                        if (host.Owner.IsPassable((int)wx, (int)wy)) NestFire.Make(host.Owner, "Crystal Wall", wx, wy);
                    }
            if (at(OpenMs)) FungalFire.Shield(host, true);
        }
    }

    internal class CrystalWallBurst : Behavior
    {
        private sealed class S { public int T; public double A; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var boss = host.GetNearestEntity(40, host.Manager.GameData.IdToObjectType["mc"]);
            state = new S { A = boss != null ? FungalFire.Bearing(host, boss.X, boss.Y + 1) + 180 : 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            int before = s.T;
            s.T += time.thisTickTimes;
            Func<int, bool> at = ms => before < ms && s.T >= ms;
            for (int id = 4; id <= 6; id++)
                if (at(1400 + 200 * (id - 4)))
                {
                    LibraryShots.Fire(host, id, host.X, host.Y, s.A, time);
                    LibraryShots.Fire(host, id, host.X, host.Y, s.A + 135, time, 2, 90);
                }
            if (at(2000)) LibraryShots.Fire(host, 7, host.X, host.Y, s.A, time);
            if (at(2200)) LibraryShots.Fire(host, 8, host.X, host.Y, s.A, time);
        }
    }

    internal class CrystalScatter : Behavior
    {
        private readonly string child;
        private readonly int count;
        private readonly double minTiles, maxTiles;

        public CrystalScatter(string child, int count, double minTiles, double maxTiles)
        {
            this.child = child;
            this.count = count;
            this.minTiles = minTiles;
            this.maxTiles = maxTiles;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            for (int i = 0, tries = 0; i < count && tries < count * 10; tries++)
            {
                double a = Random.NextDouble() * 2 * Math.PI, d = minTiles + Random.NextDouble() * (maxTiles - minTiles);
                double x = host.X + Math.Cos(a) * d, y = host.Y + Math.Sin(a) * d;
                if (!host.Owner.IsPassable((int)x, (int)y)) continue;
                NestFire.Make(host.Owner, child, x, y);
                i++;
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class CrystalSpikeHit : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int before = (int)state, t = before + time.thisTickTimes;
            state = t;
            if (before < 600 && t >= 600) FungalFire.Aoe(host, host.X, host.Y, 2.0f, 350, 0xEFB5AA);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
