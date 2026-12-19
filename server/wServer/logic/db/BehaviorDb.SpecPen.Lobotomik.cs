using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using db;
using wServer.logic.behaviors;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ SpecPenLobotomik = () => Behav()
            .Init("SpecPen Doctor Lobotomik", new State(new LobotomikFight()));
    }
}

namespace wServer.logic.behaviors
{
    internal enum LbtPhase { Symphony, Potions, Electroshock, Transformation, Sutures }

    internal class LobotomikFight : Behavior
    {
        public const string Helper1 = "SpecPen Lobotomik Helper 1", Helper2 = "SpecPen Lobotomik Helper 2", Helper5 = "SpecPen Lobotomik Helper 5",
            Helper7 = "SpecPen Lobotomik Helper 7", Emitter = "SpecPen Lobotomik Needle Emitter", PotionsTurret = "SpecPen Lobotomik Potions Turret",
            Cauldron = "SpecPen Lobotomik Cauldron", FormTurret = "SpecPen Lobotomik Transformation Turret", Form = "SpecPen LBT Transformation 2",
            Minion = "SpecPen LBT Transformation 2 Minion", ReturnTp = "SpecPen Return TP";
        public const double WakeRange = 12;
        public const int PhaseMs = 30250, ChangeMs = 2840, FormChangeMs = 2040;
        private const double Range = 30;

        private enum Stage { Asleep, Intro, Change, Phase, Form, Leaving }

        private static readonly ConditionalWeakTable<Entity, Fight> fights = new ConditionalWeakTable<Entity, Fight>();

        private static readonly double[][] Spots = { new[] { 2.0, 4 }, new[] { -2.0, 4 }, new[] { 2.0, -4 }, new[] { -2.0, -4 }, new[] { 5.0, 0 }, new[] { -5.0, 0 } };
        private static readonly double[][] Corners = { new[] { 12.0, 12 }, new[] { -12.0, 12 }, new[] { -12.0, -12 }, new[] { 12.0, -12 } };

        private static readonly Dictionary<LbtPhase, string> Taunts = new Dictionary<LbtPhase, string>
        {
            { LbtPhase.Symphony, "Behold the music of my Symphony Torturesta!" },
            { LbtPhase.Potions, "Potions Potions POTIONS! EeAHahahahaha!" },
            { LbtPhase.Electroshock, "It seems that the subjects could use a little ELECTROSHOCK THERAPY!" },
            { LbtPhase.Transformation, "This calls for self-experimentation!" },
            { LbtPhase.Sutures, "I hypothesize plenty of sutures in YOUR future! Gaheeheehahee!" },
        };

        private sealed class Later
        {
            public int At;
            public Action Act;
        }

        private sealed class Pot
        {
            public Entity E;
            public int Colour;
            public bool Used;
        }

        private sealed class Fight
        {
            public Stage Stage = Stage.Asleep;
            public LbtPhase Phase;
            public bool HasPhase;
            public int Ms;
            public double Hx, Hy;
            public RealmTime Time;
            public readonly List<Every> Clocks = new List<Every>();
            public readonly List<Later> Laters = new List<Later>();
            public readonly List<Entity> Helpers = new List<Entity>();
            public readonly List<Pot> Cauldrons = new List<Pot>();
            public readonly List<Entity> Minions = new List<Entity>();
            public readonly List<int[]> MinionPace = new List<int[]>();
            public Entity FormE;
            public bool FormEnding;
            public int PhaseStartHp;
            public bool Capped, Still;
            public double Tx = double.NaN, Ty, Heading;
            public int NextP3;
            public readonly Queue<LbtPhase> Forced = new Queue<LbtPhase>();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { Hx = host.X, Hy = host.Y };
            fights.Remove(host);
            fights.Add(host, f);
            host.SetPresentationStyle("Invis", time);
            Marble.On(host, ConditionEffectIndex.Invincible, true);
            Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            state = f;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var e = host as Enemy;
            if (f == null || e == null || host.Owner == null) return;
            f.Time = time;
            int dt = time.thisTickTimes;
            if (f.Stage == Stage.Asleep)
            {
                if (host.GetNearestEntity(WakeRange, null) == null) return;
                Intro(host, f);
                return;
            }
            f.Ms += dt;
            Every.Run(f.Clocks, f.Ms);
            RunLaters(f);
            if (host.Owner == null) return;
            Move(host, f, dt);
            MoveMinions(f, dt);
            if (f.Stage == Stage.Phase && !f.Capped && e.HP <= f.PhaseStartHp - e.MaxHP / 2)
            {
                f.Capped = true;
                Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            }
            if ((f.Stage == Stage.Phase || f.Stage == Stage.Change) && e.HP <= Math.Max(1, e.MaxHP / 100))
                Leave(host, f);
            else if (f.Stage == Stage.Form && !f.FormEnding && f.FormE != null)
            {
                var form = f.FormE as Enemy;
                if (form == null || form.Owner == null || form.HP <= Math.Max(1, form.MaxHP / 100)) FormEnd(host, f);
            }
        }

