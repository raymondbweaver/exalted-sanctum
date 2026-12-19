using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State[] GiantPartWaking()
        {
            return new[]
            {
                new State("Dormant",
                    new HpLessTransition(0.4, "Gather")
                    ),
                new State("Gather",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Orbit(0.23, 1, 12, "Assembled Giant Body", radiusVariance: 0.2)
                    ),
                new State("Reboot",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Orbit(0.23, 1, 12, "Assembled Giant Body", radiusVariance: 0.2),
                    new TimedTransition(2400, "Fight")
                    )
            };
        }

        private static State[] GiantPartDeath(int projectile)
        {
            return new[]
            {
                new State("Dying",
                    new Flash(0xFF0000, 2.0, 1),
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new TimedTransition(2000, "Burst")
                    ),
                new State("Burst",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new Shoot(15, 8, 45, projectile, fixedAngle: 157.5, coolDown: 10000),
                    new TimedTransition(200, "Gone")
                    ),
                new State("Gone", new Suicide())
            };
        }

        private static State GiantRoot(State[] first, State fight, State[] last)
        {
            var all = new System.Collections.Generic.List<IStateChildren>(first) { fight };
            all.AddRange(last);
            return new State(all.ToArray());
        }

        private _ AssembledGiant = () => Behav()
            .Init("Assembled Giant Body",
                new State(
                    new State("Dormant",
                        new GiantParts(),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new GiantGathered(2.5, "Rebooting")
                        ),
                    new State("Phase 1",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Prioritize(new StayCloseToSpawn(0.14, 4), new Wander(0.14)),
                        new GiantVolley(15, 0, 8, 45, null, 1000, 600),
                        new EntityNotExistsTransition("Assembled Giant Head", 12, "Phase 2", sameOne: true),
                        new State("Rebooting",
                            new Taunt("Bzzt... rebooting system."),
                            new Order(8, "Assembled Giant Arm", "Reboot"),
                            new Order(8, "Assembled Giant Head", "Reboot"),
                            new TimedTransition(200, "Assembled")
                            ),
                        new State("Assembled")
                        ),
                    new State("Phase 2",
                        new Taunt("A critical failure has occured, running diagnostics."),
                        new Flash(0xFF0000, 1.25, 1000000000),
                        new ConditionalEffect(ConditionEffectIndex.StasisImmune),
                        new ConditionalEffect(ConditionEffectIndex.StunImmune),
                        new HpLessTransition(0.0002, "Shutting down"),
                        new State("Chase",
                            new Follow(0.23, 15, 2),
                            new GiantVolley(15, 0, 8, 45, null, 800, 600),
                            new Shoot(15, 3, 25, 1, coolDown: 400),
                            new TimedTransition(8000, "Malfunction")
                            ),
                        new State("Malfunction",
                            new ConditionalEffect(ConditionEffectIndex.ArmorBroken),
                            new Prioritize(new StayCloseToSpawn(0.1, 6, true), new Wander(0.1)),
                            new GiantVolley(10, 2, 8, 45, null, 600),
                            new TimedTransition(3000, "Chase")
                            )
                        ),
                    new State("Shutting down",
                        new Taunt("Shutting down..."),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(2000, "Self-destruct")
                        ),
                    new State("Self-destruct",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Shoot(15, 8, 45, 2, fixedAngle: 157.5, coolDown: 10000),
                        new TimedTransition(200, "Dead")
                        ),
                    new State("Dead", new Suicide())
                    ),
                new Threshold(0.0001,
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new TierLoot(5, ItemType.Ring, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.002),
                    new ItemLoot("Potion of Mana", 0.1),
                    new ItemLoot("Potion of Defense", 0.05),
                    new ItemLoot("Potion of Wisdom", 0.05),
                    new ItemLoot("Runes of Knowledge", 0.0005)),
                new PortalDrop("The Third Dimension Portal", PortalHero)
            )
            .Init("Assembled Giant Head",
                GiantRoot(GiantPartWaking(),
                    new State("Fight",
                        new HealFull(),
                        new Orbit(0.23, 2, 12, "Assembled Giant Body", radiusVariance: 0.5),
                        new GiantCross(15),
                        new HpLessTransition(0.0002, "Dying")
                        ),
                    GiantPartDeath(0))
            )
            .Init("Assembled Giant Arm",
                GiantRoot(GiantPartWaking(),
                    new State("Fight",
                        new HealFull(),
                        new HpLessTransition(0.0002, "Dying"),
                        new State("Pick", new RandomTransition(200, "Throw", "Balls", "Rocks")),
                        new State("Throw",
                            new Orbit(0.23, 4, 12, "Assembled Giant Body", radiusVariance: 0.5),
                            new Grenade(2.5, 140, 12, coolDown: 1000, flightMs: 2000, effect: ConditionEffectIndex.Slowed, effectMs: 1000,
                                armorPiercing: false),
                            new RandomTransition(4000, "Balls", "Rocks")
                            ),
                        new State("Balls",
                            new Prioritize(new StayCloseToSpawn(0.37, 10), new Wander(0.37)),
                            new GiantVolley(10, 1, 6, 60, null, 600),
                            new RandomTransition(6000, "Throw", "Rocks")
                            ),
                        new State("Rocks",
                            new Shoot(10, 1, 0, 0, coolDown: 200),
                            new RandomTransition(3000, "Throw", "Balls")
                            )
                        ),
                    GiantPartDeath(0))
            );
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
