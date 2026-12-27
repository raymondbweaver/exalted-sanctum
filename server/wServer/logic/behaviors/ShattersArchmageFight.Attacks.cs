using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal partial class ShattersArchmageFight
    {
        private const int AttackMs = 20000;

        private sealed class Portal
        {
            public Entity E;
            public double Angle, Radius;
        }

        private static IEnumerable<int> Attack(Fight f, string name)
        {
            switch (name)
            {
                case "fm1": return FireMajority1(f);
                case "fm2": return FireMajority2(f);
                case "fn1": return FireNuke1(f);
                case "fn2": return FireNuke2(f);
                case "im1": return IceMajority1(f);
                case "im2": return IceMajority2(f);
                case "in1": return IceNuke1(f);
                default: return IceNuke2(f);
            }
        }

        private static void RingFrom(Fight f, Entity e, int id, int count, double first)
        {
            f.S.ShotFrom(e, id, e.X, e.Y, first + 180.0 - 180.0 / count, count, 360.0 / count);
        }

        private static double ToPlayer(Fight f, Entity from)
        {
            var p = f.S.World.Players.Values.Where(x => x.IsValid()).OrderBy(x => from.Dist(x)).FirstOrDefault();
            return p == null ? 90 : Math.Atan2(p.Y - from.Y, p.X - from.X) * 180 / Math.PI;
        }

        private static List<Portal> Portals(Fight f, string name, int count, double radius, double first = 0)
        {
            var made = new List<Portal>();
            for (int i = 0; i < count; i++)
            {
                double a = first + 360.0 / count * i;
                var e = LibraryShots.Spawn(f.S.Host, name, f.X + radius * Math.Cos(Rad(a)), f.Y + radius * Math.Sin(Rad(a)));
                f.Helpers.Add(e);
                made.Add(new Portal { E = e, Angle = a, Radius = radius });
            }
            return made;
        }

        private static IEnumerable<int> Turn(Fight f, List<Portal> portals, double degrees)
        {
            while (f.S.World != null)
            {
                foreach (var p in portals)
                {
                    p.Angle += degrees * f.S.Time.thisTickTimes / 1000;
                    Place(p.E, f.X + p.Radius * Math.Cos(Rad(p.Angle)), f.Y + p.Radius * Math.Sin(Rad(p.Angle)));
                }
                yield return 0;
            }
        }

        private static IEnumerable<int> Every(Fight f, int ms, Action<int> act, int delay = 0)
        {
            if (delay > 0) yield return delay;
            for (int n = 0; f.S.World != null; n++)
            {
                act(n);
                yield return ms;
            }
        }

        private static IEnumerable<int> For(int ms) { yield return ms; }

        private static void ThrowBomb(Fight f, double angle, double radius)
        {
            LibraryShots.Spawn(f.S.Host, Bomb, f.X + radius * Math.Cos(Rad(angle)), f.Y + radius * Math.Sin(Rad(angle)));
        }

        private static IEnumerable<int> IceSphere(Fight f)
        {
            double a = f.S.Random.Next(360), r = 3 + f.S.Random.NextDouble() * 6;
            var e = LibraryShots.Spawn(f.S.Host, Sphere, f.X + r * Math.Cos(Rad(a)), f.Y + r * Math.Sin(Rad(a)));
            f.Helpers.Add(e);
            for (int size = 10; size <= 100; size += 10)
            {
                e.Size = size;
                e.UpdateCount++;
                yield return 200;
            }
            if (e.Owner == null) yield break;
            f.S.ShotFrom(e, 0, e.X, e.Y, ToPlayer(f, e), 7, 10);
            e.Owner.LeaveWorld(e);
            f.Helpers.Remove(e);
        }

        private static void WallRow(Fight f)
        {
            int side = f.S.Random.Next(4);
            double inward = side * 90, off = f.S.Random.Next(-7, 8);
            for (int i = -1; i <= 1; i++)
            {
                double back = -Edge, across = off + i * 1.5;
                f.S.ShotFrom(f.S.Host, 23, f.X + back * Math.Cos(Rad(inward)) - across * Math.Sin(Rad(inward)),
                    f.Y + back * Math.Sin(Rad(inward)) + across * Math.Cos(Rad(inward)), inward);
            }
        }

        private static void EdgeFire(Fight f)
        {
            var portals = Portals(f, FirePortal, 8, Edge);
            Part(f, Turn(f, portals, -25));
            Part(f, Every(f, 1000, n => { foreach (var p in portals) RingFrom(f, p.E, 3, 6, n * 30); }));
        }

        private static IEnumerable<int> FireMajority1(Fight f)
        {
            var portals = Portals(f, FirePortal, 5, Edge);
            Part(f, Turn(f, portals, 20));
            Part(f, Every(f, 200, n => { foreach (var p in portals) f.S.ShotFrom(p.E, 1, p.E.X, p.E.Y, p.Angle + 200); }));
            Part(f, Every(f, 3000, n => f.S.Ring(28, 6), 1000));
            Part(f, Every(f, 3000, n => f.S.Ring(28, 6, 30), 1400));
            Part(f, Every(f, 1500, n => { for (int i = 0; i < 8; i++) ThrowBomb(f, i * 45, 3 + n % 3 * 3); }, 500));
            return For(AttackMs);
        }

        private static IEnumerable<int> FireMajority2(Fight f)
        {
            var portals = Portals(f, FirePortal, 3, 5.5);
            Part(f, Turn(f, portals, 40));
            Part(f, Every(f, 2400, n => { foreach (var p in portals) RingFrom(f, p.E, 0, 10, n * 18); }, 800));
            Part(f, Every(f, 1200, n => { foreach (var p in portals) RingFrom(f, p.E, 1, 6, n * 25); }));
            Part(f, Every(f, 500, n => ThrowBomb(f, f.S.Random.Next(360), 2 + f.S.Random.NextDouble() * 7.5)));
            Part(f, Every(f, 400, n => f.S.Shot(1, n * 25, 3, 12)));
            return For(AttackMs);
        }

        private static IEnumerable<int> FireNuke1(Fight f)
        {
            var balls = new[] { 29, 30, 31, 32, 34 };
            EdgeFire(f);
            Part(f, Every(f, 200, n => { for (int i = 0; i < 4; i++) f.S.Shot(balls[f.S.Random.Next(balls.Length)], f.S.Random.Next(360)); }));
            Part(f, Every(f, 2000, n => f.S.Shot(33, ToPlayer(f, f.S.Host), 3, 25), 1000));
            Part(f, Every(f, 1200, n => WallRow(f)));
            return For(AttackMs);
        }

        private static IEnumerable<int> FireNuke2(Fight f)
        {
            double axis = (f.Vertical = !f.Vertical) ? 90 : 0;
            EdgeFire(f);
            Part(f, Every(f, 200, n => { f.S.Shot(3, axis); f.S.Shot(3, axis + 180); }));
            Part(f, Every(f, 1500, n => WallRow(f)));
            yield return 3000;
            for (int n = 0; n < 14; n++)
            {
                double way = axis + (n % 2) * 180;
                for (int i = -10; i <= 10; i++)
                {
                    if ((i + 12) / 2 % 2 != n % 2) continue;
                    f.S.ShotFrom(f.S.Host, 24, f.X + (axis == 0 ? -Edge * Math.Cos(Rad(way)) : i), f.Y + (axis == 0 ? i : -Edge * Math.Sin(Rad(way))), way);
                }
                yield return 1000;
            }
            for (int r = 1; r <= 3; r++)
            {
                for (int i = 0; i < 4 + 4 * r; i++) ThrowBomb(f, i * 360.0 / (4 + 4 * r), r * 3);
                yield return 500;
            }
            yield return 2000;
        }

        private static IEnumerable<int> FlyOut(Fight f, List<Portal> portals)
        {
            while (portals[0].Radius < Edge)
            {
                foreach (var p in portals) p.Radius += 3.0 * f.S.Time.thisTickTimes / 1000;
                yield return 0;
            }
            foreach (var p in portals) { p.E.Owner?.LeaveWorld(p.E); f.Helpers.Remove(p.E); }
        }

        private static IEnumerable<int> IceMajority1(Fight f)
        {
            Part(f, Every(f, 2000, n =>
            {
                var portals = Portals(f, IcePortal, n % 2 == 0 ? 2 : 4, 1, f.S.Random.Next(8) * 45);
                double first = n % 2 * 45;
                Part(f, Turn(f, portals, 0));
                Part(f, FlyOut(f, portals));
                Part(f, Every(f, 800, k => { foreach (var p in portals) if (p.E.Owner != null) RingFrom(f, p.E, 1, 4, first); }, 400));
            }));
            for (int i = 0; i < 3; i++)
            {
                int wave = i;
                Part(f, Every(f, 4000, n => f.S.Ring(19 + (n * 3 + wave) % 4, 10, wave * 12), 1500 + wave * 400));
            }
            return For(AttackMs);
        }

        private static IEnumerable<int> IceMajority2(Fight f)
        {
            var all = new List<Portal>();
            for (int k = 0; k < 4; k++)
            {
                var ring = Portals(f, IcePortal, 4, 2.5 + 2.5 * k);
                all.AddRange(ring);
                Part(f, Turn(f, ring, k % 2 == 0 ? 20 : -20));
            }
            Part(f, Every(f, 2400, n =>
            {
                foreach (var p in all) RingFrom(f, p.E, n % 2 == 0 ? 6 : 7, p.Radius > 9 ? 4 : 2, p.Angle);
            }, 1200));
            Part(f, Every(f, 700, n => f.S.Shot(f.S.Random.Next(2) == 0 ? 16 : 17, f.S.Random.Next(360))));
            return For(AttackMs);
        }

        private static IEnumerable<int> IceNuke1(Fight f)
        {
            var s = f.S;
            Part(f, Every(f, 5800, n =>
            {
                for (int i = 0; i < 45; i++) s.ShotFrom(s.Host, 0, f.X + 9 * Math.Cos(Rad(i * 8)), f.Y + 9 * Math.Sin(Rad(i * 8)), i * 8);
            }));
            Part(f, Every(f, 600, n =>
            {
                for (int i = 0; i < 3; i++) s.ShotFrom(s.Host, 18, f.X + 3 * Math.Cos(Rad(n * 6 + i * 120)), f.Y + 3 * Math.Sin(Rad(n * 6 + i * 120)), 0);
            }));
            var portals = Portals(f, IcePortal, 6, Edge);
            Part(f, Turn(f, portals, -20));
            Part(f, Every(f, 1500, n => { foreach (var p in portals) RingFrom(f, p.E, 0, 8, n * 22.5); }));
            Part(f, Every(f, 2500, n => { foreach (var p in portals) s.ShotFrom(p.E, 2, p.E.X, p.E.Y, p.Angle + 180); }, 1000));
            var ways = new[] { 3, 6, 8 };
            var beams = new[] { new[] { 2, 10, 4, 5, 6 }, new[] { 11, 12, 13, 14, 15 } };
            Part(f, Every(f, 900, n =>
            {
                int way = ways[s.Random.Next(3)];
                double first = s.Random.Next(360);
                foreach (var id in beams[n % 2]) s.Ring(id, way, first);
            }, 1500));
            return For(AttackMs);
        }

        private static IEnumerable<int> IceNuke2(Fight f)
        {
            var portals = Portals(f, IcePortal, 6, Edge);
            Part(f, Every(f, 1500, n =>
            {
                foreach (var p in portals)
                    for (int id = 3; id <= 5; id++) f.S.ShotFrom(p.E, id, p.E.X, p.E.Y, ToPlayer(f, p.E), 2, 14);
            }, 1000));
            Part(f, Every(f, 2500, n => Part(f, IceSphere(f)), 1500));
            for (int n = 0; n < 4; n++)
            {
                foreach (var p in portals) p.Radius = n % 2 == 0 ? Edge : 4;
                var turn = Part(f, Turn(f, portals, n % 2 == 0 ? -30 : 45));
                yield return AttackMs / 4;
                f.S.Stop(turn);
            }
        }

        private static void FireFinale(Fight f)
        {
            EdgeFire(f);
            Part(f, Every(f, 9000, n =>
            {
                for (int i = 0; i < 12; i++)
                {
                    int id = n % 2 == 0 ? 35 + i : (i % 2 == 0 ? 55 : 67) + i;
                    f.S.Shot(id, 90);
                    f.S.Shot(id, 270);
                }
                if (n % 2 == 0) { f.S.Shot(47, 90); f.S.Shot(47, 270); }
            }));
            Part(f, Every(f, 2500, n => ThrowBomb(f, f.S.Random.Next(360), 3 + f.S.Random.NextDouble() * 6)));
            Part(f, Every(f, 3000, n => f.S.Ring(54, 10), 1500));
        }

        private static void IceFinale(Fight f)
        {
            var portals = Portals(f, IcePortal, 8, Edge);
            Part(f, Turn(f, portals, -25));
            Part(f, Every(f, 300, n =>
            {
                foreach (var p in portals.Where((p, i) => i % 2 == n % 2))
                    f.S.ShotFrom(f.S.Host, 48 + f.S.Random.Next(4), p.E.X, p.E.Y, p.Angle + 180 + f.S.Random.Next(-50, 51));
            }));
            Part(f, Every(f, 1000, n => { foreach (var p in portals) f.S.ShotFrom(f.S.Host, 80, p.E.X, p.E.Y, p.Angle, 3, 20); }));
            Part(f, Every(f, 2500, n => Part(f, IceSphere(f)), 1500));
        }

        private static void Aim(Fight f, Bird b, int id, double angle, int count, double gap)
        {
            if (b.E?.Owner != null) f.S.ShotFrom(b.E, id, b.E.X, b.E.Y, angle, count, gap);
        }

        private static IEnumerable<int> Guard(Fight f, Bird b, int element, double first, int birds)
        {
            b.Angle = first;
            b.Fires = true;
            Part(f, Every(f, 400 * birds, n =>
            {
                double to = b.Angle + 180;
                if (element == 0)
                {
                    if (n % 3 == 0) Aim(f, b, 0, to, 7, 8);
                    if (n % 3 == 1) { Aim(f, b, 2, to, 1, 0); Aim(f, b, 2, to + 180, 1, 0); }
                }
                else
                {
                    Aim(f, b, 3, to, 4, 90);
                    if (n % 3 == 0) Aim(f, b, 1, to, 5, 12);
                }
            }));
            while (f.S.World != null) { if (b.E != null) Circle(f, b, 6, 60); yield return 0; }
        }

        private static IEnumerable<int> Harass(Fight f, Bird b, int element)
        {
            return Every(f, 1500, n => Aim(f, b, element == 0 ? 0 : 1, b.Angle + 180, 5, 14));
        }

        private static IEnumerable<int> Attend(Fight f, Bird b, int element)
        {
            b.Fires = true;
            Part(f, Every(f, 1500, n =>
            {
                if (b.Vulnerable || b.E?.Owner == null) return;
                if (element == 0) { RingFrom(f, b.E, 3, 16, n * 11); RingFrom(f, b.E, 7, 16, n * 11); }
                else for (int id = 9; id <= 12; id++) RingFrom(f, b.E, id, 8, n * 20);
            }));
            while (f.S.World != null) { if (b.E != null) Circle(f, b, 2.5, 60); yield return 0; }
        }

        private static IEnumerable<int> Chase(Fight f, Bird b, int element, bool second)
        {
            var s = f.S;
            b.Fires = true;
            if (element == 0)
            {
                Part(f, Every(f, 1500, n => { if (b.E?.Owner != null) RingFrom(f, b.E, 4 + n % 3, 14, n * 9); }));
                Part(f, Every(f, 3000, n => { if (b.E?.Owner != null) { RingFrom(f, b.E, 3, 10, n * 18); RingFrom(f, b.E, 1, 10, n * 18); } }, 700));
                if (second) Part(f, Every(f, 250, n => ThrowBomb(f, n * 35, 1.5 + n % 24 * 0.35)));
                for (int t = 0; s.World != null; t += s.Time.thisTickTimes)
                {
                    if (b.E != null) Circle(f, b, 5.5 + 3 * Math.Cos(t / 2500.0), 40);
                    yield return 0;
                }
                yield break;
            }
            Part(f, Every(f, 900, n =>
            {
                if (b.E?.Owner == null) return;
                double to = ToPlayer(f, b.E);
                if (second) { for (int id = 9; id <= 12; id++) Aim(f, b, id, to, 3, 25); return; }
                Aim(f, b, 4 + n % 3, to, 1, 0);
                Aim(f, b, 3, to, 5, 12);
                if (n % 2 == 0) { Aim(f, b, 0, to + 90, 1, 0); Aim(f, b, 0, to - 90, 1, 0); }
                if (n % 4 == 3) RingFrom(f, b.E, 2, 12, 0);
            }));
            for (int t = 0; s.World != null; t += s.Time.thisTickTimes)
            {
                if (second && t % 8000 >= 6000)
                {
                    for (int i = 0; i < 12; i++) { if (b.E?.Owner != null) RingFrom(f, b.E, 0, 3, i * 15); yield return 150; }
                    t += 2000;
                    continue;
                }
                var p = b.E == null ? null : s.World.Players.Values.Where(x => x.IsValid()).OrderBy(x => b.E.Dist(x)).FirstOrDefault();
                if (p != null && b.E.Dist(p) > 1.5 && Math.Abs(p.X - f.X) < 14 && Math.Abs(p.Y - f.Y) < 14)
                    ShaitanFight.MoveTo(b.E, p.X, p.Y, 3, s.Time.thisTickTimes);
                yield return 0;
            }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
