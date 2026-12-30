using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal class DaichiFight : Behavior, IShootsProjectiles
    {
        internal const string PhaseKey = "DaichiPhase";

        internal static readonly double[] Gates = { 0.8, 0.65, 0.5, 0.35, 0.2 };
        private static readonly string[] GateLines =
        {
            "Fear the Elements!", "Fear my Wrath!", "You are no match for my powers!",
            "You don't lack skills! But you have underestimated the power lying within this Temple. Let me show you.",
            "ENOUGH! You fought well but now it's time for you to die."
        };

        private const double Corner = 6, Stand = 5.7;
        private const int RingMs = 6000;
        private const int AttackMs = 4800;
        private const int ShieldMs = 800;

        public IEnumerable<int> ProjectileIds { get { return new[] { 0, 1, 6, 7, 9, 10 }; } }

        private sealed class Elemental
        {
            public string Name;
            public double Dx, Dy;
            public Enemy Body;
            public Func<Fight, Elemental, IEnumerable<int>> Support, Attack;
        }

        private sealed class Fight
        {
            public BossScript S;
            public double Cx, Cy;
            public List<Elemental> Order;
            public readonly List<BossScript.Routine> Running = new List<BossScript.Routine>();
            public readonly List<Entity> Helpers = new List<Entity>();

            public Enemy Host { get { return S.Host; } }
            public bool On { get { return S.Host.Owner != null; } }

            public BossScript.Routine Own(IEnumerable<int> steps)
            {
                var r = S.Run(steps);
                Running.Add(r);
                return r;
            }

            public void EndPhase()
            {
                foreach (var r in Running) S.Stop(r);
                Running.Clear();
                foreach (var h in Helpers) Foe.Leave(h);
                Helpers.Clear();
            }

            public void Fire(Entity by, int id, double first, int count = 1, double gap = 0)
            {
                if (!Foe.Alive(by) || by.HasConditionEffect(ConditionEffects.Stunned)) return;
                Shots.First(by, S.Time, id, first, count, gap);
            }

            public void Style(Entity e, string style) { if (Foe.Alive(e)) e.SetPresentationStyle(style, S.Time); }

            public double Seconds { get { return S.Time.thisTickTimes / 1000.0; } }
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var f = Foe.Held<Fight>(e.Host, typeof(DaichiFight));
                if (f == null) return;
                f.EndPhase();
                foreach (var el in f.Order) Foe.Leave(el.Body);
            };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { S = new BossScript((Enemy) host), Cx = host.X, Cy = host.Y + 9 };
            f.Order = new List<Elemental>
            {
                new Elemental { Name = "Fire Elemental", Dx = 1, Dy = -1, Support = FireSupport, Attack = FireAttack },
                new Elemental { Name = "Air Elemental", Dx = -1, Dy = -1, Support = AirSupport, Attack = AirAttack },
                new Elemental { Name = "Water Elemental", Dx = -1, Dy = 1, Support = WaterSupport, Attack = WaterAttack },
                new Elemental { Name = "Earth Elemental", Dx = 1, Dy = 1, Support = EarthSupport, Attack = EarthAttack }
            }.OrderBy(_ => Random.Next()).ToList();
            state = f;
            host.StateStorage[typeof(DaichiFight)] = f;
            host.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            f.S.Now(PhaseKey, "asleep");
            f.S.Run(Whole(f));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            (state as Fight)?.S.Tick(time);
        }

        private static IEnumerable<int> Whole(Fight f)
        {
            var s = f.S;
            while (!s.World.Players.Values.Any(p => p.IsValid() && Math.Abs(p.X - f.Cx) <= 12.5 && p.Y > f.Cy - 11.5 && p.Y < f.Cy + 11.5)) yield return 0;
            s.Now(PhaseKey, "wakes");
            s.Say("Ha ha, you are too late! Lord Xil will soon arrive in this realm.");
            yield return 3000;
            s.Run(s.MoveTo(f.Cx, f.Cy, 5));
            yield return 1700;
            s.Say("You think you can defeat me? Then let me show you the true power of Xil!");
            yield return 1000;
            foreach (var el in f.Order)
                Fx.ThrowObject(s.Host, Fx.Spot(f.Cx + el.Dx * Corner, f.Cy + el.Dy * Corner), 1, s.Host.Manager.GameData.IdToObjectType[el.Name]);
            yield return 1000;
            foreach (var el in f.Order)
            {
                el.Body = Bring.By(s.Host, el.Name, f.Cx + el.Dx * Corner, f.Cy + el.Dy * Corner) as Enemy;
                el.Body?.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            }
            yield return 1000;
            s.Now(PhaseKey, "phase 1");
            s.Cond(ConditionEffectIndex.Invulnerable, true);
            s.Cond(ConditionEffectIndex.Invincible, false);
            f.Own(Later(3200, () => s.Cond(ConditionEffectIndex.Invulnerable, false)));
            f.Own(Spiral(f));
            f.Own(PetRings(f, RingMs));
            foreach (var el in f.Order)
            {
                f.Own(Circle(f, el.Body, () => f.Cx + el.Dx * Corner, () => f.Cy + el.Dy * Corner, 1.5, 87.5, 3));
                f.Own(Rings(f, el.Body));
            }
            while (s.Hp > Gates[0]) yield return 0;
            for (int i = 0; i < f.Order.Count; i++)
                foreach (int ms in CornerPhase(f, i)) yield return ms;
            foreach (int ms in LastPhase(f)) yield return ms;
            foreach (int ms in Dies(f)) yield return ms;
        }

        private static IEnumerable<int> Later(int ms, Action then)
        {
            yield return ms;
            then();
        }

        private static IEnumerable<int> CornerPhase(Fight f, int i)
        {
            var s = f.S;
            var el = f.Order[i];
            f.EndPhase();
            s.Now(PhaseKey, "to " + el.Name);
            s.Say(GateLines[i]);
            if (i == 0) (s.World as MountainTemple)?.Seal();
            yield return 200;
            s.Cond(ConditionEffectIndex.Invulnerable, true);
            if (i > 0) Foe.Leave(f.Order[i - 1].Body);
            else foreach (var o in f.Order) f.Own(Walk(f, o.Body, f.Cx + o.Dx * Corner, f.Cy + o.Dy * Corner, 3));
            yield return 1000;
            foreach (var o in f.Order.Skip(i)) f.Style(o.Body, "SetSoul");
            yield return 1000;
            s.Run(Vanish(f, f.Cx + el.Dx * Stand, f.Cy + el.Dy * Stand, 800));
            yield return 2200;
            f.Own(el.Support(f, el));
            yield return 200;
            f.Style(s.Host, "");
            f.Style(el.Body, "");
            s.Now(PhaseKey, el.Name);
            if (Foe.Alive(el.Body))
            {
                el.Body.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                el.Body.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
            }
            var flames = el.Name == "Fire Elemental" ? f.Own(Flames(f, el.Body)) : null;
            var attack = f.Own(el.Attack(f, el));
            while (Foe.Alive(el.Body) && el.Body.HP > 1) yield return 0;

            s.Stop(attack);
            s.Now(PhaseKey, el.Name + " beaten");
            if (Foe.Alive(el.Body))
            {
                el.Body.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                el.Body.ForceConditionEffect(ConditionEffectIndex.Armored, false);
                f.Own(Circle(f, el.Body, () => s.Host.X, () => s.Host.Y, 2.5, 137, 6));
                f.Own(Rings(f, el.Body));
            }
            if (flames != null) { s.Stop(flames); f.Own(Flames(f, el.Body)); }
            yield return 200;
            s.Cond(ConditionEffectIndex.Invulnerable, false);
            while (s.Hp > Gates[i + 1]) yield return 0;
        }

        private static IEnumerable<int> LastPhase(Fight f)
        {
            var s = f.S;
            f.EndPhase();
            s.Now(PhaseKey, "to the last");
            s.Say(GateLines[4]);
            yield return 200;
            s.Cond(ConditionEffectIndex.Invulnerable, true);
            Foe.Leave(f.Order[3].Body);
            s.Run(Vanish(f, f.Cx, f.Cy, 1000));
            yield return 2600;
            f.Style(s.Host, "SetAlt5");
            yield return 1600;
            s.Now(PhaseKey, "last");
            s.Say("Unlimited power!");
            f.Own(LastSpiral(f));
            f.Own(PetRings(f, 0));
            f.Own(AirSupport(f, null));
            f.Own(LastBolts(f));
            f.Own(Soulblasts(f, 2400));
            f.Own(Later(200, () => f.Style(s.Host, "")));
            f.Own(Later(2200, () => s.Cond(ConditionEffectIndex.Invulnerable, false)));
            while (s.Host.HP > 1) yield return 0;
        }

        private static IEnumerable<int> Dies(Fight f)
        {
            var s = f.S;
            f.EndPhase();
            s.Now(PhaseKey, "dies");
            s.Cond(ConditionEffectIndex.Invincible, true);
            f.Style(s.Host, "");
            Fx.Flash(s.Host, 1, 100, 0xFF0000);
            s.Say("Nooo! What is happening? How can I lose with such great powers!? Xil, help me...");
            yield return 3000;
            Bring.By(s.Host, "Daichi Outro", f.Cx, f.Cy);
            yield return 400;
            Bring.By(s.Host, "Xil Hand", f.Cx, f.Cy - 7);
            for (int size = 120; size <= 200; size += 20)
            {
                Foe.Resize(s.Host, size);
                yield return 200;
            }
            yield return 800;
            s.Host.Death(s.Time);
        }

        private static IEnumerable<int> Vanish(Fight f, double x, double y, int unseenMs)
        {
            var host = f.Host;
            for (int i = 1; i <= 4; i++)
            {
                f.Style(host, "SetAlt" + i);
                yield return 200;
            }
            f.Style(host, "");
            Foe.Resize(host, 0);
            f.S.Run(f.S.MoveTo(x, y, 15));
            yield return unseenMs;
            f.Style(host, "SetAlt4");
            Foe.Resize(host, 60);
            yield return 200;
            f.Style(host, "SetAlt3");
            Foe.Resize(host, 100);
            yield return 200;
            f.Style(host, "SetAlt2");
            yield return 200;
            if (unseenMs == 800) f.Style(host, "SetAlt1");
        }

        private static IEnumerable<int> Spiral(Fight f)
        {
            for (int k = 0; f.On; k++)
            {
                int step = k % 36;
                f.Fire(f.Host, 1, 10 * (step <= 18 ? step : 36 - step), 4, 90);
                yield return 200;
            }
        }

        private static IEnumerable<int> PetRings(Fight f, int firstMs)
        {
            yield return firstMs;
            while (f.On)
            {
                f.Fire(f.Host, 0, 270, 16, 22.5);
                yield return RingMs;
            }
        }

        private static IEnumerable<int> LastSpiral(Fight f)
        {
            for (int k = 0; f.On; k++)
            {
                f.Fire(f.Host, 1, 316 + 10 * k, 5, 72);
                yield return 200;
            }
        }

        private static IEnumerable<int> LastBolts(Fight f)
        {
            yield return 600;
            for (int k = 0; f.On; k++)
            {
                f.Fire(f.Host, 7, 321 + 15 * k, 5, 72);
                yield return 1800;
            }
        }

        private static IEnumerable<int> FireSupport(Fight f, Elemental el)
        {
            for (int k = 0; f.On; k++)
            {
                f.Fire(f.Host, k % 2 == 0 ? 9 : 10, 270, 16, 22.5);
                yield return 3000;
            }
        }

        private static readonly double[] AirAngles = { 330, 150, 240, 60, 195, 15, 105, 285 };

        private static IEnumerable<int> AirSupport(Fight f, Elemental el)
        {
            while (f.On)
            {
                foreach (double a in AirAngles)
                {
                    f.Fire(f.Host, 6, a, 2, 30);
                    yield return 200;
                }
                yield return 200;
            }
        }

        private static IEnumerable<int> EarthSupport(Fight f, Elemental el)
        {
            for (int k = 0; f.On; k = (k + 1) % 12)
            {
                f.Fire(f.Host, 7, 226.8 + 15 * k, 2, 180);
                if (k % 6 != 0) f.Fire(f.Host, 7, 226.8 - 15 * k, 2, 180);
                yield return 400;
            }
        }

        private static IEnumerable<int> WaterSupport(Fight f, Elemental el) { return Soulblasts(f, 1000); }

        private static IEnumerable<int> Soulblasts(Fight f, int everyMs)
        {
            while (f.On)
            {
                var soul = Bring.By(f.Host, "circlingHorror", f.Host.X, f.Host.Y);
                if (soul != null) soul.StateStorage[SoulblastRun.CentreKey] = Tuple.Create(f.Cx, f.Cy);
                yield return everyMs;
            }
        }

        private static IEnumerable<int> Rings(Fight f, Entity e)
        {
            for (int k = 0; f.On; k++)
            {
                f.Fire(e, 1, 180 + 90 * k, 6, 60);
                yield return 2000;
            }
        }

        private static IEnumerable<int> Circle(Fight f, Entity e, Func<double> cx, Func<double> cy, double radius, double degreesASecond, double speed)
        {
            while (Foe.Alive(e))
            {
                StepRound(e, cx(), cy(), radius, degreesASecond * f.Seconds, Math.Max(speed, 3) * f.Seconds * 1.2);
                yield return 0;
            }
        }

        private static void StepRound(Entity e, double cx, double cy, double radius, double turn, double most)
        {
            double a = Math.Atan2(e.Y - cy, e.X - cx) * 180 / Math.PI + turn;
            Steps.By(e, cx + radius * Shots.Cos(a), cy + radius * Shots.Sin(a), most);
        }

        private static IEnumerable<int> Walk(Fight f, Entity e, double x, double y, double speed)
        {
            while (Foe.Alive(e) && !Steps.To(e, x, y, speed, f.S.Time.thisTickTimes)) yield return 0;
        }

        private static Player Near(Entity e) { return e.GetNearestEntity(30, null) as Player; }

        private static IEnumerable<int> Chase(Fight f, Entity e, double speed)
        {
            while (Foe.Alive(e))
            {
                var p = Near(e);
                if (p != null && e.Dist(p) > 0.5) Steps.Toward(e, f.S.Time, p.X, p.Y, speed);
                yield return 0;
            }
        }

        private static IEnumerable<int> ShieldUp(Elemental el, int ms)
        {
            if (Foe.Alive(el.Body)) el.Body.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
            yield return ms;
            if (Foe.Alive(el.Body) && el.Body.HP > 1) el.Body.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
        }

        private static IEnumerable<int> Together(Fight f, int ms, params IEnumerable<int>[] parts)
        {
            var steps = parts.Select(p => p.GetEnumerator()).ToArray();
            var wait = new int[parts.Length];
            var done = new bool[parts.Length];
            for (int gone = 0; gone < ms; )
            {
                for (int i = 0; i < steps.Length; i++)
                {
                    while (!done[i] && wait[i] <= 0)
                    {
                        if (!steps[i].MoveNext()) { done[i] = true; break; }
                        wait[i] += steps[i].Current;
                        if (steps[i].Current == 0 && wait[i] <= 0) wait[i] = 1;
                    }
                }
                yield return 0;
                int tick = f.S.Time.thisTickTimes;
                gone += tick;
                for (int i = 0; i < wait.Length; i++) wait[i] -= tick;
            }
        }

        private static IEnumerable<int> FireAttack(Fight f, Elemental el)
        {
            var e = el.Body;
            yield return 1000;
            for (int round = 0; f.On; round++)
            {
                foreach (int ms in Together(f, AttackMs, ShieldUp(el, round == 0 ? 2000 : ShieldMs), Chase(f, e, 2.3), FireWaves(f, e), FireBolts(f, e))) yield return ms;
                foreach (int ms in ShieldUp(el, ShieldMs)) yield return ms;
                if (!Foe.Alive(e)) yield break;
                e.ForceConditionEffect(ConditionEffectIndex.Armored, true);
                for (int k = 0; k < AttackMs / 400; k++)
                {
                    f.Fire(e, 3, 252 + 18 * k, 6, 72);
                    yield return 400;
                }
                if (Foe.Alive(e)) e.ForceConditionEffect(ConditionEffectIndex.Armored, false);
            }
        }

        private static IEnumerable<int> FireWaves(Fight f, Entity e)
        {
            while (f.On)
            {
                var p = Near(e);
                if (p != null) f.Fire(e, 2, Shots.Angle(e, p) - 24, 5, 12);
                yield return 400;
            }
        }

        private static IEnumerable<int> FireBolts(Fight f, Entity e)
        {
            while (f.On)
            {
                var p = Near(e);
                if (p != null) f.Fire(e, 1, Shots.Angle(e, p), 4, 90);
                yield return 800;
            }
        }

        private static IEnumerable<int> Flames(Fight f, Entity e)
        {
            yield return 800;
            while (Foe.Alive(e))
            {
                f.Helpers.RemoveAll(h => !Foe.Alive(h));
                if (f.Helpers.Count < 3) f.Own(Flame(f, e));
                yield return 2400;
            }
        }

        private static IEnumerable<int> Flame(Fight f, Entity e)
        {
            double from = Random.NextDouble() * 360;
            var flame = Bring.By(e, "Fire Elemental Flame", e.X + 2.5 * Shots.Cos(from), e.Y + 2.5 * Shots.Sin(from));
            if (flame == null) yield break;
            f.Helpers.Add(flame);
            int age = 0, dropped = 0;
            while (Foe.Alive(flame) && age < 7200)
            {
                yield return 0;
                age += f.S.Time.thisTickTimes;
                if (age >= 200) f.Style(flame, "SetAnimBurning");
                if (Foe.Alive(e)) StepRound(flame, e.X, e.Y, 2.5, -137 * f.Seconds, 9 * f.Seconds);
                if (dropped < 6 && age >= 5000 + 400 * dropped)
                {
                    f.Fire(flame, 1, 0);
                    dropped++;
                }
            }
            Foe.Leave(flame);
        }

        private static IEnumerable<int> AirAttack(Fight f, Elemental el)
        {
            var e = el.Body;
            f.Own(Walk(f, e, f.Cx, f.Cy, 4));
            yield return 2800;
            f.Own(Clouds(f, e));
            yield return 800;
            for (int round = 0; f.On; round++)
            {
                f.Own(ShieldUp(el, round == 0 ? 1800 : ShieldMs));
                for (int k = 0; k < 12; k++)
                {
                    f.Fire(e, 0, 260 - 10 * k, 4, 90);
                    yield return 400;
                }
                foreach (int ms in ShieldUp(el, ShieldMs)) yield return ms;
                for (int k = 0; k < 13; k++)
                {
                    var p = Foe.Alive(e) ? Near(e) : null;
                    if (p != null) f.Fire(e, 2, Shots.Angle(e, p) + (k % 2 == 0 ? 180 : 0) - 18, 3, 18);
                    yield return 400;
                }
            }
        }

        private static readonly double[][] Axes = { new[] { 7.0, 0 }, new[] { 0, 7.0 }, new[] { -7.0, 0 }, new[] { 0, -7.0 } };

        private static IEnumerable<int> Clouds(Fight f, Entity e)
        {
            foreach (var a in Axes) Fx.Throw(e, Fx.Spot(f.Cx + a[0], f.Cy + a[1]), 1.6f, 0xFFC600);
            yield return 1600;
            var clouds = Axes.Select(a => Bring.By(f.Host, "Air Elemental Normal Cloud", f.Cx + a[0], f.Cy + a[1])).Where(c => c != null).ToList();
            f.Helpers.AddRange(clouds);
            yield return 200;
            foreach (var c in clouds)
            {
                f.Style(c, "SetAnimCloud");
                f.Own(Circle(f, c, () => f.Cx, () => f.Cy, 7, -32.7, 4));
            }
            yield return 200;
            while (f.On)
            {
                for (int k = 0; k < 5; k++)
                {
                    foreach (var c in clouds)
                    {
                        f.Fire(c, 0, 290 + 20 * k, 2, 180);
                        if (k == 3) f.Own(Later(400, () => Fx.Flash(c, 0.2, 3, 0xF7F70A)));
                        if (k == 4) f.Own(Later(400, () => f.S.Run(Strike(f, c.X, c.Y))));
                    }
                    yield return 800;
                }
                yield return 1000;
            }
        }

        private static IEnumerable<int> Strike(Fight f, double x, double y)
        {
            var mark = Bring.By(f.Host, "Air Elemental Lightning Strike", x, y);
            if (mark == null) yield break;
            yield return 200;
            Fx.Blast(mark, Fx.Spot(x, y), 2.5f, 125, ConditionEffectIndex.Paralyzed, 1000, 0xF7F70A, true);
            yield return 400;
            Foe.Leave(mark);
        }

        private static IEnumerable<int> EarthAttack(Fight f, Elemental el)
        {
            var e = el.Body;
            for (int round = 0; f.On; round++)
            {
                foreach (int ms in Together(f, 5000, ShieldUp(el, round == 0 ? 3000 : ShieldMs), Chase(f, e, 4), Rocks(f, e), EarthRings(f, e), EarthWaves(f, e))) yield return ms;
                foreach (int ms in ShieldUp(el, ShieldMs)) yield return ms;
                foreach (int ms in Together(f, AttackMs, Spikes(f, e), Lunges(f, e))) yield return ms;
            }
        }

        private static IEnumerable<int> EarthRings(Fight f, Entity e)
        {
            yield return 1200;
            while (f.On)
            {
                f.Fire(e, 0, 270, 8, 45);
                yield return 1000;
            }
        }

        private static IEnumerable<int> EarthWaves(Fight f, Entity e)
        {
            yield return 1200;
            while (f.On)
            {
                var p = Near(e);
                if (p != null) f.Fire(e, 3, Shots.Angle(e, p) - 15, 3, 15);
                yield return 600;
            }
        }

        private static IEnumerable<int> Rocks(Fight f, Entity e)
        {
            yield return 800;
            while (f.On)
            {
                var near = f.S.World.Players.Values.Where(p => p.IsValid() && e.Dist(p) <= 15).ToList();
                if (near.Count > 0 && Foe.Alive(e))
                {
                    var p = near[Random.Next(near.Count)];
                    f.S.Run(Rock(f, e, p.X, p.Y));
                }
                yield return 2000;
            }
        }

        private static IEnumerable<int> Rock(Fight f, Entity e, double x, double y)
        {
            Fx.ThrowObject(e, Fx.Spot(x, y), 1, f.Host.Manager.GameData.IdToObjectType["Earth Elemental Rock Throw"]);
            var target = Bring.By(f.Host, "Earth Elemental Target", x, y);
            yield return 1000;
            f.S.Run(Smash(f, "Earth Elemental Mid Smash", x, y));
            yield return 200;
            Foe.Leave(target);
            yield return 200;
            for (int i = 0; i < 8; i++) f.S.Run(Smash(f, "Earth Elemental Small Smash", x + 2 * Shots.Cos(22.5 + 45 * i), y + 2 * Shots.Sin(22.5 + 45 * i)));
        }

        private static IEnumerable<int> Smash(Fight f, string name, double x, double y)
        {
            var smash = Bring.By(f.Host, name, x, y);
            if (smash == null) yield break;
            yield return 200;
            f.Style(smash, "SetAnimSpike");
            yield return 200;
            if (Foe.Alive(smash)) Fx.Blast(smash, Fx.Spot(x, y), 1.5f, 150, ConditionEffectIndex.Bleeding, 3000, 0xFF0000, true);
            yield return 600;
            Foe.Leave(smash);
        }

        private static IEnumerable<int> Spikes(Fight f, Entity e)
        {
            while (Foe.Alive(e))
            {
                f.S.Run(Smash(f, "Earth Elemental Small Smash", e.X, e.Y));
                yield return 200;
            }
        }

        private static IEnumerable<int> Lunges(Fight f, Entity e)
        {
            yield return 400;
            while (Foe.Alive(e))
            {
                var p = Near(e);
                double a = p == null ? Random.NextDouble() * 360 : Shots.Angle(e, p);
                double x = e.X + 40 * Shots.Cos(a), y = e.Y + 40 * Shots.Sin(a);
                for (int gone = 0; gone < 800 && Foe.Alive(e); gone += f.S.Time.thisTickTimes)
                {
                    Steps.Toward(e, f.S.Time, x, y, 6);
                    yield return 0;
                }
                yield return 2400;
            }
        }

        private static IEnumerable<int> WaterAttack(Fight f, Elemental el)
        {
            var e = el.Body;
            yield return 1200;
            f.Own(Walk(f, e, f.Cx, f.Cy, 5));
            yield return 1700;
            for (int round = 0; f.On; round++)
            {
                f.Own(ShieldUp(el, round == 0 ? 2000 : ShieldMs));
                for (int left = 5000; left > 0; left -= 62)
                {
                    f.Fire(e, 0, Random.NextDouble() * 360);
                    yield return 62;
                }
                foreach (int ms in ShieldUp(el, ShieldMs)) yield return ms;
                for (int k = 0; k < AttackMs / 800; k++)
                {
                    for (int d = 0; d < 4; d++) f.Fire(e, 2, 355 + 90 * d + 10 * k, 2, 15);
                    yield return 800;
                }
            }
        }
    }

    internal class SoulblastRun : Behavior, IShootsProjectiles
    {
        internal const string CentreKey = "SoulblastCentre";
        private const double Speed = 8;

        public IEnumerable<int> ProjectileIds { get { return new[] { 0 }; } }

        private sealed class Run { public int Age; public double Radius; public int Way; public bool Flashed, Fired; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Run { Radius = 9 + Random.NextDouble(), Way = Random.Next(2) == 0 ? 1 : -1 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Run;
            var centre = Foe.Held<Tuple<double, double>>(host, CentreKey);
            if (r == null) return;
            r.Age += time.thisTickTimes;
            double tiles = Speed * time.thisTickTimes / 1000.0;
            if (centre != null && r.Age < 6500)
            {
                double a = Math.Atan2(host.Y - centre.Item2, host.X - centre.Item1) * 180 / Math.PI + r.Way * tiles / r.Radius * 180 / Math.PI;
                Steps.By(host, centre.Item1 + r.Radius * Shots.Cos(a), centre.Item2 + r.Radius * Shots.Sin(a), tiles);
            }
            if (!r.Flashed && r.Age >= 6100)
            {
                r.Flashed = true;
                Fx.Flash(host, 0.5, 1, 0xFFFFFF);
            }
            if (!r.Fired && r.Age >= 6500)
            {
                r.Fired = true;
                Shots.Aimed(host, time, 0, 1, 0, 30);
            }
            if (r.Age >= 6700) Foe.Leave(host);
        }
    }

    internal class TempleSoul : Behavior
    {
        private sealed class Run { public int Age, There; public double X, Y; public bool Said; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Run { X = host.X, Y = host.Y - 7 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Run;
            if (r == null) return;
            r.Age += time.thisTickTimes;
            if (!r.Said && r.Age >= 200)
            {
                r.Said = true;
                Fx.Say(host, "Xil! Finally, you have arrived. Deal with these maggots!", 5, "Daichi's Soul");
            }
            if (r.There == 0)
            {
                if (r.Age >= 400 && Steps.To(host, r.X, r.Y, 1.65, time.thisTickTimes)) { r.There = r.Age; host.SetPresentationStyle("SetAlt1", time); }
            }
            else if (r.Age >= r.There + 200) Foe.Leave(host);
        }
    }

    internal class XilHand : Behavior
    {
        private const int StepMs = 200, CloseAtMs = 4450;
        private static readonly string[] Open = { "SetAlt19", "SetAlt1", "SetAlt2", "SetAlt3", "SetAlt4", "SetAlt5", "SetAlt6", "" };
        private static readonly string[] Close =
        {
            "SetAlt7", "SetAlt8", "SetAlt9", "SetAlt10", "SetAlt11", "SetAlt12", "SetAlt13", "SetAlt14", "SetAlt15", "SetAlt16", "SetAlt17",
            "SetAlt18", "SetAlt4", "SetAlt3", "SetAlt2", "SetAlt1", "SetAlt19"
        };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int before = state as int? ?? 0, age = before + time.thisTickTimes;
            state = age;
            if (before < 1400 && age >= 1400) Fx.Say(host, "Daichi, you failed me. I'm not here to save you. I'm here to call in your debt.");
            if (age >= CloseAtMs)
            {
                int k = (age - CloseAtMs) / StepMs;
                if (k < Close.Length) host.SetPresentationStyle(Close[k], time);
                else Foe.Leave(host);
            }
            else if (age >= StepMs) host.SetPresentationStyle(Open[Math.Min(age / StepMs - 1, Open.Length - 1)], time);
        }
    }

    internal class CorruptedArmorBolts : Behavior, IShootsProjectiles
    {
        private sealed class Run { public int Left; public double[] Angles; }

        public IEnumerable<int> ProjectileIds { get { return new[] { 2, 3, 4 }; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Run { Left = 200, Angles = Enumerable.Range(0, 3).Select(_ => Random.NextDouble() * 360).ToArray() };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Run;
            if (r == null || (r.Left -= time.thisTickTimes) > 0) return;
            r.Left += 4000;
            if (host.HasConditionEffect(ConditionEffects.Stunned)) return;
            for (int i = 0; i < 3; i++) Shots.First(host, time, 2 + i, r.Angles[i], 2, 180);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
