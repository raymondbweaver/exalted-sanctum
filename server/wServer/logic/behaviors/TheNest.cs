using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal static class NestFire
    {
        internal static Random Rand => wServer.logic.Behavior.Random;

        internal static readonly HashSet<string> PhasedIds = new HashSet<string>
        {
            "EH Small Bees", "EH Fat Bees", "EH Red Fat Bees", "EH Blue Fat Bees", "EH Queen Blue Bees", "EH Queen Yellow Bees",
            "EH Blue Maggots", "EH Red Maggots", "EH Yellow Maggots", "EH Mini Hive",
            "EH Secret Fat Bees", "EH Secret Red Fat Bees", "EH Secret Blue Fat Bees",
        };

        internal static void Fan(Entity host, RealmTime time, int id, double centre, int count, double gap, bool turning = false)
        {
            LibraryShots.Fire(host, id, host.X, host.Y, centre, time, count, gap, turning: turning);
        }

        internal static Entity Nearest(Entity host, double range)
        {
            return host.GetNearestEntity(range, null);
        }

        internal static double Aimed(Entity host, RealmTime time, int id, int count, double gap, double range = 20)
        {
            var p = Nearest(host, range);
            if (p == null) return double.NaN;
            double a = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            Fan(host, time, id, a, count, gap);
            return a;
        }

        internal static void Bomb(Entity host, double x, double y, uint color, float radius, int damage, ConditionEffectIndex effect, int effectMs,
            bool pierce = false, int flightMs = 1600)
        {
            World w = host.Owner;
            if (w == null) return;
            var target = new Position { X = (float)x, Y = (float)y };
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, Color = new ARGB(color), TargetId = host.Id, PosA = target,
                PosB = new Position { X = host.X, Y = host.Y }, Duration = flightMs / 1000f
            }, null);
            ushort origin = host.ObjectType;
            Entity thrower = host;
            w.Timers.Add(new WorldTimer(flightMs, (world, t) =>
            {
                if (world == null) return;
                world.BroadcastPacket(new AOEPacket
                {
                    Position = target, Radius = radius, Damage = (ushort)damage, Effects = effect, EffectDuration = effectMs / 1000f,
                    OriginType = origin, Color = (int)(color & 0xFFFFFF), ArmorPierce = pierce
                }, null);
                world.FoesAOE(target, radius, p =>
                {
                    p.Damage(damage, thrower as Character, pierce);
                    (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
                });
            }));
        }

        internal static void Toss(Entity host, string name, double x, double y, int flightMs = 1600)
        {
            World w = host.Owner;
            if (w == null) return;
            ushort type = host.Manager.GameData.IdToObjectType[name];
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, Color = new ARGB(type), TargetId = host.Id, PosA = new Position { X = (float)x, Y = (float)y },
                PosB = new Position { X = host.X, Y = host.Y }, Duration = flightMs / 1000f
            }, null);
            w.Timers.Add(new WorldTimer(flightMs, (world, t) =>
            {
                if (world == null) return;
                Make(world, name, x, y);
            }));
        }

        internal static Entity Make(World w, string name, double x, double y)
        {
            Entity e = Entity.Resolve(w.Manager, name);
            e.Move((float)x, (float)y);
            w.EnterWorld(e);
            return e;
        }

        internal static void Flash(Entity host, uint color, double period, int repeats)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, PosA = new Position { X = (float)period, Y = repeats }, TargetId = host.Id,
                Color = new ARGB(0xff000000 | color)
            }, null);
        }

        internal static void Say(Entity host, string name, string text, int bubble)
        {
            host.Owner?.BroadcastPacket(new TextPacket
            {
                Name = "#" + name, ObjectId = host.Id, Stars = -1, BubbleTime = (byte)bubble, Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        internal static void On(Entity host, ConditionEffectIndex effect, bool on)
        {
            host.ForceConditionEffect(effect, on);
        }

        internal static void Heal(Entity host, int amount)
        {
            var e = host as Enemy;
            if (e == null || amount <= 0) return;
            e.HP = Math.Min(e.MaxHP, e.HP + amount);
            e.UpdateCount++;
            host.Owner?.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = host.Id, Color = new ARGB(0xffffffff) }, null);
        }

        internal static double Share(Entity host)
        {
            var e = host as Enemy;
            return e == null || e.MaxHP <= 0 ? 1 : (double)e.HP / e.MaxHP;
        }

        internal static void Toward(Entity host, RealmTime time, double x, double y, double speed)
        {
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = speed * time.thisTickTimes / 1000.0;
            if (d < 0.01) return;
            if (d <= step) host.ValidateAndMove((float)x, (float)y);
            else host.ValidateAndMove((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
            host.UpdateCount++;
        }

        internal static void Log(string text)
        {
        }
    }

    internal sealed class NestRhythm
    {
        private readonly int period;
        private readonly Action<int> act;
        private int next, count;

        public NestRhythm(int start, int period, Action<int> act)
        {
            this.period = period;
            this.act = act;
            next = start;
        }

        public void Run(int ms)
        {
            while (ms >= next && (period > 0 || count == 0))
            {
                act(count++);
                if (period <= 0) { next = int.MaxValue; break; }
                next += period;
            }
        }
    }

    internal sealed class NestLitter
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, NestLitter> Parents =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, NestLitter>();
        private readonly List<Entity> kids = new List<Entity>();
        private readonly int cap;
        internal NestLitter Calm;
        internal int Joint;

        public NestLitter(int cap)
        {
            this.cap = cap;
        }

        internal int Alive
        {
            get
            {
                kids.RemoveAll(k => k.Owner == null);
                return kids.Count;
            }
        }

        internal List<Entity> Breed(Entity host, string name, int count, double x = double.NaN, double y = double.NaN)
        {
            var made = new List<Entity>();
            if (host.Owner == null) return made;
            int room = Joint > 0 && Calm != null ? Joint - Calm.Alive : int.MaxValue;
            for (int i = 0, alive = Alive; i < count && alive < cap && alive < room; i++, alive++)
            {
                var e = NestFire.Make(host.Owner, name, double.IsNaN(x) ? host.X : x, double.IsNaN(y) ? host.Y : y);
                kids.Add(e);
                Parents.AddOrUpdate(e, this);
                made.Add(e);
            }
            return made;
        }

        internal static void Became(Entity was, Entity now)
        {
            NestLitter litter;
            if (!Parents.TryGetValue(was, out litter)) return;
            litter.kids.Remove(was);
            var to = litter.Calm ?? litter;
            to.kids.Add(now);
            Parents.AddOrUpdate(now, to);
        }
    }

    internal class NestCalm : Behavior
    {
        private readonly string target;

        public NestCalm(string target)
        {
            this.target = target;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            World w = host.Owner;
            if (w == null) return;
            Entity e = NestFire.Make(w, target, host.X, host.Y);
            w.LeaveWorld(host);
            NestLitter.Became(host, e);
        }
    }

    internal class KingBeeFight : Behavior
    {
        internal enum Phase { Asleep, Waking, One, ToTwo, Two, ToThree, Three, ToFour, Four, ToFive, Five, ToSix, Six, Seven, ToEight, Eight }

        internal const double WakeRange = 8;
        private const int Red = 0, RedBig = 1, YellowSmall = 2, BlueSmall = 4, BlueBig = 5, RedGlaiveBreak = 6, BlueStasis = 7,
            BlueBall = 8, YellowBall = 9, YellowGlaive = 10, RedGlaive = 11, BlueGlaive = 12, RedBall = 13, HiveSpiral = 14, BeeShot = 23,
            RedBigSlow = 20, YellowSmallSlow = 21, RedBig22 = 22;

        internal sealed class Fight
        {
            public Phase Phase = Phase.Asleep;
            public int Ms, PhaseMs;
            public double HomeX, HomeY, Angle;
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
            public readonly List<Entity> Bees = new List<Entity>(), Hives = new List<Entity>(), Corpses = new List<Entity>(), Beehemoths = new List<Entity>();
            public readonly List<string> HiveColors = new List<string>(), DeadColors = new List<string>();
            public int InvulnerableUntil, BroodAt = -1, HealNext, HatchedMs = -1;
            public bool Sealed, Brood;
            public int Players;
            public readonly NestLitter SmallBees = new NestLitter(3), BlueBees = new NestLitter(4);
        }

        private const double BreedReach = 20;

        internal static Fight Of(Entity host)
        {
            object st;
            return host.StateStorage.TryGetValue(Key, out st) ? st as Fight : null;
        }

        private static readonly object Key = new object();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { HomeX = host.X, HomeY = host.Y };
            state = f;
            host.StateStorage[Key] = f;
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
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
                NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            double share = NestFire.Share(host);
            switch (f.Phase)
            {
                case Phase.Asleep:
                    if (NestFire.Nearest(host, WakeRange) != null)
                    {
                        Enter(host, f, Phase.Waking);
                        NestFire.Flash(host, 0xffffff, 0.8, 5);
                    }
                    return;
                case Phase.Waking:
                    if (f.PhaseMs >= 4000) EnterOne(host, f, time);
                    break;
                case Phase.One:
                    Circle(host, time, f, 5.5, -8.4);
                    if (share <= 0.90) EnterShift(host, f, Phase.ToTwo, 0x0000ff, 4600, time);
                    break;
                case Phase.ToTwo: if (f.PhaseMs >= 4600) EnterTwo(host, f, time); else Home(host, time, f, 5); break;
                case Phase.Two:
                    Chase(host, time, f, 5.0);
                    if (share <= 0.75) EnterShift(host, f, Phase.ToThree, 0xffffff, 2600, time);
                    break;
                case Phase.ToThree: Home(host, time, f, 5.5); if (f.PhaseMs >= 2600) EnterThree(host, f, time); break;
                case Phase.Three:
                    if (share <= 0.60) EnterShift(host, f, Phase.ToFour, 0xffffff, 2800, time);
                    break;
                case Phase.ToFour: if (f.PhaseMs >= 2800) EnterFour(host, f, time); break;
                case Phase.Four:
                    Circle(host, time, f, 0.8, -1.24);
                    if (share <= 0.45) EnterShift(host, f, Phase.ToFive, 0xffff00, 5000, time);
                    break;
                case Phase.ToFive: if (f.PhaseMs >= 5000) EnterFive(host, f, time); else Home(host, time, f, 3); break;
                case Phase.Five:
                    if (share <= 0.25) EnterSix(host, f, time);
                    break;
                case Phase.Six: Home(host, time, f, 5); SixWatch(host, f, time); break;
                case Phase.Seven:
                    FanOut(host, f, time);
                    Circle(host, time, f, 4.6, 3.5);
                    BeehemothHeals(host, f);
                    if (share <= 0.125) EnterShift(host, f, Phase.ToEight, 0xffffff, 2000, time);
                    break;
                case Phase.ToEight: Home(host, time, f, 4); if (f.PhaseMs >= 2000) EnterEight(host, f, time); break;
                case Phase.Eight: Home(host, time, f, 2); break;
            }
            for (int i = 0; i < f.Rhythms.Count; i++) f.Rhythms[i].Run(f.PhaseMs);
        }

        private static void Enter(Entity host, Fight f, Phase phase)
        {
            f.Phase = phase;
            f.PhaseMs = 0;
            f.Rhythms.Clear();
            NestFire.Log("King Bee " + phase + " at " + (NestFire.Share(host) * 100).ToString("0.0") + "%");
        }

        private static void EnterShift(Entity host, Fight f, Phase phase, uint color, int ms, RealmTime time)
        {
            Enter(host, f, phase);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.On(host, ConditionEffectIndex.Armored, false);
            f.Rhythms.Add(new NestRhythm(ms - 2000 > 0 ? ms - 2000 : 0, 0, n => NestFire.Flash(host, color, 0.5, 4)));
            if (phase == Phase.ToTwo && !f.Sealed)
            {
                f.Sealed = true;
                (host.Owner as TheNest)?.Seal(host);
            }
            if (phase == Phase.ToThree || phase == Phase.ToFive) DespawnBees(f);
            if (phase == Phase.ToFive)
            {
                string[] kinds = { "EH Fat Bees", "EH Red Fat Bees", "EH Blue Fat Bees" };
                for (int k = 0; k < kinds.Length; k++)
                {
                    string kind = kinds[k];
                    f.Rhythms.Add(new NestRhythm(3400 + 600 * k, 0, n =>
                    {
                        foreach (var d in Cross)
                        {
                            double r = 0.7 + 2 * NestFire.Rand.NextDouble();
                            NestFire.Toss(host, kind, f.HomeX + r * d[0], f.HomeY + r * d[1]);
                        }
                    }));
                }
            }
        }

        private static void EnterOne(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.One);
            f.InvulnerableUntil = f.Ms + 4200;
            f.Rhythms.Add(new NestRhythm(0, 2004, n =>
            {
                double a = NestFire.Aimed(host, time, RedBig, 6, 236);
                if (double.IsNaN(a)) return;
                NestFire.Fan(host, time, YellowSmall, a, 4, 232);
                NestFire.Fan(host, time, BlueBig, a, 3, 9);
            }));
            f.Rhythms.Add(new NestRhythm(0, 800, n => BlueCross(host)));
            f.Rhythms.Add(new NestRhythm(0, 3000, n => WhiteAt(host, 3, 120, 2000)));
        }

        private static void EnterTwo(Entity host, Fight f, RealmTime time)
        {
            if (NestFire.Rand.Next(2) == 0) EnterTwoBlue(host, f, time);
            else EnterTwoRed(host, f, time);
        }

        private static void EnterTwoBlue(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Two);
            NestFire.Log("King Bee phase two is blue");
            f.InvulnerableUntil = f.Ms + 2000;
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            f.Rhythms.Add(new NestRhythm(400, 0, n => NestFire.On(host, ConditionEffectIndex.Armored, true)));
            f.Bees.AddRange(f.BlueBees.Breed(host, "EH Blue Fat Bees", 4));
            f.Rhythms.Add(new NestRhythm(0, 2000, n => { if (NestFire.Nearest(host, BreedReach) != null) f.SmallBees.Breed(host, "EH Small Bees", 3); }));
            f.Rhythms.Add(new NestRhythm(5000, 5000, n => { if (NestFire.Nearest(host, BreedReach) != null) f.Bees.AddRange(f.BlueBees.Breed(host, "EH Blue Fat Bees", 1)); }));
            f.Rhythms.Add(new NestRhythm(0, 1000, n => NestFire.Aimed(host, time, BlueBig, 9, 128)));
            f.Rhythms.Add(new NestRhythm(1800, 200, n => NestFire.Fan(host, time, BlueSmall, 240 - 15 * (n % 8) + 120, 3, 120, turning: true)));
            f.Rhythms.Add(new NestRhythm(1800, 800, n => NestFire.Fan(host, time, BlueStasis, 270 + 165, 12, 30)));
            f.Rhythms.Add(new NestRhythm(0, 800, n => BlueCross(host)));
        }

        private static void EnterTwoRed(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Two);
            NestFire.Log("King Bee phase two is red");
            f.InvulnerableUntil = f.Ms + 1600;
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            f.Bees.AddRange(f.BlueBees.Breed(host, "EH Red Fat Bees", 4));
            f.Rhythms.Add(new NestRhythm(0, 2000, n => { if (NestFire.Nearest(host, BreedReach) != null) f.SmallBees.Breed(host, "EH Small Bees", 3); }));
            f.Rhythms.Add(new NestRhythm(5000, 5000, n => { if (NestFire.Nearest(host, BreedReach) != null) f.Bees.AddRange(f.BlueBees.Breed(host, "EH Red Fat Bees", 1)); }));
            f.Rhythms.Add(new NestRhythm(1000, 1000, n =>
            {
                NestFire.Aimed(host, time, Red, 12, 238);
                NestFire.Aimed(host, time, RedBig, 5, 124);
            }));
            f.Rhythms.Add(new NestRhythm(0, 800, n => RedCross(host)));
        }

        private static void EnterThree(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Three);
            Snap(host, f);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            f.InvulnerableUntil = f.Ms + 2200;
            f.Rhythms.Add(new NestRhythm(0, 6000, n => NestFire.Fan(host, time, RedGlaiveBreak, 270 + 177, 60, 6)));
            f.Rhythms.Add(new NestRhythm(1000, 400, n =>
            {
                double a = 240 + 15 * n, b = 300 - 15 * n;
                NestFire.Fan(host, time, BlueBall, a + 120, 3, 120, turning: true);
                if (((a - b) % 120 + 120) % 120 > 0.5) NestFire.Fan(host, time, BlueBall, b + 120, 3, 120, turning: true);
            }));
            f.Rhythms.Add(new NestRhythm(1000, 400, n => NestFire.Fan(host, time, RedBall, 270 + 11 * n + 90, 2, 180, turning: true)));
            f.Rhythms.Add(new NestRhythm(1000, 2500, n => NestFire.Aimed(host, time, YellowBall, 9, 40)));
            f.Rhythms.Add(new NestRhythm(1000, 3000, n => NestFire.Aimed(host, time, BeeShot, 11, 92)));
            f.Rhythms.Add(new NestRhythm(1000, 3200, n => WhiteCompass(host, f, n % 2 == 1)));
        }

        private static void EnterFour(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Four);
            Snap(host, f);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            f.Rhythms.Add(new NestRhythm(0, 1400, n =>
            {
                double c = 271 - 45 * n;
                NestFire.Fan(host, time, YellowGlaive, c, 20, 88, turning: true);
                NestFire.Fan(host, time, RedGlaive, c + 23, 20, 88, turning: true);
                NestFire.Fan(host, time, BlueGlaive, c + 45, 20, 88, turning: true);
            }));
            f.Rhythms.Add(new NestRhythm(0, 3200, n => WhiteCompass(host, f, n % 2 == 1)));
        }

        private static void EnterFive(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Five);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            NestFire.Fan(host, time, RedGlaive, 192 + 168, 15, 24);
            f.Rhythms.Add(new NestRhythm(1260, 200, n =>
            {
                int k = n % 16;
                NestFire.Fan(host, time, RedBall, 180 + 8 * (k < 8 ? k : 16 - k) + 135, 4, 90, turning: true);
            }));
            f.Rhythms.Add(new NestRhythm(1260, 3000, n => NestFire.Aimed(host, time, HiveSpiral, 7, 122)));
            f.Rhythms.Add(new NestRhythm(1260, 4000, n => NestFire.Aimed(host, time, RedBig, 6, 230)));
        }

        private static void EnterSix(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Six);
            DespawnBees(f);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            NestFire.Flash(host, 0xff0000, 0.5, 4);
            f.Rhythms.Add(new NestRhythm(2400, 0, n => SpawnHives(host, f)));
            f.Rhythms.Add(new NestRhythm(3800, 200, n =>
            {
                if (n >= 145) return;
                int count = n < 10 ? 1 + 2 * (n / 2) : 10;
                double first = 270 + 8 * Math.Max(0, n - 9);
                NestFire.Fan(host, time, Red, first + 10 * (count - 1) / 2.0, count, 10, turning: true);
                NestFire.Fan(host, time, Red, first + 180 + 10 * (count - 1) / 2.0, count, 10, turning: true);
            }));
        }

        private static void SpawnHives(Entity host, Fight f)
        {
            var nest = host.Owner as TheNest;
            if (nest?.Layout == null) return;
            for (int i = 0; i < nest.Layout.Hives.Count; i++)
            {
                string name = nest.Layout.HiveNames[i];
                var spot = nest.Layout.Hives[i];
                f.Hives.Add(NestFire.Make(host.Owner, name, spot[0] + 0.5, spot[1] + 0.5));
                f.HiveColors.Add(name);
            }
        }

        internal static void HiveFell(Entity hive)
        {
            var kb = hive.Owner == null ? null : FindKing(hive.Owner);
            var f = kb == null ? null : Of(kb);
            if (f == null) return;
            string name = hive.ObjectDesc.ObjectId;
            if (!f.DeadColors.Contains(name)) f.DeadColors.Add(name);
            f.Hives.Remove(hive);
            f.Corpses.Add(NestFire.Make(hive.Owner, Corpse(name), hive.X, hive.Y));
        }

        internal static string Corpse(string hive)
        {
            return hive == "EH Queen Blue Hive" ? "EH QBH Corpse" : hive == "EH Queen Red Hive" ? "EH QRH Corpse" : "EH QYH Corpse";
        }

        private static string Beehemoth(string hive)
        {
            return hive == "EH Queen Blue Hive" ? "EH QLB Blue" : hive == "EH Queen Red Hive" ? "EH QLB Red" : "EH QLB Yellow";
        }

        internal static Entity FindKing(World w)
        {
            foreach (var e in w.Enemies.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == TheNestMapGenerator.Boss) return e;
            return null;
        }

        private static void SixWatch(Entity host, Fight f, RealmTime time)
        {
            if (f.BroodAt < 0 && f.Hives.Count > 0 && (f.DeadColors.Count >= 2 || f.PhaseMs >= 2400 + 29000))
            {
                f.BroodAt = f.PhaseMs + (f.DeadColors.Count >= 2 ? 2400 : 0);
                foreach (var h in f.Hives) NestFire.Flash(h, Color(h.ObjectDesc.ObjectId), 0.8, 3);
            }
            if (f.BroodAt >= 0 && f.PhaseMs >= f.BroodAt && !f.Brood) Hatch(host, f, time);
        }

        private static void Hatch(Entity host, Fight f, RealmTime time)
        {
            f.Brood = true;
            var alive = new List<Entity>(f.Hives);
            if (alive.Count == 0) { EnterSeven(host, f, time); return; }
            for (int i = 0; i < 3; i++)
            {
                Entity hive = alive[i < alive.Count ? i : NestFire.Rand.Next(alive.Count)];
                var b = NestFire.Make(host.Owner, Beehemoth(hive.ObjectDesc.ObjectId), hive.X, hive.Y);
                NestFire.Flash(b, Color(hive.ObjectDesc.ObjectId), 0.5, 6);
                f.Beehemoths.Add(b);
            }
            f.HatchedMs = f.Ms;
            foreach (var hive in alive)
            {
                f.Corpses.Add(NestFire.Make(host.Owner, Corpse(hive.ObjectDesc.ObjectId), hive.X, hive.Y));
                if (hive.Owner != null) hive.Owner.LeaveWorld(hive);
            }
            f.Hives.Clear();
            f.Players = Math.Max(1, host.Owner.Players.Count);
            EnterSeven(host, f, time);
        }

        private static uint Color(string hive)
        {
            return hive == "EH Queen Blue Hive" ? 0x0000ffu : hive == "EH Queen Red Hive" ? 0xff0000u : 0xffff00u;
        }

        private static void EnterSeven(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Seven);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.On(host, ConditionEffectIndex.Armored, true);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            f.InvulnerableUntil = f.Ms + 5000;
            f.HealNext = FirstHealMs;
            f.Rhythms.Add(new NestRhythm(0, 200, n => { if (n < 10) { host.Size = 122 + 2 * n; host.UpdateCount++; } }));
            f.Rhythms.Add(new NestRhythm(2800, 3426, n => NestFire.Fan(host, time, RedGlaive, 147 + 150, 6, 60)));
            f.Rhythms.Add(new NestRhythm(2800, 4430, n => NestFire.Aimed(host, time, RedBig22, 5, 45)));
            f.Rhythms.Add(new NestRhythm(3000, 803, n => NestFire.Fan(host, time, HiveSpiral, 180 + 30 * n + 150, 6, 60, turning: true)));
            f.Rhythms.Add(new NestRhythm(3400, 803, n => NestFire.Fan(host, time, RedBall, 195 + 30 * n + 150, 6, 60, turning: true)));
            f.Rhythms.Add(new NestRhythm(5400, 3600, n => NestFire.Fan(host, time, RedBigSlow, 270 + 162, 10, 36)));
            f.Rhythms.Add(new NestRhythm(2800, 800, n => RedBombs(host, true)));
            f.Rhythms.Add(new NestRhythm(3400, 800, n => RedBombs(host, false)));
        }

        private static void EnterEight(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Eight);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            NestFire.On(host, ConditionEffectIndex.StunImmune, false);
            NestFire.On(host, ConditionEffectIndex.Armored, false);
            f.Rhythms.Add(new NestRhythm(800, 2400, n => NestFire.Fan(host, time, YellowSmallSlow, 270 + 162, 10, 36)));
            f.Rhythms.Add(new NestRhythm(0, 800, n => RedBombs(host, true)));
            f.Rhythms.Add(new NestRhythm(600, 800, n => RedBombs(host, false)));
        }

        private const int FirstHealMs = 1000;

        private static void BeehemothHeals(Entity host, Fight f)
        {
            if (f.PhaseMs < f.HealNext) return;
            bool first = f.HealNext == FirstHealMs;
            f.HealNext += 10000;
            int each = !first ? 600 : f.Players < 5 ? 600 : f.Players < 10 ? 3000 : f.Players <= 20 ? 15000 : 25500;
            int n = f.Beehemoths.FindAll(b => b.Owner != null).Count;
            if (n > 0) NestFire.Heal(host, each * n);
        }

        private static readonly double[][] Nudge = { new[] { 0.0, 2.0 }, new[] { 2.0, 0.0 }, new[] { 1.4, 1.4 } };
        private static readonly double[] FanSpeed = { 2.3, 2.8, 3.2 };

        private static void FanOut(Entity host, Fight f, RealmTime time)
        {
            if (f.HatchedMs < 0) return;
            int t = f.Ms - f.HatchedMs;
            if (t > 2400) { f.HatchedMs = -1; return; }
            if (t < 200) return;
            for (int i = 0; i < f.Beehemoths.Count && i < 3; i++)
            {
                var b = f.Beehemoths[i];
                if (b.Owner == null) continue;
                if (t < 600)
                {
                    double step = time.thisTickTimes / 1000.0;
                    b.ValidateAndMove((float)(b.X + Nudge[i][0] * step), (float)(b.Y + Nudge[i][1] * step));
                    b.UpdateCount++;
                }
                else NestFire.Toward(b, time, host.X, host.Y, FanSpeed[i]);
            }
        }

        private static void Snap(Entity host, Fight f)
        {
            f.Angle = 0;
        }

        private static void Home(Entity host, RealmTime time, Fight f, double speed)
        {
            NestFire.Toward(host, time, f.HomeX, f.HomeY, speed);
        }

        private static void Circle(Entity host, RealmTime time, Fight f, double radius, double tilesPerSecond)
        {
            double dx = host.X - f.HomeX, dy = host.Y - f.HomeY;
            double r = Math.Sqrt(dx * dx + dy * dy);
            if (Math.Abs(r - radius) > 0.6)
            {
                double a0 = r < 0.01 ? 0 : Math.Atan2(dy, dx);
                NestFire.Toward(host, time, f.HomeX + radius * Math.Cos(a0), f.HomeY + radius * Math.Sin(a0), Math.Abs(tilesPerSecond));
                return;
            }
            double a = Math.Atan2(dy, dx) + tilesPerSecond / radius * time.thisTickTimes / 1000.0;
            host.ValidateAndMove((float)(f.HomeX + radius * Math.Cos(a)), (float)(f.HomeY + radius * Math.Sin(a)));
            host.UpdateCount++;
        }

        private static void Chase(Entity host, RealmTime time, Fight f, double speed)
        {
            var p = NestFire.Nearest(host, 20);
            if (p == null) { Home(host, time, f, speed); return; }
            double dx = p.X - host.X, dy = p.Y - host.Y;
            if (dx * dx + dy * dy < 4) return;
            NestFire.Toward(host, time, p.X, p.Y, speed);
        }

        private static void BlueCross(Entity host)
        {
            foreach (var d in Cross)
                NestFire.Bomb(host, host.X + 2 * d[0], host.Y + 2 * d[1], 0xff0000ff, 2, 80, ConditionEffectIndex.Quiet, 1000);
        }

        private static void RedCross(Entity host)
        {
            foreach (var d in Cross)
                NestFire.Bomb(host, host.X + 2 * d[0], host.Y + 2 * d[1], 0xffff0000, 2, 80, ConditionEffectIndex.Unstable, 1000);
        }

        private static readonly int[][] Cross = { new[] { -1, 0 }, new[] { 0, -1 }, new[] { 0, 1 }, new[] { 1, 0 } };

        private static void WhiteAt(Entity host, float radius, int damage, int dazedMs)
        {
            var p = NestFire.Nearest(host, 20);
            if (p != null) NestFire.Bomb(host, p.X, p.Y, 0xffffffff, radius, damage, ConditionEffectIndex.Dazed, dazedMs);
        }

        private static void WhiteCompass(Entity host, Fight f, bool diagonal)
        {
            for (int i = 0; i < 4; i++)
            {
                double a = (diagonal ? 45 : 0) + 90 * i;
                NestFire.Bomb(host, f.HomeX + 5.5 * Math.Cos(a * Math.PI / 180), f.HomeY + 5.5 * Math.Sin(a * Math.PI / 180), 0xffffffff, 2.5f, 100,
                    ConditionEffectIndex.Dazed, 2000);
            }
        }

        private static void RedBombs(Entity host, bool three)
        {
            if (three)
                foreach (var d in new[] { new[] { -1, 0 }, new[] { 0, -1 }, new[] { 1, 0 } })
                    NestFire.Bomb(host, host.X + 2 * d[0], host.Y + 2 * d[1], 0xffff0000, 2, 80, ConditionEffectIndex.ArmorBroken, 3000);
            else NestFire.Bomb(host, host.X, host.Y + 2, 0xffff0000, 2, 80, ConditionEffectIndex.ArmorBroken, 3000);
        }

        private static void DespawnBees(Fight f)
        {
            foreach (var b in f.Bees) if (b.Owner != null) b.Owner.LeaveWorld(b);
            f.Bees.Clear();
        }

        internal static void Died(Entity host)
        {
            var f = Of(host);
            var w = host.Owner;
            if (w == null) return;
            (w as TheNest)?.Unseal();
            if (f == null) return;
            var corpses = new List<Entity>(f.Corpses);
            w.Timers.Add(new WorldTimer(900, (world, t) =>
            {
                foreach (var c in corpses)
                {
                    if (c.Owner == null) continue;
                    NestFire.Make(world, "EH QH Fake Corpse", c.X, c.Y);
                    world.LeaveWorld(c);
                }
            }));
            foreach (var b in f.Beehemoths)
            {
                if (b.Owner == null) continue;
                NestFire.Flash(b, 0xffffff, 0.5, 6);
                var bee = b;
                w.Timers.Add(new WorldTimer(3000, (world, t) =>
                {
                    if (bee.Owner == null) return;
                    NestFire.Fan(bee, t, 1, 0 + 157.5, 8, 45);
                    world.LeaveWorld(bee);
                }));
            }
            DespawnBees(f);
        }
    }

    internal class QueenHive : Behavior
    {
        private sealed class Clock { public int Ms; public bool Fell; public NestRhythm Shots, Bees; public readonly NestLitter Litter = new NestLitter(1); }
        private const double BreedReach = 20;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var c = new Clock();
            c.Shots = new NestRhythm(3000, 400, n => NestFire.Fan(host, time, 0, 240 - 10 * (n % 6) + 150, 6, 60));
            c.Bees = new NestRhythm(0, 2000, n => { if (NestFire.Nearest(host, BreedReach) != null) c.Litter.Breed(host, "EH Small Bees", 1); });
            state = c;
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.Flash(host, host.ObjectDesc.ObjectId == "EH Queen Blue Hive" ? 0x0000ffu : host.ObjectDesc.ObjectId == "EH Queen Red Hive" ? 0xff0000u : 0xffff00u, 5, 3);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Clock;
            if (c == null || c.Fell || host.Owner == null) return;
            int was = c.Ms;
            c.Ms += time.thisTickTimes;
            if (was < 5200 && c.Ms >= 5200) NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            if (c.Ms / 200 != was / 200) { host.Size += 1; host.UpdateCount++; }
            c.Shots.Run(c.Ms);
            c.Bees.Run(c.Ms);
            if (NestFire.Share(host) <= 0.90)
            {
                c.Fell = true;
                KingBeeFight.HiveFell(host);
                host.Owner.LeaveWorld(host);
            }
        }
    }

    internal class BeekeeperFight : Behavior
    {
        private enum Phase { Coming, One, Two, Three, Four }

        internal const string Name = "The Beekeeper";
        private const int SilentMs = 10000;
        private const double Reach = 18;
        private const int FireA = 0, FirePair = 1, FireB = 2, Bee = 3, Blast = 4;

        private sealed class Fight
        {
            public Phase Phase = Phase.Coming;
            public int Ms, PhaseMs, InvulnerableUntil, SilentMs;
            public double HomeX, HomeY;
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
            public readonly List<Entity> Helpers = new List<Entity>();
            public readonly NestLitter Secret = new NestLitter(12);
            public NestHealOver Heal;
            public int HealFrom;
        }

        private static readonly object Key = new object();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { HomeX = host.X, HomeY = host.Y };
            state = f;
            host.StateStorage[Key] = f;
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.On(host, ConditionEffectIndex.StunImmune, true);
            NestFire.Say(host, Name, "Who goes there! Oryx... have you come for me at last?", 5);
            f.Rhythms.Add(new NestRhythm(4800, 0, n => NestFire.Flash(host, 0xffffff, 2, 2)));
            f.Rhythms.Add(new NestRhythm(6800, 0, n => NestFire.Flash(host, 0xffffff, 2, 2)));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            if (f == null || host.Owner == null) return;
            f.Ms += time.thisTickTimes;
            f.PhaseMs += time.thisTickTimes;
            if (f.InvulnerableUntil > 0 && f.Ms >= f.InvulnerableUntil)
            {
                f.InvulnerableUntil = 0;
                NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            double share = NestFire.Share(host);
            switch (f.Phase)
            {
                case Phase.Coming:
                    if (f.PhaseMs >= 7800) EnterOne(host, f, time);
                    break;
                case Phase.One:
                    Chase(host, time, 3.0);
                    if (share <= 0.80) EnterTwo(host, f, time);
                    break;
                case Phase.Two:
                    Circle(host, time, f, 2.5, 2.8);
                    if (share <= 0.60) EnterThree(host, f, time);
                    break;
                case Phase.Three:
                    NestFire.Toward(host, time, f.HomeX, f.HomeY, 5);
                    if (share <= 0.30) EnterFour(host, f, time);
                    break;
                case Phase.Four:
                    if (f.PhaseMs > 2200) Circle(host, time, f, 6.5, 4.0);
                    break;
            }
            var nest = host.Owner as TheNest;
            if (nest != null && !nest.AnyoneInLab())
            {
                f.SilentMs += time.thisTickTimes;
                if (f.SilentMs >= SilentMs && f.Phase != Phase.Coming) { f.SilentMs = int.MinValue; NestFire.Say(host, Name, "Show yourself you lousy rat!", 10); }
            }
            else if (f.SilentMs > 0) f.SilentMs = 0;
            for (int i = 0; i < f.Rhythms.Count; i++) f.Rhythms[i].Run(f.PhaseMs);
            if (f.Heal != null && f.Ms >= f.HealFrom && f.Heal.Step(host, time.thisTickTimes)) f.Heal = null;
        }

        private static void Enter(Entity host, Fight f, Phase phase)
        {
            f.Phase = phase;
            f.PhaseMs = 0;
            f.Rhythms.Clear();
            NestFire.Log("Beekeeper " + phase + " at " + (NestFire.Share(host) * 100).ToString("0.0") + "%");
        }

        private static void Flamethrower(Entity host, Fight f, RealmTime time, int start)
        {
            f.Rhythms.Add(new NestRhythm(start, 200, n => NestFire.Aimed(host, time, (n / 3) % 2 == 0 ? FireA : FireB, 1, 0)));
            f.Rhythms.Add(new NestRhythm(start, 400, n => NestFire.Aimed(host, time, FirePair, 2, 6)));
        }

        private static void EnterOne(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.One);
            NestFire.Say(host, Name, "You... You will not stop me again!", 5);
            f.InvulnerableUntil = f.Ms + 2200;
            Flamethrower(host, f, time, 0);
            f.Rhythms.Add(new NestRhythm(1000, 2000, n =>
            {
                double a = NestFire.Aimed(host, time, Bee, 7, 25);
                if (!double.IsNaN(a)) NestFire.Fan(host, time, Blast, a, 6, 30);
            }));
            f.Rhythms.Add(new NestRhythm(1000, 2400, n => f.Helpers.Add(NestFire.Make(host.Owner, "EH Beekeeper Flame", host.X, host.Y))));
        }

        private static void EnterTwo(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Two);
            NestFire.Say(host, Name, "Enough! Come forth my insect children, and make them beg for death!", 10);
            NestFire.Flash(host, 0x0000ff, 2, 4);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            f.InvulnerableUntil = f.Ms + 2000;
            string[] kinds = { "EH Secret Fat Bees", "EH Secret Red Fat Bees", "EH Secret Blue Fat Bees" };
            foreach (var s in Spots)
                for (int i = 0; i < 3; i++)
                    f.Helpers.AddRange(f.Secret.Breed(host, kinds[NestFire.Rand.Next(3)], 1, f.HomeX + s[0], f.HomeY + s[1]));
            f.Rhythms.Add(new NestRhythm(6000, 6000, n =>
            {
                var s = Spots[NestFire.Rand.Next(Spots.Length)];
                for (int i = 0; i < 3; i++) f.Helpers.AddRange(f.Secret.Breed(host, kinds[NestFire.Rand.Next(3)], 1, f.HomeX + s[0], f.HomeY + s[1]));
            }));
            f.Rhythms.Add(new NestRhythm(5000, 5000, n =>
            {
                int bees = 0;
                foreach (var h in f.Helpers) if (h.Owner != null && h.ObjectDesc.ObjectId.StartsWith("EH Secret")) bees++;
                NestFire.Heal(host, 200 * bees);
            }));
            f.Rhythms.Add(new NestRhythm(2000, 200, n =>
            {
                double a = 24 + 10 * (n % 9);
                int id = (n / 3) % 2 == 0 ? FireA : FireB;
                for (int i = 0; i < 4; i++) NestFire.Fan(host, time, id, a + 90 * i, 1, 0);
                if (n % 2 == 0) for (int i = 0; i < 4; i++) NestFire.Fan(host, time, FirePair, a + 90 * i, 2, 6, turning: true);
            }));
        }

        private static readonly double[][] Spots = { new[] { -7.5, 4.5 }, new[] { 7.5, 10.5 }, new[] { 7.5, 4.5 }, new[] { -7.5, 10.5 } };

        private static void EnterThree(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Three);
            NestFire.Say(host, Name, "I am the creator of a perfect insect race! You WILL kneel beefore me RIGHT NOW!!", 10);
            NestFire.Flash(host, 0xff0000, 2, 999);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            f.InvulnerableUntil = f.Ms + 4000;
            f.Rhythms.Add(new NestRhythm(2800, 0, n => f.Helpers.Add(NestFire.Make(host.Owner, "EH Secret Bullet Spawner", f.HomeX, f.HomeY))));
            f.Rhythms.Add(new NestRhythm(3000, 0, n => NestFire.On(host, ConditionEffectIndex.Armored, true)));
            f.Rhythms.Add(new NestRhythm(4600, 1400, n =>
            {
                var set = FlameSets[n % FlameSets.Length];
                for (int i = 0; i + 1 < set.Length; i += 2)
                    f.Helpers.Add(NestFire.Make(host.Owner, "EH Beekeeper Flame H", f.HomeX + set[i], f.HomeY + set[i + 1]));
            }));
            Flamethrower(host, f, time, 4000);
        }

        private static readonly double[][] FlameSets =
        {
            new[] { 7.0, 6, 7, 1, -7, 1, -7, 11, 7, 11, -7, 6 },
            new[] { -7.0, 9, 7, 9, -7, 4, 7, 4 },
            new[] { 7.0, 10, -7, 2, 7, 2, -7, 10 },
            new[] { 5.0, 7, -5, 7, 2, 2, -2, 2 },
            new[] { 6.0, 5, -6, 5 },
        };

        private static void EnterFour(Entity host, Fight f, RealmTime time)
        {
            Enter(host, f, Phase.Four);
            NestFire.Say(host, Name, "Augh! No...I cannot...My experiments...", 10);
            NestFire.Flash(host, 0xff0000, 1, 999999);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            NestFire.On(host, ConditionEffectIndex.Armored, false);
            f.InvulnerableUntil = f.Ms + 4400;
            string[] kinds = { "EH SLBY", "EH SLBR", "EH SLBB" };
            string kind = kinds[NestFire.Rand.Next(kinds.Length)];
            f.Rhythms.Add(new NestRhythm(600, 0, n =>
            {
                f.Helpers.Add(NestFire.Make(host.Owner, kind, host.X - 7.5, host.Y + 7.5));
                f.Helpers.Add(NestFire.Make(host.Owner, kind, host.X + 7.5, host.Y + 7.5));
            }));
            f.Rhythms.Add(new NestRhythm(2000, 0, n =>
            {
                bool queen = KingBeeFight.FindKing(host.Owner) != null;
                NestFire.Say(host, Name, queen ? "I WILL NOT LET YOU DESTROY THE QUEEN!" : "YOU WILL PAY FOR DESTROYING THE QUEEN!", 10);
            }));
            f.Heal = new NestHealOver(20000, 400);
            f.HealFrom = f.Ms + 2000;
            Flamethrower(host, f, time, 2800);
        }

        private static void Chase(Entity host, RealmTime time, double speed)
        {
            var p = NestFire.Nearest(host, Reach);
            if (p == null) return;
            double dx = p.X - host.X, dy = p.Y - host.Y;
            if (dx * dx + dy * dy < 9) return;
            NestFire.Toward(host, time, p.X, p.Y, speed);
        }

        private static void Circle(Entity host, RealmTime time, Fight f, double radius, double speed)
        {
            double cx = f.HomeX, cy = f.HomeY + 7;
            double dx = host.X - cx, dy = host.Y - cy, r = Math.Sqrt(dx * dx + dy * dy);
            if (Math.Abs(r - radius) > 0.6)
            {
                double a0 = r < 0.01 ? Math.PI / 2 : Math.Atan2(dy, dx);
                NestFire.Toward(host, time, cx + radius * Math.Cos(a0), cy + radius * Math.Sin(a0), speed);
                return;
            }
            double a = Math.Atan2(dy, dx) + speed / radius * time.thisTickTimes / 1000.0;
            host.ValidateAndMove((float)(cx + radius * Math.Cos(a)), (float)(cy + radius * Math.Sin(a)));
            host.UpdateCount++;
        }

        internal static void Died(Entity host)
        {
            object st;
            var f = host.StateStorage.TryGetValue(Key, out st) ? st as Fight : null;
            var w = host.Owner;
            if (w == null) return;
            (w as TheNest)?.Computer();
            if (f == null) return;
            foreach (var h in f.Helpers)
            {
                if (h.Owner == null) continue;
                string id = h.ObjectDesc.ObjectId;
                if (id.StartsWith("EH SLB"))
                {
                    NestFire.Flash(h, 0xffffff, 0.5, 6);
                    var bee = h;
                    w.Timers.Add(new WorldTimer(3200, (world, t) =>
                    {
                        if (bee.Owner == null) return;
                        NestFire.Fan(bee, t, 2, 0, 12, 30);
                        world.LeaveWorld(bee);
                    }));
                }
                else if (!id.StartsWith("EH Secret Fat") && !id.StartsWith("EH Secret Red") && !id.StartsWith("EH Secret Blue")) w.LeaveWorld(h);
            }
        }
    }

    internal class NestDeath : Behavior
    {
        private readonly bool king;

        public NestDeath(bool king)
        {
            this.king = king;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                if (king) KingBeeFight.Died(e.Host);
                else BeekeeperFight.Died(e.Host);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class NestMinionHealth : Behavior
    {
        internal static int MaxHp(int baseHp, int players)
        {
            int past = Math.Max(0, players - 8);
            long percent = 100 + 33 * Math.Min(past, 22) + 25 * Math.Max(0, past - 22);
            return (int)(baseHp * percent / 100);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null || host.Owner.Players == null) return;
            int players = host.Owner.Players.Count;
            if (state != null && (int)state == players) return;
            state = players;
            int max = MaxHp(enemy.BaseMaxHP, players);
            if (max == enemy.MaxHP || enemy.MaxHP <= 0) return;
            enemy.HP = (int)Math.Max(1, (long)enemy.HP * max / enemy.MaxHP);
            enemy.MaxHP = max;
            enemy.UpdateCount++;
        }
    }
    internal class SoldierBee : Behavior
    {
        private readonly char color;
        private enum Stage { Idle, Opening, Spiral, Chase }

        private sealed class Bee
        {
            public Stage Stage = Stage.Idle;
            public int Ms, StageMs, InvulnerableUntil, BeelineUntil;
            public bool Raged;
            public int RageMs = -1, Healed, LungeAt, LungeUntil;
            public int Phase = NestFire.Rand.Next(0, 3) * LogicTicker.ExaltTickMs;
            public Entity Hive;
            public readonly List<NestRhythm> Rhythms = new List<NestRhythm>();
            public NestRhythm Breed, Enraged;
            public readonly NestLitter Small = new NestLitter(SmallCap), Killers = new NestLitter(KillerCap), Angered = new NestLitter(EnragedCap);
            public Bee() { Angered.Calm = Killers; Angered.Joint = KillerCap + EnragedCap; }
        }

        private const int SmallCap = 4, KillerCap = 5, EnragedCap = 2;
        private const double BreedReach = 12;

        private const double RageReach = 12, FlySpeed = 10;
        private const double ChaseSpeed = 4.5, LungeSpeed = 9.8, LungeReach = 7.6, CloseIn = 3;
        private const int LungeMs = 600, LungeEvery = 1900;
        private const double BombRange = 15;
        private static readonly int[] ChaseRedBombs = { 0, 800, 1600 }, ChaseBlueBombs = { 0, 1600, 3200 }, ChaseYellowBombs = { 0, 2000, 4000 };

        private static void Bomb(Entity host, uint colour, float radius, int damage, ConditionEffectIndex effect, int effectMs)
        {
            var p = NestFire.Nearest(host, BombRange);
            if (p != null) NestFire.Bomb(host, p.X, p.Y, colour, radius, damage, effect, effectMs);
        }

        private void Bombs(Entity host, Bee b, Stage stage)
        {
            if (stage == Stage.Opening || stage == Stage.Spiral)
            {
                int[] at = stage == Stage.Opening ? (color == 'Y' ? new[] { 0 } : new[] { 0, 1400 }) : new[] { 0, 2000 };
                foreach (int ms in at)
                {
                    bool dazed = color == 'Y' && stage == Stage.Spiral && ms == 0;
                    b.Rhythms.Add(new NestRhythm(ms, 0, n =>
                    {
                        if (color == 'Y') Bomb(host, dazed ? 0xffffffffu : 0xff007f0eu, 2, 130, dazed ? ConditionEffectIndex.Dazed : ConditionEffectIndex.Sick, 1200);
                        else if (color == 'R') Bomb(host, 0xffff0000u, 2, 90, ConditionEffectIndex.ArmorBroken, 2000);
                        else Bomb(host, 0xff0000ffu, 2, 90, ConditionEffectIndex.Silenced, 3000);
                    }));
                    if (color == 'Y' && stage == Stage.Spiral) break;
                }
            }
            else if (stage == Stage.Chase)
            {
                foreach (int ms in color == 'R' ? ChaseRedBombs : color == 'B' ? ChaseBlueBombs : ChaseYellowBombs)
                    b.Rhythms.Add(new NestRhythm(ms, 0, n =>
                    {
                        if (color == 'R') Bomb(host, 0xffff0000u, 1, 150, ConditionEffectIndex.ArmorBroken, 5000);
                        else if (color == 'B') Bomb(host, 0xff0000ffu, 2.5f, 90, ConditionEffectIndex.Silenced, 3000);
                        else Bomb(host, 0xff007f0eu, 2, 130, ConditionEffectIndex.Sick, 1200);
                    }));
            }
        }
        private static readonly int[] HealSteps = { 300, 150, 300, 75, 300 };
        private const double LiveNestHeal = 1.9;

        private static Entity NearestHive(Entity host, double range)
        {
            Entity best = null;
            double bd = range;
            foreach (var e in host.Owner.Enemies.Values)
            {
                string id = e.ObjectDesc?.ObjectId;
                if (id != "EH Mini Hive") continue;
                double d = e.Dist(host);
                if (d <= bd) { bd = d; best = e; }
            }
            foreach (var e in host.Owner.StaticObjects.Values)
            {
                if (e.ObjectDesc?.ObjectId != "EH Fake Hive") continue;
                double d = e.Dist(host);
                if (d <= bd) { bd = d; best = e; }
            }
            return best;
        }

        private bool Rage(Entity host, Bee b, RealmTime time)
        {
            int t = b.Ms - b.RageMs;
            int size = Math.Min(118, 100 + 2 * (t / 200));
            if (host.Size < size) { host.Size = size; host.UpdateCount++; }
            if (b.Hive == null) { if (t >= 1600) b.RageMs = -1; return false; }
            NestFire.Toward(host, time, b.Hive.X, b.Hive.Y, FlySpeed);
            bool live = b.Hive.ObjectDesc?.ObjectId == "EH Mini Hive" && b.Hive.Owner != null;
            while (b.Healed < HealSteps.Length && t >= 1400 + 200 * b.Healed)
                NestFire.Heal(host, (int)(HealSteps[b.Healed++] * (live ? LiveNestHeal : 1)));
            if (b.Healed < HealSteps.Length) return true;
            b.RageMs = -1;
            b.Hive = null;
            ToStage(host, b, Stage.Chase, time);
            return false;
        }

        public SoldierBee(char color)
        {
            this.color = color;
        }

        private string Killer { get { return color == 'Y' ? "EH Fat Bees" : color == 'R' ? "EH Red Fat Bees" : "EH Blue Fat Bees"; } }
        private string Angry { get { return color == 'Y' ? "EH Queen Yellow Bees" : color == 'B' ? "EH Queen Blue Bees" : null; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var b = new Bee();
            state = b;
            ToStage(host, b, Stage.Idle, time);
            b.StageMs = -b.Phase;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var b = state as Bee;
            if (b == null || host.Owner == null) return;
            b.Ms += time.thisTickTimes;
            b.StageMs += time.thisTickTimes;
            if (b.InvulnerableUntil > 0 && b.Ms >= b.InvulnerableUntil) { b.InvulnerableUntil = 0; NestFire.On(host, ConditionEffectIndex.Invulnerable, false); }
            if (!b.Raged && NestFire.Share(host) <= 0.30)
            {
                b.Raged = true;
                b.RageMs = b.Ms;
                NestFire.Flash(host, 0xff0000, 0.3, 6);
                NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
                NestFire.On(host, ConditionEffectIndex.Armored, true);
                b.InvulnerableUntil = b.Ms + 2000;
                b.Killers.Breed(host, Killer, 3);
                b.Hive = NearestHive(host, RageReach);
                if (b.Hive != null) b.InvulnerableUntil = b.Ms + 1400 + 200 * HealSteps.Length;
            }
            if (b.Raged && b.RageMs >= 0 && Rage(host, b, time)) return;
            var player = NestFire.Nearest(host, 12);
            bool beeline = Beeline(host, b, NestFire.Nearest(host, 20), time);
            switch (b.Stage)
            {
                case Stage.Idle:
                    if (NestFire.Nearest(host, 10) != null || (NestFire.Share(host) < 1 && NestFire.Nearest(host, BombRange) != null))
                    {
                        ToStage(host, b, Stage.Opening, time);
                        b.StageMs = -b.Phase;
                    }
                    break;
                case Stage.Opening:
                    if (!beeline) Hunt(host, b, player, time);
                    if (b.StageMs >= 2000) ToStage(host, b, Stage.Spiral, time);
                    break;
                case Stage.Spiral: if (b.StageMs >= 4000) ToStage(host, b, Stage.Chase, time); break;
                case Stage.Chase:
                    if (!beeline) Hunt(host, b, player, time);
                    if (b.StageMs >= 6000) ToStage(host, b, player == null ? Stage.Idle : Stage.Opening, time);
                    break;
            }
            b.Breed?.Run(b.Ms);
            b.Enraged?.Run(b.Ms);
            for (int i = 0; i < b.Rhythms.Count; i++) b.Rhythms[i].Run(b.StageMs);
        }

        private static bool Breeds(Entity host, Bee b)
        {
            return b.Stage != Stage.Idle && NestFire.Nearest(host, BreedReach) != null;
        }

        internal class CallSoldiers : Behavior
        {
            internal const string Called = "NestCalled";

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
            {
                if (host.Owner == null) return;
                NestFire.Log("Mini Nest " + host.Id + " calls the Soldier Bees");
                foreach (var e in host.Owner.Enemies.Values)
                    if (e.Dist(host) <= RageReach) e.StateStorage[Called] = true;
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
            }
        }

        private static bool Beeline(Entity host, Bee b, Entity player, RealmTime time)
        {
            if (host.StateStorage.ContainsKey(CallSoldiers.Called))
            {
                host.StateStorage.Remove(CallSoldiers.Called);
                b.BeelineUntil = b.Ms + 3000;
                NestFire.Log("Soldier Bee " + host.Id + " called, player " + (player == null ? "none" : player.Dist(host).ToString("0.0")));
            }
            if (b.Ms >= b.BeelineUntil) return false;
            if (player == null || player.Dist(host) <= CloseIn) { b.BeelineUntil = 0; return false; }
            NestFire.Toward(host, time, player.X, player.Y, LungeSpeed);
            return true;
        }

        private static void Hunt(Entity host, Bee b, Entity player, RealmTime time)
        {
            if (player == null) return;
            double dx = host.X - player.X, dy = host.Y - player.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (b.Ms < b.LungeUntil) { NestFire.Toward(host, time, player.X, player.Y, LungeSpeed); return; }
            if (d <= LungeReach && d > 1 && b.Ms >= b.LungeAt)
            {
                NestFire.Log("Soldier Bee " + host.Id + " lunges from " + d.ToString("0.0"));
                b.LungeUntil = b.Ms + LungeMs;
                b.LungeAt = b.Ms + LungeEvery;
                NestFire.Toward(host, time, player.X, player.Y, LungeSpeed);
                return;
            }
            double speed = b.Raged ? 5.1 : ChaseSpeed;
            if (d > CloseIn) { NestFire.Toward(host, time, player.X, player.Y, speed); return; }
            double a = Math.Atan2(dy, dx) + speed * time.thisTickTimes / 1000.0 / CloseIn;
            NestFire.Toward(host, time, player.X + Math.Cos(a) * CloseIn, player.Y + Math.Sin(a) * CloseIn, speed);
        }

        private void ToStage(Entity host, Bee b, Stage stage, RealmTime time)
        {
            NestFire.Log("Soldier Bee " + host.Id + " " + stage);
            b.Stage = stage;
            b.StageMs = 0;
            b.Rhythms.Clear();
            if (!b.Raged) NestFire.On(host, ConditionEffectIndex.Armored, stage == Stage.Spiral);
            int ring = color == 'Y' ? 5 : 4, big = 1, small = 0, ball = 2, glaive = 3;
            Bombs(host, b, stage);
            switch (stage)
            {
                case Stage.Idle:
                    b.Rhythms.Add(new NestRhythm(0, 2000, n => NestFire.Fan(host, time, glaive, 270 + 150, 6, 60)));
                    break;
                case Stage.Opening:
                    if (b.Breed == null)
                    {
                        b.Breed = new NestRhythm(b.Ms + b.Phase + 5000, 5000, n => { if (Breeds(host, b)) b.Killers.Breed(host, Killer, 1); });
                        if (Angry != null) b.Enraged = new NestRhythm(b.Ms + b.Phase + 6000, 6000, n => { if (Breeds(host, b)) b.Angered.Breed(host, Angry, 2); });
                    }
                    b.Rhythms.Add(new NestRhythm(0, 1000, n => NestFire.Aimed(host, time, big, 2, color == 'Y' ? 15 : 20, 14)));
                    b.Rhythms.Add(new NestRhythm(200, 900, n => NestFire.Fan(host, time, ring, 282 + 168, 15, 24)));
                    break;
                case Stage.Spiral:
                    b.Rhythms.Add(new NestRhythm(0, 200, n => NestFire.Fan(host, time, glaive, (n < 2 ? 240 + 20 * n : 280 + 20 * ((n - 2) % 6)) + 120, 3, 120, turning: true)));
                    b.Rhythms.Add(new NestRhythm(0, 1000, n => NestFire.Aimed(host, time, small, 3, 90, 14)));
                    b.Rhythms.Add(new NestRhythm(0, 1000, n => { if (Breeds(host, b)) b.Small.Breed(host, "EH Small Bees", 3); }));
                    break;
                case Stage.Chase:
                    if (color == 'R')
                    {
                        double[] firsts = { 180, 180, 210, 210, 240, 240 };
                        b.Rhythms.Add(new NestRhythm(0, 200, n => NestFire.Fan(host, time, ball, firsts[n % 6] + 135, 4, 90)));
                        b.Rhythms.Add(new NestRhythm(0, 1000, n => NestFire.Aimed(host, time, small, 3, 20, 14)));
                    }
                    else if (color == 'B')
                    {
                        b.Rhythms.Add(new NestRhythm(0, 200, n => NestFire.Fan(host, time, ball, 180 + 15 * (n % 4) + 150, 6, 60)));
                        b.Rhythms.Add(new NestRhythm(0, 1000, n => NestFire.Aimed(host, time, big, 3, 70, 14)));
                    }
                    else
                    {
                        b.Rhythms.Add(new NestRhythm(0, 1600, n => NestFire.Aimed(host, time, small, 3, 45, 14)));
                        b.Rhythms.Add(new NestRhythm(400, 2000, n => NestFire.Aimed(host, time, big, 2, 15, 14)));
                        b.Rhythms.Add(new NestRhythm(4000, 0, n =>
                        {
                            NestFire.Aimed(host, time, big, 3, 90, 14);
                            NestFire.Fan(host, time, 4, 270 + 172.5, 16, 22.5);
                            NestFire.Aimed(host, time, small, 3, 12, 14);
                        }));
                    }
                    break;
            }
        }
    }

    internal class NestSlbbBombs : Behavior
    {
        private const int Every = 2000;
        private const double Range = 16;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (int)state - time.thisTickTimes;
            if (left > 0) { state = left; return; }
            var p = NestFire.Nearest(host, Range);
            if (p == null) { state = 0; return; }
            NestFire.Bomb(host, p.X, p.Y, 0xff0000ff, 2, 120, ConditionEffectIndex.Weak, 3000);
            state = Every;
        }
    }

    internal class NestSelfHeal : Behavior
    {
        private readonly int amount;
        private readonly double[] shares;

        public NestSelfHeal(int amount, params double[] shares)
        {
            this.amount = amount;
            this.shares = shares;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int done = (int)state;
            if (done >= shares.Length || NestFire.Share(host) > shares[done]) return;
            NestFire.Heal(host, amount);
            state = done + 1;
        }
    }

    internal class NestScatter : Behavior
    {
        private static long litterTick = -1;
        private static readonly Dictionary<long, double[]> litters = new Dictionary<long, double[]>();
        private readonly int waitMs, hopMs, holdMs;
        private readonly double speed;

        private sealed class Hop { public int Ms; public double Dx, Dy; public float X, Y; }

        public NestScatter(int waitMs, int hopMs, double speed, int holdMs)
        {
            this.waitMs = waitMs;
            this.hopMs = hopMs;
            this.speed = speed;
            this.holdMs = holdMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            double a;
            lock (litters)
            {
                if (litterTick != time.tickCount) { litters.Clear(); litterTick = time.tickCount; }
                long spot = (long)Math.Round(host.X * 4) << 32 | (uint)(int)Math.Round(host.Y * 4);
                double[] l;
                if (!litters.TryGetValue(spot, out l)) litters[spot] = l = new[] { 0, NestFire.Rand.NextDouble() * 2 * Math.PI };
                a = l[1] + l[0]++ * 137.508 * Math.PI / 180;
            }
            state = new Hop { Dx = Math.Cos(a), Dy = Math.Sin(a), X = host.X, Y = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var h = state as Hop;
            if (h == null || h.Ms >= holdMs) return;
            int from = h.Ms;
            h.Ms += time.thisTickTimes;
            if (host.X.CompareTo(h.X) != 0 || host.Y.CompareTo(h.Y) != 0) { host.Move(h.X, h.Y); host.UpdateCount++; }
            int ms = Math.Min(h.Ms, waitMs + hopMs) - Math.Max(from, waitMs);
            if (ms <= 0) return;
            double step = speed * ms / 1000.0;
            host.ValidateAndMove((float)(host.X + h.Dx * step), (float)(host.Y + h.Dy * step));
            host.UpdateCount++;
            h.X = host.X;
            h.Y = host.Y;
        }
    }

    internal class NestBrood : Behavior
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, Dictionary<string, NestLitter>> Litters =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, Dictionary<string, NestLitter>>();

        private readonly string[] names;
        private readonly int min, max, everyMs, cap;
        private readonly double range;

        public NestBrood(int min, int max, int everyMs, double range, int cap, params string[] names)
        {
            this.names = names;
            this.min = min;
            this.max = max;
            this.everyMs = everyMs;
            this.range = range;
            this.cap = cap;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int)state + time.thisTickTimes;
            if (NestFire.Nearest(host, range) == null) { state = 0; return; }
            if (ms < everyMs) { state = ms; return; }
            state = ms - everyMs;
            Of(host, names[0], cap).Breed(host, names[NestFire.Rand.Next(names.Length)], NestFire.Rand.Next(min, max + 1));
        }

        internal static NestLitter Of(Entity host, string first, int cap)
        {
            var mine = Litters.GetOrCreateValue(host);
            NestLitter litter;
            if (!mine.TryGetValue(first, out litter)) mine[first] = litter = new NestLitter(cap);
            return litter;
        }
    }

    internal class NestHiveLitter : Behavior
    {
        internal static readonly string[] Killers = { "EH Fat Bees", "EH Red Fat Bees", "EH Blue Fat Bees" };
        private const int EveryMs = 2000, SmallCap = 5, KillerCap = 4;
        private const double Range = 16;
        private readonly int small, pairEvery;
        private readonly bool atOnce;

        private sealed class Clock { public int Ms, N; }

        public NestHiveLitter(int small, int pairEvery, bool atOnce)
        {
            this.small = small;
            this.pairEvery = pairEvery;
            this.atOnce = atOnce;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Clock { Ms = atOnce ? EveryMs : 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Clock;
            if (c == null) state = c = new Clock();
            if (NestFire.Nearest(host, Range) == null) { c.Ms = atOnce && c.N == 0 ? EveryMs : 0; return; }
            c.Ms += c.N == 0 && atOnce ? 0 : time.thisTickTimes;
            if (c.Ms < EveryMs) return;
            c.Ms -= EveryMs;
            NestBrood.Of(host, "EH Small Bees", SmallCap).Breed(host, "EH Small Bees", small);
            if (c.N++ % pairEvery == 0) Pair(host);
        }

        internal static void Pair(Entity host)
        {
            var litter = NestBrood.Of(host, Killers[0], KillerCap);
            for (int i = 0; i < 2; i++) litter.Breed(host, Killers[NestFire.Rand.Next(Killers.Length)], 1);
        }

        internal class OnDeath : Behavior
        {
            protected internal override void Resolve(State parent)
            {
                parent.Death += (sender, e) =>
                {
                    if (e.Host.Owner == null) return;
                    for (int i = 0; i < 2; i++) NestFire.Make(e.Host.Owner, Killers[NestFire.Rand.Next(Killers.Length)], e.Host.X, e.Host.Y);
                };
            }

            protected override void TickCore(Entity host, RealmTime time, ref object state) { }
        }
    }

    internal sealed class NestHealOver
    {
        private readonly int amount, ms;
        private int done, elapsed;

        public NestHealOver(int amount, int ms)
        {
            this.amount = amount;
            this.ms = ms;
        }

        public bool Step(Entity host, int tickMs)
        {
            elapsed = Math.Min(ms, elapsed + tickMs);
            int due = (int)((long)amount * elapsed / ms);
            if (due > done) { NestFire.Heal(host, due - done); done = due; }
            return elapsed >= ms;
        }
    }

    internal class NestPortal : Behavior
    {
        private readonly string portal;

        public NestPortal(string portal)
        {
            this.portal = portal;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            var entity = Entity.Resolve(host.Manager, portal);
            if (entity == null) return;
            entity.Move(host.X, host.Y);
            var door = entity as Portal;
            if (door != null && door.Descriptor.DungeonName != null) SpawnOnDeath.OpenDropped(door);
            host.Owner.EnterWorld(entity);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
