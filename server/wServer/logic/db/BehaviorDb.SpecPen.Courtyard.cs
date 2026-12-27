using System;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double CourtSight = 12;
        private const uint CourtRed = 0xFF0000, CourtWhite = 0xFFFFFF, CourtBlack = 0x000000, CourtBlue = 0x0000FF;

        private static CourtyardStep At(int ms, Action<CourtyardRun> act)
        {
            return new CourtyardStep(ms, act);
        }

        private static CourtyardCycle Every(int ms, params CourtyardStep[] steps)
        {
            return new CourtyardCycle(CourtSight, ms, 0, steps);
        }

        private static CourtyardCycle CourtOnce(params CourtyardStep[] steps)
        {
            return new CourtyardCycle(CourtSight, 0, 0, steps);
        }

        private static State CourtAsleep(double wake, params string[] next)
        {
            return new State("asleep",
                new Prioritize(new StayCloseToSpawn(EncoreSpeed(1), 5), new Wander(EncoreSpeed(1))),
                new CourtWake(wake, next));
        }

        private static NoPlayerWithinTransition CourtLost()
        {
            return new NoPlayerWithinTransition(CourtSight, "asleep");
        }

        private static State CourtShoved(string back)
        {
            return new State("shoved",
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new DoorSwitchShove(),
                new TimedTransition(DoorSwitchShove.Ms, back));
        }

        private static CourtyardCycle HosRing()
        {
            return Every(410, At(0, r =>
            {
                if (r.Loops == 0) r.Angle = r.Dice.NextDouble() * 360;
                r.FireAt(4, r.Angle, 3, 120);
                r.Angle += 30;
            }));
        }

        private static void EliteSlash(CourtyardRun r)
        {
            r.FireFrom(0, -1, 0);
            r.FireFrom(0, 0, 0);
            r.FireFrom(0, 1, 0);
            r.Fire(0, 20);
            r.Fire(0, -20);
        }

        private static readonly double[][] EliteThin =
        {
            new[] { 0, 1.5, 0 }, new[] { 5, 0.75, 0.75 }, new[] { -5, 0.75, -0.75 }, new[] { 10, 0, 1.5 }, new[] { -10, 0, -1.5 }
        };
        private static readonly double[][] EliteThick =
        {
            new[] { 0.0, 0, 0 }, new[] { 20, -0.5, 0.5 }, new[] { -20, -0.5, -0.5 }, new[] { 40, -1.0, 1 }, new[] { -40, -1.0, -1 },
            new[] { 60, -1.5, 1.5 }, new[] { -60, -1.5, -1.5 }
        };

        private static CourtyardStep ExecutionerWave(int ms, int count)
        {
            return At(ms, r =>
            {
                if (ms == 0) r.Angle = r.Aim;
                for (int i = 0; i < count; i++) r.FireAt(1, r.Angle + r.Dice.NextDouble() * 80 - 40);
            });
        }

        private static CourtyardCycle MedicPill(int first)
        {
            return Every(4270,
                At(first, r =>
                {
                    var me = r.Host as Enemy;
                    bool half = me != null && me.HP * 2 < me.MaxHP;
                    r.Kind = half ? r.Dice.Next(2) : 0;
                    r.Flash(1.0f, 1, r.Kind == 0 ? CourtBlue : CourtRed);
                    r.Condition(ConditionEffectIndex.Invulnerable, 420);
                }),
                At(first + 1020, r => r.Fire(r.Kind == 0 ? 2 : 1, 0, 4, 30)));
        }

        private static Prioritize SilencerWalk(double back)
        {
            return new Prioritize(new StayBack(EncoreSpeed(back), 7.5), new Follow(EncoreSpeed(1), CourtSight, 7.6));
        }

        private _ SpecPenCourtyard = () => Behav()
            .Init("SpecPen Head of Security",
                new State(
                    new State("asleep",
                        new Follow(EncoreSpeed(0.25), CourtSight, 1),
                        new PlayerWithinTransition(8, "fight")),
                    new State("fight",
                        Every(1220, At(0, r => { r.Fire(0); r.Fire(1); r.Fire(2); r.Fire(3); })),
                        HosRing(),
                        Every(6100,
                            At(0, r =>
                            {
                                if (r.Loops > 0) r.Flash(1.0f, 2, CourtBlack);
                                r.Chase(r.Loops > 0 ? 1.5 : 4.5, 2);
                            }),
                            At(2000, r => r.Chase(4.5, 2))),
                        new CourtMark(0.5, "circle", 3100),
                        new DoorSwitchNear(CourtSight, "shoved"),
                        CourtLost()),
                    new State("circle",
                        new CourtyardCycle(CourtSight, 0, 0, At(0, r =>
                        {
                            r.Flash(1.0f, 5, CourtRed);
                            r.Condition(ConditionEffectIndex.Invulnerable, 630);
                            r.Circle(1, 2000, -72);
                        })) { Walks = true },
                        HosRing(),
                        CourtLost()),
                    CourtShoved("fight")
                    )
            )
            .Init("SpecPen Elite Skeletal Guard",
                new State(
                    new State("asleep",
                        new Prioritize(new StayCloseToSpawn(EncoreSpeed(1.5), 5), new Wander(EncoreSpeed(1.5))),
                        new PlayerWithinTransition(8.5, "fight")),
                    new State("fight",
                        new Follow(EncoreSpeed(5), CourtSight, 1),
                        Every(1020, At(0, EliteSlash)),
                        Every(2000, At(0, r => r.FireAt(3, r.Dice.NextDouble() * 360, 8, 45))),
                        new HpLessTransition(0.8, "special"),
                        CourtLost()),
                    new State("special",
                        Every(3800,
                            At(0, r =>
                            {
                                if (r.Kind < 0) r.Kind = r.Dice.Next(2);
                                r.Stand();
                                r.Flash(0.2f, 4, r.Kind == 0 ? CourtWhite : CourtBlack);
                                r.Condition(ConditionEffectIndex.Invulnerable, 200);
                                r.Condition(r.Kind == 0 ? ConditionEffectIndex.Berserk : ConditionEffectIndex.Armored, 850);
                            }),
                            At(880, r => { if (r.Kind == 0) r.DashAlong(2, 10); }),
                            At(1080, r =>
                            {
                                foreach (double[] s in r.Kind == 0 ? EliteThin : EliteThick) r.FireFrom(r.Kind == 0 ? 1 : 2, s[1], s[2], s[0]);
                                if (r.Kind == 1) r.Away(5);
                            }),
                            At(1820, r => { if (r.Kind == 0) { EliteSlash(r); r.Chase(5); } }),
                            At(2080, r => { if (r.Kind == 1) r.Chase(5); }),
                            At(2840, EliteSlash)),
                        Every(1900, At(0, r => r.FireAt(3, r.Dice.NextDouble() * 360, 8, 45))),
                        CourtLost())
                    )
            )
            .Init("SpecPen Skeletal Taskmaster",
                new State(
                    CourtAsleep(7, "fight"),
                    new State("fight",
                        new Prioritize(new StayBack(EncoreSpeed(2), 6.5), new Follow(EncoreSpeed(2), CourtSight, 8.5), new Wander(EncoreSpeed(1))),
                        new Taunt(0.33, "Get them!", "Har har har!", "Put your backs into it!"),
                        Every(2440, At(0, r => r.Fire(0, 0, 3, 20)), At(410, r => r.Fire(1, 0, 6, 30)), At(1220, r => r.Fire(0, 0, 3, 20))),
                        new CourtMark(0.5, "rage"),
                        new DoorSwitchNear(CourtSight, "shoved"),
                        CourtLost()),
                    new State("rage",
                        new Prioritize(new Follow(EncoreSpeed(4.5), CourtSight, 3), new Wander(EncoreSpeed(2.5))),
                        new Taunt(0.27, "Rraagh!", "You'll pay for fighting back!", "Get back here!"),
                        CourtOnce(At(0, r =>
                        {
                            r.Flash(1.0f, 1, CourtRed);
                            r.Flash(1.0f, 1, CourtWhite);
                            r.Condition(ConditionEffectIndex.Invulnerable, 630);
                        })),
                        Every(200, At(0, r => r.FireAt(1, r.Dice.NextDouble() * 360, 2, 180))),
                        CourtLost()),
                    CourtShoved("fight")
                    )
            )
            .Init("SpecPen Skeletal Shieldbearer",
                new State(
                    CourtAsleep(7.5, "fight"),
                    new State("awake",
                        new CourtMark(0.5, "ring"),
                        CourtLost(),
                        new State("fight",
                            CourtOnce(At(0, r =>
                            {
                                r.Flash(1.0f, 1, CourtWhite);
                                r.Condition(ConditionEffectIndex.Armored, -1);
                            })),
                            Every(1220, At(200, r => r.Fire(0, 0, 4, 15))),
                            Every(3000, At(0, r => r.Chase(3)), At(2000, r => r.Stand())),
                            new TimedTransition(6080, "charge")),
                        new State("charge",
                            new ConditionalEffect(ConditionEffectIndex.SlowedImmune),
                            new ConditionalEffect(ConditionEffectIndex.ParalyzedImmune),
                            CourtOnce(
                                At(0, r =>
                                {
                                    r.Flash(1.0f, 1, CourtRed);
                                    r.Condition(ConditionEffectIndex.Armored, 0);
                                    r.Condition(ConditionEffectIndex.Invulnerable, 600);
                                }),
                                At(1070, r => { r.Fire(1, 0, 3, 15); r.Dash(12.5); }),
                                At(2430, r => { r.Fire(1, 0, 3, 15); r.Dash(12.5); }),
                                At(3100, r => r.Stand())),
                            new TimedTransition(3200, "fight"))
                        ),
                    new State("ring",
                        CourtOnce(
                            At(0, r =>
                            {
                                r.Flash(1.0f, 1, CourtWhite);
                                r.Condition(ConditionEffectIndex.Armored, 0);
                                r.Condition(ConditionEffectIndex.Invulnerable, 1050);
                            }),
                            At(420, r => r.Fire(0, 0, 10, 36))),
                        new TimedTransition(1050, "fight"))
                    )
            )
            .Init("SpecPen Skeletal Silencer",
                new State(
                    CourtAsleep(8.5, "notes", "boosted"),
                    new State("notes",
                        SilencerWalk(1),
                        CourtOnce(At(0, r => r.Condition(ConditionEffectIndex.Invulnerable, 600))),
                        Every(1450, At(0, r => r.Fire(0, 0, 2)), At(200, r => r.Fire(0, 0, 2)), At(400, r => r.Fire(0, 0, 2))),
                        new CourtMark(0.5, "boosted"),
                        new TimedTransition(7650, "boosted"),
                        new DoorSwitchNear(CourtSight, "shoved"),
                        CourtLost()),
                    new State("boosted",
                        SilencerWalk(0.73),
                        CourtOnce(At(0, r =>
                        {
                            r.Flash(0.2f, 4, CourtWhite);
                            r.Condition(ConditionEffectIndex.Invulnerable, 420);
                        })),
                        Every(2840, At(840, r => r.Fire(1, 0, 3, 25)), At(1470, r => r.Fire(1, 0, 2, 25))),
                        new TimedTransition(6100, "notes"),
                        new DoorSwitchNear(CourtSight, "shoved"),
                        CourtLost()),
                    new State("shoved",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new DoorSwitchShove(),
                        new RandomTransition(DoorSwitchShove.Ms, "notes", "boosted"))
                    )
            )
            .Init("SpecPen Dead Medic",
                new State(
                    CourtAsleep(6.5, "well"),
                    new State("awake",
                        new Prioritize(new StayBack(EncoreSpeed(1.5), 4), new Follow(EncoreSpeed(1.5), CourtSight, 5.8)),
                        Every(2080,
                            At(0, r => r.Fire(0, -30)), At(200, r => r.Fire(0)), At(400, r => r.Fire(0, 30)),
                            At(1040, r => r.Fire(0, 30)), At(1240, r => r.Fire(0)), At(1440, r => r.Fire(0, -30))),
                        Every(3060, At(0, r => r.Fire(3, 0, 6, 20))),
                        CourtLost(),
                        new State("well", MedicPill(3100), new CourtMark(0.5, "hurt")),
                        new State("hurt", MedicPill(0)))
                    )
            )
            .Init("SpecPen Wretched Executioner",
                new State(
                    new State("asleep",
                        new Follow(EncoreSpeed(0.4), 14, 1),
                        new PlayerWithinTransition(8, "wall")),
                    new State("wall",
                        CourtOnce(At(0, r =>
                        {
                            for (int k = -2; k <= 2; k++) r.FireFrom(0, 0, k);
                            r.Flash(1.0f, 1, CourtWhite);
                            r.Condition(ConditionEffectIndex.Armored, 1000);
                        })),
                        new Follow(EncoreSpeed(3), CourtSight, 3),
                        new CourtWait(620, 1420, "waves"),
                        CourtLost()),
                    new State("waves",
                        CourtOnce(At(0, r =>
                        {
                            r.Flash(1.0f, 3, CourtBlack);
                            r.Condition(ConditionEffectIndex.Armored, 1000);
                        })),
                        CourtOnce(ExecutionerWave(0, 3), ExecutionerWave(200, 2), ExecutionerWave(400, 3), ExecutionerWave(600, 2),
                            ExecutionerWave(800, 3), ExecutionerWave(1000, 2)),
                        new TimedTransition(1050, "wall"),
                        CourtLost())
                    )
            )
            .Init("SpecPen Infested Pestilent",
                new State(
                    CourtAsleep(6.5, "walk"),
                    new State("walk",
                        new Prioritize(new StayBack(EncoreSpeed(1), 3.3), new Follow(EncoreSpeed(1), CourtSight, 5.3)),
                        Every(1830, At(0, PestilentDiamond)),
                        new CourtMark(0.5, "spray"),
                        CourtLost()),
                    new State("spray",
                        CourtOnce(At(0, r =>
                        {
                            r.Flash(1.0f, 1, CourtRed);
                            r.Condition(ConditionEffectIndex.Invulnerable, 620);
                        })),
                        Every(200, At(0, r => r.Fire(1, r.Dice.NextDouble() * 32 - 16))),
                        Every(1430, At(0, r =>
                        {
                            for (int k = 0; k < 3; k++)
                            {
                                double a = (r.Loops % 2 * 180 + 120 * k) * Math.PI / 180;
                                r.Throw(0x5ce5, r.Host.X + 4 * Math.Cos(a), r.Host.Y + 4 * Math.Sin(a), 1.0f);
                            }
                        })),
                        CourtLost())
                    )
            );

        private static void PestilentDiamond(CourtyardRun r)
        {
            r.FireFrom(0, 1, 0);
            r.FireFrom(0, -1, 0);
            r.FireFrom(0, 0, 1);
            r.FireFrom(0, 0, -1);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
