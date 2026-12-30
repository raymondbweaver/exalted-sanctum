using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal partial class ShattersKingFight
    {
        private const string Lane = "Shatters Guitar Hero Zones";
        private const double Corner = 11;

        private static readonly Dictionary<string, string> AccursedLines = new Dictionary<string, string>
        {
            { "3a", "KNEEL before me!" }, { "3b", "You are ALL BENEATH ME!" }, { "3c", "KNOW YOUR PLACE, defiant subjects!" },
            { "3d", "I have failed NOTHING!" }, { "3e", "I am a king! YOUR king! And you WILL fear me!" },
            { "3f", "Be dragged to the abyss like the writhing vermin you are!" }
        };

        private static void Curse(Fight f)
        {
            f.Accursed = true;
            Pose(f, "SetAlt4");
            for (int i = 0; i < 4; i++)
            {
                f.Shades[i] = Bring.By(f.S.Host, "Shatters The Forgotten King Clone " + (i + 1), f.X + Corner * (i % 3 == 0 ? -1 : 1),
                    f.Y + Corner * (i < 2 ? -1 : 1));
                f.Shades[i].Size = 150;
                f.Shades[i].SetPresentationStyle("SetAnimDMActive", f.S.Time);
            }
        }

        private static double CornerX(Fight f, int i) { return f.X + Corner * (i % 3 == 0 ? -1 : 1); }
        private static double CornerY(Fight f, int i) { return f.Y + Corner * (i < 2 ? -1 : 1); }

        private static IEnumerable<int> One(Fight f, string name)
        {
            var s = f.S;
            f.Shield = true;
            f.Last = name;
            f.S.Now(AttackKey, name);
            foreach (var ms in Warp(f)) yield return ms;
            if (f.Taunted.Add(name)) s.Say(AccursedLines[name]);
            Pose(f, name == "3b" || name == "3c" ? "SetAnimCorruptDefendStance" : name == "3d" ? "SetAnimCorruptReflectActive" : "SetAlt5");
            yield return 1000;
            switch (name)
            {
                case "3a": Kneels(f); break;
                case "3b": Corridors(f); break;
                case "3c": Tentacles(f); break;
                case "3d": Reflectors(f); break;
                case "3e": Fears(f); break;
                default: Abyss(f); break;
            }
            foreach (var ms in Hold(f, AttackMs, name == "3c" || name == "3f")) yield return ms;
            Pose(f, "SetAlt4");
            yield return 2500;
        }

        private static IEnumerable<int> Warp(Fight f)
        {
            Pose(f, "corruptTeleStart");
            yield return 1600;
            Place(f.S.Host, f.X, f.Y);
            Pose(f, "corruptTeleEnd");
            yield return 800;
        }

        private static void ForShades(Fight f, Action<Entity, int> act)
        {
            for (int i = 0; i < 4; i++) if (f.Shades[i]?.Owner != null) act(f.Shades[i], i);
        }

        private static IEnumerable<int> ShadesRound(Fight f, double radius, double degrees)
        {
            for (double a = 225; f.S.World != null; a += degrees * f.S.Time.thisTickTimes / 1000.0)
            {
                ForShades(f, (e, i) => Step(f, e, f.X + radius * Shots.Cos(a + i * 90), f.Y + radius * Shots.Sin(a + i * 90), 14));
                yield return 0;
            }
        }

        private static IEnumerable<int> ShadesTo(Fight f, Func<int, double> x, Func<int, double> y, double speed)
        {
            bool there = false;
            while (!there && f.S.World != null)
            {
                there = true;
                ForShades(f, (e, i) => there &= Step(f, e, x(i), y(i), speed));
                yield return 0;
            }
        }

        private static void Kneels(Fight f)
        {
            var s = f.S;
            Part(f, KneelShades(f));
            Part(f, Every(f, 2800, n =>
            {
                if (n % 3 == 0)
                    for (int i = 0; i < 3; i++)
                        s.ShotFrom(s.Host, i % 2 == 0 ? 82 : 81, s.Host.X + s.Random.Next(-3, 4), s.Host.Y + s.Random.Next(-3, 4), i * 7, 16, 22.5);
                else if (n % 3 == 1)
                    for (int id = 83; id <= 88; id++) s.Ring(id, 8, id < 86 ? 0 : 22.5);
                else s.Ring(89, 12, n * 10);
            }));
        }

        private static IEnumerable<int> KneelShades(Fight f)
        {
            while (f.S.World != null)
            {
                foreach (var ms in ShadesTo(f, i => CornerX(f, i), i => CornerY(f, i), 8)) yield return ms;
                for (int n = 0; n < 12; n++)
                {
                    ForShades(f, (e, i) =>
                    {
                        f.S.ShotFrom(e, 42, e.X, e.Y, i * 90 + 45, 2, 90);
                        if (n % 4 == 0) for (int id = 43; id <= 45; id++) f.S.ShotFrom(e, id, e.X, e.Y, Inward(f, e), 3, 25);
                    });
                    yield return 500;
                }
                foreach (var ms in ShadesTo(f, i => f.X + 2 * Shots.Cos(225 + i * 90), i => f.Y + 2 * Shots.Sin(225 + i * 90), 8)) yield return ms;
                for (int n = 0; n < 3; n++)
                {
                    ForShades(f, (e, i) => { for (int id = 39; id <= 41; id++) f.S.ShotFrom(e, id, e.X, e.Y, 225 + i * 90 + n * 15, 3, 30); });
                    yield return 1500;
                }
            }
        }

        private static void Corridors(Fight f)
        {
            var s = f.S;
            s.Ring(117, 12);
            s.Ring(118, 12, 15);
            for (int i = 0; i < 4; i++)
            {
                double way = i * 90;
                var zone = Help(f, Lane, 0, 0);
                Part(f, Every(f, 200, n =>
                {
                    foreach (var side in new[] { -3.0, 3.0 }) Across(f, zone, 0, way, side);
                    if (n % 3 == 0) s.ShotFrom(zone, 0, zone.X, zone.Y, way + 45 + 22 * Shots.Sin(n * 6));
                }));
            }
            Part(f, CornerShades(f));
            Part(f, LaneAttacks(f));
        }

        private static void Across(Fight f, Entity shooter, int id, double way, double side)
        {
            f.S.ShotFrom(shooter, id, f.X - side * Shots.Sin(way), f.Y + side * Shots.Cos(way), way);
        }

        private static IEnumerable<int> CornerShades(Fight f)
        {
            for (int t = 0; f.S.World != null; t += f.S.Time.thisTickTimes)
            {
                double a = t * 0.09;
                ForShades(f, (e, i) =>
                {
                    Step(f, e, CornerX(f, i) + 2 * Shots.Cos(a), CornerY(f, i) + 2 * Shots.Sin(a), 14);
                    if (Due(f, t, 1600)) f.S.ShotFrom(e, 100, e.X, e.Y, Inward(f, e), 2, 40);
                });
                yield return 0;
            }
        }

        private static IEnumerable<int> LaneAttacks(Fight f)
        {
            var host = f.S.Host;
            yield return 1500;
            for (int round = 0; f.S.World != null; round++)
                foreach (var kind in Enumerable.Range(0, 5).Where(k => k != 3 || round == 0).OrderBy(k => f.S.Random.Next()).ToList())
                {
                    if (kind == 0)
                        for (int k = 0; k < 3; k++)
                        {
                            int side = k % 2 == 0 ? 1 : -1;
                            for (int i = 0; i < 4; i++) { Across(f, host, 128, i * 90, side * 2); Across(f, host, 128, i * 90, side); }
                            yield return 700;
                        }
                    else if (kind == 1 || kind == 2)
                        for (int wall = 0; wall < 2; wall++)
                        {
                            for (int i = 0; i < 4; i++)
                            {
                                int gap = f.S.Random.Next(-2, 3), other = kind == 2 ? f.S.Random.Next(-2, 3) : gap;
                                for (int side = -2; side <= 2; side++)
                                    if (side != gap && side != other) Across(f, host, kind == 2 ? 80 : wall == 0 ? 128 : 130, i * 90, side);
                            }
                            yield return kind == 2 ? 700 : 1100;
                        }
                    else if (kind == 3)
                    {
                        f.Shield = true;
                        foreach (var id in Enumerable.Range(120, 8).Concat(Enumerable.Range(132, 4)))
                            for (int i = 0; i < 4; i++) f.S.Shot(id, i * 90);
                        yield return 9000;
                        f.Shield = false;
                    }
                    else
                        for (int i = 0; i < 4; i++) for (int side = -2; side <= 2; side++) Across(f, host, 129, i * 90, side);
                    yield return 1800;
                }
        }

        private static void Tentacles(Fight f)
        {
            Part(f, Every(f, 320, n => f.S.Ring(154, 6, n * 5)));
            Part(f, Every(f, 2400, n => f.S.Ring(155 + n % 2, 4, n * 30), 800));
            Part(f, ShadesRound(f, Reach, 25));
            Part(f, Every(f, 350, n => ForShades(f, (e, i) =>
            {
                if (n % 10 < 7) f.S.ShotFrom(e, 106, e.X, e.Y, Inward(f, e) + 25);
                if (n % 2 == 0) f.S.ShotFrom(e, 107, e.X, e.Y, Inward(f, e) - 25);
            })));
        }

        private static void Reflectors(Fight f)
        {
            var s = f.S;
            Part(f, Patrol(f));
            Part(f, Every(f, 900, n => ForShades(f, (e, i) => s.ShotFrom(e, 101, e.X, e.Y, Inward(f, e) + 180, 3, 30))));
            Part(f, Every(f, 700, n => ForShades(f, (e, i) => s.ShotFrom(e, 105, e.X, e.Y, ToPlayer(f, e))), 400));
            Part(f, RoundTheRoom(f));
            Part(f, Every(f, 1200, n => s.Shot(154, Inward(f, s.Host) + 180, 5, 18)));
            Part(f, Every(f, 1500, n => s.Shot(138, Aim(f)), 600));
            Part(f, Every(f, 4000, n => Scissor(f, 139, 153), 2000));
            Part(f, Every(f, 8000, n => Part(f, TendrilLines(f)), 3000));
        }

        private static IEnumerable<int> Patrol(Fight f)
        {
            for (int n = 0; f.S.World != null; n++)
            {
                bool level = n / 2 % 2 == 0;
                int way = n % 2 == 0 ? 1 : -1;
                foreach (var ms in ShadesTo(f, i => f.X + (level ? (i % 2 == 0 ? way : -way) * 12 : i * 7 - 10.5),
                    i => f.Y + (level ? i * 7 - 10.5 : (i % 2 == 0 ? way : -way) * 12), 6)) yield return ms;
            }
        }

        private static IEnumerable<int> RoundTheRoom(Fight f)
        {
            foreach (var ms in f.S.MoveTo(f.X, f.Y - 8, 6)) yield return ms;
            for (double a = -90; f.S.World != null; a += 30 * f.S.Time.thisTickTimes / 1000.0)
            {
                Place(f.S.Host, f.X + 8 * Shots.Cos(a), f.Y + 8 * Shots.Sin(a));
                yield return 0;
            }
        }

        private static IEnumerable<int> TendrilLines(Fight f)
        {
            var p = Closest(f, f.S.Host);
            if (p == null) yield break;
            double x = p.X - f.X, y = p.Y - f.Y;
            var from = Enumerable.Range(0, 6).Select(i => new[] { Reach * Shots.Cos(i * 60), Reach * Shots.Sin(i * 60) }).ToList();
            for (int step = 0; step <= 5; step++)
            {
                foreach (var at in from) Part(f, Burst(f, at[0] + (x - at[0]) * step / 5, at[1] + (y - at[1]) * step / 5, 600, 2));
                yield return 350;
            }
        }

        private static IEnumerable<int> Burst(Fight f, double dx, double dy, int delay, int shots)
        {
            var e = Help(f, Tendril, dx, dy);
            yield return delay;
            f.S.ShotFrom(f.S.Host, 131, e.X, e.Y, f.S.Random.Next(360), shots, 360.0 / shots);
            yield return 800;
            e.Owner?.LeaveWorld(e);
            f.Helpers.Remove(e);
        }

        private static void Fears(Fight f)
        {
            var s = f.S;
            Part(f, ShadesRound(f, 2, -40));
            Part(f, Every(f, 450, n => ForShades(f, (e, i) => s.ShotFrom(e, 30, e.X, e.Y, Inward(f, e) + 180, 2, 14))));
            Part(f, Chase(f, 3));
            Part(f, Every(f, 1300, n =>
            {
                if (n % 2 == 0) { s.Ring(76, 10, n * 9); s.Ring(77, 10, n * 9); }
                else s.Shot(78, Aim(f), 5, 12);
            }));
        }

        private static void Abyss(Fight f)
        {
            var s = f.S;
            Part(f, ShadesRound(f, Reach - 2, -25));
            Part(f, Every(f, 3000, n => ForShades(f, (e, i) => RingFrom(f, e, 47, 10, n * 18))));
            Part(f, Every(f, 900, n => ForShades(f, (e, i) => s.ShotFrom(e, 33, e.X, e.Y, Inward(f, e) + 180)), 300));
            Part(f, Every(f, 2000, n => ForShades(f, (e, i) => s.ShotFrom(e, 32, e.X, e.Y, Inward(f, e))), 1000));
            Part(f, Every(f, 6000, n =>
            {
                var e = f.Shades[n % 4];
                var p = Closest(f, s.Host);
                if (e?.Owner == null || p == null) return;
                double dx = p.X - f.X, dy = p.Y - f.Y;
                Fx.ThrowObject(e, Fx.Spot(p.X, p.Y), 1, 0xab79, Fx.Spot(e.X, e.Y));
                Part(f, Once(1000, () =>
                {
                    for (int i = -2; i <= 2; i++)
                        for (int j = Math.Abs(i) - 2; j <= 2 - Math.Abs(i); j++) Part(f, Burst(f, dx + i * 1.2, dy + j * 1.2, 1500, 1));
                }));
            }, 1500));
            Part(f, Chase(f, 2.5));
            Part(f, Every(f, 1200, n =>
            {
                Arrow(f, 80, 45);
                Arrow(f, 79, 0);
            }));
        }

        private static void Arrow(Fight f, int id, double first)
        {
            var h = f.S.Host;
            for (int i = 0; i < 4; i++)
                foreach (var side in new[] { 0, -0.5, 0.5, -1, 1 })
                {
                    double a = first + i * 90, back = -Math.Abs(side);
                    f.S.ShotFrom(h, id, h.X + back * Shots.Cos(a) - side * Shots.Sin(a), h.Y + back * Shots.Sin(a) + side * Shots.Cos(a), a);
                }
        }

        private static IEnumerable<int> Patience(Fight f)
        {
            var s = f.S;
            f.Shield = true;
            f.Patience = true;
            f.S.Now(AttackKey, "patience");
            foreach (var ms in Warp(f)) yield return ms;
            s.Say("You test the patience of a GOD!");
            Pose(f, "SetAnimLaughIdle1");
            s.Tint(30, 0xff0000, 1);
            Part(f, Every(f, 500, n =>
            {
                foreach (var p in s.World.Players.Values.Where(p => p.IsValid() && s.Host.Dist(p) < 40))
                    foreach (var effect in new[] { ConditionEffectIndex.Sick, ConditionEffectIndex.Silenced })
                        p.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = 1000 });
            }));
            var sides = new[] { "E", "S", "W", "N" };
            for (int i = 0; i < 4; i++)
                for (int k = -2; k <= 2; k++)
                {
                    double way = i * 90, across = k * 6;
                    var e = Help(f, "Shatters King DM Tendril " + sides[i], Reach * Shots.Cos(way) - across * Shots.Sin(way), Reach * Shots.Sin(way) + across * Shots.Cos(way));
                    e.SetPresentationStyle("SetAnimIdle", s.Time);
                    Part(f, Every(f, 2500, n => s.ShotFrom(e, s.Random.Next(6), e.X + s.Random.Next(-2, 3) * Math.Abs(Shots.Sin(way)),
                        e.Y + s.Random.Next(-2, 3) * Math.Abs(Shots.Cos(way)), way + 180), s.Random.Next(2500)));
                }
            Part(f, PatienceShades(f));
            yield return 30000;
            EndAttack(f);
            s.Tint(0, 0, 1);
            Pose(f, "SetAlt4");
            yield return 4000;
        }

        private static IEnumerable<int> PatienceShades(Fight f)
        {
            for (int n = 0, t = 0; f.S.World != null; t += f.S.Time.thisTickTimes)
            {
                bool still = t / 5000 % 2 == 0;
                ForShades(f, (e, i) =>
                {
                    var p = still ? null : Closest(f, e);
                    if (still) Step(f, e, CornerX(f, i), CornerY(f, i), 6);
                    else if (p != null && e.Dist(p) > 3) Step(f, e, p.X, p.Y, 1.5);
                    if (Due(f, t, 2000)) RingFrom(f, e, (n + i) % 2 == 0 ? 38 : 37, 10, n * 18);
                });
                if (Due(f, t, 2000)) n++;
                yield return 0;
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
