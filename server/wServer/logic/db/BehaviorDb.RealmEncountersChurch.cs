using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static IStateChildren[] ChurchJoin(params object[] parts)
        {
            var o = new List<IStateChildren>();
            foreach (var p in parts)
            {
                if (p is IStateChildren) o.Add((IStateChildren) p);
                else o.AddRange((IEnumerable<IStateChildren>) p);
            }
            return o.ToArray();
        }

        private static IEnumerable<IStateChildren> ChurchRing(string child, double radius, int count, double startDeg)
        {
            for (int i = 0; i < count; i++)
            {
                double a = (startDeg + 360.0 * i / count) * Math.PI / 180;
                yield return new SpawnAt(child, radius * Math.Cos(a), radius * Math.Sin(a));
            }
        }

        private static IStateChildren[] ChurchArms(int projectile, int arms, int perArm, double gap, double firstDeg, double turn,
            int coolDown, int coolDownOffset = 0, double radius = 15)
        {
            double spacing = 360.0 / arms;
            double centre = firstDeg + spacing * (arms - 1) / 2;
            var o = new IStateChildren[perArm];
            for (int j = 0; j < perArm; j++)
                o[j] = new ShootTurning(radius, arms, spacing, projectile, centre + (j - (perArm - 1) / 2.0) * gap, turn,
                    coolDownOffset: coolDownOffset, coolDown: coolDown);
            return o;
        }

        private static int ChurchSlopId(int goo, bool energy)
        {
            return !energy ? goo : goo < 8 ? goo + 11 : goo + 10;
        }

        private static State ChurchSlopForm(string name, string style, bool energy, string next)
        {
            Func<int, int> id = g => ChurchSlopId(g, energy);
            var parts = new List<IStateChildren>
            {
                new SetStyle(style),
                new TossObject("Slop Emitter", 10, coolDown: 4000, coolDownOffset: 2000)
            };
            if (energy) parts.Add(new Order(30, "Slop Emitter", "Energy"));
            if (next != null) parts.Add(new HpLessTransition(0.5, next));
            parts.Add(new State(name + " spew",
                new Shoot(14, 3, 15, id(3), coolDown: 1000),
                new Shoot(14, 5, 12, id(4), coolDown: 1600, coolDownOffset: 400),
                new Shoot(16, 2, 8, id(9), coolDown: 1600, coolDownOffset: 1200),
                new ShootTurning(20, 10, 36, id(0), turn: 18, coolDown: 2400),
                new TimedTransition(6000, name + " churn")
                ));
            parts.Add(new State(name + " churn",
                new ShootTurning(16, 8, 45, id(5), turn: 22.5, coolDown: 2000),
                new ShootTurning(11, 12, 30, id(6), startAngle: 15, coolDown: 3000, coolDownOffset: 1000),
                new ShootTurning(10, 8, 45, id(10), turn: 15, coolDown: 1800, coolDownOffset: 900),
                new Shoot(20, 1, projectileIndex: id(7), coolDown: 3000, coolDownOffset: 500),
                new Shoot(18, 3, 20, id(1), coolDown: 1500),
                new Shoot(18, 1, projectileIndex: id(2), coolDown: 1500, coolDownOffset: 750),
                new TimedTransition(6000, name + " spew")
                ));
            return new State(name, parts.ToArray());
        }

        private _ RealmEncountersChurch = () => Behav()
            .Init("The Lich King",
                new State(
                    new State("Asleep",
                        new SpawnAt("The Lich King Anchor", 0, 0),
                        new PlayerWithinTransition(12, "Bones"),
                        new DamageTakenTransition(0.00001, "Bones")
                        ),
                    new State("Alive",
                        OneHp(80000),
                        new State("One",
                            new HpLessTransition(0.8, "Whispers"),
                            new State("Bones",
                                new Prioritize(new StayCloseToSpawn(0.4, 12, true), new Follow(0.4, 13, 3), new Wander(0.2)),
                                new Shoot(13, 2, 10, 3, coolDown: 800),
                                new Shoot(13, 6, 12, 3, coolDown: 3200, coolDownOffset: 1600),
                                new TimedTransition(6000, "Purple")
                                ),
                            new State("Purple", ChurchJoin(
                                new Wander(0.15),
                                ChurchArms(4, 4, 3, 12, 0, 45, 1000, radius: 13),
                                new TimedTransition(6000, "Bones")
                                ))
                            ),
                        new State("Whispers",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Taunt("My sweet whispers bring back the dead from the afterlife."),
                            new Spawn("Resurrected Corpse", 4, 1, coolDown: 999999),
                            new TimedTransition(1500, "Chase")
                            ),
                        new State("Two",
                            new Reproduce("Resurrected Corpse", 20, 8, coolDown: 2500, spawnRadius: 8),
                            new HpLessTransition(0.4, "Doomed"),
                            new State("Chase",
                                new Prioritize(new StayCloseToSpawn(0.4, 12, true), new Follow(0.4, 13, 3), new Wander(0.2)),
                                new TossObject("Bone Tower 1", 6, coolDown: 2000),
                                new TossObject("Bone Tower 1", 3, coolDown: 2000, coolDownOffset: 1000, randomToss: true),
                                new ShootVolleys(15, new[] { new ShootVolleys.Volley(0, 5, 10, 90), new ShootVolleys.Volley(0, 5, 10, -90) }, 1600),
                                new TimedTransition(7000, "Indicators")
                                ),
                            new State("Indicators", ChurchJoin(
                                new ReturnToSpawn(speed: 0.8),
                                ChurchArms(2, 2, 1, 0, 90, 0, 500, radius: 14),
                                ChurchArms(2, 4, 1, 0, 45, 0, 1000, 250, 14),
                                new ShootTurning(14, 7, 10, 1, turn: 137, coolDown: 1500),
                                new Shoot(5, 7, 10, 1, coolDown: 1000, coolDownOffset: 500),
                                new TossObject("Bone Tower 2", 5, coolDown: 1200, randomToss: true),
                                new TossObject("Bone Tower 2", 9, coolDown: 1200, coolDownOffset: 400, randomToss: true),
                                new TossObject("Bone Tower 2", 13, coolDown: 1200, coolDownOffset: 800, randomToss: true),
                                new TimedTransition(8000, "Chase")
                                ))
                            ),
                        new State("Doomed",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Taunt("The doomed are calling for you to join them."),
                            new Spawn("Resurrected Corpse", 4, 1, coolDown: 999999),
                            new Order(40, "The Lich King Anchor", "Towers"),
                            new TimedTransition(1500, "Spreads")
                            ),
                        new State("Three",
                            new Reproduce("Resurrected Corpse", 20, 12, coolDown: 2000, spawnRadius: 8),
                            new Wander(0.15),
                            new State("Spreads", ChurchJoin(
                                ChurchArms(0, 4, 5, 8, 0, 30, 1000, radius: 13),
                                new TimedTransition(3000, "Crescents")
                                )),
                            new State("Crescents",
                                new ShootTurning(14, 16, 22.5, 2, turn: 11.25, coolDown: 700),
                                new TimedTransition(3000, "Spreads")
                                )
                            )
                        ),
                    new State("Dying",
                        new Taunt("You will never be rid of me, where life exists death will always follow."),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xffffffff, 0.2, 15),
                        new Prioritize(new Follow(0.8, 20, 0), new Wander(0.3)),
                        new State("Sitting",
                            new Shoot(20, 20, 18, 0, fixedAngle: 0, coolDown: 999999, coolDownOffset: 3000),
                            new TimedTransition(3200, "Dead")
                            ),
                        new State("Dead", new Suicide())
                        )
                    )
            )
            .Init("Bone Tower 1",
                new State(
                    new State("Here",
                        new EntityNotExistsTransition("The Lich King", 40, "Gone"),
                        new Shoot(20, 1, projectileIndex: 0, fixedAngle: 0, coolDown: 2400),
                        new State("Placed", new TimedTransition(6000, "Gone")),
                        new State("Circling",
                            new State("Choosing",
                                new EntityExistsTransition("The Lich King Anchor", 7, "Inner"),
                                new TimedTransition(0, "Outer")
                                ),
                            new State("Inner", new Orbit(0.3, 4, 15, "The Lich King Anchor", 0, 0)),
                            new State("Outer", new Orbit(0.4, 10, 15, "The Lich King Anchor", 0, 0, true))
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Bone Tower 2",
                new State(
                    new State("Marking", new TimedTransition(800, "Rising")),
                    new State("Rising", new SpawnAt("Bone Tower 3", 0, 0), new Suicide())
                    )
            )
            .Init("Bone Tower 3",
                new State(
                    new State("Rising",
                        new SelfBlast(2.5, 150, 999999, 600, ConditionEffectIndex.Exposed, 1500, color: 0xFFFFFF, armorPierce: true),
                        new TimedTransition(1200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Resurrected Corpse",
                new State(
                    new State("Shamble",
                        new Prioritize(new StayCloseToSpawn(0.55, 15, true), new Follow(0.55, 15, 0.5), new Wander(0.3)),
                        new Shoot(2.5, 1, projectileIndex: 0, coolDown: 500),
                        new EntityNotExistsTransition("The Lich King", 40, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("The Lich King Anchor",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new State("Here",
                        new EntityNotExistsTransition("The Lich King", 40, "Cleared"),
                        new State("Marking"),
                        new State("Towers", ChurchJoin(
                            ChurchRing("Bone Tower 1", 4, 4, 0),
                            ChurchRing("Bone Tower 1", 10, 6, 30),
                            new Order(11, "Bone Tower 1", "Circling")
                            ))
                        ),
                    new State("Cleared", new Suicide())
                    )
            )

            .Init("Artificial Slop",
                new State(
                    new SpawnOnDeath("High Tech Terror Portal", 1),
                    new State("Asleep",
                        new PlayerWithinTransition(12, "Goo spew"),
                        new DamageTakenTransition(0.00001, "Goo spew")
                        ),
                    ChurchSlopForm("Goo", "Normal", false, "Mutant"),
                    ChurchSlopForm("Mutant", "Mutant", true, null)
                    )
            )
            .Init("Slop Emitter",
                new State(
                    new State("Here",
                        new EntityNotExistsTransition("Artificial Slop", 30, "Gone"),
                        new TimedTransition(8000, "Gone"),
                        new State("Goo",
                            new Shoot(5, 1, projectileIndex: 0, fixedAngle: 0, coolDown: 500),
                            new ShootTurning(12, 6, 60, 1, turn: 30, coolDown: 1200, coolDownOffset: 600)
                            ),
                        new State("Energy",
                            new Shoot(5, 1, projectileIndex: 2, fixedAngle: 0, coolDown: 500),
                            new ShootTurning(12, 6, 60, 3, turn: 30, coolDown: 1200, coolDownOffset: 600)
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            ;
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