        private static void Reset(Fight f, Stage s)
        {
            f.Stage = s;
            f.Ms = 0;
            f.Clocks.Clear();
            f.Laters.Clear();
        }

        private static void At(Fight f, int ms, Action act) { f.Laters.Add(new Later { At = ms, Act = act }); }

        private static void RunLaters(Fight f)
        {
            while (true)
            {
                var due = f.Laters.Where(l => l.At <= f.Ms).OrderBy(l => l.At).FirstOrDefault();
                if (due == null) return;
                f.Laters.Remove(due);
                due.Act();
            }
        }

        private static void Intro(Entity host, Fight f)
        {
            Reset(f, Stage.Intro);
            Style(host, f, "SetSmoke");
            SpecPenTorture.ClearLab(host, f.Hx, f.Hy, false);
            At(f, SpecPenTorture.BringMs, () => SpecPenTorture.BringPlayers(host, f.Hx, f.Hy));
            At(f, SpecPenTorture.PylonsGoMs, () => SpecPenTorture.ClearLab(host, f.Hx, f.Hy, true));
            At(f, 1840, () => Marble.Say(host, "Welcome to the lab, subjects!"));
            At(f, 2040, () => Style(host, f, ""));
            At(f, 4900, () => Marble.Say(host, "You're just in time for my latest experiment!"));
            At(f, 7930, () => Marble.Say(host, "Don't you worry, I've made extra precautions to make sure that this procedure is as PAINFUL as possible! EhehehahaHAhaAH!"));
            At(f, 8140, () => Style(host, f, "SetLaugh"));
            At(f, 11190, () => Style(host, f, ""));
            At(f, 12230, () =>
            {
                Marble.On(host, ConditionEffectIndex.Invincible, false);
                Change(host, f, Pick(f), false);
            });
        }

        private static LbtPhase Pick(Fight f)
        {
            if (f.Forced.Count > 0) return f.Forced.Dequeue();
            var pool = Enum.GetValues(typeof(LbtPhase)).Cast<LbtPhase>().Where(p => !f.HasPhase || p != f.Phase).ToList();
            return pool[Random.Next(pool.Count)];
        }

        private static void Change(Entity host, Fight f, LbtPhase next, bool vanish = true)
        {
            Reset(f, Stage.Change);
            Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            Marble.On(host, ConditionEffectIndex.ArmorBroken, false);
            f.Still = false;
            if (vanish) Style(host, f, "Invis");
            ClearHelpers(host, f);
            At(f, 200, () =>
            {
                Home(host, f);
                Style(host, f, "SetSmoke");
            });
            if (next != LbtPhase.Transformation) At(f, 2200, () => Style(host, f, ""));
            At(f, next == LbtPhase.Transformation ? FormChangeMs : ChangeMs, () => StartPhase(host, f, next));
        }

        private static void StartPhase(Entity host, Fight f, LbtPhase p)
        {
            Reset(f, p == LbtPhase.Transformation ? Stage.Form : Stage.Phase);
            f.Phase = p;
            f.HasPhase = true;
            f.Capped = false;
            f.FormEnding = false;
            f.FormE = null;
            f.PhaseStartHp = (host as Enemy).HP;
            f.Tx = double.NaN;
            Marble.Say(host, Taunts[p]);
            if (p == LbtPhase.Transformation)
            {
                Transformation(host, f);
                return;
            }
            At(f, 200, () => Style(host, f, "SetLaugh"));
            At(f, 3200, () =>
            {
                Style(host, f, "");
                if (!f.Capped) Marble.On(host, ConditionEffectIndex.Invulnerable, false);
            });
            At(f, PhaseMs, () => Change(host, f, Pick(f)));
            switch (p)
            {
                case LbtPhase.Symphony: Walls(host, f, false); Songs(host, f); break;
                case LbtPhase.Potions: Potions(host, f); break;
                case LbtPhase.Electroshock: Electroshock(host, f); break;
                case LbtPhase.Sutures: Walls(host, f, true); Sutures(host, f); break;
            }
        }

