using System;
using wServer.logic.behaviors;
using wServer.logic.transitions;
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

        private static CourtyardCycle Once(double below, params CourtyardStep[] steps)
        {
            return new CourtyardCycle(CourtSight, 0, below, steps);
        }

        private static CourtyardCycle HosRing()
        {
            var steps = new CourtyardStep[8];
            for (int i = 0; i < steps.Length; i++)
            {
                bool first = i == 0;
                steps[i] = At(410 * i, r =>
                {
                    if (first) r.Angle = r.Dice.NextDouble() * 360;
                    r.FireAt(4, r.Angle, 3, 120);
                    r.Angle += 30;
                });
            }
            return Every(410 * 8, steps);
        }

        private static CourtyardCycle HosFlash(double below)
        {
            return Once(below, At(0, r => r.Flash(1.0f, 5, CourtRed)), At(200, r => r.Condition(ConditionEffectIndex.Invulnerable, 600)));
        }

        private static void ExecutionerWave(CourtyardRun r)
        {
            int n = 2 + r.Dice.Next(2);
            for (int i = 0; i < n; i++) r.FireAt(1, r.Angle + r.Dice.NextDouble() * 80 - 40);
        }

        private _ SpecPenCourtyard = () => Behav()
            .Init("SpecPen Head of Security",
                new State(
                    new Follow(EncoreSpeed(3.0), CourtSight, 7.7),
                    Every(1220, At(0, r => { r.Fire(0); r.Fire(1); r.Fire(2); r.Fire(3); })),
                    HosRing(),
                    HosFlash(0.50),
                    HosFlash(0.25)
                    )
            )
            .Init("SpecPen Elite Skeletal Guard",
                new State(
                    new Follow(EncoreSpeed(5), CourtSight, 4.3),
                    Every(1020, At(0, r =>
                    {
                        r.FireFrom(0, -1, 0);
                        r.FireFrom(0, 0, 0);
                        r.FireFrom(0, 1, 0);
                        r.Fire(0, 20);
                        r.Fire(0, -20);
                    })),
                    Every(2000, At(0, r => r.FireAt(3, r.Dice.NextDouble() * 360, 8, 45))),
                    Every(3800,
                        At(0, r =>
                        {
                            if (r.Kind < 0) r.Kind = r.Dice.Next(2);
                            r.Flash(0.2f, 4, r.Kind == 0 ? CourtWhite : CourtBlack);
                        }),
                        At(200, r => r.Condition(ConditionEffectIndex.Invulnerable, 200)),
                        At(400, r => r.Condition(r.Kind == 0 ? ConditionEffectIndex.Berserk : ConditionEffectIndex.Armored, 800)),
                        At(1200, r =>
                        {
                            double[] offs = r.Kind == 0 ? new double[] { 0, 17, -17, 30, -30 } : new double[] { 0, 24, -24, 48, -48, 71, -71 };
                            foreach (double off in offs) r.Fire(r.Kind == 0 ? 1 : 2, off);
                        }))
                    )
            )
            .Init("SpecPen Skeletal Taskmaster",
                new State(
                    new Follow(EncoreSpeed(1.76), CourtSight, 7.6),
                    new Taunt(new Cooldown(15000, 5000), "Rraagh!", "Get them!", "Har har har!", "Put your backs into it!",
                        "You'll pay for fighting back!", "Get back here!"),
                    Every(2440, At(0, r => r.Fire(0, 0, 3, 20)), At(410, r => r.Fire(1, 0, 6, 30)), At(1220, r => r.Fire(0, 0, 3, 20))),
                    Once(0.55, At(0, r => r.Flash(1.0f, 1, CourtRed)), At(200, r => r.Condition(ConditionEffectIndex.Invulnerable, 600))),
                    new CourtyardCycle(CourtSight, 200, 0.55, At(0, r => r.FireAt(1, r.Dice.NextDouble() * 360, 2, 180)))
                    )
            )
            .Init("SpecPen Skeletal Shieldbearer",
                new State(
                    new Follow(EncoreSpeed(3), CourtSight, 0.5),
                    Once(0, At(0, r => r.Flash(1.0f, 1, CourtWhite)), At(200, r => r.Condition(ConditionEffectIndex.Armored, -1))),
                    Every(1220, At(0, r => r.Fire(0, 0, 4, 15))),
                    Once(0.55,
                        At(0, r => r.Flash(1.0f, 1, CourtWhite)),
                        At(200, r =>
                        {
                            r.Condition(ConditionEffectIndex.Armored, 0);
                            r.Condition(ConditionEffectIndex.Invulnerable, 800);
                        }),
                        At(1000, r => r.Flash(1.0f, 1, CourtWhite)),
                        At(1200, r =>
                        {
                            r.Condition(ConditionEffectIndex.Armored, -1);
                            r.Fire(0, 162 + 4.5 * 36, 10, 36);
                        }))
                    )
            )
            .Init("SpecPen Skeletal Silencer",
                new State(
                    new Follow(EncoreSpeed(1), CourtSight, 7.8),
                    Every(1400, At(0, r => r.Fire(0, 0, 2)), At(200, r => r.Fire(0, 0, 2)), At(400, r => r.Fire(0, 0, 2))),
                    Every(3040,
                        At(0, r => r.Flash(0.2f, 4, CourtWhite)),
                        At(200, r => r.Condition(ConditionEffectIndex.Invulnerable, 400)),
                        At(800, r => r.Fire(1, 0, 3, 25)),
                        At(1400, r => r.Fire(1, 0, 2, 25)))
                    )
            )
            .Init("SpecPen Dead Medic",
                new State(
                    new Follow(EncoreSpeed(1.39), CourtSight, 8.5),
                    Every(1000,
                        At(0, r =>
                        {
                            r.Sign = r.Dice.Next(2) == 0 ? 1 : -1;
                            r.Fire(0, -30 * r.Sign);
                        }),
                        At(200, r => r.Fire(0)),
                        At(400, r => r.Fire(0, 30 * r.Sign))),
                    Every(3060, At(0, r => r.Fire(3, 0, 6, 20))),
                    Every(4234,
                        At(0, r =>
                        {
                            r.Kind = r.Dice.Next(2);
                            r.Flash(1.0f, 1, r.Kind == 0 ? CourtBlue : CourtRed);
                        }),
                        At(200, r => r.Condition(ConditionEffectIndex.Invulnerable, 400)),
                        At(1000, r => r.Fire(r.Kind == 0 ? 2 : 1, 0, 4, 30)))
                    )
            )
            .Init("SpecPen Wretched Executioner",
                new State(
                    new Follow(EncoreSpeed(0.8), CourtSight, 4.7),
                    Every(2440,
                        At(0, r =>
                        {
                            for (int k = -2; k <= 2; k++) r.FireFrom(0, 0, k);
                            r.Flash(1.0f, 1, CourtWhite);
                        }),
                        At(200, r => r.Condition(ConditionEffectIndex.Armored, 1000)),
                        At(1000, r =>
                        {
                            r.Flash(1.0f, 3, CourtBlack);
                            r.Angle = r.Aim;
                            ExecutionerWave(r);
                        }),
                        At(1200, ExecutionerWave), At(1400, ExecutionerWave), At(1600, ExecutionerWave), At(1800, ExecutionerWave))
                    )
            )
            .Init("SpecPen Infested Pestilent",
                new State(
                    new State("idle", new PlayerWithinTransition(CourtSight, "walk")),
                    new State("walk",
                        new Follow(EncoreSpeed(1.23), CourtSight, 9.0),
                        Once(0,
                            At(0, PestilentDiamond), At(1830, PestilentDiamond), At(3660, PestilentDiamond)),
                        new TimedTransition(5490, "spray")
                        ),
                    new State("spray",
                        Once(0, At(0, r => r.Flash(1.0f, 1, CourtRed)), At(200, r => r.Condition(ConditionEffectIndex.Invulnerable, 600))),
                        Every(200, At(0, r => r.Fire(1, r.Dice.NextDouble() * 32 - 16))),
                        Every(1420, At(0, r =>
                        {
                            for (int k = 0; k < 3; k++)
                            {
                                double a = (90 + 120 * k) * Math.PI / 180;
                                r.Throw(0x5ce5, r.Host.X + 4 * Math.Cos(a), r.Host.Y + 4 * Math.Sin(a), 1.0f);
                            }
                        })),
                        new TimedTransition(3200, "rest")
                        ),
                    new State("rest",
                        new Follow(EncoreSpeed(1.23), CourtSight, 9.0),
                        new TimedTransition(2000, "walk")
                        )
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
// Last modified by raymond at 3:31 PM EST December 19th, 2026
