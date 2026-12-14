using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static ShootVolleys HellArms(int first, int last, int count, double offset, int coolDown, int coolDownOffset)
        {
            var v = new ShootVolleys.Volley[last - first + 1];
            for (int i = 0; i < v.Length; i++)
                v[i] = V(first + i, count, 360.0 / count, offset);
            return new ShootVolleys(16, v, coolDown, coolDownOffset);
        }

        private static State HellMirrorWaiting()
        {
            var c = new List<IStateChildren>();
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    if (x != 0 || y != 0)
                        c.Add(new SpawnAt("Small Stygian Mirror", 6 * x, 6 * y));
            c.Add(new PlayerWithinTransition(12, "Beams"));
            return new State("Waiting", c.ToArray());
        }

        private static State HellMinionForm(string form, int id, int count, double gap, int coolDown)
        {
            return new State(form,
                new SetStyle(form),
                new Shoot(12, count, gap, id, coolDown: coolDown)
                );
        }

        private _ RealmEncountersHell = () => Behav()
            .Init("Stygian Mirror",
                new State(
                    HellMirrorWaiting(),
                    new State("Alive",
                        OneHp(100000),
                        new KeepChildren("Mirror Minion", 3, 20, 10000),
                        new TossObject("Mirror Blast", 10, coolDown: 4000, coolDownOffset: 2000),
                        new State("Reflect",
                            new HpLessTransition(0.4, "Shattering"),
                            new State("Beams",
                                new Shoot(16, 3, 15, 2, coolDown: 1200),
                                new Shoot(15, 10, 36, 7, coolDown: 2400, coolDownOffset: 600),
                                new TimedTransition(5000, "Spin")
                                ),
                            new State("Spin",
                                new ShootTurning(16, 8, 45, 3, turn: 15, coolDown: 1000),
                                new ShootTurning(16, 8, 45, 5, startAngle: 22.5, turn: -15, coolDown: 1000, coolDownOffset: 500),
                                new ShootTurning(16, 4, 90, 4, startAngle: 45, coolDown: 2000, coolDownOffset: 250),
                                new ShootTurning(16, 4, 90, 6, coolDown: 2000, coolDownOffset: 1250),
                                new TimedTransition(5000, "Burst")
                                ),
                            new State("Burst",
                                new Shoot(8, 8, 45, 0, coolDown: 1500),
                                new Shoot(8, 8, 45, 1, angleOffset: 22.5, coolDown: 1500, coolDownOffset: 750),
                                new Shoot(16, 1, projectileIndex: 18, coolDown: 1000, coolDownOffset: 300),
                                new TimedTransition(5000, "Beams")
                                )
                            ),
                        new State("Shattering",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Order(30, "Small Stygian Mirror", "Exposed"),
                            new EntitiesNotExistsTransition(30, "Walls", "Small Stygian Mirror"),
                            new Shoot(16, 2, 20, 20, coolDown: 1400),
                            new ShootTurning(16, 6, 60, 19, turn: 10, coolDown: 800)
                            ),
                        new State("Unveiled",
                            new State("Walls",
                                HellArms(8, 12, 4, 0, 2000, 0),
                                HellArms(13, 17, 4, 45, 2000, 1000),
                                new TimedTransition(6000, "Rings")
                                ),
                            new State("Rings",
                                new Shoot(8, 8, 45, 0, coolDown: 1200),
                                new Shoot(8, 8, 45, 1, angleOffset: 22.5, coolDown: 1200, coolDownOffset: 600),
                                new Shoot(16, 3, 15, 2, coolDown: 1000, coolDownOffset: 300),
                                new TimedTransition(4000, "Walls")
                                )
                            )
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("Small Stygian Mirror",
                new State(
                    new State("Guarded",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(12, 1, projectileIndex: 0, coolDown: 3000),
                        new EntityNotExistsTransition("Stygian Mirror", 30, "Gone")
                        ),
                    new State("Exposed",
                        new EntityNotExistsTransition("Stygian Mirror", 30, "Gone"),
                        new State("Cracking",
                            new Shoot(12, 1, projectileIndex: 0, coolDown: 3000),
                            new HpLessTransition(2.0 / 200, "Shatter")
                            ),
                        new State("Shatter",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new Shoot(15, 10, 36, 0, fixedAngle: 0, coolDown: 999999),
                            new TimedTransition(200, "Broken")
                            ),
                        new State("Broken", new Suicide())
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Mirror Minion",
                new State(
                    new State("Alive",
                        new HpLessTransition(2.0 / 6500, "Gone"),
                        new EntityNotExistsTransition("Stygian Mirror", 30, "Gone"),
                        new Prioritize(new StayCloseToSpawn(0.4, 10, true), new Follow(0.4, 12, 3), new Wander(0.2)),
                        new State("Form", new RandomTransition(0, "Staff", "Sword", "Dagger", "Bow", "Katana", "Wand")),
                        HellMinionForm("Staff", 0, 2, 6, 900),
                        HellMinionForm("Sword", 1, 1, 0, 1200),
                        HellMinionForm("Dagger", 2, 2, 10, 700),
                        HellMinionForm("Bow", 3, 3, 15, 1000),
                        HellMinionForm("Katana", 4, 2, 8, 800),
                        HellMinionForm("Wand", 5, 1, 0, 700)
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Mirror Blast",
                new State(
                    new State("Glowing",
                        new TimedTransition(600, "Flash"),
                        new EntityNotExistsTransition("Stygian Mirror", 30, "Faded")
                        ),
                    new State("Flash",
                        new Shoot(8, 8, 45, 0, fixedAngle: 0, coolDown: 999999),
                        new Shoot(8, 8, 45, 1, fixedAngle: 22.5, coolDown: 999999),
                        new Shoot(16, 4, 90, 2, fixedAngle: 45, coolDown: 999999),
                        new TimedTransition(200, "Faded")
                        ),
                    new State("Faded", new Suicide())
                    )
            )

            .Init("Cold Soul",
                new State(
                    new SpawnOnDeath("Parasite Chambers Portal", 1.0),
                    new State("Waiting",
                        new PlayerWithinTransition(12, "Hunt")
                        ),
                    new State("Alive",
                        OneHp(90000),
                        new SpawnAt("Cold Cloud", 5, 0),
                        new SpawnAt("Cold Cloud", -5, 0),
                        new SpawnAt("Cold Cloud Fake", 0, 5),
                        new SpawnAt("Cold Cloud Fake", 0, -5),
                        new Prioritize(new StayCloseToSpawn(0.3, 5, true), new Wander(0.15)),
                        new TossObject("Cold Trap", 10, coolDown: 4000, coolDownOffset: 2000),
                        new State("Hunt",
                            new Shoot(16, 3, 12, 2, coolDown: 800),
                            new Shoot(16, 1, projectileIndex: 3, coolDown: 2400, coolDownOffset: 1200),
                            new Shoot(16, 5, 20, 5, coolDown: 2000, coolDownOffset: 400),
                            new TimedTransition(5000, "Shatter")
                            ),
                        new State("Shatter",
                            new Shoot(16, 8, 45, 0, coolDown: 1500),
                            new Shoot(16, 16, 22.5, 1, angleOffset: 11.25, coolDown: 1500, coolDownOffset: 750),
                            new TimedTransition(5000, "Frost")
                            ),
                        new State("Frost",
                            new ShootTurning(12, 10, 36, 4, turn: 12, coolDown: 600),
                            new Shoot(14, 6, 60, 6, coolDown: 2000),
                            new Shoot(14, 4, 90, 7, angleOffset: 45, coolDown: 2000, coolDownOffset: 1000),
                            new TimedTransition(6000, "Hunt")
                            )
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("Cold Cloud",
                new State(
                    new State("Drifting",
                        new Orbit(0.4, 5, 20, "Cold Soul"),
                        new Shoot(12, 1, projectileIndex: 0, coolDown: 1800),
                        new EntityNotExistsTransition("Cold Soul", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Cold Cloud Fake",
                new State(
                    new State("Drifting",
                        new Orbit(0.4, 5, 20, "Cold Soul"),
                        new EntityNotExistsTransition("Cold Soul", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Cold Trap",
                new State(
                    new State("Armed",
                        new TimedTransition(1200, "Sprung"),
                        new EntityNotExistsTransition("Cold Soul", 30, "Gone")
                        ),
                    new State("Sprung",
                        new Shoot(14, 8, 45, 0, fixedAngle: 0, coolDown: 999999),
                        new TimedTransition(200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("Corrupted Bramblethorn",
                new State(
                    new State("Waiting",
                        new PlayerWithinTransition(12, "Spiral")
                        ),
                    new State("Alive",
                        OneHp(115000),
                        new KeepChildren("Corrupted Bramblethorn Bud", 3, 20, 12000),
                        new TossObject("Corrupted Bramblethorn Thorn", 8, coolDown: 5000, coolDownOffset: 2500),
                        new State("Spiral",
                            HellArms(1, 9, 4, 0, 2400, 0),
                            HellArms(10, 17, 4, 45, 2400, 1200),
                            new TimedTransition(6000, "Spikes")
                            ),
                        new State("Spikes",
                            new Shoot(15, 5, 15, 19, coolDown: 1000),
                            new Shoot(12, 12, 30, 20, coolDown: 1600, coolDownOffset: 500),
                            new Shoot(16, 2, 30, 21, coolDown: 2000, coolDownOffset: 1000),
                            new TimedTransition(6000, "Pillars")
                            ),
                        new State("Pillars",
                            new Shoot(16, 3, 25, 18, coolDown: 2000),
                            new Shoot(16, 3, 25, 0, coolDown: 2000, coolDownOffset: 600),
                            new Shoot(16, 6, 60, 22, coolDown: 6000, coolDownOffset: 200),
                            new TimedTransition(6000, "Spiral")
                            )
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("Corrupted Bramblethorn Thorn",
                new State(
                    new State("Rooted",
                        new Shoot(2, 8, 45, 0, fixedAngle: 0, coolDown: 400),
                        new Shoot(5, 5, 72, 1, fixedAngle: 36, coolDown: 2000, coolDownOffset: 1000),
                        new TimedTransition(8000, "Gone"),
                        new EntityNotExistsTransition("Corrupted Bramblethorn", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Corrupted Bramblethorn Bud",
                new State(
                    new State("Growing",
                        new Prioritize(new StayCloseToSpawn(0.3, 6, true), new Follow(0.3, 10, 1), new Wander(0.15)),
                        new Shoot(6, 8, 45, 0, coolDown: 1200),
                        new Shoot(6, 8, 45, 1, angleOffset: 22.5, coolDown: 1200, coolDownOffset: 600),
                        new Shoot(9, 1, projectileIndex: 2, coolDown: 2500, coolDownOffset: 300),
                        new EntityNotExistsTransition("Corrupted Bramblethorn", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            ;
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