        private static void Leave(Entity host, Fight f)
        {
            Reset(f, Stage.Leaving);
            Marble.On(host, ConditionEffectIndex.Invincible, true);
            Marble.On(host, ConditionEffectIndex.Invulnerable, true);
            Style(host, f, "Invis");
            At(f, 200, () =>
            {
                Home(host, f);
                Style(host, f, "SetSmoke");
            });
            At(f, 1010, () => ClearHelpers(host, f));
            At(f, 2230, () => Marble.Say(host, "Ow ow ow OoooWwW! The subject isn't supposed to fight back!"));
            At(f, 5480, () => Marble.Say(host, "Seems like my concoctions aren't up to the Warden's standards yet... Oh well!"));
            At(f, 7730, () => Marble.Say(host, "Toodaloo for now! Nyehehehehe!"));
            At(f, 7930, () => Style(host, f, "SetLaugh"));
            At(f, 10190, () =>
            {
                World w = host.Owner;
                if (w == null) return;
                double x = f.Hx - 0.5, y = f.Hy;
                if (!(w is wServer.realm.worlds.SpectralPenitentiary))
                    w.Timers.Add(new WorldTimer(4920, (world, t) =>
                    {
                        if (!world.Manager.GameData.IdToObjectType.ContainsKey(ReturnTp)) return;
                        Entity tp = Entity.Resolve(world.Manager, ReturnTp);
                        tp.Move((float) x, (float) y);
                        world.EnterWorld(tp);
                    }));
                var e = host as Enemy;
                if (e != null) e.Death(f.Time);
                else w.LeaveWorld(host);
            });
        }

        private static void Walls(Entity host, Fight f, bool turned)
        {
            foreach (int side in new[] { 1, -1 })
            {
                double[] h1 = Turn(0, 9 * side, turned);
                Entity w1 = Spawn(host, f, Helper1, h1[0], h1[1]);
                double wallAngle = (side > 0 ? 270 : 90) + (turned ? 90 : 0);
                var wall = new List<double[]>();
                for (int x = -13; x <= 13; x++) wall.Add(Turn(x, 12 * side, turned));
                At(f, 1400, () => Row(f, w1, 2, wall, wallAngle));
                f.Clocks.Add(new Every(2400, 1010, n => Row(f, w1, 1, wall, wallAngle)));
                double[] s1 = Turn(-10, 5 * side, turned), s2 = Turn(10, 5 * side, turned);
                f.Clocks.Add(new Every(2400, 200, n =>
                {
                    Shot(f, w1, 0, s1, 0 + (turned ? 90 : 0));
                    Shot(f, w1, 0, s2, 180 + (turned ? 90 : 0));
                }));

                double[] h2 = Turn(11 * side, 0, turned);
                Entity w2 = Spawn(host, f, Helper2, h2[0], h2[1]);
                int delay = side > 0 ? 0 : 4500;
                var streams = new List<Tuple<int, double[], double>>();
                for (int c = 10; c <= 12; c++)
                {
                    int id = c == 10 ? 0 : 1;
                    streams.Add(Tuple.Create(id, Turn(c * side, -5, turned), 90.0 + (turned ? 90 : 0)));
                    streams.Add(Tuple.Create(id, Turn(c * side, 5, turned), 270.0 + (turned ? 90 : 0)));
                }
                At(f, 1400 + delay, () => { foreach (var s in streams) Shot(f, w2, 2, s.Item2, s.Item3); });
                f.Clocks.Add(new Every(2400 + delay, 200, n => { foreach (var s in streams) Shot(f, w2, s.Item1, s.Item2, s.Item3); }));
            }
        }

