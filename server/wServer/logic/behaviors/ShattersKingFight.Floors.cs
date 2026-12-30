using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal partial class ShattersKingFight
    {
        private static readonly Dictionary<string, string> FloorLines = new Dictionary<string, string>
        {
            { "1a", "You will NOT stand in the way of my kingdom’s destiny." },
            { "1b", "Do not mistake your success so far as progress…" },
            { "1c", "Do not think, even for a moment, that you will best me." },
            { "1d", "Your body shall be thrown to the sea, where you may join your worthless caste in its depths." },
            { "1e", "You are unfit to stand before a king." },
            { "1f", "I expected more, for how far you came for a fleeting moment in my presence. How pathetic." },
            { "1g", "You are unworthy of the honor to die at my own hand." },
            { "1h", "You will die here, before you can so much as tatter my robes." }
        };

        private static readonly string[] Stances = { "neutral", "offense", "defense", "reflect" };
        private static readonly string[] DecoyLines =
        {
            "I have seen more convincing trickery from my own jesters.", "You think it wise to use such cheap tricks?",
            "Insolent fool! I see through your crude deception.", "A decoy? Oh, I am afraid you will find I’m much more capable than that."
        };

        private static IEnumerable<int> Floor(Fight f, string name)
        {
            var s = f.S;
            f.Shield = true;
            f.Last = name;
            f.S.Now(AttackKey, name);
            if (f.Taunted.Add(name)) s.Say(FloorLines[name]);
            Pose(f, "SetAnimCrystalSummon");
            yield return 2000;
            Lay(f, name);
            Part(f, Cycle(f, name));
            foreach (var ms in Hold(f, name == "1b" || name == "1g" ? AttackMs + 4000 : AttackMs, false)) yield return ms;
            Pose(f, null);
            yield return 3000;
        }

        private static Entity Crystal(Fight f, string name, double dx, double dy)
        {
            var e = Help(f, "Shatters " + name, dx, dy);
            e.SetPresentationStyle("SetAnimSpin", f.S.Time);
            return e;
        }

        private static List<Entity> Circle(Fight f, string name, int count, double radius, double first = 0)
        {
            return Enumerable.Range(0, count).Select(i => first + i * 360.0 / count)
                .Select(a => Crystal(f, name, radius * Shots.Cos(a), radius * Shots.Sin(a))).ToList();
        }

        private static IEnumerable<int> Turn(Fight f, List<Entity> all, double radius, double degrees, double first = 0)
        {
            for (double t = 0; f.S.World != null; t += f.S.Time.thisTickTimes / 1000.0)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    double a = first + i * 360.0 / all.Count + degrees * t;
                    Place(all[i], f.X + radius * Shots.Cos(a), f.Y + radius * Shots.Sin(a));
                }
                yield return 0;
            }
        }

        private static IEnumerable<int> InAndOut(Fight f, List<Entity> all)
        {
            for (double t = 0; f.S.World != null; t += f.S.Time.thisTickTimes / 1000.0)
            {
                double radius = 8.5 + 5.5 * Shots.Cos(t * 45);
                for (int i = 0; i < all.Count; i++) Place(all[i], f.X + radius * Shots.Cos(i * 360.0 / all.Count), f.Y + radius * Shots.Sin(i * 360.0 / all.Count));
                yield return 0;
            }
        }

        private static void Lay(Fight f, string name)
        {
            switch (name)
            {
                case "1a": SmallGrids(f); break;
                case "1b": SmallCarousels(f); break;
                case "1c": FiveTentacles(f); break;
                case "1d": BigGrids(f); break;
                case "1e": SingleTentacle(f); break;
                case "1f": WalledGardens(f); break;
                case "1g": BigCarousels(f); break;
                default: SickenGardens(f); break;
            }
        }

        private static void SmallGrids(Fight f)
        {
            var yellow = new List<Entity>();
            var blue = new List<Entity>();
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                    if (Math.Abs(i) + Math.Abs(j) == 4) blue.Add(Crystal(f, "Blue Crystal 3", i * 7, j * 7));
                    else yellow.Add(Crystal(f, "Yellow Crystal 2", i * 7, j * 7));
            Part(f, Every(f, 1200, n => { foreach (var e in yellow) RingFrom(f, e, 0, 4, 0); }));
            Part(f, Every(f, 1500, n =>
            {
                foreach (var e in blue)
                    for (int i = 0; i < 6; i++) f.S.ShotFrom(e, i % 3, e.X, e.Y, Inward(f, e) + f.S.Random.Next(-40, 41));
            }, 500));
        }

        private static void SmallCarousels(Fight f)
        {
            var green = Crystal(f, "Alt Crystal Roulette 1", 0, 0);
            Part(f, Once(0, () => { for (int id = 17; id <= 32; id++) RingFrom(f, green, id, 4, 0); }));
            Part(f, Once(3900, () => { for (int id = 0; id <= 16; id++) if (id != 15) RingFrom(f, green, id, 4, 0); }));
            Pulse(f, "Alt Crystal Roulette 1");
            var yellow = Circle(f, "Yellow Crystal", 8, Reach);
            Part(f, InAndOut(f, yellow));
            Part(f, Every(f, 2400, n =>
            {
                foreach (var e in yellow)
                {
                    f.S.ShotFrom(e, 0, e.X, e.Y, Inward(f, e), 3, 25);
                    f.S.ShotFrom(e, 2, e.X, e.Y, Inward(f, e));
                }
            }, 1000));
        }

        private static void Pulse(Fight f, string name)
        {
            var green = Crystal(f, name, 0, 0);
            Part(f, Every(f, 3000, n => RingFrom(f, green, 15, 10, n * 18), 4000));
        }

        private static void FiveTentacles(Fight f)
        {
            var red = Circle(f, "Red Crystal", 4, Reach * 1.35, 45);
            red.Add(Crystal(f, "Red Crystal", 0, 0));
            foreach (var e in red) Part(f, Spiral(f, e, 0));
            var yellow = Circle(f, "Yellow Crystal", 4, 7);
            Part(f, StopAndFire(f, yellow));
            var blue = Circle(f, "Blue Crystal", 4, Reach);
            Part(f, Every(f, 2200, n => { foreach (var e in blue) f.S.ShotFrom(e, 0, e.X, e.Y, ToPlayer(f, e), 3, 8); }, 700));
        }

        private static IEnumerable<int> Spiral(Fight f, Entity e, int id)
        {
            for (int n = 0; e.Owner != null; n++)
            {
                RingFrom(f, e, id, 6, n * 7);
                yield return n % 8 == 7 ? 1600 : 300;
            }
        }

        private static IEnumerable<int> StopAndFire(Fight f, List<Entity> all)
        {
            double a = 0;
            while (f.S.World != null)
            {
                for (int t = 0; t < 1500; t += f.S.Time.thisTickTimes)
                {
                    a += 30 * f.S.Time.thisTickTimes / 1000.0;
                    for (int i = 0; i < all.Count; i++) Place(all[i], f.X + 7 * Shots.Cos(a + i * 90), f.Y + 7 * Shots.Sin(a + i * 90));
                    yield return 0;
                }
                for (int i = 0; i < 4; i++)
                {
                    foreach (var e in all) RingFrom(f, e, i % 2, 4, 0);
                    yield return 250;
                }
            }
        }

        private static void BigGrids(Fight f)
        {
            var yellow = new List<Entity>();
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) yellow.Add(Crystal(f, "Alt Crystal Maze 1", i * 10, j * 10));
            Part(f, Every(f, 1000, n => { foreach (var e in yellow) RingFrom(f, e, 0, 4, 0); }));
            Part(f, Every(f, 900, n => { var e = yellow[n % 9]; f.S.ShotFrom(e, 1, e.X, e.Y, ToPlayer(f, e)); }, 500));
        }

        private static void SingleTentacle(Fight f)
        {
            var red = Crystal(f, "Alt Crystal Tentacle 1", 0, 0);
            Part(f, Every(f, 400, n => RingFrom(f, red, n / 6 % 2, 6, n * 4)));
            Part(f, Every(f, 2600, n => RingFrom(f, red, 2 + n % 2, 6, 30 + n * 11), 1200));
        }

        private static void WalledGardens(Fight f)
        {
            var red = Circle(f, "Alt Crystal Minefield 2", 8, Reach);
            Part(f, Turn(f, red, Reach, -20));
            Part(f, Every(f, 350, n => { foreach (var e in red) f.S.ShotFrom(e, 0, e.X, e.Y, Inward(f, e)); }));
            Part(f, Every(f, 3000, n => { foreach (var e in red) f.S.ShotFrom(e, 1, e.X, e.Y, Inward(f, e)); }, 1500));
            Part(f, Gardens(f, "Alt Crystal Minefield 1", n => f.S.Random.Next(3) == 0
                ? new[] { new[] { 0.0, 0.0 } }
                : Around(f.S.Random.Next(2, 5), 6, f.S.Random.Next(360))));
        }

        private static void SickenGardens(Fight f)
        {
            var red = Circle(f, "Red Crystal 3", 4, Reach);
            Part(f, Every(f, 2400, n => { foreach (var e in red) RingFrom(f, e, 0, 8, n * 20); }));
            var blue = Circle(f, "Blue Crystal 2", 4, Reach * 1.35, 45);
            Part(f, Every(f, 2000, n =>
            {
                foreach (var e in blue) for (int id = 0; id < 3; id++) f.S.ShotFrom(e, id, e.X, e.Y, ToPlayer(f, e));
            }, 800));
            Part(f, Gardens(f, "Green Crystal", n => Around(4, 7.5, n % 2 * 45)));
        }

        private static double[][] Around(int count, double radius, double first)
        {
            return Enumerable.Range(0, count).Select(i => new[] { radius * Shots.Cos(first + i * 360.0 / count), radius * Shots.Sin(first + i * 360.0 / count) }).ToArray();
        }

        private static IEnumerable<int> Gardens(Fight f, string name, Func<int, double[][]> where)
        {
            for (int n = 0; f.S.World != null; n++)
            {
                var green = where(n).Select(at => Crystal(f, name, at[0], at[1])).ToList();
                foreach (var id in new[] { 1, 1, 0 })
                {
                    foreach (var e in green)
                        for (int i = -3; i <= 3; i++)
                            for (int j = Math.Abs(i) - 3; j <= 3 - Math.Abs(i); j++) f.S.ShotFrom(e, id, e.X + i, e.Y + j, 0);
                    yield return id == 1 ? 1000 : 2600;
                }
                foreach (var e in green) { e.Owner?.LeaveWorld(e); f.Helpers.Remove(e); }
                yield return 1500;
            }
        }

        private static void BigCarousels(Fight f)
        {
            var green = Crystal(f, "Green Crystal 3", 0, 0);
            Action<int> blocks = first =>
            {
                for (int i = 0; i < 15; i++)
                {
                    int ring = i / 5, count = ring + 2;
                    for (int b = 0; b < count; b++) f.S.ShotFrom(green, first + i, green.X, green.Y, b * 360.0 / count, 4, ring == 0 ? 15 : ring == 1 ? 9 : 6);
                }
            };
            Part(f, Once(0, () => blocks(16)));
            Part(f, Once(3900, () => blocks(0)));
            Pulse(f, "Green Crystal 3");
            var yellow = Circle(f, "Alt Crystal Roulette 2", 8, Reach);
            Part(f, InAndOut(f, yellow));
            Part(f, Every(f, 3000, n => { foreach (var e in yellow) RingFrom(f, e, 1 + n % 2, 4, Inward(f, e)); }, 1000));
            var red = Circle(f, "Alt Crystal Roulette 3", 6, Reach - 2);
            Part(f, Turn(f, red, Reach - 2, 30));
            Part(f, Every(f, 500, n => { foreach (var e in red) f.S.ShotFrom(e, 0, e.X, e.Y, Inward(f, e) + 180); }));
        }

        private static IEnumerable<int> Once(int delay, Action act)
        {
            if (delay > 0) yield return delay;
            act();
        }

        private static IEnumerable<int> Cycle(Fight f, string floor)
        {
            while (f.S.World != null)
            {
                var order = f.Stance != null ? new List<string> { f.Stance } : Stances.OrderBy(x => f.S.Random.Next()).ToList();
                foreach (var stance in order)
                {
                    EndStance(f);
                    f.S.Now(AttackKey, floor + " " + stance);
                    Pose(f, stance == "offense" ? "SetAlt3" : stance == "defense" ? "SetAnimDefendStance" : stance == "reflect" ? "SetAnimReflectStance" : null);
                    f.StanceParts.Add(f.S.Run(stance == "offense" ? Chase(f, 2.5) : stance == "neutral" ? Paths(f) : stance == "reflect" ? Drift(f) : Still()));
                    Attack(f, floor + stance[0]);
                    yield return f.S.Random.Next(4000, 8001);
                }
            }
        }

        private static IEnumerable<int> Still() { yield break; }

        private static IEnumerable<int> Paths(Fight f)
        {
            int shape = f.S.Random.Next(3), from = f.S.Random.Next(4);
            for (int n = 0; f.S.World != null; n++)
            {
                double a = shape == 0 ? (from + n * 2) * 90 : (from + n) * 90 + (shape == 1 ? 45 : 0), r = shape == 1 ? 11 : 9;
                foreach (var ms in f.S.MoveTo(f.X + r * Shots.Cos(a), f.Y + r * Shots.Sin(a), Speed)) yield return ms;
            }
        }

        private static IEnumerable<int> Drift(Fight f)
        {
            foreach (var ms in f.S.MoveTo(f.X, f.Y, 1)) yield return ms;
        }

        private static IEnumerable<int> Chase(Fight f, double speed)
        {
            for (int quiet = 0; f.S.World != null; quiet -= f.S.Time.thisTickTimes)
            {
                var p = Closest(f, f.S.Host);
                if (p != null && f.S.Host.Dist(p) > 1.5 && Math.Abs(p.X - f.X) < Reach + 2 && Math.Abs(p.Y - f.Y) < Reach + 2)
                    Step(f, f.S.Host, p.X, p.Y, speed);
                if (f.S.ClearDecoys(5) > 0 && quiet <= 0)
                {
                    f.S.Say(DecoyLines[f.S.Random.Next(DecoyLines.Length)]);
                    quiet = 5000;
                }
                yield return 0;
            }
        }

        private static void Again(Fight f, int ms, Action<int> act, int delay = 0) { f.StanceParts.Add(f.S.Run(Every(f, ms, act, delay))); }

        private static void Answer(Fight f, int limit, Action act) { f.StanceParts.Add(f.S.Run(Answers(f, limit, act))); }

        private static IEnumerable<int> Answers(Fight f, int limit, Action act)
        {
            int last = f.S.Host.HP;
            while (f.S.World != null)
            {
                bool hit = f.S.Host.HP < last;
                last = f.S.Host.HP;
                if (hit) act();
                yield return hit ? limit : 0;
            }
        }

        private static double Aim(Fight f) { return ToPlayer(f, f.S.Host); }

        private static void Bursting(Fight f, int id, double angle, double flight, string split, int pieces)
        {
            double x = f.S.Host.X + flight * Shots.Cos(angle), y = f.S.Host.Y + flight * Shots.Sin(angle);
            f.S.Shot(id, angle);
            var e = Help(f, split, x - f.X, y - f.Y);
            Part(f, Once(1000, () =>
            {
                RingFrom(f, e, 0, pieces, angle);
                Part(f, Once(3000, () => { e.Owner?.LeaveWorld(e); f.Helpers.Remove(e); }));
            }));
        }

        private static void Attack(Fight f, string which)
        {
            var s = f.S;
            switch (which)
            {
                case "1an": Again(f, 2200, n => { for (int id = 0; id < 16; id++) s.Ring(id, 4, n * 30); }); break;
                case "1ao": Again(f, 1100, n => { for (int id = 16; id <= 18; id++) s.Ring(id, 12, n * 15 + id * 10); }); break;
                case "1ad": Again(f, 400, n => s.Ring(26 + n % 2, 8, 20 * Shots.Sin(n * 30))); break;
                case "1ar": Answer(f, 500, () => s.Shot(33, Aim(f), 5, 12)); break;
                case "1bn": Again(f, 1500, n => s.Ring(68, 14, n * 13)); break;
                case "1bo": Again(f, 1300, n => { s.Ring(23, 10, n * 18); s.Ring(24, 10, n * 18); }); break;
                case "1bd": Again(f, 1500, n => { for (int id = 100; id <= 110; id++) s.Ring(id, 2, n * 25); }); break;
                case "1br": Answer(f, 700, () => { for (int id = 57; id <= 59; id++) s.Shot(id, Aim(f), 3, 20); }); break;
                case "1cn": Again(f, 1400, n => s.Ring(29, 14, n * 13)); break;
                case "1co": Again(f, 900, n => s.Shot(74, Aim(f))); Again(f, 1800, n => s.Ring(75, 10, n * 18), 400); break;
                case "1cd": Again(f, 400, n => s.Shot(73, Aim(f))); Again(f, 1800, n => s.Ring(157, 14, n * 13), 400); break;
                case "1cr": Answer(f, 700, () => s.Shot(159, Aim(f), 3, 15)); break;
                case "1dn": Again(f, 1400, n => s.Ring(69, 6, n * 25)); Again(f, 2400, n => s.Ring(70, 12, n * 15), 700); break;
                case "1do":
                    Again(f, 1800, n => s.Ring(162, 14, n * 13));
                    Again(f, 3500, n => Scissor(f, 39, 54), 800);
                    break;
                case "1dd": Again(f, 450, n => { s.Shot(28, n * 11, 3, 10); s.Shot(28, n * 11 + 180, 3, 10); }); Again(f, 2400, n => s.Ring(71, 12, n * 15), 700); break;
                case "1dr": Answer(f, 900, () => s.Ring(161, 10, s.Random.Next(36))); break;
                case "1en": Again(f, 2400, n => s.Ring(35, 5, n * 36)); Again(f, 1500, n => s.Shot(60, Aim(f), 7, 5), 600); break;
                case "1eo": Again(f, 1600, n => { s.Ring(166, 8, n * 22); s.Ring(167, 8, n * 22); }); Again(f, 1900, n => s.Shot(160, Aim(f), 3, 18), 800); break;
                case "1ed": Again(f, 300, n => s.Ring(26, 3, n * 13)); Again(f, 1500, n => s.Shot(30, -n * 25, 3, 20), 600); break;
                case "1er": Answer(f, 1800, () => s.Ring(32, 16, s.Random.Next(22))); break;
                case "1fn": Again(f, 1600, n => { s.Ring(55, 8, n * 22); s.Ring(56, 8, n * 22); }); break;
                case "1fo": Again(f, 450, n => s.Shot(17, Aim(f), 5, 10)); break;
                case "1fd": Again(f, 2000, n => { for (int i = 0; i < 6; i++) Bursting(f, 36, n * 30 + i * 60, 4, "Shatters King Bullet Split Alt", 6); }); break;
                case "1fr": Answer(f, 900, () => s.Ring(163, 12, s.Random.Next(30))); break;
                case "1gn": Again(f, 1500, n => s.Ring(61, 4, n * 30)); break;
                case "1go": Again(f, 1000, n => s.Shot(74, Aim(f))); Again(f, 1800, n => s.Ring(75, 10, n * 18), 500); break;
                case "1gd": Again(f, 1500, n => { s.Ring(164, 8, n * 22); s.Ring(165, 8, n * 22); }); break;
                case "1gr": Answer(f, 900, () => s.Ring(34, 12, s.Random.Next(30))); break;
                case "1hn": Again(f, 1700, n => s.Ring(35, 4, n * 45)); break;
                case "1ho": Again(f, 1100, n => { for (int id = 16; id <= 18; id++) s.Shot(id, Aim(f), 6, 9); }); break;
                case "1hd": Again(f, 2000, n => { for (int i = 0; i < 4; i++) Bursting(f, 114, n * 45 + i * 90, 6.5, "Shatters King Bullet Split", 5); }); break;
                default: Answer(f, 700, () => { for (int id = 32; id <= 34; id++) s.Ring(id, 4, Aim(f)); }); break;
            }
        }

        private static void Scissor(Fight f, int first, int last)
        {
            double at = Aim(f);
            for (int id = first; id <= last; id++) f.S.Shot(id, at + ((id - first) % 2 == 0 ? -45 : 45));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
