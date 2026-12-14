using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static ShootVolleys.Volley AlienV(int id, int count = 1, double gap = 0, double angleOffset = 0)
        {
            return new ShootVolleys.Volley(id, count, gap, angleOffset);
        }

        private static IStateChildren AlienHunt(double keep)
        {
            return new Prioritize(new Follow(0.77, 12, keep), new Wander(0.3));
        }

        private static IStateChildren[] UfoBombs(params IStateChildren[] more)
        {
            var o = new System.Collections.Generic.List<IStateChildren>(more);
            for (int i = 0; i < 8; i++)
                o.Add(new InvisiToss("AI Alien UFO Bomb", 6, i * 135 % 360, coolDown: 16000, coolDownOffset: i * 2000));
            return o.ToArray();
        }

        private _ RealmAlienInvasion = () => Behav()
            .Init("AI Alien Mini Satellite",
                new State(
                    new Prioritize(new Follow(0.4, 12, 6), new Wander(0.2)),
                    new ShootVolleys(9, new[] { AlienV(0), AlienV(0, 1, 0, 180) }, 1000)
                    )
            )
            .Init("AI Alien Mini Tank",
                new State(
                    AlienHunt(1),
                    new Shoot(10.8, 3, 15, 0, coolDown: 1000)
                    )
            )
            .Init("AI Alien Tank",
                new State(
                    AlienHunt(1),
                    new Shoot(10.8, 5, 15, 0, coolDown: 1000)
                    )
            )
            .Init("AI Alien Pod",
                new State(
                    AlienHunt(2),
                    new Shoot(13.2, 2, 10, 0, coolDown: 800)
                    )
            )
            .Init("AI Alien Champion",
                new State(
                    AlienHunt(1),
                    new Shoot(7.2, 1, 0, 0, coolDown: 800),
                    new Shoot(5.6, 3, 20, 1, coolDown: 1600, coolDownOffset: 400)
                    )
            )
            .Init("AI Alien Sage",
                new State(
                    AlienHunt(6),
                    new Shoot(15.4, 1, 0, 0, coolDown: 1000),
                    new ShootVolleys(12.6, new[] { AlienV(1), AlienV(2), AlienV(3) }, 1600, 500)
                    )
            )
            .Init("AI Alien Shadow",
                new State(
                    AlienHunt(1),
                    new Shoot(8.8, 1, 0, 0, coolDown: 1200),
                    new Shoot(8.8, 2, 12, 1, coolDown: 1200, coolDownOffset: 600)
                    )
            )
            .Init("AI Alien Destroyer",
                new State(
                    AlienHunt(3),
                    new Shoot(16.2, 5, 15, 0, coolDown: 1200)
                    )
            )
            .Init("AI Alien Buster",
                new State(
                    AlienHunt(4),
                    new Shoot(11, 1, 0, 0, coolDown: 1400),
                    new ShootTurning(9, 8, 45, 1, turn: 22.5, coolDown: 2000)
                    )
            )
            .Init("AI Alien Spoder",
                new State(
                    AlienHunt(5),
                    new ShootTurning(19.2, 6, 60, 0, turn: 15, coolDown: 1500),
                    new Shoot(20, 3, 12, 1, coolDown: 1000, coolDownOffset: 500)
                    )
            )

            .Init("AI Alien UFO",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.25, 8), new Wander(0.15)),
                    new State("Lasers",
                        new HpLessTransition(0.66, "Shield 2"),
                        new ShootTurning(14, 10, 36, 0, turn: 12, coolDown: 2400),
                        new Shoot(12, 5, 12, 1, coolDown: 1600, coolDownOffset: 800),
                        new State("Arrive",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new TimedTransition(5000, "Slow")
                            ),
                        new State("Slow",
                            new InvisiToss("AI Alien UFO Laser Spawner", 0, 0, coolDown: 5100),
                            new State("Shield",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(3000, "Open")
                                ),
                            new State("Open",
                                new TimedTransition(27500, "Fast")
                                )
                            ),
                        new State("Fast",
                            new InvisiToss("AI Alien UFO Laser Spawner", 0, 0, coolDown: 600),
                            new TimedTransition(10000, "Slow again")
                            ),
                        new State("Slow again",
                            new InvisiToss("AI Alien UFO Laser Spawner", 0, 0, coolDown: 5100),
                            new TimedTransition(30500, "Fast")
                            )
                        ),
                    new State("Shield 2",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3000, "Bombs")
                        ),
                    new State("Bombs",
                        UfoBombs(
                            new HpLessTransition(0.33, "Shield 3"),
                            new ShootTurning(14, 10, 36, 0, turn: 12, coolDown: 2400),
                            new Shoot(12, 5, 12, 1, coolDown: 1600, coolDownOffset: 800),
                            new Shoot(15, 1, 0, 10, coolDown: 3000, coolDownOffset: 1500))
                        ),
                    new State("Shield 3",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3000, "Cross")
                        ),
                    new State("Cross",
                        new ShootTurning(14, 10, 36, 0, turn: 12, coolDown: 2400),
                        new Shoot(12, 5, 12, 1, coolDown: 1600, coolDownOffset: 800),
                        new Shoot(15, 1, 0, 10, coolDown: 3000, coolDownOffset: 1500),
                        new InvisiToss("AI Alien UFO Bomb", 7, 0, coolDown: 6000),
                        new InvisiToss("AI Alien UFO Bomb", 7, 90, coolDown: 6000),
                        new InvisiToss("AI Alien UFO Bomb", 7, 180, coolDown: 6000),
                        new InvisiToss("AI Alien UFO Bomb", 7, 270, coolDown: 6000),
                        new InvisiToss("AI Alien UFO Bomb", 7, 45, coolDown: 6000, coolDownOffset: 3000),
                        new InvisiToss("AI Alien UFO Bomb", 7, 135, coolDown: 6000, coolDownOffset: 3000),
                        new InvisiToss("AI Alien UFO Bomb", 7, 225, coolDown: 6000, coolDownOffset: 3000),
                        new InvisiToss("AI Alien UFO Bomb", 7, 315, coolDown: 6000, coolDownOffset: 3000)
                        )
                    )
            )
            .Init("AI Alien UFO Laser Spawner",
                new State(
                    new AimedLaser(20, 0, 1, 1000),
                    new State("Beam", new TimedTransition(2400, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("AI Alien UFO Bomb",
                new State(
                    new AimedLaser(20, 0, 1, 1400, 0, 0, 180),
                    new State("Lit", new TimedTransition(2000, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("True Commander Calbrik",
                new State(
                    new Spawn("True Commander Calbrik Generator", 4, 1, coolDown: 999999),
                    new Prioritize(new StayCloseToSpawn(0.4, 10), new Follow(0.3, 14, 5), new Wander(0.2)),
                    new State("Suit",
                        new HpLessTransition(0.5, "Neo turn"),
                        new AimedLaser(20, 0, 1, 1000, 4000),
                        new Shoot(8, 3, 25, 22, coolDown: 4000, coolDownOffset: 3200),
                        new State("Stars",
                            new ShootTurning(18, 8, 45, 2, turn: 15, coolDown: 1600),
                            new ShootTurning(18, 8, 45, 3, startAngle: 22.5, turn: 15, coolDown: 1600, coolDownOffset: 800),
                            new Shoot(10, 6, 60, 5, coolDown: 2000),
                            new Shoot(10, 6, 60, 6, fixedAngle: 30, coolDown: 2000, coolDownOffset: 1000),
                            new TimedTransition(6000, "Bullets")
                            ),
                        new State("Bullets",
                            new ShootVolleys(21, new[] { AlienV(7), AlienV(8), AlienV(9) }, 1000),
                            new Shoot(21, 1, 0, 4, coolDown: 600, coolDownOffset: 300),
                            new Shoot(10, 3, 30, 10, coolDown: 2000),
                            new TimedTransition(6000, "Swords")
                            ),
                        new State("Swords",
                            new ShootVolleys(17, new[] { AlienV(13, 3, 20), AlienV(14, 3, 20), AlienV(15, 3, 20) }, 1200),
                            new Shoot(15, 2, 90, 12, coolDown: 2000, coolDownOffset: 600),
                            new TimedTransition(6000, "Rockets")
                            ),
                        new State("Rockets",
                            new ShootVolleys(21, new[] { AlienV(19), AlienV(20, 2, 16), AlienV(21, 2, 32) }, 1400),
                            new ShootTurning(21, 5, 72, 11, turn: 20, coolDown: 1600),
                            new ShootTurning(21, 5, 72, 17, startAngle: 24, turn: 20, coolDown: 1600, coolDownOffset: 400),
                            new ShootTurning(21, 5, 72, 18, startAngle: 48, turn: 20, coolDown: 1600, coolDownOffset: 800),
                            new Shoot(10, 2, 30, 38, coolDown: 2400),
                            new Shoot(24, 4, 90, 16, coolDown: 3000, coolDownOffset: 1200),
                            new TimedTransition(6000, "Stars")
                            )
                        ),
                    new State("Neo turn",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0x7f00ff, 0.5, 6),
                        new TimedTransition(3000, "Neo")
                        ),
                    new State("Neo",
                        new AimedLaser(20, 0, 1, 800, 3000, 0, 120, 240),
                        new State("Neo Stars",
                            new ShootTurning(19, 8, 45, 23, turn: 15, coolDown: 1400),
                            new ShootTurning(19, 8, 45, 24, startAngle: 22.5, turn: 15, coolDown: 1400, coolDownOffset: 700),
                            new Shoot(10, 8, 45, 25, coolDown: 1800),
                            new Shoot(10, 8, 45, 26, fixedAngle: 22.5, coolDown: 1800, coolDownOffset: 900),
                            new Shoot(15, 3, 120, 27, coolDown: 2000, coolDownOffset: 500),
                            new TimedTransition(6000, "Neo Bullets")
                            ),
                        new State("Neo Bullets",
                            new ShootVolleys(21, new[] { AlienV(28), AlienV(29), AlienV(30) }, 900),
                            new Shoot(21, 1, 0, 43, coolDown: 500, coolDownOffset: 250),
                            new Shoot(27, 6, 60, 34, coolDown: 2500),
                            new TimedTransition(6000, "Neo Swords")
                            ),
                        new State("Neo Swords",
                            new ShootVolleys(18, new[] { AlienV(31, 3, 20), AlienV(32, 3, 20), AlienV(33, 3, 20) }, 1000),
                            new ShootVolleys(22, new[] { AlienV(35), AlienV(36, 2, 16), AlienV(37, 2, 32) }, 1400, 700),
                            new TimedTransition(6000, "Neo Rockets")
                            ),
                        new State("Neo Rockets",
                            new ShootTurning(21, 5, 72, 40, turn: 20, coolDown: 1400),
                            new ShootTurning(21, 5, 72, 41, startAngle: 24, turn: 20, coolDown: 1400, coolDownOffset: 350),
                            new ShootTurning(24, 5, 72, 42, startAngle: 48, turn: 20, coolDown: 1400, coolDownOffset: 700),
                            new Shoot(12, 2, 30, 39, coolDown: 2000),
                            new TimedTransition(6000, "Neo Stars")
                            )
                        )
                    )
            )
            .Init("True Commander Calbrik Generator",
                new State(
                    new Orbit(0.4, 5, 20, "True Commander Calbrik"),
                    new State("Watch",
                        new EntityNotExistsTransition("True Commander Calbrik", 30, "Gone"),
                        new Shoot(31, 1, 0, 0, coolDown: 5000),
                        new ShootTurning(11.2, 4, 90, 1, turn: 10, coolDown: 1200),
                        new Shoot(20, 1, 0, 2, coolDown: 2500),
                        new Shoot(18, 2, 20, 3, coolDown: 1800, coolDownOffset: 900),
                        new Shoot(38.5, 1, 0, 4, coolDown: 3000, coolDownOffset: 1500),
                        new ShootTurning(24, 2, 180, 5, turn: 30, coolDown: 2000)
                        ),
                    new State("Gone", new Suicide())
                    )
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