        private static void Songs(Entity host, Fight f)
        {
            Entity h5 = Spawn(host, f, Helper5, 0, 0);
            Func<int, double[]> lane = i => new[] { -11.0, i - 4.0 };
            f.Clocks.Add(new Every(4080, 1010, n =>
            {
                int gap = Random.Next(8);
                for (int i = 0; i < 9; i++) if (i != gap && i != gap + 1) Shot(f, h5, 1, lane(i), 0);
            }, 4080 + 5 * 1010));
            f.Clocks.Add(new Every(9960, 200, n =>
            {
                double s = (n * 0.75) % 8 - 4;
                Shot(f, h5, 0, new[] { -11.0, s }, 0);
                Shot(f, h5, 0, new[] { -11.0, -s }, 0);
            }, 9960 + 29 * 200));
            f.NextP3 = 16630;
            f.Clocks.Add(new Every(16630, 200, n =>
            {
                if (n % 2 == 0) Shot(f, h5, 2, lane(Random.Next(9)), 0);
                if (f.Ms >= f.NextP3)
                {
                    Shot(f, h5, 3, lane(Random.Next(9)), 0);
                    f.NextP3 = f.Ms + 600 + Random.Next(801);
                }
            }, 23150));
            f.Clocks.Add(new Every(23350, 1210, n => Shot(f, h5, 5, lane(Random.Next(9)), 0)));
            f.Clocks.Add(new Every(23955, 1210, n => Shot(f, h5, 7, lane(Random.Next(9)), 0)));
            f.Clocks.Add(new Every(23350, 200, n =>
            {
                Shot(f, h5, 8, lane(Random.Next(9)), 0);
                Shot(f, h5, (n / 3) % 2 == 0 ? 4 : 6, lane(Random.Next(9)), 0);
            }));
        }

        private static void Sutures(Entity host, Fight f)
        {
            Entity em = Spawn(host, f, Emitter, 0, 0);
            f.Clocks.Add(new Every(1400, 5500, n =>
            {
                bool east = n % 2 == 0;
                var spots = new List<double[]>();
                if (east) for (int k = 0; k < 9; k++) spots.Add(new[] { -5.5, -9.0 + 2 * k });
                else for (int k = 0; k < 8; k++) spots.Add(new[] { 5.5, -8.0 + 2 * k });
                double a = east ? 0 : 180;
                Row(f, em, 1, spots, a);
                At(f, f.Ms + 1020, () => Row(f, em, 0, spots, a));
            }));
            f.Clocks.Add(new Every(3200, 410, n => Marble.Fire(host, f.Time, 2, f.Heading + 90, 2, 180)));
            f.Clocks.Add(new Every(3200, 2040, n =>
            {
                double b = n * 12.5;
                for (int k = 0; k < 8; k++)
                {
                    double a = b + 45 * k, r = a * Math.PI / 180;
                    Marble.FireFrom(host, f.Time, 3, host.X + 0.6 * Math.Cos(r), host.Y + 0.6 * Math.Sin(r), a, 1, 0);
                }
            }));
        }

        private static void Potions(Entity host, Fight f)
        {
            f.Clocks.Add(new Every(3200, 3260, n =>
            {
                double b = 225 + 45 * n;
                foreach (double o in new[] { 0.0, 20, -20 }) Marble.Fire(host, f.Time, 0, b + o, 4, 90);
            }));
            for (int c = 0; c < 4; c++)
            {
                Entity t = Spawn(host, f, PotionsTurret, Corners[c][0], Corners[c][1], "SetAppear");
                double first = 180 + 90 * c;
                f.Clocks.Add(new Every(1000, 410, n =>
                {
                    int slot = n % 14;
                    if (slot == 0) t.SetPresentationStyle("SetAttack", f.Time);
                    if (slot < 7) Marble.Fire(t, f.Time, 0, first + 15 * slot, 1, 0);
                    else if (slot == 7) t.SetPresentationStyle("SetIdle", f.Time);
                }));
            }
            f.Cauldrons.Clear();
            int c1 = Random.Next(3), c2 = (c1 + 1 + Random.Next(2)) % 3;
            foreach (var s in Spots)
            {
                int colour = Random.Next(2) == 0 ? c1 : c2;
                Entity ce = Spawn(host, f, Cauldron, s[0], s[1], "RYB"[colour] + "M");
                f.Cauldrons.Add(new Pot { E = ce, Colour = colour });
            }
            f.Clocks.Add(new Every(2000, 5600, n =>
            {
                var free = f.Cauldrons.Where(c => !c.Used && c.E.Owner != null).ToList();
                if (free.Count == 0) return;
                var cd = free[Random.Next(free.Count)];
                cd.Used = true;
                Marble.Flash(cd.E, 0.5f, 2, CauldronColours[cd.Colour]);
                double a0 = Random.Next(360), turn = cd.Colour == 1 ? 40 : 30;
                for (int v = 0; v < 8; v++)
                {
                    int k = v;
                    At(f, f.Ms + 1000 + 410 * k, () => { if (cd.E.Owner != null) Marble.Fire(cd.E, f.Time, cd.Colour, a0 + turn * k, 3, 120); });
                }
                At(f, f.Ms + 1000 + 410 * 8, () => { if (cd.E.Owner != null) cd.E.SetPresentationStyle("RYB"[cd.Colour] + "F", f.Time); });
                At(f, f.Ms + 2000 + 410 * 8, () => { if (cd.E.Owner != null) cd.E.SetPresentationStyle("Normal", f.Time); });
            }));
        }

