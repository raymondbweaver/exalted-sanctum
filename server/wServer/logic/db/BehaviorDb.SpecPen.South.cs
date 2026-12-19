using System;
using wServer.logic.behaviors;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double GardenSight = 12;

        private static CourtyardCycle GardenEvery(int ms, params CourtyardStep[] steps)
        {
            return new CourtyardCycle(GardenSight, ms, 0, steps);
        }

        private static void GardenJitter(CourtyardRun r, int id, double spread)
        {
            r.Fire(id, r.Dice.NextDouble() * 2 * spread - spread);
        }

        private static CourtyardStep[] PhantNails(int at)
        {
            return new[]
            {
                At(at, r => GardenJitter(r, 1, 30)), At(at + 200, r => GardenJitter(r, 1, 30)), At(at + 400, r => GardenJitter(r, 1, 30))
            };
        }

        private static CourtyardStep[] PhantCycle()
        {
            var steps = new System.Collections.Generic.List<CourtyardStep>
            {
                At(0, r => r.Fire(0)), At(1200, r => r.Fire(0)), At(2400, r => r.Fire(0)), At(3600, r => r.Fire(0))
            };
            foreach (int at in new[] { 4200, 5650, 7100, 8550 }) steps.AddRange(PhantNails(at));
            return steps.ToArray();
        }

        private static void PlanterMud(CourtyardRun r)
        {
            for (int id = 1; id <= 5; id++) { GardenJitter(r, id, 60); GardenJitter(r, id, 60); }
        }

        private _ SpecPenSouth = () => Behav()
            .Init("SpecPen Potted Phant",
                new State(
                    new Prioritize(new StayCloseToSpawn(EncoreSpeed(1.75), 4), new Wander(EncoreSpeed(1.75))),
                    GardenEvery(9800, PhantCycle()),
                    GardenEvery(400, At(0, r => Interregnum.Aoe(r.Host, new Position { X = r.Host.X, Y = r.Host.Y }, 0.5f, 0,
                        ConditionEffectIndex.Slowed, 400, 0, false)))
                    )
            )
            .Init("SpecPen Foul Flower",
                new State(
                    GardenEvery(3000,
                        At(0, r => { r.Fire(0, 0, 3, 120); r.Fire(2, 0, 3, 120); }),
                        At(1000, r => r.Fire(1)), At(1400, r => r.Fire(1)), At(1800, r => r.Fire(1)), At(2200, r => r.Fire(1)),
                        At(2600, r => r.Fire(1)))
                    )
            )
            .Init("SpecPen Rebirth Worm",
                new State(
                    new SpawnOnDeath("SpecPen Rebirth Worm Death Effect", 1),
                    new Follow(EncoreSpeed(4.0), GardenSight, 1),
                    GardenEvery(10600,
                        At(0, r => r.Fire(0)), At(600, r => r.Fire(0)), At(1200, r => r.Fire(0)), At(1800, r => r.Fire(0)),
                        At(2400, r => r.Fire(0)), At(3000, r => r.Fire(0)), At(3600, r => r.Fire(0)), At(4200, r => r.Fire(0)),
                        At(4800, r => r.Fire(0)),
                        At(5600, r => r.FireAt(1, 90, 5, 72)), At(7600, r => r.FireAt(1, 90, 5, 72)),
                        At(9600, r => r.FireAt(1, 90, 5, 72)))
                    )
            )
            .Init("SpecPen Rebirth Worm Death Effect",
                new State(
                    new CourtyardCycle(GardenSight, 0, 0, At(0, r => r.Fire(0))),
                    new Decay(1000)
                    )
            )
            .Init("SpecPen Shunned Shrubbery",
                new State(
                    new Follow(EncoreSpeed(1.7), GardenSight, 5),
                    GardenEvery(200, At(0, r => GardenJitter(r, 1, 15))),
                    GardenEvery(600, At(0, r =>
                    {
                        double a = r.Dice.NextDouble() * 360;
                        r.FireAt(0, a, 2, 0);
                        r.FireAt(0, a - 140, 2, 0);
                    }))
                    )
            )
            .Init("SpecPen Blighted Twiglet",
                new State(
                    new Follow(EncoreSpeed(4.0), GardenSight, 5),
                    GardenEvery(400,
                        At(0, r => { GardenJitter(r, 0, 100); GardenJitter(r, 0, 100); }),
                        At(200, r => GardenJitter(r, 0, 100))),
                    GardenEvery(4000,
                        At(1200, r => { r.Condition(ConditionEffectIndex.Invulnerable, 400); r.Fire(1, 0, 3, 120); }),
                        At(1780, r => { r.Fire(2); r.Fire(3); r.Fire(4); }),
                        At(1980, r => { r.Fire(2); r.Fire(3); r.Fire(4); }))
                    )
            )
            .Init("SpecPen Possessed Planter",
                new State(
                    new Prioritize(new StayCloseToSpawn(EncoreSpeed(1.7), 4), new Wander(EncoreSpeed(1.0))),
                    GardenEvery(1600,
                        At(0, r => r.Fire(0)), At(400, r => r.Fire(0, 0, 2, 30)), At(800, r => r.Fire(0, 0, 2, 60)),
                        At(1200, r => r.Fire(0, 0, 2, 90))),
                    GardenEvery(13000,
                        At(6200, r =>
                        {
                            r.Flash(0.2f, 5, CourtRed);
                            r.Condition(ConditionEffectIndex.Invulnerable, 600);
                            r.Condition(ConditionEffectIndex.Armored, 1000);
                        }),
                        At(7420, PlanterMud), At(7620, PlanterMud), At(7820, PlanterMud), At(8020, PlanterMud),
                        At(10020, r => r.Flash(1.0f, 4, CourtBlack)))
                    )
            )
            .Init("SpecPen Blighted Bark",
                new State(
                    new Follow(EncoreSpeed(3.0), GardenSight, 7),
                    new BlightedRootLines(GardenSight, 3000),
                    GardenEvery(17670, BarkRound())
                    )
            )
            .Init("SpecPen Blighted Roots", new State(new SouthHazard(1000, 1600, 0.8f, 100, ConditionEffectIndex.Slowed, 1600)))
            .Init("SpecPen Wandering Wailer",
                new State(
                    new Wander(EncoreSpeed(1.2)),
                    GardenEvery(4800, WailerPairs()),
                    GardenEvery(4800, At(2400, r => { r.Flash(0.2f, 5, CourtRed); r.Fire(1, r.Dice.NextDouble() * 120, 3, 120); }))
                    )
            )
            .Init("SpecPen Groundskeeper Gretch", new State(new GretchFight()))
            .Init("SpecPen Gretch Helper 1", new State(new GretchFlower()))
            .Init("SpecPen Gretch Helper 4", new State(new GretchTree()))
            .Init("SpecPen Gretch Axe Minion",
                new State(new CourtyardCycle(30, 6400, 0, At(0, r => r.Fire(0, 0, 3, 35)), At(3200, r => r.Fire(0, 0, 4, 25)))))
            .Init("SpecPen Gretch Helper 3",
                new State(new CourtyardCycle(30, 200, 0, At(0, r =>
                {
                    foreach (double dx in new[] { -1.0, 0, 1.0 })
                        LibraryShots.Fire(r.Host, 0, r.Host.X + dx, r.Host.Y, 270, r.Time, 2, 180);
                }))))
            .Init("SpecPen Gretch Helper 3 Dirtbomb Spawner", new State(new GretchDirtbombSpawner()))
            .Init("SpecPen Gretch Dirtbomb Telegraph", new State(new SouthHazard(950, 1170, 0.75f, 100, ConditionEffectIndex.Slowed, 2400)));

        private static CourtyardStep[] BarkRound()
        {
            var steps = new System.Collections.Generic.List<CourtyardStep>
            {
                At(0, r => { r.Flash(1.0f, 1, CourtRed); r.Condition(ConditionEffectIndex.Armored, 1000); })
            };
            for (int i = 0; i < 15; i++)
            {
                double a = 90 + 18 * i;
                steps.Add(At(1010 + 810 * i, r => r.FireAt(0, a, 10, 36)));
            }
            steps.Add(At(12850, r => { r.Flash(1.0f, 1, CourtRed); r.Condition(ConditionEffectIndex.Armored, 1000); }));
            steps.Add(At(13860, r => r.FireAt(0, 90, 10, 36)));
            steps.Add(At(14020, r => r.Condition(ConditionEffectIndex.Invincible, 2030)));
            return steps.ToArray();
        }

        private static CourtyardStep[] WailerPairs()
        {
            var steps = new CourtyardStep[12];
            for (int i = 0; i < steps.Length; i++)
            {
                bool first = i == 0;
                steps[i] = At(400 * i, r =>
                {
                    if (first) r.Angle = 60 + r.Dice.Next(12) * 30;
                    r.FireAt(0, r.Angle, 2, 180);
                    r.Angle += 30;
                });
            }
            return steps;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
