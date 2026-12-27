using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double McReach = 30;
        internal const string McKey = "SpecPen Murcian Key Helper", McConveyor = "SpecPen Murcian Conveyor";
        internal const string McUpperPick = "upper pick", McLowerPick = "lower pick";
        internal static readonly string[] McUpper = { "bars", "clock", "law", "roulette", "winds" }, McLower = { "slow", "treadmill", "bars2", "roulette2" };

        private static readonly string[] McHelpers =
        {
            "SpecPen Murcian Helper 1", "SpecPen Murcian Helper 2", "SpecPen Murcian Helper 3", "SpecPen Murcian Helper 4",
            "SpecPen Murcian Clone", "SpecPen Murcian Gavel", "SpecPen M4 Lanes", "SpecPen Murcian Intermission VFX",
            MurcianWheel.Mark, MurcianChain.Line
        };

        private static ShootTurning McT(int id, int count, double gap, double angle, int coolDown, double turn = 0, int offset = 0,
            double[] lanes = null, bool randomEach = false)
        {
            return new ShootTurning(McReach, count, gap, id, angle, turn, coolDownOffset: offset, coolDown: coolDown, unseen: true,
                lanes: lanes, randomEach: randomEach);
        }

        private static Shoot McA(int id, int count, double gap, int coolDown, int offset = 0)
        {
            return new Shoot(McReach, count, gap, id, coolDownOffset: offset, coolDown: coolDown);
        }

        private static double[] McLine(int n, int sign)
        {
            return Enumerable.Range(0, n).Select(i => (double)(sign * i)).ToArray();
        }

        private static MurcianPlace McPut(string child, string state, int atMs, params float[] spots)
        {
            return new MurcianPlace("SpecPen Murcian " + child, state, spots, atMs);
        }

        private static MurcianPlace McDeathEdges(int atMs)
        {
            return McPut("Helper 2", "death", atMs, 0, 12, 12, 0, -12, 0, 0, -12);
        }

        private static MurcianPlace McDeathClones(int atMs)
        {
            return McPut("Clone", "death", atMs, -11, 0, -11, 2, -11, 4, -11, 6, -11, 7.5f, -9, 9.5f, -11, -2, -11, -4, 11, 1, 11, 3, 11, 5,
                10.5f, 7, 9.5f, 8.5f, 7.5f, 10.5f, 11, -1, 11, -3, 11, -5, 7.5f, -11, 9.5f, -9, 11, -7, -9, -10, -11, -8, -11, -6);
        }

        private static State McPick(string name, params string[] pool)
        {
            return new State(name,
                new MurcianClear(McHelpers),
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new PickUnusedTransition(200, name, pool));
        }

        private static State McPhase(string name, string next, int tauntAt, IStateChildren[] parent, params IStateChildren[] attack)
        {
            var kids = new List<IStateChildren>(parent)
            {
                new State(name + " 1",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReturnToSpawn(speed: 0.6),
                    new Flash(0xFFFFFF, 1, 1),
                    new TimedTransition(tauntAt, name + " 2")),
                new State(name + " 2",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(6900 - 200 - tauntAt, name + " 3")),
                new State(name + " 3", attack.Concat(new IStateChildren[]
                {
                    new DamageTakenTransition(0.2, next),
                    new TimedTransition(26800, next)
                }).ToArray())
            };
            return new State(name, kids.ToArray());
        }

        private static State[] McDash(string name, int shotgun, int rings = 2)
        {
            return new[]
            {
                new State(name + " chase",
                    new Follow(0.4, 20, 2),
                    McA(2, shotgun, 20, 810),
                    new TimedTransition(3050, name + " armored")),
                new State(name + " armored",
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new Flash(0xFF0000, 0.2, 4),
                    new Follow(0.6, 20, 0),
                    new MurcianHop(820, 1430),
                    new HardTimedTransition(2030, name + " hard ring"),
                    new TimedTransition(2030, name + " ring")),
                new State(name + " ring",
                    McT(14, 20, 18, 0, 200, randomEach: true, offset: 200),
                    new TimedTransition(200 * rings + 200, name + " broken")),
                new State(name + " hard ring",
                    McT(14, 20, 18, 0, 200, randomEach: true, offset: 200),
                    new TimedTransition(800, name + " broken")),
                new State(name + " broken",
                    new ConditionalEffect(ConditionEffectIndex.ArmorBroken),
                    new TimedTransition(2440, name + " chase"))
            };
        }

        private static State McBars(string name, string next, int tauntAt, bool six, IStateChildren[] extra)
        {
            var parent = new List<IStateChildren>
            {
                new MurcianSay(tauntAt, "You need to spend some time behind bars!"),
                new MurcianMarks(tauntAt + 100, 900, (x, y) => System.Math.Abs(y) > 8.5 || System.Math.Abs(x) > 10.5),
                McPut("Helper 1", "bars n", tauntAt, 0, -9), McPut("Helper 1", "bars s", tauntAt, 0, 9),
                McPut("Helper 2", "bars w", tauntAt, -11, 0), McPut("Helper 2", "bars e", tauntAt, 11, 0),
                McPut("Helper 3", "bars", tauntAt + 1000, six ? new float[] { -10, 8, -6, 8, -2, 8, 2, 8, 6, 8, 10, 8 } : new float[] { -10, 8, -6, 8, -2, 8, 2, 8, 6, 8 }),
                McPut("Helper 4", "bars", tauntAt + 1000, -8, -8, -4, -8, 0, -8, 4, -8, 8, -8)
            };
            for (int k = 0; k < 5; k++)
                parent.Add(new MurcianPlace("SpecPen M4 Lanes", "lane", k % 2 == 0 ? new float[] { 7, 0, 3, 0, -1, 0, -5, 0, -9, 0 }
                    : new float[] { 9, 0, 5, 0, 1, 0, -3, 0, -7, 0 }, tauntAt + 5000 + 6100 * k));
            parent.AddRange(extra);
            return new State(name, parent.ToArray());
        }

        private static IStateChildren[] McHeadRings()
        {
            return new IStateChildren[]
            {
                new Wander(0.25), new StayCloseToSpawn(0.4, 4),
                new Shoot(McReach, 9, 40, 0, fixedAngle: 160, coolDown: 3260, coolDownOffset: 600),
                new Shoot(McReach, 9, 40, 1, fixedAngle: 180, coolDown: 3260, coolDownOffset: 2230)
            };
        }

        private _ SpecPenMurcian = () => Behav()
            .Init("SpecPen Soulwarden Murcian",
                new State(
                    new MurcianDecoys(),
                    new State("upper",
                        new HardHpLessTransition(0.6, "hard sixty"),
                        new HpLessTransition(0.6, "sixty"),
                        new State("intro",
                            new MurcianPlace("SpecPen Murcian Anchor", null, null),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new MurcianSay(8150, "Congratulations on making it this far, prisoner. Are you ready for your final test?"),
                            new MurcianSay(11200, "I hope you're prepared, because your next challenge shall be..."),
                            new MurcianSay(14270, "ME!!!"),
                            new TimedTransition(17310, "keys")),
                        new State("keys",
                            new MurcianSay(0, "You'll never escape as long as I hold the keys to your fate!"),
                            new MurcianPlace("SpecPen Murcian Key Helper", null, new float[] { 0, -5, -4, 4, 4, 4 }, throwMs: 1000),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(380, "upper pick")),
                        McPick(McUpperPick, McUpper),
                        McBars("bars", "upper pick", 3450, false, new IStateChildren[]
                        {
                            new State("bars 1",
                                new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new ReturnToSpawn(speed: 0.6),
                                new Flash(0xFFFFFF, 1, 1),
                                new TimedTransition(3450, "bars 2")),
                            new State("bars 2",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(3250, "bars 3")),
                            new State("bars 3", McHeadRings().Concat(new IStateChildren[]
                            {
                                new DamageTakenTransition(0.2, "upper pick"),
                                new TimedTransition(26800, "upper pick")
                            }).ToArray())
                        }),
                        McPhase("clock", "upper pick", 3450, new IStateChildren[]
                        {
                            new MurcianSay(3450, "The clock is ticking towards your inevitable demise!"),
                            McPut("Helper 3", "clock", 3450, 0, 0),
                            McPut("Helper 2", "clock", 3450, 13, 0, 0, 13, -13, 0, 0, -13),
                            McPut("Helper 1", "clock", 4550, 4.95f, 4.95f, -4.95f, 4.95f, -4.95f, -4.95f, 4.95f, -4.95f)
                        },
                            McT(9, 16, 22.5, 280, 3260, turn: 10, offset: 0),
                            McT(10, 16, 22.5, 280, 3260, turn: 10, offset: 1630)),
                        McPhase("law", "upper pick", 3450, new IStateChildren[]
                        {
                            new MurcianSay(3450, "I am the LAW, and I shall have ORDER!"),
                            McPut("Clone", "law", 3450, 4, 0, 2, 3.46f, -2, 3.46f, -4, 0, -2, -3.46f, 2, -3.46f),
                            new MurcianPlace("SpecPen Murcian Gavel", "gavel", null, 3450, 3070, 10)
                        }, McHeadRings()),
                        McPhase("roulette", "upper pick", 3450, new IStateChildren[]
                        {
                            new MurcianSay(3450, "You wagered your soul when you entered the gate, now the wheel shall decide your fate!"),
                            McPut("Helper 1", "roulette", 3450, 0, 0)
                        }, new StayCloseToSpawn(0.4, 1)),
                        McPhase("winds", "upper pick", 3450, new IStateChildren[]
                        {
                            new MurcianSay(3450, "The winds of fate shall blow you away like insects!"),
                            McPut("Helper 3", "winds", 3450, 8.84f, 8.84f, -8.84f, 8.84f, -8.84f, -8.84f, 8.84f, -8.84f),
                            McPut("Helper 2", "winds", 3450, 0, 0)
                        },
                            new State("winds grow", new ChangeSize(4, 180, 200), new TimedTransition(5250, "winds blow")),
                            new State("winds blow",
                                McT(5, 6, 5, 45, 210, offset: 0), McT(5, 6, 5, 135, 210), McT(5, 6, 5, 225, 210), McT(5, 6, 5, 315, 210),
                                new TimedTransition(400, "winds shrink")),
                            new State("winds shrink", new ChangeSize(-9, 120, 200), new TimedTransition(3540, "winds grow")))
                    ),
                    new State("mid",
                        new HpLessTransition(0.5, "fifty"),
                        new State("sixty",
                            new MurcianClear(McHelpers),
                            new ChangeSize(-20, 120, 100),
                            new MurcianSay(2440, "Look sharp! Your death is approaching!"),
                            new MurcianSay(4080, "I am the Judge, Jury, and the Executioner!"),
                            new MurcianPlace("SpecPen Murcian Intermission VFX", null, new float[] { 0, 0.1f }, 4490, 200, 3),
                            McDeathEdges(4690), McDeathClones(4690),
                            new State("sixty 0", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(200, "sixty 1")),
                            new State("sixty 1", new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2440, "sixty 2")),
                            new State("sixty 2", new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new SetHpShare(0.6),
                                new TimedTransition(1850, "sixty 3")),
                            new State("sixty 3", new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                McT(16, 30, 12, 110, 600000),
                                new TimedTransition(2840, "sixty 4")),
                            new State("sixty 4", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(2250, "death chase")),
                            new State("death", McDash("death", 5))
                        )
                    ),
                    new State("hard mid",
                        new State("hard sixty",
                            new MurcianClear(McHelpers),
                            new ChangeSize(-20, 120, 100),
                            new MurcianSay(2440, "Yes, YES! You are brimming with power..."),
                            new MurcianSay(4080, "...and that power shall be MINE!"),
                            new MurcianPlace("SpecPen Murcian Intermission VFX", null, new float[] { 0, 0.1f }, 4490, 200, 3),
                            new State("hard sixty 0", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(200, "hard sixty 1")),
                            new State("hard sixty 1", new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2440, "hard sixty 2")),
                            new State("hard sixty 2", new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new SetHpShare(0.7),
                                new TimedTransition(1850, "hard sixty 3")),
                            new State("hard sixty 3", new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                McT(16, 30, 12, 110, 600000),
                                new TimedTransition(2840, "hard death"))),
                        new State("hard death",
                            new HpLessTransition(0.6, "hard fifty"),
                            new MurcianSay(0, "Look sharp! Your death is approaching!"),
                            new MurcianSay(1640, "I am the Judge, Jury, and the Executioner!"),
                            McDeathEdges(2250), McDeathClones(2250),
                            new State("hard death 0", new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(4300, "hard death chase")),
                            new State("hard death 1", McDash("hard death", 5)))
                    ),
                    new State("lower",
                        new HpLessTransition(0.1, "dark"),
                        new State("fifty",
                            new MurcianClear(McHelpers),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new MurcianSay(2430, "Your prowess in battle has been impressive... and most surprising!"),
                            new MurcianSay(5490, "You've piqued my interest mortal, but enough games. The real challenge begins now!"),
                            new State("fifty 0", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(2640, "fifty 1")),
                            new State("fifty 1", new ConditionalEffect(ConditionEffectIndex.Invincible), new SetHpShare(0.5),
                                new ReturnToSpawn(speed: 0.6), new TimedTransition(3410, "lower pick"))),
                        new State("hard fifty",
                            new MurcianClear(McHelpers),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new SetHpShare(0.5),
                            new MurcianSay(2430, "Ahaha! It appears that this might not be your first time here."),
                            new MurcianSay(5490, "Very well. It seems that a more ADEQUATE punishment is required."),
                            new State("hard fifty 0", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(2640, "hard fifty 1")),
                            new State("hard fifty 1", new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new ReturnToSpawn(speed: 0.6), new TimedTransition(3410, "lower pick"))),
                        McPick(McLowerPick, McLower),
                        McPhase("slow", "lower pick", 3450, new IStateChildren[]
                        {
                            new MurcianSay(3450, "Your performance so far has been acceptable. Thus, your reward shall be...",
                                hard: "Your performance so far has been adequate at best. For that, your punishment shall be..."),
                            new MurcianSay(5520, "A SLOW DEATH!"),
                            McPut("Helper 1", "slow", 5520, 0, 0),
                            McPut("Helper 3", "slow", 5520, 0, 0),
                            new MurcianPlace("SpecPen Murcian Clone", "slow", null, 9970, 1000, 25, random: 12)
                        }, McDash("slow", 5)),
                        McPhase("treadmill", "lower pick", 3450, new IStateChildren[]
                        {
                            new MurcianSay(3450, "Run, as fast as you can!"),
                            new MurcianConveyor(McConveyor, 3450 + 1590, 5),
                            new MurcianMarks(3450, 1600, (x, y) => System.Math.Abs(y) > 5.5 || System.Math.Abs(x) > 11.5),
                            McPut("Helper 4", "treadmill", 3450, 12, 0),
                            McPut("Helper 2", "treadmill", 3450, -12, 0),
                            McPut("Helper 1", "treadmill n", 4450, 0, -6),
                            McPut("Helper 1", "treadmill s", 4450, 0, 6),
                            new MurcianPlace("SpecPen Murcian Helper 3", "skull",
                                new float[] { -11.7f, -1, -11.3f, -2, -10.9f, -3, -10.4f, 5, -11.7f, 1, -11.3f, 3 }, 6950, 2430, 10, random: -1)
                        }, McDash("treadmill", 5)),
                        McBars("bars2", "lower pick", 3450, true, new IStateChildren[]
                        {
                            new State("bars2 1", new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(speed: 0.6),
                                new TimedTransition(3450, "bars2 2")),
                            new State("bars2 2", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3250, "bars2 chase")),
                            new State("bars2 a", new IStateChildren[] { new DamageTakenTransition(0.2, "lower pick"), new TimedTransition(26800, "lower pick") }
                                .Concat(McDash("bars2", 5)).ToArray())
                        }),
                        McPhase("roulette2", "lower pick", 3450, new IStateChildren[]
                        {
                            new MurcianSay(3450, "You wagered your soul when you entered the gate, now I shall be the one to decide your fate!"),
                            McPut("Helper 1", "roulette", 3450, 0, 0)
                        }, new MurcianCircle(-45, 4, 4))
                    ),
                    new State("dark",
                        new MurcianClear(McHelpers),
                        new MurcianSay(2440, "Are you afraid of the dark?"),
                        new MurcianFloor("SpecPen Black", 2440),
                        new MurcianSay(5470, "Well... you WILL be."),
                        McPut("Helper 2", "dark", 8470, 0, 12, -12, 0, 12, 0, 0, -12),
                        new MurcianPlace("SpecPen Murcian Key Helper", null, new float[] { 0, -5, -4, 4, 4, 4 }, 8510, throwMs: 1000),
                        new MurcianPlace("SpecPen Murcian Lamp Helper", "lamp", null, 8510, throwMs: 1000),
                        new State("dark 0", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(200, "dark 1")),
                        new State("dark 1", new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(speed: 0.6),
                            new TimedTransition(2440, "dark 2")),
                        new State("dark 2", new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable), new SetHpShare(0.2),
                            new TimedTransition(9310, "dark1 0")),
                        McDark("dark1", "dark2"), McDark("dark2", "dark1")
                    ),
                    new State("final",
                        new HpLessTransition(0.01, "defeat"),
                        new MurcianSay(5860, "Enough dread, it's time for you to be DEAD! HAHAHAHAHA!",
                            hard: "As the light fades from your eyes, remember that I'll be the one who claims your soul when you die!"),
                        new State("final 0", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(10710, "final chase")),
                        new State("final a", McDash("final", 7, 3))
                    ),
                    new State("defeat",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new MurcianClear(McHelpers.Concat(new[] { "SpecPen Murcian Key Helper", "SpecPen Murcian Lamp Helper" }).ToArray()),
                        new MurcianFloor(null, 200),
                        new MurcianSay(0, "Haaauggh!"),
                        new MurcianSay(2620, "Ha...ha..."),
                        new MurcianSay(7680, "Hahahahaha! Yes, EXCELLENT!"),
                        new MurcianSay(11720, "I am delighted to admit I have underestimated you, mortal.",
                            "I am delighted to admit I have underestimated you mortals.",
                            "Congratulations mortals, you have clearly demonstrated your capability to be a part of something greater."),
                        new MurcianSay(14750, "We'll keep in touch. You're free to go... for now.",
                            hard: "Unfortunately I'm not ready yet, but when I am I will await you in my office."),
                        new TimedTransition(18400, "gone")),
                    new State("gone",
                        new MurcianClear("SpecPen Murcian Anchor"),
                        new Suicide())
                )
            )
            .Init("SpecPen Murcian Helper 1",
                new State(
                    new State("idle"),
                    new State("bars n", McT(0, 1, 0, 0, 410, offset: 1400, lanes: McLine(6, -1)), McT(0, 1, 0, 180, 410, offset: 1400, lanes: McLine(6, 1))),
                    new State("bars s", McT(0, 1, 0, 0, 410, offset: 1400, lanes: McLine(6, 1)), McT(0, 1, 0, 180, 410, offset: 1400, lanes: McLine(6, -1))),
                    new State("clock", new MurcianCircle(15),
                        new MurcianAoe(3.5f, 150, ConditionEffectIndex.Slowed, 800, 0xffff00, 9800, 6900)),
                    new State("roulette",
                        McT(5, 6, 60, 180, 4910, offset: 1400),
                        McT(6, 6, 60, 180, 4910, offset: 1600), McT(6, 6, 60, 180, 4910, offset: 1800), McT(6, 6, 60, 180, 4910, offset: 2000),
                        McT(8, 5, 72, 0, 450, offset: 1400, randomEach: true),
                        new MurcianWheel(7, 11, 6, 1380)),
                    new State("slow",
                        McT(1, 30, 12, 5, 600000, offset: 1400),
                        McT(4, 12, 30, 6, 6010, offset: 2500), McT(4, 16, 22.5, 4, 6010, offset: 3500), McT(4, 20, 18, 3, 6010, offset: 4500),
                        McT(2, 4, 90, 0, 2040, turn: 45, offset: 3500)),
                    new State("treadmill n", McT(0, 1, 0, 0, 410, offset: 1000, lanes: McLine(10, -1)), McT(0, 1, 0, 180, 410, offset: 1000, lanes: McLine(10, 1))),
                    new State("treadmill s", McT(0, 1, 0, 0, 410, offset: 1000, lanes: McLine(10, 1)), McT(0, 1, 0, 180, 410, offset: 1000, lanes: McLine(10, -1)))
                )
            )
            .Init("SpecPen Murcian Helper 2",
                new State(
                    new State("idle"),
                    new State("bars w", McT(0, 1, 0, 90, 410, offset: 1400, lanes: McLine(4, 1)), McT(0, 1, 0, 270, 410, offset: 1400, lanes: McLine(4, -1))),
                    new State("bars e", McT(0, 1, 0, 90, 410, offset: 1400, lanes: McLine(4, -1)), McT(0, 1, 0, 270, 410, offset: 1400, lanes: McLine(4, 1))),
                    new State("clock", new MurcianCircle(-70.3), McT(0, 2, 180, 0, 200, turn: -14, offset: 1500),
                        new State("clock wait", new TimedTransition(8500, "clock chains")),
                        new State("clock chains", new MurcianChain(850, 1700, 4100, "slow", "slow", "slow", "slow", "slow", "fast", "fast"))),
                    new State("winds", McT(1, 4, 90, 45, 200, offset: 3000)),
                    new State("death", McT(0, 4, 90, 0, 410, offset: 1400)),
                    new State("treadmill", McT(0, 1, 0, 180, 400, offset: 1400, lanes: McLine(11, 1).Select(o => o - 5).ToArray())),
                    new State("dark", new MurcianCircle(-23),
                        McT(6, 1, 0, 0, 200, turn: 7, offset: 1500), McT(3, 3, 20, 0, 200, turn: 5, offset: 1500), McA(2, 1, 0, 600, 1500))
                )
            )
            .Init("SpecPen Murcian Helper 3",
                new State(
                    new State("idle"),
                    new State("bars", new TimedTransition(1800, "bars burst", randomized: true)),
                    new State("bars burst", McT(1, 1, 0, 270, 600000), McT(2, 1, 0, 270, 200, offset: 200), new TimedTransition(500, "bars rest")),
                    new State("bars rest", new TimedTransition(1900, "bars wait")),
                    new State("bars wait", new TimedTransition(1900, "bars burst", randomized: true)),
                    new State("clock", McT(3, 4, 90, 0, 200, turn: 3, offset: 1500)),
                    new State("winds", new MurcianCircle(-43.3),
                        McT(4, 6, 60, 0, 200, turn: -8.66, offset: 1400), McA(5, 2, 30, 1020, 1400), McA(6, 1, 0, 620, 1400)),
                    new State("slow", McT(3, 3, 120, 0, 200, turn: 4, offset: 3100)),
                    new State("skull", new MurcianSlide(3.3, 0),
                        new MurcianAoe(1.2f, 100, ConditionEffectIndex.Sick, 3000, 0x00ff00, 300, 300), new Decay(7200))
                )
            )
            .Init("SpecPen Murcian Helper 4",
                new State(
                    new State("idle"),
                    new State("bars", new TimedTransition(1800, "bars burst", randomized: true)),
                    new State("bars burst", McT(2, 1, 0, 90, 600000), McT(3, 1, 0, 90, 200, offset: 200), new TimedTransition(500, "bars rest")),
                    new State("bars rest", new TimedTransition(1900, "bars wait")),
                    new State("bars wait", new TimedTransition(1900, "bars burst", randomized: true)),
                    new State("treadmill",
                        McT(0, 1, 0, 90, 410, lanes: McLine(4, -1)), McT(0, 1, 0, 270, 410, lanes: McLine(4, 1)), McA(1, 1, 0, 810, 2400))
                )
            )
            .Init("SpecPen Murcian Clone",
                new State(
                    new State("idle"),
                    new State("law", McT(0, 6, 60, 0, 200, randomEach: true, offset: 4500), new MurcianChain(9830, 1630, 1630, "blue"),
                        new State("law wait", new TimedTransition(1250, "law turn")),
                        new State("law turn", new MurcianCircle(120), new TimedTransition(2030, "law out")),
                        new State("law out", new MurcianCircle(59, 11.5, 13))),
                    new State("death", McT(4, 2, 180, 180, 4270, offset: 4100)),
                    new State("slow", McA(1, 1, 0, 1020, 1000), new TimedTransition(4000, "slow burst")),
                    new State("slow burst", new MurcianAoe(2, 100), new Decay(0))
                )
            )
            .Init(MurcianChain.Line,
                new State(
                    new State("idle"),
                    new State("slow", new MurcianChainShots(3, 4, 4, 7, true)),
                    new State("fast", new MurcianChainShots(5, 6, 4, 7, true)),
                    new State("blue", new MurcianChainShots(1, 2, 3, 0, false))
                )
            )
            .Init("SpecPen Murcian Gavel",
                new State(
                    new State("idle"),
                    new State("gavel", McT(0, 20, 18, 270, 600000, offset: 1400), new Decay(2300))
                )
            )
            .Init("SpecPen M4 Lanes",
                new State(
                    new State("idle"),
                    new State("lane",
                        new MurcianMarks(),
                        new State("lane arrow", McT(1, 2, 180, 180, 600000), new TimedTransition(1000, "lane fire")),
                        new State("lane fire", McT(0, 2, 180, 180, 200), new TimedTransition(1000, "lane end"))),
                    new State("lane end", new Decay(0))
                )
            )
            .Init("SpecPen Murcian Lamp Helper",
                new State(
                    new State("idle"),
                    new State("lamp", new TimedTransition(2000, "lamp on")),
                    new State("lamp on", McT(0, 3, 120, 20, 200, turn: 5), new TimedTransition(11700, "lamp off")),
                    new State("lamp off", new TimedTransition(16900, "lamp on"))
                )
            )
            .Init("SpecPen Murcian Key Helper",
                new State(
                    new State("arrive", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3000, "circle")),
                    new State("circle", new MurcianCircle(-40))
                )
            )
            .Init("SpecPen Murcian Intermission VFX",
                new State(new Decay(2200))
            )
            .Init("SpecPen Murcian NPC",
                new State(
                    new State("welcome",
                        new MurcianSay(8560, "Ah, I've been expecting you to arrive. Welcome to the penitentiary!"),
                        new MurcianSay(11620, "Our facility is dedicated to making the rest of your afterlife uneventful and excruciatingly painful."),
                        new MurcianSay(14660, "Once you're ready to face your eternal sentence, say 'READY'."),
                        new MurcianSay(17720, "Now otherwise if you don't mind, I'll take some time to explain how things work around here."),
                        new MurcianSay(20760, "To the south of our facility you'll find the penitentiary's grounds. Unlike some folk, we like to upkeep our property."),
                        new MurcianSay(23800, "Over on the east you'll find the cell branch of the penitentiary. You'll be spending most of your time there, under the Griefkeeper's authority."),
                        new MurcianSay(29890, "If you make your way to the north, you'll see our delightful administrative staff and security putting their SOUL into their work."),
                        new MurcianSay(32950, "Well, that should be everything. Make yourself at home!"),
                        new MurcianSay(36210, "We here at the penitentiary hope you settle in quite nicely! After all, we expect your stay to be PERMANENT."),
                        new MurcianSay(42730, "Just say 'READY' when you're ready to go.")),
                    new State("west branch",
                        new MurcianSay(0, "Dr. Lobotomik, prepare your experiments! I have WILLING subjects on their way to your laboratory!")),
                    new State("second",
                        new MurcianSay(0, "When you're ready to continue, say 'READY'.")),
                    new State("east branch",
                        new MurcianSay(0, "It's about time you settled down in your cell now. Make sure to put on a frown for the Griefkeeper!")),
                    new State("eager",
                        new MurcianSay(0, "Eager now, aren't we? Well I won't waste our time any longer.")),
                    new State("south branch",
                        new MurcianSay(0, "We hope you have a relaxing time digging your own grave with Groundskeeper Gretch!")),
                    new State("office",
                        new MurcianSay(1020, "You have done well to make it this far! I await your presence in my office."))
                )
            );

        private static State McDark(string name, string next)
        {
            return new State(name,
                new EntityNotExistsTransition(McKey, McReach, "final"),
                new State(name + " 0", new ConditionalEffect(ConditionEffectIndex.Invincible), new ReturnToSpawn(speed: 0.6),
                    new TimedTransition(15090, name + " 1")),
                new State(name + " 1", new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3030, name + " 2")),
                new State(name + " 2", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new Follow(0.4, 20, 2),
                    McA(2, 7, 20, 810, 1800), new TimedTransition(4050, name + " 3")),
                new State(name + " 3", new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ConditionalEffect(ConditionEffectIndex.Armored), new Flash(0xFF0000, 0.2, 4), new Follow(0.6, 20, 0),
                    new MurcianHop(820, 1430), new TimedTransition(2020, name + " 4")),
                new State(name + " 4", new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    McT(15, 20, 18, 0, 200, randomEach: true, offset: 200), new TimedTransition(800, name + " 5")),
                new State(name + " 5", new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ConditionalEffect(ConditionEffectIndex.ArmorBroken), new TimedTransition(3600, next + " 0")));
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
