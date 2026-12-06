using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State CubesWithMove(string name, IStateChildren[] attacks)
        {
            var c = new List<IStateChildren> { new Prioritize(new StayCloseToSpawn(0.15, 3, true), new Wander(0.15)) };
            c.AddRange(attacks);
            return new State(name, c.ToArray());
        }

        private static State DeityPicker(string name, bool rage, int first)
        {
            return new State(name + " Attacks",
                new State(name + " Wait", new TimedTransition(first, name + " Pick")),
                new State(name + " Pick", new RandomTransition(0, name + " Spinner", name + " Spray", name + " Diamonds")),
                new State(name + " Spinner", new DeitySpinner(rage), new TimedTransition(4000, name + " Pick")),
                new State(name + " Spray", new DeitySpray(rage), new TimedTransition(3400, name + " Pick")),
                new State(name + " Diamonds", new DeityDiamonds(rage), new TimedTransition(3000, name + " Pick")));
        }

        private _ RealmEncountersCubes = () => Behav()
            .Init("New Cube God",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.1, 10, true), new Wander(0.1)),
                    new Reproduce("New Cube Overseer", 12, 4, coolDown: 5000),
                    new Shoot(15, 13, 8, 0, coolDown: 1500, coolDownOffset: 1000),
                    new Shoot(15, 5, 8, 1, coolDown: 3000, coolDownOffset: 1200),
                    new State("Whole",
                        new HpLessTransition(2.0 / 3, "Flinch")
                        ),
                    new State("Flinch",
                        new Flash(0xFF0000, 0.2, 10),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(2000, "Cracked")
                        ),
                    new State("Cracked",
                        new HpLessTransition(1.0 / 3, "Flinch2")
                        ),
                    new State("Flinch2",
                        new Flash(0xFF0000, 0.2, 10),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(2000, "Last")
                        ),
                    new State("Last",
                        new ConditionalEffect(ConditionEffectIndex.StunImmune)
                        )
                    )
            )
            .Init("New Cube Overseer",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.1, 3, true), new Wander(0.1)),
                    new Shoot(12, 5, 10, 0, predictive: 1, coolDown: 1000, coolDownOffset: 600),
                    new Shoot(12, 1, projectileIndex: 1, predictive: 1, coolDown: 2000, coolDownOffset: 800),
                    new State("Serving",
                        new Reproduce("New Cube Defender", 6, 4, coolDown: 3000),
                        new Reproduce("New Cube Blaster", 6, 2, coolDown: 5000),
                        new EntityNotExistsTransition("New Cube God", 50, "Orphaned")
                        ),
                    new State("Orphaned",
                        new TimedTransition(50000, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("New Cube Defender",
                new State(
                    new Prioritize(new Orbit(0.6, 2.5, 15, "New Cube Overseer"), new Wander(0.05)),
                    new Shoot(12, 1, coolDown: 1000),
                    new State("Serving",
                        new EntityNotExistsTransition("New Cube God", 50, "Orphaned")
                        ),
                    new State("Orphaned",
                        new TimedTransition(50000, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("New Cube Blaster",
                new State(
                    new Prioritize(new Orbit(0.6, 4, 15, "New Cube Overseer"), new Wander(0.05)),
                    new Shoot(12, 1, projectileIndex: 1, coolDown: 1000),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 2000),
                    new State("Serving",
                        new EntityNotExistsTransition("New Cube God", 50, "Orphaned")
                        ),
                    new State("Orphaned",
                        new TimedTransition(50000, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("Cube Deity",
                new State(
                    new State("Alive",
                        OneHp(125000),
                        new DeitySpawn("Deity Overseer", 40, 6, 12000, near: 0, far: 3.5, initial: 6),
                        new DeitySpawn("Deity Defender", 25, 4, 6000, near: 1, far: 2),
                        new State("Calm",
                            new Prioritize(new StayCloseToSpawn(0.047, 1, true), new Wander(0.047)),
                            new FlashRepeat(0xFF0019, 0.2, 5, 7000),
                            new FlashRepeat(0xFF0019, 0.2, 5, 7000, 3000),
                            new HpLessTransition(0.666, "Shift"),
                            DeityPicker("Calm", false, 0)
                            ),
                        new State("Shift",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new DeityHome(),
                            new TimedTransition(2000, "Shield")
                            ),
                        new State("Purple",
                            new DeitySquares(800),
                            new DeityBolts(1800),
                            new DeityBombs(800),
                            new FlashRepeat(0xFF0000, 0.2, 5, 2000, 800),
                            new HpLessTransition(0.333, "Turn"),
                            new State("Shield",
                                new SetHpShare(0.666),
                                new Flash(0xD52EE8, 0.2, 5),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(1000, "Shield Armored")
                                ),
                            new State("Shield Armored",
                                new SetStyle("Purple"),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new ConditionalEffect(ConditionEffectIndex.Armored),
                                new TimedTransition(1000, "Armored")
                                ),
                            new State("Armored",
                                new ConditionalEffect(ConditionEffectIndex.Armored)
                                )
                            ),
                        new State("Turn",
                            new SetHpShare(0.333),
                            new Flash(0xFF624A, 0.2, 5),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new State("Turn Plain", new TimedTransition(1000, "Turn Rage")),
                            new State("Turn Rage", new SetStyle("Rage"), new TimedTransition(1000, "Rage"))
                            ),
                        new State("Rage",
                            new SetStyle("Rage"),
                            new Prioritize(new StayCloseToSpawn(0.047, 1, true), new Wander(0.047)),
                            new FlashRepeat(0xFF0019, 0.2, 5, 7000, 1000),
                            new FlashRepeat(0xFF0019, 0.2, 5, 7000, 4000),
                            DeityPicker("Rage", true, 800)
                            )
                        ),
                    Dying(fadeMs: 200)
                    )
            )
            .Init("Deity Overseer",
                new State(
                    new State("Alive",
                        new Orbit(1.39, 13.3, 40, "Cube Deity", speedVariance: 0.14, radiusVariance: 3.2, reverse: true),
                        new EntityNotExistsTransition("Cube Deity", 60, "Gone"),
                        new State("Born",
                            new DeityGrowIn(0, 60, 86, 112, 130),
                            new Flash(0xFFFFFF, 0.2, 5),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new TimedTransition(2200, "Serving")
                            ),
                        new State("Serving",
                            new DeitySpawn("Deity Blaster", 60, 30, 16000, first: 0, near: 0, far: 4),
                            new DeitySpawn("Deity Defender", 25, 4, 16000, first: 0, near: 0, far: 4, countAround: "Cube Deity")
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Deity Defender",
                new State(
                    new State("Alive",
                        new Orbit(0.62, 3, 25, "Cube Deity", speedVariance: 0.06, radiusVariance: 1.4, reverse: true),
                        new EntityNotExistsTransition("Cube Deity", 60, "Gone"),
                        new State("Born",
                            new DeityGrowIn(0, 60, 82, 104, 110),
                            new Flash(0xFFFFFF, 0.2, 5),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new TimedTransition(1400, "Serving")
                            ),
                        new State("Serving",
                            new Shoot(13, 1, coolDown: 1000)
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Deity Blaster",
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition("Cube Deity", 60, "Gone"),
                        new Prioritize(new Follow(1.22, 12, 3), new Protect(1.22, "Deity Overseer", 20, 4, 2), new Wander(0.2)),
                        new State("Born",
                            new DeityGrowIn(0, 60, 78, 90),
                            new Flash(0xFFFFFF, 0.2, 5),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new TimedTransition(1200, "Serving")
                            ),
                        new State("Serving",
                            new Shoot(12, 2, 15, 1, coolDown: 1200),
                            new Shoot(12, 1, projectileIndex: 0, coolDown: 4000, coolDownOffset: 2000)
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            ;
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