        private static readonly uint[] CauldronColours = { 0xFF0000, 0xFFFF00, 0x0000FF };

        private static void Electroshock(Entity host, Fight f)
        {
            Entity h7 = null;
            At(f, 1430, () =>
            {
                h7 = Spawn(host, f, Helper7, 0, 0);
                f.Clocks.Add(new Every(f.Ms, 200, n => { if (h7.Owner != null) Marble.Fire(h7, f.Time, 1, Random.Next(360), 2, 180); }));
                f.Clocks.Add(new Every(f.Ms, 1030, n =>
                {
                    double a = Random.Next(360);
                    for (int k = 0; k < 3; k++) At(f, f.Ms + 200 * k, () => { if (h7.Owner != null) Marble.Fire(h7, f.Time, 0, a, 3, 120); });
                }));
            });
            f.Clocks.Add(new Every(3200, 1230, n => { if (!f.Still) Marble.Aimed(host, f.Time, 6, 3, 20); }));
            foreach (int clear in new[] { 13300, 25980 })
            {
                At(f, clear - 2460, () => { f.Still = true; Flashes(host, h7, 1f, 1); });
                At(f, clear - 1460, () => Flashes(host, h7, 0.5f, 2));
                At(f, clear - 360, () => Flashes(host, h7, 0.25f, 4));
                At(f, clear, () => Marble.Say(host, "CLEAR!"));
                At(f, clear + 820, () =>
                {
                    Style(host, f, "SetShock");
                    double b = Random.Next(360);
                    for (int k = 0; k < 16; k++)
                    {
                        int i = k;
                        At(f, f.Ms + 200 * i, () => Marble.Fire(host, f.Time, 5, b + 10 * i, 5, 72));
                    }
                });
                At(f, clear + 4020, () => f.Still = false);
                At(f, clear + 3890, () =>
                {
                    Style(host, f, "SetLaugh");
                    Marble.On(host, ConditionEffectIndex.ArmorBroken, true);
                });
                At(f, clear + 5930, () => Marble.On(host, ConditionEffectIndex.ArmorBroken, false));
                At(f, clear + 6890, () => { if (f.Stage == Stage.Phase) Style(host, f, ""); });
            }
        }

        private static void Flashes(Entity host, Entity h7, float period, float cycles)
        {
            Marble.Flash(host, period, cycles, 0x38EBFF);
            if (h7 != null && h7.Owner != null) Marble.Flash(h7, period, cycles, 0x38EBFF);
        }

