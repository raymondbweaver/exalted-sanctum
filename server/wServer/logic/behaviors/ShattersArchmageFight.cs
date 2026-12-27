using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal partial class ShattersArchmageFight : Behavior, IShootsProjectiles
    {
        internal const string AttackKey = "ShattersArchmageAttack";
        private const string FirePortal = "shtrs Fire Portal 2", IcePortal = "shtrs Ice Portal 2", Sphere = "shtrs Ice Shield 2",
            Bomb = "shtrs Firebomb";
        private static readonly string[] Birds = { "shtrs Inferno", "shtrs Blizzard" };
        private static readonly string[] Generators = { "Shatters Generator TL", "Shatters Generator TR", "Shatters Generator BL", "Shatters Generator BR" };
        private static readonly double[] Gates = { 0.7, 0.4, 0.1 };
        private const uint Orange = 0xffff8000, Blue = 0xff40a0ff;
        private const double Edge = 10;
        private const int ChargeMs = 3000, StaggerMs = 20000, GraceMs = 3000;
        private const double CastleEast = 230;

        public IEnumerable<int> ProjectileIds { get { return Enumerable.Range(0, 81).Where(i => i != 79); } }

        internal sealed class Bird
        {
            public Enemy E;
            public int Saved;
            public bool Vulnerable, Fires, Down;
            public double Angle;
        }

        internal sealed class Fight
        {
            public BossScript S;
            public BossScript.Routine Main;
            public double X, Y;
            public bool Shield = true;
            public readonly bool[] Fire = new bool[3];
            public readonly bool[] Sealed = new bool[3];
            public readonly Enemy[] Gen = new Enemy[3];
            public readonly Bird[] Birds = { new Bird(), new Bird() };
            public readonly Dictionary<string, int> Last = new Dictionary<string, int>();
            public readonly List<BossScript.Routine> Parts = new List<BossScript.Routine>();
            public readonly List<Entity> Helpers = new List<Entity>();
            public int Stage;
            public int Element;
            public bool Nuke, Vertical;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var s = new BossScript((Enemy) e.Host);
                s.Say("Im…impossible.");
                s.Say("Wait, there’s still time! I JUST NEED MORE POWER! WAIT!");
                s.Tint(0, 0, 1);
                object o;
                if (e.Host.StateStorage.TryGetValue(typeof(ShattersArchmageFight), out o)) CleanUp((Fight) o);
            };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { S = new BossScript((Enemy) host), X = host.X, Y = host.Y };
            state = f;
            host.StateStorage[typeof(ShattersArchmageFight)] = f;
            host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
            f.Main = f.S.Run(Whole(f));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            if (f == null) return;
            f.S.Tick(time);
            if (host.Owner == null) return;
            if (host.HasConditionEffect(ConditionEffects.Invulnerable) != f.Shield) f.S.Cond(ConditionEffectIndex.Invulnerable, f.Shield);
        }

        internal static bool Force(Entity host, string attack)
        {
            object o;
            if (!host.StateStorage.TryGetValue(typeof(ShattersArchmageFight), out o)) return false;
            var f = (Fight) o;
            if (f.Gen[0] == null) return false;
            bool finale = attack == "finalefire" || attack == "finaleice";
            if (!finale && !Lines.ContainsKey(attack)) return false;
            f.S.Stop(f.Main);
            EndAttack(f);
            foreach (var b in f.Birds) Dismiss(b);
            f.S.Tint(0, 0, 1);
            if (f.Stage < 3) Floor(f);
            if (finale) f.Main = f.S.Run(Finale(f, attack == "finalefire" ? 0 : 1));
            else f.Main = f.S.Run(One(f, attack).Concat(Rest(f)));
            return true;
        }

        private static IEnumerable<int> Whole(Fight f)
        {
            var s = f.S;
            while (s.Nearest(12) == null) yield return 200;
            foreach (var p in s.World.Players.Values.Where(p => p.IsValid() && p.X < CastleEast && s.Host.Dist(p) > 14).ToList())
                p.ServerTeleport((float) f.X - 6, (float) f.Y);
            var spots = new[] { new[] { -4, -6.5 }, new[] { 4, -6.5 }, new[] { -4, 6.5 }, new[] { 4, 6.5 } };
            int left = s.Random.Next(4);
            for (int i = 0, n = 0; i < 4; i++)
            {
                if (i == left) continue;
                f.Gen[n] = (Enemy) LibraryShots.Spawn(s.Host, Generators[i], f.X + spots[i][0], f.Y + spots[i][1]);
                f.Gen[n++].ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
            }
            s.Say("Eheh…heh…eheheheheh! Oh, it must have taken you quite some power to bring me back here!");
            yield return 4000;
            s.Say("But if you got yourself here…then that spiteful doorman has dropped his post! SPLENDID!");
            yield return 4000;
            s.Say("Yes yes, that is just grand! Allow me to show my thanks. After all, you’ve already brought me the tools.");
            yield return 3000;
            foreach (var ms in Rest(f)) yield return ms;
        }

        private static IEnumerable<int> Rest(Fight f)
        {
            while (f.S.World != null && f.Stage < 3)
            {
                Floor(f);
                if (AtGate(f)) { foreach (var ms in GeneratorPhase(f)) yield return ms; continue; }
                foreach (var ms in Charge(f)) yield return ms;
                foreach (var ms in One(f, Choose(f))) yield return ms;
            }
            if (f.S.World == null) yield break;
            foreach (var ms in LastBirds(f)) yield return ms;
            foreach (var ms in Finale(f, Majority(f) == 0 ? 0 : 1)) yield return ms;
        }

        private static void Floor(Fight f) { f.S.Host.HpFloor = Math.Max(1, (int) (f.S.Host.MaxHP * Gates[f.Stage])); }
        private static bool AtGate(Fight f) { return f.S.Host.HP <= f.S.Host.HpFloor; }
        private static int Majority(Fight f) { return f.Fire.Count(x => x) >= 2 ? 0 : 1; }
        private static void Name(Fight f, string name) { f.S.Host.StateStorage[AttackKey] = name; }

        private static readonly string[] ChargeLines =
        {
            "Ahhhhh yes…let’s see what fate chose for you.", "Stay put now, you’ll love this next spell!", "Now, what shall I conjure up with this?",
            "Eeeheheheheh! It has been too long since I’ve felt this!", "You’ll find that it was…unwise…to wake me.",
            "Ohh yes, this will more than suffice.", "Hmm, how best to end this…", "Yesss…more, MORE!"
        };

        private static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            { "fm1", "Firos Xiflis’TOh Dristatiks Quantinoftus!" }, { "fm2", "Firos Xiflis’TOh Gantsualo Quantinoftus!" },
            { "fn1", "Firos Xiflis’TOh Wavunwavun Quantinoftus!" }, { "fn2", "Firos Xiflis’TOh Pridigioc Quantinoftus!" },
            { "im1", "Toahc Xifls’TOh Rigroatah Qualtinoc!" }, { "im2", "Toahc Xifls’TOh Puroktis Qualtinoc!" },
            { "in1", "Toahc Xifls’TOh Nohsdrol Qualtinoc!" }, { "in2", "Toahc Xifls’TOh Merilmeril Qualtinoc!" }
        };

        private static IEnumerable<int> Charge(Fight f)
        {
            f.Shield = true;
            Name(f, "charge");
            for (int i = 0; i < 3; i++)
            {
                if (!f.Sealed[i]) f.Fire[i] = f.S.Random.Next(2) == 0;
                if (f.Gen[i]?.Owner != null) LibraryShots.Flash(f.Gen[i], 0.5f, 6, f.Fire[i] ? Orange : Blue);
            }
            LibraryShots.Flash(f.S.Host, 0.5f, 6, Majority(f) == 0 ? Orange : Blue);
            f.S.Say(ChargeLines[f.S.Random.Next(ChargeLines.Length)]);
            yield return ChargeMs;
        }

        private static string Choose(Fight f)
        {
            int fire = f.Fire.Count(x => x);
            string set = (fire >= 2 ? "f" : "i") + (fire % 3 == 0 ? "n" : "m");
            int last;
            int next = f.Last.TryGetValue(set, out last) ? 3 - last : f.S.Random.Next(1, 3);
            f.Last[set] = next;
            return set + next;
        }

        private static IEnumerable<int> One(Fight f, string name)
        {
            var s = f.S;
            f.Element = name[0] == 'f' ? 0 : 1;
            f.Nuke = name[1] == 'n';
            Name(f, name);
            s.Say(Lines[name]);
            var up = new List<Bird>();
            if (f.Stage >= 1) up.Add(Summon(f, f.Element));
            if (f.Stage >= 2) up.Add(Summon(f, 1 - f.Element));
            if (f.Stage >= 1)
            {
                if (up.Count == 1) s.Say(f.Element == 0 ? "Inferno, incinerate them!" : "Freeze the life from our guests, Blizzard!");
                else s.Say("Inferno, Blizzard, to me!");
                up[0].E.ForceConditionEffect(ConditionEffectIndex.Armored, f.Nuke);
                if (up.Count == 2)
                    up[1].E.ForceConditionEffect(f.Nuke ? ConditionEffectIndex.ArmorBroken : ConditionEffectIndex.Exposed, true);
            }
            f.Shield = up.Count > 0;
            int start = s.Host.HP;
            bool felled = false;
            var main = Part(f, Attack(f, name));
            while (!main.Done && !felled && !AtGate(f) && (f.Shield || start - s.Host.HP < s.Host.MaxHP / 10))
            {
                yield return 0;
                if (up.Count > 0) felled = up.Count(b => !IsDown(b)) == 0;
            }
            EndAttack(f);
            if (felled) foreach (var ms in Stagger(f, up)) yield return ms;
            f.Shield = true;
            foreach (var b in up) Dismiss(b);
        }

        private static IEnumerable<int> Stagger(Fight f, List<Bird> up)
        {
            var s = f.S;
            Name(f, "stagger");
            s.Say("…");
            yield return GraceMs;
            for (int i = 0; i < up.Count; i++)
            {
                int element = Array.IndexOf(f.Birds, up[i]);
                Dismiss(up[i]);
                up[i].Saved = 0;
                Summon(f, element).Vulnerable = false;
                Part(f, Guard(f, up[i], element, i * 180, up.Count));
            }
            f.Shield = false;
            int start = s.Host.HP;
            for (int t = 0; t < StaggerMs && start - s.Host.HP < s.Host.MaxHP * 0.15 && !AtGate(f); t += s.Time.thisTickTimes) yield return 0;
            EndAttack(f);
            foreach (var b in up) { Dismiss(b); b.Saved = 0; }
        }

        private static readonly string[][] GeneratorLines =
        {
            new[] { "Oooh, admirable indeed! You’ve put up more fight than those pompous lords ever did. Let’s put that to good use…", "BEHOLD! Your new place in my king’s forces!" },
            new[] { "Hmph, you would have made a more competent force than the royal guard!", "But it’s never too late to change that, wouldn’t you say?" },
            new[] { "You have far overstayed your welcome! My master can wait no longer…", "My lord, these souls are yours to reap! COME TO ME!" }
        };
        private static readonly string[] SealedLines =
        {
            "You…you impetuous oaf, you sealed the generator! Fine then, let us do this the slow way…",
            "You really are dragging this out, you know. So much for making it painless! Eheheeeeh!", "NO!"
        };

        private static IEnumerable<int> GeneratorPhase(Fight f)
        {
            var s = f.S;
            f.Shield = true;
            Name(f, "generators");
            foreach (var line in GeneratorLines[f.Stage]) s.Say(line);
            s.Tint(45, 0, 1);
            for (int i = 0; i < 2; i++)
            {
                if (f.Stage == 0 || (f.Stage == 1 && i != f.Element)) continue;
                Summon(f, i).Vulnerable = false;
                Part(f, Harass(f, f.Birds[i], i));
            }
            var open = Enumerable.Range(0, 3).Where(i => !f.Sealed[i]).ToList();
            foreach (var i in open) f.Gen[i].ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
            Part(f, GeneratorShots(f, open));
            Part(f, Afflict(f));
            while (open.All(i => f.Gen[i].Owner != null && f.Gen[i].HP > 1)) yield return 0;
            int lost = open.First(i => f.Gen[i].Owner == null || f.Gen[i].HP <= 1);
            f.Sealed[lost] = true;
            if (f.Gen[lost].Owner != null) s.World.LeaveWorld(f.Gen[lost]);
            EndAttack(f);
            foreach (var b in f.Birds) Dismiss(b);
            foreach (var i in open.Where(i => i != lost && f.Gen[i].Owner != null)) f.Gen[i].ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
            s.Tint(0, 0, 1);
            s.Say(SealedLines[f.Stage]);
            f.Stage++;
            yield return 3000;
        }

        private static IEnumerable<int> GeneratorShots(Fight f, List<int> open)
        {
            for (int n = 0; f.S.World != null; n++)
            {
                foreach (var i in open)
                    if (f.Gen[i].Owner != null) RingFrom(f, f.Gen[i], (n + i) % 2, 12, n * 15);
                yield return 1500;
            }
        }

        private static IEnumerable<int> Afflict(Fight f)
        {
            while (f.S.World != null)
            {
                foreach (var p in f.S.World.Players.Values.Where(p => p.IsValid() && f.S.Host.Dist(p) < 40))
                {
                    p.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Sick, DurationMS = 1000 });
                    p.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Bleeding, DurationMS = 1000 });
                }
                yield return 500;
            }
        }

        private static IEnumerable<int> LastBirds(Fight f)
        {
            var s = f.S;
            f.Shield = true;
            s.Host.HpFloor = 0;
            Name(f, "birds");
            s.Say("I leave the rest to you, my undying hosts. Time is short!");
            s.Host.HP = Math.Max(s.Host.HP, s.Host.MaxHP / 5);
            s.Host.UpdateCount++;
            int major = Majority(f), first = 1 - major;
            foreach (var b in f.Birds) b.Saved = 0;
            Summon(f, major).Vulnerable = false;
            var close = Part(f, Attend(f, f.Birds[major], major));
            var bird = Summon(f, first);
            Part(f, Chase(f, bird, first, false));
            while (!IsDown(bird)) yield return 0;
            Dismiss(bird);
            s.Stop(close);
            bird = f.Birds[major];
            bird.Vulnerable = true;
            bird.E.ForceConditionEffect(ConditionEffectIndex.Armored, true);
            Part(f, Chase(f, bird, major, true));
            while (!IsDown(bird)) yield return 0;
            EndAttack(f);
            Dismiss(bird);
        }

        private static IEnumerable<int> Finale(Fight f, int element)
        {
            var s = f.S;
            s.Host.HpFloor = 0;
            f.Stage = 3;
            Name(f, element == 0 ? "finalefire" : "finaleice");
            s.Say("That’s IT! You brought this fate upon yourselves!");
            f.Shield = true;
            if (element == 0) FireFinale(f); else IceFinale(f);
            yield return 10000;
            f.Shield = false;
            s.Cond(ConditionEffectIndex.Armored, true);
            yield return 10000;
            s.Cond(ConditionEffectIndex.Armored, false);
            while (s.World != null) yield return 1000;
        }

        private static Bird Summon(Fight f, int element)
        {
            var b = f.Birds[element];
            Dismiss(b);
            b.Angle = f.S.Random.Next(360);
            b.E = (Enemy) LibraryShots.Spawn(f.S.Host, Birds[element], f.X + 8 * Math.Cos(Rad(b.Angle)), f.Y + 8 * Math.Sin(Rad(b.Angle)));
            if (b.Saved > 1) b.E.HP = Math.Min(b.Saved, b.E.MaxHP);
            b.E.HpFloor = 1;
            b.Vulnerable = true;
            b.Fires = b.Down = false;
            f.S.Run(Fly(f, b, b.E));
            return b;
        }

        private static bool IsDown(Bird b)
        {
            if (!b.Down && (b.E?.Owner == null || b.E.HP <= 1))
            {
                b.Down = true;
                b.Saved = 0;
                b.Vulnerable = false;
            }
            return b.Down;
        }

        private static void Dismiss(Bird b)
        {
            if (b.E == null) return;
            b.Saved = b.Down || b.E.Owner == null ? 0 : b.E.HP;
            b.E.Owner?.LeaveWorld(b.E);
            b.E = null;
        }

        private static IEnumerable<int> Fly(Fight f, Bird b, Enemy e)
        {
            while (e.Owner != null && b.E == e)
            {
                bool shield = !b.Vulnerable;
                if (e.HasConditionEffect(ConditionEffects.Invulnerable) != shield) e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, shield);
                if (!b.Fires && !b.Down) Circle(f, b, 8, 35);
                yield return 0;
            }
        }

        private static void Circle(Fight f, Bird b, double radius, double degrees)
        {
            b.Angle += degrees * f.S.Time.thisTickTimes / 1000;
            Place(b.E, f.X + radius * Math.Cos(Rad(b.Angle)), f.Y + radius * Math.Sin(Rad(b.Angle)));
        }

        private static void Place(Entity e, double x, double y)
        {
            if (e?.Owner == null) return;
            e.Move((float) x, (float) y);
            e.UpdateCount++;
        }

        private static double Rad(double degrees) { return degrees * Math.PI / 180; }

        private static void EndAttack(Fight f)
        {
            foreach (var r in f.Parts) f.S.Stop(r);
            f.Parts.Clear();
            foreach (var e in f.Helpers) e.Owner?.LeaveWorld(e);
            f.Helpers.Clear();
            f.S.Cond(ConditionEffectIndex.Armored, false);
        }

        private static void CleanUp(Fight f)
        {
            EndAttack(f);
            foreach (var b in f.Birds) Dismiss(b);
            foreach (var g in f.Gen) g?.Owner?.LeaveWorld(g);
        }

        private static BossScript.Routine Part(Fight f, IEnumerable<int> steps)
        {
            var r = f.S.Run(steps);
            f.Parts.Add(r);
            return r;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
