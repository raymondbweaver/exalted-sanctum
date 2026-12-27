using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal class ShattersSentinelFight : Behavior, IShootsProjectiles
    {
        internal const string AttackKey = "ShattersSentinelAttack";
        private const string Anchor = "Shatters Bridge Center Anchor", Short = "Shatters Sentinel Claymore Summoner",
            Long = "Shatters Sentinel Claymore Summoner Long", ObeliskClaymore = "Shatters Obelisk Claymore Summoner";
        private static readonly string[] Obelisks = { "shtrs Bridge Obelisk A", "shtrs Bridge Obelisk B", "shtrs Bridge Obelisk C", "shtrs Bridge Obelisk D" };
        private const float Cx = 255.5f, Cy = 285.5f, TopY = 272.5f, Left = 244.5f, Right = 266.5f, Bottom = 297.5f;
        private const int GapMs = 4000;
        private static readonly double[] Gates = { 0.8, 0.6, 0.4, 0.2 };
        private static readonly string[] GateLines =
        {
            "You have already seen what came of this place... Is this the fate you seek?",
            "Why is it that you still stand your ground? Do you too seek power, as did my liege?!",
            "Your persistence will only worsen your fate, adventurers. You are not the first to take on this accursed quest, nor will you be the last.",
            "For the good of the realm...I must strike you down!"
        };

        public IEnumerable<int> ProjectileIds { get { return Enumerable.Range(0, 22); } }

        internal sealed class Fight
        {
            public BossScript S;
            public BossScript.Routine Main;
            public bool Asleep = true, Between, Opened;
            public int Fallen;
            public bool DesperationDue, DesperationKnown;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var s = new BossScript((Enemy) e.Host);
                s.Say("I tried to protect you...I have failed...");
                s.Say("You release a great evil upon this realm...");
                s.Tint(0, 0, 1);
                (e.Host.Owner as Shatters)?.SentinelDefeated();
            };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { S = new BossScript((Enemy) host) };
            state = f;
            host.StateStorage[typeof(ShattersSentinelFight)] = f;
            host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
            f.Main = f.S.Run(Whole(f));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            if (f == null) return;
            f.S.Tick(time);
            if (host.Owner == null) return;
            bool shield = f.Asleep || f.Between || f.Opened;
            if (host.HasConditionEffect(ConditionEffects.Invulnerable) != shield) f.S.Cond(ConditionEffectIndex.Invulnerable, shield);
        }

        internal static bool Force(Entity host, string attack)
        {
            object o;
            if (!host.StateStorage.TryGetValue(typeof(ShattersSentinelFight), out o)) return false;
            var f = (Fight) o;
            var steps = Attack(f, attack);
            if (steps == null || f.Asleep) return false;
            f.S.Stop(f.Main);
            f.S.Cond(ConditionEffectIndex.Armored, false);
            f.Between = false;
            f.Main = f.S.Run(steps.Concat(Cycles(f)));
            return true;
        }

        private static IEnumerable<int> Attack(Fight f, string name)
        {
            switch (name)
            {
                case "a1": return A1Sweep(f);
                case "a2": return A2Bounce(f);
                case "a3": return A3Swords(f);
                case "b1": return B1Leaps(f);
                case "b2": return B2Claymores(f);
                case "b3": return B3Spin(f);
                case "last": return Desperation(f);
                default: return null;
            }
        }

        private static IEnumerable<int> Whole(Fight f)
        {
            var s = f.S;
            while (!s.World.Players.Values.Any(p => p.IsValid()) || s.World.Players.Values.Any(p => p.IsValid() && s.Host.Dist(p) > 50)) yield return 200;
            yield return 800;
            s.Say("Who goes there...? Turn back at once.");
            (s.World as Shatters)?.SealDrawbridge();
            yield return 2000;
            s.Say("Beyond this bridge is nothing but shadows. Abandon your arms and leave this place, for you will not find what you seek.");
            yield return 6900;
            f.Asleep = false;
            f.Between = true;
            s.Run(Wait(2500, () => f.Between = false));
            s.Run(ObeliskPhases(f));
            s.Run(ObeliskClaymores(f));
            foreach (var ms in Cycles(f)) yield return ms;
        }

        private static IEnumerable<int> Wait(int ms, Action then)
        {
            yield return ms;
            then();
        }

        private static IEnumerable<int> Cycles(Fight f)
        {
            while (f.S.World != null)
            {
                int pick = f.S.Random.Next(f.DesperationKnown ? 3 : 2);
                if (f.DesperationDue) pick = 2;
                foreach (var name in pick == 2 ? new[] { "last" } : pick == 1 ? new[] { "b1", "b2", "b3" } : new[] { "a1", "a2", "a3" })
                {
                    foreach (var ms in Attack(f, name)) yield return ms;
                    f.Between = true;
                    f.S.Host.StateStorage[AttackKey] = "between";
                    yield return GapMs;
                    f.Between = false;
                }
            }
        }

        private static void Began(Fight f, string name) { f.S.Host.StateStorage[AttackKey] = name; }

        private static IEnumerable<int> ObeliskPhases(Fight f)
        {
            var s = f.S;
            for (int i = 0; i < Gates.Length; i++)
            {
                double gate = Gates[i];
                do { s.Host.HpFloor = Math.Max(1, (int) (s.Host.MaxHP * gate)); yield return 0; }
                while (s.Host.HP > (int) (s.Host.MaxHP * gate));
                f.Opened = true;
                s.Say(GateLines[i]);
                foreach (var o in Obelisks) s.Order(o, "Open");
                while (Standing(s).Count > Obelisks.Length - 1 - i) yield return 0;
                f.Fallen = i + 1;
                foreach (var o in Standing(s)) s.Order(o.ObjectDesc.ObjectId, "Shut");
                if (f.Fallen == 3) f.DesperationDue = true;
                yield return 2000;
                f.Opened = false;
            }
            s.Host.HpFloor = 0;
        }

        private static List<Enemy> Standing(BossScript s)
        {
            return s.World.Enemies.Values.Where(e => Obelisks.Contains(e.ObjectDesc?.ObjectId) && (e.CurrentState == null || (e.CurrentState.Name != "Spent" && e.CurrentState.Name != "Down"))).ToList();
        }

        private static IEnumerable<int> ObeliskClaymores(Fight f)
        {
            while (f.S.World != null)
            {
                while (f.Opened) yield return 200;
                for (int n = 0; n < 4; n++)
                {
                    foreach (var o in Standing(f.S))
                        LibraryShots.Spawn(f.S.Host, ObeliskClaymore, o.X + (f.S.Random.NextDouble() * 4 - 2), o.Y + (f.S.Random.NextDouble() * 4 - 2));
                    yield return 400;
                }
                yield return 14600;
            }
        }

        private static IEnumerable<int> A1Sweep(Fight f)
        {
            var s = f.S;
            Began(f, "a1");
            foreach (var ms in s.MoveTo(Cx, TopY, 14)) yield return ms;
            for (int i = 0; i < 75; i++)
            {
                s.Shot(9 + i % 3, 90 + 65 * Math.Sin(i * Math.PI / 12), 3, 8);
                if (i % 15 == 7)
                {
                    var p = s.Nearest();
                    double aim = p == null ? 90 : s.AngleTo(p.X, p.Y);
                    for (int id = 1; id <= 5; id++) s.Shot(id, aim, 5, 16);
                }
                if (i % 25 == 20) s.Shot(0, 90, 19, 9.5);
                yield return 200;
            }
        }

        private static IEnumerable<int> Bounce(BossScript s, int ms, double speed, Action<bool> hit = null)
        {
            double a = (s.Random.Next(4) * 90 + 30 + s.Random.NextDouble() * 30) * Math.PI / 180, dx = Math.Cos(a), dy = Math.Sin(a);
            for (int t = 0; t < ms; t += s.Time.thisTickTimes)
            {
                double step = speed * s.Time.thisTickTimes / 1000, x = s.Host.X + dx * step, y = s.Host.Y + dy * step;
                bool side = x <= Left || x >= Right, end = y <= TopY || y >= Bottom;
                if (side) dx = x <= Left ? Math.Abs(dx) : -Math.Abs(dx);
                if (end) dy = y <= TopY ? Math.Abs(dy) : -Math.Abs(dy);
                s.Host.Move((float) Math.Max(Left, Math.Min(Right, x)), (float) Math.Max(TopY, Math.Min(Bottom, y)));
                s.Host.UpdateCount++;
                if ((side || end) && hit != null)
                    hit(Math.Min(s.Host.X - Left, Right - s.Host.X) < 2 && Math.Min(s.Host.Y - TopY, Bottom - s.Host.Y) < 2);
                yield return 0;
            }
        }

        private static IEnumerable<int> Rings(BossScript s, int periodMs, int count, params int[] ids)
        {
            while (s.World != null)
            {
                s.Ring(ids[s.Random.Next(ids.Length)], count, s.Random.Next(360));
                yield return periodMs;
            }
        }

        private static IEnumerable<int> A2Bounce(Fight f)
        {
            Began(f, "a2");
            var rings = f.S.Run(Rings(f.S, 1000, 24, 20, 21));
            foreach (var ms in Bounce(f.S, 12000, 9)) { if (Interrupted(f, "a2")) f.S.Stop(rings); yield return ms; }
            f.S.Stop(rings);
        }

        private static bool Interrupted(Fight f, string name) { return !Equals(f.S.Host.StateStorage[AttackKey], name); }

        private static IEnumerable<int> Sword(Fight f, Entity anchor, double x, bool red)
        {
            Action<int> lay = id =>
            {
                for (int i = 0; i < 6; i++) f.S.ShotFrom(anchor, id, x, TopY - 0.5 + i * 0.7, 90);
                f.S.ShotFrom(anchor, id, x - 0.7, TopY + 0.9, 90);
                f.S.ShotFrom(anchor, id, x + 0.7, TopY + 0.9, 90);
            };
            lay(red ? 12 : 9);
            yield return 1200;
            if (!Interrupted(f, "a3")) lay(red ? (x > Cx ? 2 : 5) : 0);
        }

        private static IEnumerable<int> Streams(Fight f, Entity anchor)
        {
            for (int i = 0; !Interrupted(f, "a3"); i++)
            {
                f.S.ShotFrom(anchor, i < 6 ? 14 : 15, 243, 271, 0);
                f.S.ShotFrom(anchor, i < 6 ? 14 : 15, 243, 299, 0);
                yield return 200;
            }
        }

        private static IEnumerable<int> A3Swords(Fight f)
        {
            var s = f.S;
            Began(f, "a3");
            foreach (var ms in s.MoveTo(Cx, TopY, 14)) yield return ms;
            var anchor = s.World.Enemies.Values.FirstOrDefault(e => e.ObjectDesc?.ObjectId == Anchor);
            if (anchor == null) yield break;
            s.Cond(ConditionEffectIndex.Armored, true);
            s.Run(Streams(f, anchor));
            yield return 1500;
            Action<bool, double[]> row = (red, at) => { foreach (var x in at) s.Run(Sword(f, anchor, Cx + x, red)); };
            row(false, new double[] { -11, -2.5, 0, 2.5, 11 });
            yield return 2500;
            row(true, new double[] { 2, 4.25, 6.5, 8.75, 11 });
            yield return 2000;
            row(true, new double[] { -2, -4.25, -6.5, -8.75, -11 });
            yield return 2500;
            foreach (var x in new[] { 11, 8.25, 5.5, 2.75 }) { row(false, new[] { -x, x }); yield return 400; }
            row(false, new double[] { 0 });
            yield return 2500;
            row(false, new double[] { -11.5, -5, -3, -1, 1, 3, 5, 11.5 });
            yield return 2500;
            row(false, new double[] { -11, -8.75, -6.5, 6.5, 8.75, 11 });
            yield return 1000;
            row(false, new double[] { -1.5, 1.5 });
            yield return 2500;
            for (int n = 0; n < 2; n++)
            {
                double off = n * 2.5 + s.Random.NextDouble();
                row(false, new[] { -10 + off, -5 + off, off, 5 + off });
                row(true, new[] { -7.5 + off, -2.5 + off, 2.5 + off, 7.5 + off });
                yield return 2500;
            }
            row(false, new double[] { -11.5, -9.5, -7.5, -5.5, -3.5, 3.5, 5.5, 7.5, 9.5, 11.5 });
            yield return 1000;
            row(false, new double[] { 0 });
            yield return 3000;
            s.Cond(ConditionEffectIndex.Armored, false);
        }

        private static IEnumerable<int> Leap(BossScript s, double leadSeconds, int flightMs, bool past)
        {
            var p = s.Nearest();
            double x = p == null ? Cx : p.X, y = p == null ? Cy : p.Y;
            if (p != null && leadSeconds > 0)
            {
                var was = p.TryGetHistory(200);
                if (was != null) { x += (p.X - was.Value.X) * 5 * leadSeconds; y += (p.Y - was.Value.Y) * 5 * leadSeconds; }
            }
            if (past) y -= 2;
            x = Math.Max(Left, Math.Min(Right, x));
            y = Math.Max(TopY, Math.Min(Bottom, y));
            double d = Math.Sqrt((x - s.Host.X) * (x - s.Host.X) + (y - s.Host.Y) * (y - s.Host.Y));
            foreach (var ms in s.MoveTo(x, y, Math.Max(1, d * 1000 / flightMs))) yield return ms;
            s.ClearDecoys(2);
        }

        private static IEnumerable<int> Slashes(Fight f, bool aimed)
        {
            var s = f.S;
            var p = s.Nearest();
            double to = p == null ? 90 : s.AngleTo(p.X, p.Y);
            if (aimed) s.Shot(9, to, 7, 15);
            else s.Ring(9, 24, 270);
            for (int t = 0; t < 5; t++)
            {
                for (int i = 0; i < (aimed ? 6 : 18); i++) s.Shot(9 + i % 3, aimed ? to - 50 + s.Random.NextDouble() * 100 : s.Random.NextDouble() * 360);
                yield return 200;
            }
        }

        private static IEnumerable<int> B1Leaps(Fight f)
        {
            var s = f.S;
            Began(f, "b1");
            for (int n = 1; n <= 11; n++)
            {
                bool lead = n == 3 || n == 9 || (n == 6 && s.Random.Next(2) == 0), above = n == 5 || n == 11;
                int left = 2700;
                foreach (var ms in Leap(s, lead ? 0.8 : 0, lead || above ? 400 : 800, above)) { left -= s.Time.thisTickTimes; yield return ms; }
                s.Run(Slashes(f, above || ((n == 3 || n == 9) && s.Random.Next(2) == 0)));
                yield return Math.Max(200, left);
            }
        }

        private static IEnumerable<int> B2Claymores(Fight f)
        {
            var s = f.S;
            Began(f, "b2");
            foreach (var ms in s.MoveTo(Cx, Cy, 12)) yield return ms;
            Action<string, double, double> put = (name, r, a) =>
                LibraryShots.Spawn(s.Host, name, Cx + r * Math.Cos(a * Math.PI / 180), Cy + r * Math.Sin(a * Math.PI / 180));
            s.Run(EdgeRing(f, put));
            yield return 1000;
            foreach (int rest in new[] { 400, 1200 })
            {
                for (int i = 0; i < 9; i++) { put(Short, 2, 45 + 45 * i); yield return 200; }
                yield return rest;
            }
            foreach (int rest in new[] { 2600, 2400 })
            {
                for (int a = 0; a < 360; a += 90) for (int r = 3; r <= 8; r++) put(Short, r, a);
                yield return rest;
            }
            for (int i = 0; i < 16; i++) { put(Short, 6, 22.5 + 22.5 * i); yield return 200; }
            yield return 2000;
        }

        private static IEnumerable<int> EdgeRing(Fight f, Action<string, double, double> put)
        {
            yield return 400;
            for (int i = 0; i < 32; i++)
            {
                if (Interrupted(f, "b2")) yield break;
                put(Long, 11, 349 - 11.25 * i);
                put(Long, 11, 169 - 11.25 * i);
                yield return 400;
            }
        }

        private static IEnumerable<int> B3Spin(Fight f)
        {
            var s = f.S;
            Began(f, "b3");
            var rings = s.Run(Rings(s, 800, 20, 7, 8));
            foreach (var ms in Bounce(s, 9000, 13)) { if (Interrupted(f, "b3")) s.Stop(rings); yield return ms; }
            s.Stop(rings);
            foreach (var ms in s.MoveTo(Cx + 4, Cy, 10)) yield return ms;
            int next = 0;
            for (int t = 0; t < 6000; t += s.Time.thisTickTimes)
            {
                double a = -t * 60 / 1000.0;
                s.Host.Move((float) (Cx + 4 * Math.Cos(a * Math.PI / 180)), (float) (Cy + 4 * Math.Sin(a * Math.PI / 180)));
                s.Host.UpdateCount++;
                if (t >= next)
                {
                    for (int g = 0; g < 4; g++) s.Shot(7, a + g * 90, 6, 11);
                    next += 1000;
                }
                yield return 0;
            }
        }

        private static IEnumerable<int> Desperation(Fight f)
        {
            var s = f.S;
            Began(f, "last");
            f.DesperationDue = false;
            f.DesperationKnown = true;
            foreach (var ms in s.MoveTo(Cx, TopY, 14)) yield return ms;
            s.Tint(45, 0, 120);
            s.ClearDecoys(60);
            s.Say("I SHALL DEFEND THE REALM WITH MY LIFE!");
            yield return 3000;
            for (int round = 1; round <= 3; round++)
            {
                for (int n = 0; n < 5; n++)
                {
                    foreach (var ms in Leap(s, 0, 500, false)) yield return ms;
                    var p = s.Nearest();
                    double to = p == null ? 90 : s.AngleTo(p.X, p.Y);
                    foreach (int id in new[] { 17, 18, 19 }) s.Shot(id, to, 5 + n % 3 * 2, 12);
                    yield return round == 1 ? 1000 : 600;
                }
                foreach (var ms in Slam(f, round == 2 ? 3 : 1)) yield return ms;
                if (round == 3)
                {
                    foreach (var ms in Slam(f, 2)) yield return ms;
                    continue;
                }
                int trail = 0;
                foreach (var ms in Bounce(s, 6000, 14, corner =>
                {
                    int count = corner ? 24 : 12;
                    double first = s.Random.Next(360);
                    for (int id = 1; id <= 5; id++) s.Ring(id, count, first);
                }))
                {
                    if ((trail += s.Time.thisTickTimes) >= 400) { trail = 0; LibraryShots.Spawn(s.Host, Short, s.Host.X, s.Host.Y); }
                    yield return ms;
                }
                yield return 1000;
            }
            s.Tint(0, 0, 1);
        }

        private static IEnumerable<int> Slam(Fight f, int leaps)
        {
            var s = f.S;
            for (int n = 0; n < leaps; n++)
            {
                foreach (var ms in Leap(s, 0, 500, false)) yield return ms;
                yield return 500;
            }
            s.Ring(13, 16, s.Random.Next(360));
            for (int t = 0; t < 4; t++)
            {
                for (int i = 0; i < 12; i++) s.Shot(14 + i % 3, s.Random.NextDouble() * 360);
                yield return 200;
            }
            yield return 1000;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