        private static void Transformation(Entity host, Fight f)
        {
            f.Minions.Clear();
            f.MinionPace.Clear();
            At(f, 2440, () =>
            {
                f.FormE = Spawn(host, f, Form, 5, -5);
                f.Helpers.Remove(f.FormE);
                Marble.On(f.FormE, ConditionEffectIndex.Invulnerable, true);
                Marble.Flash(f.FormE, 0.5f, 2, 0xBB550D);
                for (int c = 0; c < 4; c++)
                {
                    Entity t = Spawn(host, f, FormTurret, Corners[c][0], Corners[c][1], "SetAppear");
                    double toHome = 225 + 90 * c;
                    f.Clocks.Add(new Every(f.Ms + 1000, 3000, n =>
                    {
                        for (int id = 1; id <= 3; id++)
                        {
                            int k = id;
                            At(f, f.Ms + 200 * (k - 1), () => { if (t.Owner != null) Marble.Fire(t, f.Time, k, n % 2 == 0 ? toHome : toHome - 22.5, n % 2 == 0 ? 1 : 2, 45); });
                        }
                    }));
                }
            });
            At(f, 2640, () =>
            {
                Style(host, f, "InvisNoHud");
                Marble.On(host, ConditionEffectIndex.Invincible, true);
            });
            At(f, 4480, () =>
            {
                if (FormGone(f)) return;
                Marble.Say(f.FormE, "Snap Snap Snap!");
                for (int i = 0; i < Spots.Length; i++) Throw(f, Spots[i][0], Spots[i][1]);
            });
            At(f, 5510, () =>
            {
                if (FormGone(f)) return;
                for (int i = 0; i < Spots.Length; i++) AddMinion(host, f, Spots[i][0], Spots[i][1], i);
            });
            At(f, 5720, () => { if (!FormGone(f)) Marble.On(f.FormE, ConditionEffectIndex.Invulnerable, false); });
            f.Clocks.Add(new Every(5720, 2040, n =>
            {
                if (FormGone(f)) return;
                for (int id = 0; id <= 3; id++) Marble.Fire(f.FormE, f.Time, id, 300 + 30 * n, 2, 180);
            }, 5720 + 5 * 2040));
            At(f, 16130, () =>
            {
                if (FormGone(f)) return;
                Marble.Say(f.FormE, "Clap Clap Clap!");
                foreach (var s in new[] { new[] { 0.0, -3 }, new[] { -3.0, 0 }, new[] { 0.0, 3 }, new[] { 3.0, 0 } }) Throw(f, s[0], s[1]);
                Marble.Flash(f.FormE, 0.5f, 2, 0xFF0000);
            });
            At(f, 16330, () => { if (!FormGone(f)) Marble.On(f.FormE, ConditionEffectIndex.Invulnerable, true); });
            At(f, 17170, () =>
            {
                if (FormGone(f)) return;
                foreach (var s in new[] { new[] { 0.0, -3 }, new[] { -3.0, 0 }, new[] { 0.0, 3 }, new[] { 3.0, 0 } }) AddMinion(host, f, s[0], s[1], -1);
            });
            At(f, 18390, () => { if (!FormGone(f)) Marble.On(f.FormE, ConditionEffectIndex.Invulnerable, false); });
            f.Clocks.Add(new Every(18390, 1640, n =>
            {
                if (FormGone(f)) return;
                for (int tries = 0; tries < 8; tries++)
                {
                    double a = Random.NextDouble() * 2 * Math.PI, d = 3 + Random.NextDouble() * 3;
                    double x = f.FormE.X + Math.Cos(a) * d, y = f.FormE.Y + Math.Sin(a) * d;
                    if (Math.Abs(x - f.Hx) > 11 || Math.Abs(y - f.Hy) > 11) continue;
                    f.FormE.Move((float) x, (float) y);
                    f.FormE.UpdateCount++;
                    break;
                }
                for (int id = 4; id <= 7; id++) Marble.Aimed(f.FormE, f.Time, id, 2, 30);
            }));
            f.Clocks.Add(new Every(6000, 610, n =>
            {
                foreach (var m in f.Minions) if (m.Owner != null) Marble.Aimed(m, f.Time, 0, 1, 0);
            }));
        }

        private static bool FormGone(Fight f) { return f.FormE == null || f.FormE.Owner == null || f.FormEnding; }

