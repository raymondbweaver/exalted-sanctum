using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static Prioritize LegionCampMove(double speed, int roam)
        {
            return new Prioritize(new StayCloseToSpawn(speed, roam, true), new Wander(speed));
        }

        private static Prioritize LegionCampChase(double speed, int roam, double range)
        {
            return new Prioritize(new StayCloseToSpawn(speed, roam, true), new Follow(speed, 12, range), new Wander(speed * 0.5));
        }

        private static State LegionCampArcanist(double speed)
        {
            return new State(
                LegionCampMove(speed, 3),
                new State("Spin",
                    new ShootTurning(20, 4, 90, 1, startAngle: 63, turn: 18, coolDown: 400),
                    new TimedTransition(2400, "Cross")
                    ),
                new State("Cross",
                    new ShootTurning(20, 2, 0, 0, startAngle: 90, turn: 90, coolDownOffset: 200, coolDown: 600),
                    new ShootTurning(20, 2, 0, 0, startAngle: 270, turn: 90, coolDownOffset: 200, coolDown: 600),
                    new TimedTransition(2400, "Spin")
                    )
                );
        }

        private static State LegionCampResearcher(double speed, double radius)
        {
            return new State(
                LegionCampMove(speed, 4),
                new Shoot(radius, 1, coolDown: 2000),
                new Shoot(radius, 2, 15, 1, coolDown: 2000, coolDownOffset: 400),
                new Shoot(radius, 3, 15, 2, coolDown: 2000, coolDownOffset: 800)
                );
        }

        private static State LegionCampShinobi(double radius)
        {
            return new State(
                LegionCampChase(0.86, 16, 3),
                new Shoot(radius, 1, coolDown: 1000)
                );
        }

        private static State LegionCampScout(double radius)
        {
            return new State(
                LegionCampMove(0.1, 1),
                new Shoot(radius, 2, 15, 0, coolDown: 1200)
                );
        }

        private static State LegionCampGuard(double radius, int coolDownMs)
        {
            return new State(
                LegionCampChase(0.32, 6, 3),
                new Shoot(radius, 3, 15, 0, coolDown: coolDownMs)
                );
        }

        private static State LegionCampKnight()
        {
            return new State(
                LegionCampChase(0.32, 6, 2),
                new Shoot(5, 3, 30, 1, coolDown: 1600),
                new Shoot(8, 1, projectileIndex: 0, coolDown: 1000)
                );
        }

        private static State LegionCampSpearman(double radius)
        {
            return new State(
                LegionCampChase(0.32, 6, 1.5),
                new ShootVolleys(radius, new[] { V(0), V(1), V(2) }, 1000)
                );
        }

        private static State LegionScoutDash()
        {
            return new State(
                new Prioritize(new StayCloseToSpawn(0.86, 16, true), new Charge(0.86, 5, new Cooldown(2400, 400)), new Wander(0.02)),
                new Shoot(10, 1, coolDown: 200)
                );
        }

        private static State LegionShinobiCircle()
        {
            return new State(
                new State("Shinobi rush",
                    new Prioritize(new StayCloseToSpawn(0.86, 16, true), new Follow(0.86, 12, 3), new Wander(0.3)),
                    new Shoot(7, 1, coolDown: 1200),
                    new PlayerWithinTransition(4, "Shinobi circle")
                    ),
                new State("Shinobi circle",
                    new Prioritize(new Orbit(1.49, 4.5, 12), new Wander(0.3)),
                    new Shoot(7, 2, 20, 0, coolDown: 600),
                    new TimedTransition(1800, "Shinobi rush")
                    )
                );
        }

        private static State LegionGuardPair(double speed, int roam, int first, int second, int gapMs, int period)
        {
            return new State(
                LegionCampChase(speed, roam, 3),
                new Shoot(12, first, 9, 0, coolDown: period),
                new Shoot(12, second, 9, 0, coolDown: period, coolDownOffset: gapMs)
                );
        }

        private static State LegionKnightSlash(int count, int period, params int[] singles)
        {
            var parts = new List<IStateChildren>
            {
                new Prioritize(new StayCloseToSpawn(0.95, 8, true), new Charge(0.95, 8, new Cooldown(period, 0)), new Wander(0.05)),
                new Shoot(11, count, 9, 1, coolDown: period)
            };
            foreach (int at in singles)
                parts.Add(new Shoot(9, 1, coolDown: singles.Length == 1 ? at : period, coolDownOffset: singles.Length == 1 ? 0 : at));
            return new State(parts.ToArray());
        }

        private static State LegionSpearLine(double speed, int count)
        {
            return new State(
                LegionCampChase(speed, 8, 1.5),
                new ShootVolleys(8, new[] { V(0, count, 20), V(1, count, 20), V(2, count, 20) }, 1200)
                );
        }

        private _ RealmSetpiecesLegion = () => Behav()
            .Init("Legion Scout Master",
                new State(
                    new State("Waiting",
                        new PlayerWithinTransition(17, "Rings")
                        ),
                    new State("Rings",
                        LegionCampMove(0.38, 12),
                        new ShootTurning(25, 8, 45, 2, startAngle: 90, turn: 22.5, coolDown: 400),
                        new TimedTransition(2400, "Advance")
                        ),
                    new State("Advance",
                        new Prioritize(new Orbit(0.59, 4.5, 12), new Wander(0.3)),
                        new Shoot(9, 3, 25, 1, coolDown: 800),
                        new Shoot(9, 4, 25, 1, coolDown: 800, coolDownOffset: 400),
                        new TimedTransition(3400, "Volley")
                        ),
                    new State("Volley",
                        LegionCampMove(0.38, 12),
                        new Shoot(8.4, 1, coolDown: 600),
                        new Shoot(8.4, 1, coolDown: 600, coolDownOffset: 200),
                        new Shoot(8.4, 3, 30, 0, coolDown: 1200, coolDownOffset: 400),
                        new TimedTransition(6400, "Advance again")
                        ),
                    new State("Advance again",
                        new Prioritize(new Orbit(0.59, 4.5, 12), new Wander(0.3)),
                        new Shoot(9, 3, 25, 1, coolDown: 800),
                        new Shoot(9, 4, 25, 1, coolDown: 800, coolDownOffset: 400),
                        new TimedTransition(3600, "Rings")
                        )
                    )
            )
            .Init("Legion Scout", LegionScoutDash())
            .Init("Legion Shinobi", LegionShinobiCircle())
            .Init("Legion Hunter",
                new State(
                    LegionCampMove(0.41, 8),
                    new Shoot(16, 3, 9, 0, coolDown: 3000),
                    new Shoot(16, 1, coolDown: 3000, coolDownOffset: 1000),
                    new Shoot(16, 1, coolDown: 3000, coolDownOffset: 2000)
                    )
            )

            .Init("Legion Excavator",
                new State(
                    new State("Waiting",
                        new PlayerWithinTransition(30, "Circling")
                        ),
                    new State("Circling",
                        new Swirl(0.77, 5, targeted: false, reverse: true),
                        new ShootTurning(30, 3, 120, 0, turn: 48.5, coolDown: 200),
                        new ShootTurning(30, 8, 45, 1, startAngle: 90, turn: 22.5, coolDownOffset: 400, coolDown: 1200),
                        new TimedTransition(4000, "Return")
                        ),
                    new State("Return",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(speed: 0.59),
                        new TimedTransition(1000, "Digging")
                        ),
                    new State("Digging",
                        new ShootTurning(30, 3, 15, 1, startAngle: 18, turn: 18, coolDownOffset: 200, coolDown: 400),
                        new ShootTurning(30, 3, 15, 1, startAngle: 138, turn: 18, coolDownOffset: 200, coolDown: 400),
                        new ShootTurning(30, 3, 15, 1, startAngle: 258, turn: 18, coolDownOffset: 200, coolDown: 400),
                        new ShootTurning(30, 10, 36, 0, startAngle: 90, turn: 18, coolDownOffset: 400, coolDown: 1200),
                        new TimedTransition(4000, "Circling")
                        )
                    )
            )
            .Init("Legion Arcanist", LegionCampArcanist(0.14))
            .Init("Legion Researcher", LegionCampResearcher(0.37, 12))
            .Init("Legion Mage",
                new State(
                    LegionCampMove(0.32, 8),
                    new Shoot(11, 1, coolDown: 1400),
                    new Shoot(11, 1, projectileIndex: 1, coolDown: 1400, coolDownOffset: 200),
                    new Shoot(11, 1, projectileIndex: 2, coolDown: 1400, coolDownOffset: 400)
                    )
            )

            .Init("Legion Surveyor",
                new State(
                    LegionCampMove(0.23, 6),
                    new State("Survey",
                        new ShootTurning(30, 4, 90, 0, startAngle: 60, turn: 15, coolDown: 400),
                        new Shoot(9, 1, projectileIndex: 1, coolDown: 6000, coolDownOffset: 400),
                        new Shoot(9, 1, projectileIndex: 1, coolDown: 6000, coolDownOffset: 2200),
                        new Shoot(9, 1, projectileIndex: 1, coolDown: 6000, coolDownOffset: 4000),
                        new TimedTransition(6000, "Close")
                        ),
                    new State("Close",
                        new ShootVolleys(9, new[] { V(0, 4, 30), V(1) }, 6000, 400),
                        new ShootVolleys(9, new[] { V(0, 4, 30), V(1) }, 6000, 2200),
                        new ShootVolleys(9, new[] { V(0, 4, 30), V(1) }, 6000, 4000),
                        new TimedTransition(6000, "Survey")
                        )
                    )
            )
            .Init("Legion Novice Guard",
                new State(
                    LegionCampChase(0.5, 7, 2),
                    new Shoot(7, 1, coolDown: 800)
                    )
            )
            .Init("Legion Novice Hunter",
                new State(
                    LegionCampChase(0.23, 4, 5),
                    new Shoot(10, 1, coolDown: 1200)
                    )
            )
            .Init("Legion Novice Mage",
                new State(
                    LegionCampChase(0.41, 4, 3),
                    new Shoot(7, 1, coolDown: 1200)
                    )
            )

            .Init("Legion Guard Captain",
                new State(
                    new State("Checkpoint",
                        new PlayerWithinTransition(14, "Rings")
                        ),
                    new State("Rings",
                        new Shoot(12, 12, 30, 1, fixedAngle: 90, coolDown: 10000),
                        new Shoot(12, 12, 30, 1, fixedAngle: 105, coolDown: 10000, coolDownOffset: 2200),
                        new ShootTurning(12, 6, 60, 2, startAngle: 90, turn: 30, coolDownOffset: 200, coolDown: 400),
                        new TimedTransition(2600, "Aim")
                        ),
                    new State("Aim",
                        new Prioritize(new Orbit(0.32, 4, 14), new Wander(0.2)),
                        new ShootVolleys(14, new[] { V(3), V(0, 2, 20), V(2, 2, 50) }, 1200, 400),
                        new Shoot(9, 4, 90, 1, coolDown: 2400, coolDownOffset: 400),
                        new TimedTransition(5600, "Rings")
                        )
                    )
            )
            .Init("Legion Guard", LegionGuardPair(0.41, 7, 1, 2, 800, 1800))
            .Init("Legion Knight Enemy", LegionKnightSlash(3, 4000, 1000, 1800, 2600, 3400))
            .Init("Legion Spearman", LegionSpearLine(0.5, 1))

            .Init("Legion Lead Strategist",
                new State(
                    new SpawnOnDeath("The Crawling Depths", 1),
                    new Shoot(16, 5, 10, 0, coolDown: 1200),
                    new Shoot(12, 12, 30, 1, coolDown: 2400, coolDownOffset: 600),
                    new ShootTurning(12, 8, 45, 2, turn: 15, coolDown: 4000, coolDownOffset: 1000),
                    new ShootTurning(12, 8, 45, 3, startAngle: 22.5, turn: 15, coolDown: 4000, coolDownOffset: 1000),
                    new ShootTurning(12, 8, 45, 4, turn: 15, coolDown: 4000, coolDownOffset: 1000)
                    )
            )
            .Init("Legion Ballista Turret Strategy Center",
                new State(
                    new Shoot(16, 1, coolDown: 2500)
                    )
            )
            .Init("Legion Veteran Hunter",
                new State(
                    LegionCampMove(0.19, 2),
                    new ShootVolleys(16, new[] { V(0, 3, 9), V(1) }, 1600)
                    )
            )
            .Init("Legion Veteran Scout", LegionCampScout(8))
            .Init("Legion Veteran Shinobi", LegionCampShinobi(6))

            .Init("Legion Watchmaster",
                new State(
                    new State("Watch",
                        new HpLessTransition(0.4, "Brace"),
                        new State("Patrol",
                            new Swirl(1.13, 6, targeted: false, reverse: true),
                            new ShootTurning(26, 5, 72, 0, turn: -4.4, coolDown: 600),
                            new Shoot(12, 3, 30, 5, coolDown: 800),
                            new Shoot(12, 4, 30, 5, coolDown: 800, coolDownOffset: 400),
                            new TimedTransition(5600, "Press")
                            ),
                        new State("Press",
                            new Prioritize(new Follow(0.59, 12, 3), new Wander(0.2)),
                            new ShootVolleys(8, new[] { V(1), V(2), V(3) }, 400),
                            new Shoot(12, 5, 57, 0, angleOffset: 180, coolDown: 800),
                            new TimedTransition(5000, "Patrol")
                            )
                        ),
                    new State("Brace",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(1000, "Fury")
                        ),
                    new State("Fury",
                        LegionCampMove(0.4, 20),
                        new ShootVolleys(8, new[] { V(1), V(2), V(3), V(5) }, 400),
                        new Shoot(12, 7, 42, 0, angleOffset: 180, coolDown: 800)
                        )
                    )
            )
            .Init("Legion Veteran Guard", LegionGuardPair(0.68, 12, 2, 3, 600, 1400))
            .Init("Legion Veteran Knight", LegionKnightSlash(6, 3800, 600))
            .Init("Legion Veteran Spearman", LegionSpearLine(0.77, 3))

            .Init("Legion Head Researcher",
                new State(
                    LegionCampMove(0.2, 2),
                    new ShootTurning(20, 4, 90, 0, turn: 15, coolDown: 800),
                    new ShootVolleys(8, new[] { V(1, 3, 30), V(2, 3, 30) }, 1600),
                    new Shoot(16, 2, 10, 3, coolDown: 1200, coolDownOffset: 600)
                    )
            )
            .Init("Legion Ballista Turret Research Base",
                new State(
                    new Shoot(16, 1, coolDown: 2500)
                    )
            )
            .Init("Legion Veteran Mage", LegionCampResearcher(0.25, 11))
            .Init("Legion Veteran Researcher", LegionCampResearcher(0.37, 8))
            .Init("Legion Veteran Arcanist", LegionCampArcanist(0.14))
            ;
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
