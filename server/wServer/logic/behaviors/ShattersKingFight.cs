using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal partial class ShattersKingFight : Behavior, IShootsProjectiles
    {
        internal const string AttackKey = "ShattersKingAttack";
        private const string Eye = "Shatters King Fragment", Avatar = "Shatters Shade Avatar", Soul = "shtrs Lava Souls",
            Crown = "shtrs The Cursed Crown", Tendril = "Shatters King Tendril";
        private const double Reach = 14;
        private const int AttackMs = 25000, CrownMs = 15000, WakeRange = 14, Eyes = 12, Souls = 12;
        private const double Speed = 4;

        public IEnumerable<int> ProjectileIds { get { return Enumerable.Range(0, 168).Where(i => i < 90 || i > 99); } }

        internal sealed class Fight
        {
            public BossScript S;
            public BossScript.Routine Main;
            public double X, Y;
            public bool Shield = true, Accursed, Patience, Running;
            public string Last, Stance;
            public double PatienceAt;
            public readonly HashSet<string> Taunted = new HashSet<string>();
            public readonly List<BossScript.Routine> Parts = new List<BossScript.Routine>();
            public readonly List<BossScript.Routine> StanceParts = new List<BossScript.Routine>();
            public readonly List<Entity> Helpers = new List<Entity>();
            public readonly Entity[] Shades = new Entity[4];
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                object o;
                if (e.Host.StateStorage.TryGetValue(typeof(ShattersKingFight), out o)) CleanUp((Fight) o);
            };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { S = new BossScript((Enemy) host), X = host.X, Y = host.Y, PatienceAt = 0.3 + Random.NextDouble() * 0.1 };
            state = f;
            host.StateStorage[typeof(ShattersKingFight)] = f;
            host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
            f.Main = f.S.Run(Whole(f));
            f.S.Run(Door(f));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            if (f == null) return;
            f.S.Tick(time);
            if (host.Owner == null) return;
            if (host.HasConditionEffect(ConditionEffects.Invulnerable) != f.Shield) f.S.Cond(ConditionEffectIndex.Invulnerable, f.Shield);
        }

        internal static bool Force(Entity host, string words)
        {
            object o;
            if (!host.StateStorage.TryGetValue(typeof(ShattersKingFight), out o)) return false;
            var f = (Fight) o;
            var w = words.Split(' ');
            string name = w[0], stance = w.Length > 1 ? w[1] : null;
            bool floor = FloorLines.ContainsKey(name), accursed = AccursedLines.ContainsKey(name);
            if (!f.Running || (!floor && !accursed && name != "eyes" && name != "patience" && name != "death")) return false;
            if (stance != null && (!floor || !Stances.Contains(stance))) return false;
            f.S.Stop(f.Main);
            EndAttack(f);
            f.S.Tint(0, 0, 1);
            f.Stance = stance;
            if (name == "death") { f.Main = f.S.Run(Death(f)); return true; }
            if (name == "eyes") { f.Main = f.S.Run(Skulls(f).Concat(Second(f))); return true; }
            f.S.Host.HpFloor = floor ? Math.Max(1, f.S.Host.MaxHP / 2) : 1;
            if (floor) { f.Main = f.S.Run(Floor(f, name).Concat(First(f)).Concat(Skulls(f)).Concat(Second(f))); return true; }
            if (!f.Accursed) Curse(f);
            f.Main = f.S.Run((name == "patience" ? Patience(f) : One(f, name)).Concat(Second(f)));
            return true;
        }

        private static IEnumerable<int> Whole(Fight f)
        {
            var s = f.S;
            while (s.Nearest(WakeRange) == null) yield return 200;
            var room = s.World as Shatters;
            if (room != null) { f.X = Shatters.ThroneX; f.Y = Shatters.ThroneY; }
            f.Running = true;
            Name(f, "wake");
            s.Say("So my path to the realm has been revealed at last…");
            foreach (var ms in s.MoveTo(f.X, f.Y, Speed)) yield return ms;
            yield return 2000;
            s.Say("You have made a grave mistake coming here. I shall erase those who stand against the crown, and take my proper place.");
            yield return 4000;
            s.Say("Still you would challenge me? …Very well. Let us make this quick.");
            yield return 3000;
            foreach (var ms in First(f).Concat(Skulls(f)).Concat(Second(f))) yield return ms;
        }

        private static IEnumerable<int> First(Fight f)
        {
            f.S.Host.HpFloor = Math.Max(1, f.S.Host.MaxHP / 2);
            while (f.S.World != null && f.S.Host.HP > f.S.Host.HpFloor)
                foreach (var ms in Floor(f, Other(f, FloorLines.Keys))) yield return ms;
        }

        private static IEnumerable<int> Second(Fight f)
        {
            var s = f.S;
            s.Host.HpFloor = 1;
            if (!f.Accursed)
            {
                Name(f, "curse");
                s.Say("Drown, and be swallowed by those who have failed before!");
                Pose(f, "SetAnimClone");
                yield return 3000;
                Curse(f);
                yield return 1500;
            }
            while (s.World != null)
            {
                if (!f.Patience && s.Hp <= f.PatienceAt) foreach (var ms in Patience(f)) yield return ms;
                else if (s.Host.HP <= 1) break;
                else foreach (var ms in One(f, Other(f, AccursedLines.Keys))) yield return ms;
            }
            foreach (var ms in Death(f)) yield return ms;
        }

        private static string Other(Fight f, IEnumerable<string> names)
        {
            var pick = names.Where(n => n != f.Last).ToList();
            return pick[f.S.Random.Next(pick.Count)];
        }

        private static void Name(Fight f, string name) { f.S.Host.StateStorage[AttackKey] = name; }
        private static void Pose(Fight f, string style) { f.S.Host.SetPresentationStyle(style, f.S.Time); }

        private static IEnumerable<int> Hold(Fight f, int ms, bool toTheEnd)
        {
            var host = f.S.Host;
            int start = host.HP;
            f.Shield = false;
            for (int t = 0; t < ms && f.S.World != null && host.HP > host.HpFloor; t += f.S.Time.thisTickTimes)
            {
                if (start - host.HP >= host.MaxHP / 10)
                {
                    if (!toTheEnd) break;
                    f.Shield = true;
                }
                yield return 0;
            }
            f.Shield = true;
            EndAttack(f);
        }

        private static IEnumerable<int> Door(Fight f)
        {
            while (f.S.World != null)
            {
                var room = f.S.World as Shatters;
                if (room == null) yield break;
                room.SealThroneRoom(f.Running && room.Players.Values.Any(p => p.IsValid() && Shatters.InThroneRoom(p)));
                yield return 1000;
            }
        }

        private static IEnumerable<int> Skulls(Fight f)
        {
            var s = f.S;
            f.Shield = true;
            EndAttack(f);
            Name(f, "eyes");
            s.Say("TRAITOR! FIEND! I treat him as though he were my…own……?");
            Pose(f, "SetAnimIntermission");
            foreach (var ms in s.MoveTo(f.X, f.Y - Reach + 1, Speed * 2)) yield return ms;
            s.Say("ENOUGH! I…I shall not deign to let you vagrants provoke me further!");
            yield return 2500;
            Pose(f, null);
            s.Host.AltTextureIndex = 2;
            s.Host.UpdateCount++;
            s.Tint(45, 0, 1);
            (s.World as Shatters)?.FloodThroneRoom(true);
            var eyes = new List<Entity>();
            for (int i = 0; i < Eyes; i++)
            {
                var e = Help(f, Eye, 0, 0);
                eyes.Add(e);
                Part(f, EyeFlight(f, e, i));
            }
            Part(f, AvatarHunt(f));
            Part(f, SoulTide(f));
            while (eyes.Any(e => e.Owner != null)) yield return 0;
            EndAttack(f);
            (s.World as Shatters)?.FloodThroneRoom(false);
            s.Tint(0, 0, 1);
            s.Host.AltTextureIndex = 0;
            s.Host.UpdateCount++;
            yield return 2000;
        }

        private static IEnumerable<int> EyeFlight(Fight f, Entity e, int n)
        {
            bool circles = n % 3 != 2;
            for (int t = f.S.Random.Next(1500); e.Owner != null; t += f.S.Time.thisTickTimes)
            {
                double a = n * 360.0 / Eyes + t * 0.03;
                if (circles) Place(e, f.X + 10 * Cos(a), f.Y + 10 * Sin(a));
                else
                {
                    double way = 5 * Sin(t * 0.09), side = n / 3 * 90;
                    Place(e, f.X + 6 * Cos(side) - way * Sin(side), f.Y + 6 * Sin(side) + way * Cos(side));
                }
                if (Due(f, t, 1800)) f.S.ShotFrom(e, 1, e.X, e.Y, ToPlayer(f, e));
                if (Due(f, t, 3500)) RingFrom(f, e, 0, 5, t / 50.0);
                yield return 0;
            }
        }

        private static IEnumerable<int> AvatarHunt(Fight f)
        {
            var e = Help(f, Avatar, 0, 0);
            e.SetPresentationStyle("SetAnimSpawn", f.S.Time);
            yield return 1500;
            e.SetPresentationStyle("SetAnimIdle", f.S.Time);
            for (int t = 0; e.Owner != null; t += f.S.Time.thisTickTimes)
            {
                var p = Closest(f, e);
                bool lunge = t % 7000 > 6200;
                if (p != null && (lunge || e.Dist(p) > 2)) Step(f, e, p.X, p.Y, lunge ? 12 : 2.5);
                if (Due(f, t, 1500)) f.S.ShotFrom(e, 1, e.X, e.Y, ToPlayer(f, e), 5, 12);
                if (Due(f, t, 4000)) RingFrom(f, e, t / 4000 % 3 == 0 ? 0 : t / 4000 % 3 == 1 ? 2 : 3, 12, t / 40.0);
                yield return 0;
            }
        }

        private static IEnumerable<int> SoulTide(Fight f)
        {
            while (f.S.World != null)
            {
                f.Helpers.RemoveAll(e => e.Owner == null);
                if (f.Helpers.Count(e => e.ObjectDesc.ObjectId == Soul) < Souls)
                {
                    double along = f.S.Random.NextDouble() * 2 * Reach - Reach, side = f.S.Random.Next(4) * 90;
                    var e = Help(f, Soul, Reach * Cos(side) - along * Sin(side), Reach * Sin(side) + along * Cos(side));
                    e.Size = 100;
                    Part(f, SoulRush(f, e));
                }
                yield return 700;
            }
        }

        private static IEnumerable<int> SoulRush(Fight f, Entity e)
        {
            while (e.Owner != null)
            {
                var p = Closest(f, e);
                if (p != null)
                {
                    if (e.Dist(p) < 1)
                    {
                        RingFrom(f, e, 0, 8, 0);
                        yield return 100;
                        e.Owner?.LeaveWorld(e);
                        yield break;
                    }
                    Step(f, e, p.X, p.Y, 4);
                }
                yield return 0;
            }
        }

        private static IEnumerable<int> Death(Fight f)
        {
            var s = f.S;
            f.Shield = true;
            EndAttack(f);
            for (int i = 0; i < 4; i++) Remove(ref f.Shades[i]);
            Name(f, "death");
            s.Say("Impossible…");
            Pose(f, "SetAnimShake");
            foreach (var ms in s.MoveTo(f.X, f.Y - Reach + 1, Speed * 2)) yield return ms;
            s.Say("IMPOSSIBLE!!!");
            s.Host.HP = Math.Max(s.Host.HP, s.Host.MaxHP * 15 / 100);
            s.Host.UpdateCount++;
            yield return 2500;
            bool alone = s.World.Players.Values.Count(p => p.IsValid()) == 1;
            s.Say("This is not the fate they promised! To be vanquished by " + (alone ? "this…WORM?!" : "such…WORMS?!"));
            yield return 3500;
            s.Say("You who covet the crown, who seek to match MY eminence without relent, and possess the impudence to believe yourselves WORTHIER…tell me.");
            yield return 4000;
            s.Say("…Do you truly think your end will be any different?");
            Pose(f, "SetAnimOutro");
            yield return 3000;
            Pose(f, null);
            s.Host.AltTextureIndex = 2;
            s.Host.UpdateCount++;
            Name(f, "crown");
            var crown = Help(f, Crown, 0, -Reach + 1);
            for (int t = 0; t < CrownMs && crown.Owner != null; t += s.Time.thisTickTimes) yield return 0;
            s.Host.HpFloor = 0;
            s.Host.Death(s.Time);
        }

        private static double Cos(double degrees) { return Math.Cos(degrees * Math.PI / 180); }
        private static double Sin(double degrees) { return Math.Sin(degrees * Math.PI / 180); }

        private static bool Due(Fight f, int t, int period) { return t / period != (t - f.S.Time.thisTickTimes) / period || t == 0; }

        private static Entity Help(Fight f, string name, double dx, double dy)
        {
            var e = LibraryShots.Spawn(f.S.Host, name, f.X + dx, f.Y + dy);
            f.Helpers.Add(e);
            return e;
        }

        private static Player Closest(Fight f, Entity from)
        {
            return f.S.World?.Players.Values.Where(p => p.IsValid() && from.Dist(p) < 40).OrderBy(p => from.Dist(p)).FirstOrDefault();
        }

        private static double ToPlayer(Fight f, Entity from)
        {
            var p = Closest(f, from);
            return p == null ? 90 : Math.Atan2(p.Y - from.Y, p.X - from.X) * 180 / Math.PI;
        }

        private static double Inward(Fight f, Entity e) { return Math.Atan2(f.Y - e.Y, f.X - e.X) * 180 / Math.PI; }

        private static void RingFrom(Fight f, Entity e, int id, int count, double first)
        {
            f.S.ShotFrom(e, id, e.X, e.Y, first + 180.0 - 180.0 / count, count, 360.0 / count);
        }

        private static void Place(Entity e, double x, double y)
        {
            if (e?.Owner == null) return;
            e.Move((float) x, (float) y);
            e.UpdateCount++;
        }

        private static bool Step(Fight f, Entity e, double x, double y, double speed)
        {
            return ShaitanFight.MoveTo(e, (float) x, (float) y, speed, f.S.Time.thisTickTimes);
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

        private static BossScript.Routine Part(Fight f, IEnumerable<int> steps)
        {
            var r = f.S.Run(steps);
            f.Parts.Add(r);
            return r;
        }

        private static void Remove(ref Entity e)
        {
            e?.Owner?.LeaveWorld(e);
            e = null;
        }

        private static void EndStance(Fight f)
        {
            foreach (var r in f.StanceParts) f.S.Stop(r);
            f.StanceParts.Clear();
        }

        private static void EndAttack(Fight f)
        {
            EndStance(f);
            foreach (var r in f.Parts) f.S.Stop(r);
            f.Parts.Clear();
            foreach (var e in f.Helpers) e.Owner?.LeaveWorld(e);
            f.Helpers.Clear();
            if (f.S.Host.AltTextureIndex != 0)
            {
                f.S.Host.AltTextureIndex = 0;
                f.S.Host.UpdateCount++;
                (f.S.World as Shatters)?.FloodThroneRoom(false);
            }
        }

        private static void CleanUp(Fight f)
        {
            var room = f.S.World as Shatters;
            f.S.Tint(0, 0, 1);
            EndAttack(f);
            for (int i = 0; i < 4; i++) Remove(ref f.Shades[i]);
            room?.FloodThroneRoom(false);
            room?.SealThroneRoom(false);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