        private static void Throw(Fight f, double dx, double dy)
        {
            f.FormE.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, Color = new ARGB(0xffbb550d), TargetId = f.FormE.Id,
                PosA = new Position { X = (float) (f.Hx + dx), Y = (float) (f.Hy + dy) }, PosB = new Position { X = f.FormE.X, Y = f.FormE.Y },
                Duration = 1f,
            }, null);
        }

        private static void AddMinion(Entity host, Fight f, double dx, double dy, int pace)
        {
            Entity m = Spawn(host, f, Minion, dx, dy);
            f.Minions.Add(m);
            f.MinionPace.Add(new[] { pace, 1 });
        }

        private static void FormEnd(Entity host, Fight f)
        {
            f.FormEnding = true;
            f.Clocks.Clear();
            f.Laters.Clear();
            f.Ms = 0;
            Entity form = f.FormE;
            if (form != null && form.Owner != null)
            {
                Marble.Flash(form, 0.5f, 1, 0xBB550D);
                Marble.On(form, ConditionEffectIndex.Invulnerable, true);
            }
            At(f, 600, () => { if (form != null && form.Owner != null) form.Owner.LeaveWorld(form); });
            At(f, 1000, () =>
            {
                Marble.On(host, ConditionEffectIndex.Invincible, false);
                Home(host, f);
                Style(host, f, "SetSmoke");
            });
            At(f, 1200, () => ClearHelpers(host, f));
            At(f, 3000, () => Style(host, f, ""));
            At(f, 3660, () => StartPhase(host, f, Pick(f)));
        }

        private static void Move(Entity host, Fight f, int dt)
        {
            if (f.Stage == Stage.Form && !FormGone(f) && f.Ms < 18390) Marble.MoveTo(f.FormE, f.Hx, f.Hy, 4, dt);
            if (f.Stage != Stage.Phase || f.Still || f.Ms < 3200) return;
            bool runs = f.Phase == LbtPhase.Sutures;
            double speed = runs ? 5 : 4;
            if (double.IsNaN(f.Tx))
            {
                if (runs) { f.Tx = f.Hx + Random.NextDouble() * 22 - 11; f.Ty = f.Hy + Random.NextDouble() * 14 - 7; }
                else
                {
                    double r = (f.Phase == LbtPhase.Symphony ? 12 : 6) * Math.Sqrt(Random.NextDouble()), a = Random.NextDouble() * 2 * Math.PI;
                    f.Tx = Math.Max(f.Hx - 12, Math.Min(f.Hx + 12, f.Hx + Math.Cos(a) * r));
                    f.Ty = Math.Max(f.Hy - 12, Math.Min(f.Hy + 12, f.Hy + Math.Sin(a) * r));
                }
                f.Heading = Math.Atan2(f.Ty - host.Y, f.Tx - host.X) * 180 / Math.PI;
            }
            if (Marble.MoveTo(host, f.Tx, f.Ty, speed, dt)) f.Tx = double.NaN;
        }

        private static void MoveMinions(Fight f, int dt)
        {
            for (int i = 0; i < f.Minions.Count; i++)
            {
                Entity m = f.Minions[i];
                int[] p = f.MinionPace[i];
                if (m.Owner == null || p[0] < 0) continue;
                double sx = Spots[p[0]][0], sy = Spots[p[0]][1], d = Math.Sqrt(sx * sx + sy * sy);
                double reach = p[1] > 0 ? d + 3 : Math.Max(1, d - 3);
                if (Marble.MoveTo(m, f.Hx + sx / d * reach, f.Hy + sy / d * reach, 4, dt)) p[1] = -p[1];
            }
        }

        private static double[] Turn(double x, double y, bool turned) { return turned ? new[] { -y, x } : new[] { x, y }; }

        private static void Shot(Fight f, Entity from, int id, double[] at, double angle)
        {
            if (from.Owner == null) return;
            Marble.FireFrom(from, f.Time, id, f.Hx + at[0], f.Hy + at[1], angle, 1, 0);
        }

        private static void Row(Fight f, Entity from, int id, List<double[]> spots, double angle)
        {
            foreach (var s in spots) Shot(f, from, id, s, angle);
        }

        private static Entity Spawn(Entity host, Fight f, string name, double dx, double dy, string style = null)
        {
            Entity e = Marble.Spawn(host, name, f.Hx + dx, f.Hy + dy);
            if (style != null) e.SetPresentationStyle(style, f.Time);
            f.Helpers.Add(e);
            return e;
        }

        private static void ClearHelpers(Entity host, Fight f)
        {
            World w = host.Owner;
            foreach (var e in f.Helpers.Concat(f.Minions).Concat(f.Cauldrons.Select(c => c.E)))
                if (e.Owner == w && w != null) w.LeaveWorld(e);
            f.Helpers.Clear();
            f.Minions.Clear();
            f.MinionPace.Clear();
            f.Cauldrons.Clear();
        }

        private static void Home(Entity host, Fight f)
        {
            host.Move((float) f.Hx, (float) f.Hy);
            host.UpdateCount++;
        }

        private static void Style(Entity host, Fight f, string style) { host.SetPresentationStyle(style, f.Time); }

    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
