using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ Ocean = () => Behav()
            .Init("Thessal the Mermaid Goddess",
                new State(
                    new SpawnOnDeath("Glowing Realm Portal", 1),
                    new SpawnOnDeath("Thessal the Mermaid Goddess Wounded", 0.1),
                    new State("default",
                        new PlayerWithinTransition(8, "fight")
                        ),
                    new State("fight",
                        new KeepOnVents("Deep Sea Beast", "Ocean Vent", 16, 5000),
                        new State("phase1", Concat(CoralBombs(2500, 3000, 1),
                            new HpLessTransition(0.5, "phase2"),
                            new Prioritize(
                                new StayCloseToSpawn(0.4, 3),
                                new Wander(0.3)
                                ),
                            new State("p1 still",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(1600, "p1 tridents")
                                ),
                            new State("p1 tridents",
                                Tridents(9, 400, 400),
                                new TimedTransition(9*400, "p1 swirl")
                                ),
                            new State("p1 swirl", Concat(Swirls(4, 8, 500),
                                new TimedTransition(4*500, "p1 still")
                                ))
                            )),
                        new State("phase2", Concat(CoralBombs(2000, 2500, 2),
                            new HpLessTransition(0.2, "phase3"),
                            new State("p2 centre",
                                new Flash(0xffffff00, 0.3, 3),
                                new ConditionalEffect(ConditionEffectIndex.StunImmune),
                                new ReturnToSpawn(speed: 1),
                                new TimedTransition(1500, "p2 walls")
                                ),
                            new State("p2 walls", Concat(Walls(),
                                new TimedTransition(3*600, "p2 still")
                                )),
                            new State("p2 cycle",
                                new Prioritize(
                                    new StayCloseToSpawn(0.4, 3),
                                    new Wander(0.3)
                                    ),
                                new State("p2 still",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new TimedTransition(1600, "p2 tridents")
                                    ),
                                new State("p2 tridents",
                                    Tridents(11, 300, 300),
                                    new TimedTransition(11*300, "p2 swirl")
                                    ),
                                new State("p2 swirl", Concat(Swirls(4, 16, 500),
                                    new TimedTransition(4*500, "p2 walls")
                                    ))
                                )
                            )),
                        new State("phase3", Concat(CoralBombs(1500, 2000, 3),
                            new State("p3 open", Concat(Walls(),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new Flash(0xffffff00, 0.3, 3),
                                new TimedTransition(8000, "p3 still")
                                )),
                            new State("p3 walls", Concat(Walls(),
                                new TimedTransition(3*600, "p3 still")
                                )),
                            new State("p3 cycle",
                                new Prioritize(
                                    new StayCloseToSpawn(0.4, 3),
                                    new Wander(0.3)
                                    ),
                                new State("p3 still",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new TimedTransition(1600, "p3 tridents")
                                    ),
                                new State("p3 tridents",
                                    Tridents(13, 300, 120),
                                    new TimedTransition(300 + 12*120, "p3 swirl")
                                    ),
                                new State("p3 swirl", Concat(Swirls(5, 16, 400),
                                    new TimedTransition(5*400, "p3 walls")
                                    ))
                                )
                            ))
                        )
                    ),
                    new GuaranteedLoot(3, 0.0001, 0,
                        new ItemLoot("Potion of Mana", 1)
                    ),
                    new Threshold(0.0001,
                    new ItemLoot("Coral Juice", 0.33),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Sea Slurp Skin Unlocker", 0.005),
                    new ItemLoot("Sharktooth Blueprint", 0.005),
                    new ItemLoot("2WizardST0", 0.01),
                    new ItemLoot("2WizardST1", 0.01),
                    new ItemLoot("Coral Bow", 0.01),
                    new ItemLoot("Coral Venom Trap", 0.01),
                    new ItemLoot("Coral Silk Armor", 0.01),
                    new ItemLoot("Coral Ring", 0.01),
                    new ItemLoot("Sharktooth Sigil", 0.01)
                    )
        	     )
        .Init("Thessal the Mermaid Goddess Wounded",
                new State(
                    new State("ask",
                        new Taunt("Is King Alexander alive?"),
                        new ChatTransition(20, "thanks", "He lives and reigns and conquers the world"),
                        new TimedTransition(8000, "lies")
                        ),
                    new State("thanks",
                        new Taunt("Thank you, kind sailor."),
                        new TossObject("Coral Gift", 3, 90, coolDown: 999999),
                        new TossObject("Coral Gift", 3, 210, coolDown: 999999),
                        new TossObject("Coral Gift", 3, 330, coolDown: 999999),
                        new TimedTransition(1500, "gone")
                        ),
                    new State("lies",
                        new Taunt("You speak LIES!"),
                        new Flash(0xffff0000, 0.5, 20),
                        new Shoot(20, 8, 45, projectileIndex: 0, fixedAngle: 0, coolDown: 800),
                        new Shoot(25, 4, 90, projectileIndex: 2, fixedAngle: 0, coolDown: 600),
                        new Shoot(25, 4, 90, projectileIndex: 2, fixedAngle: 45, coolDown: 600, coolDownOffset: 300),
                        new Shoot(25, 2, 10, projectileIndex: 1, coolDown: 400),
                        new Shoot(20, 16, 22.5, projectileIndex: 3, fixedAngle: 0, coolDown: 1600, coolDownOffset: 800),
                        new TimedTransition(10000, "gone")
                        ),
                    new State("gone",
                        new Decay(0)
                        )
                    )
            )
        .Init("Coral Gift",
                new State(),
                new Threshold(0.0001,
                    new ItemLoot("Coral Juice", 0.33),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Potion of Mana", 0.33),
                    new ItemLoot("Sea Slurp Skin Unlocker", 0.005),
                    new ItemLoot("Sharktooth Blueprint", 0.005),
                    new ItemLoot("2WizardST0", 0.01),
                    new ItemLoot("2WizardST1", 0.01),
                    new ItemLoot("Coral Bow", 0.01),
                    new ItemLoot("Coral Venom Trap", 0.01),
                    new ItemLoot("Coral Silk Armor", 0.01),
                    new ItemLoot("Coral Ring", 0.01),
                    new ItemLoot("Sharktooth Sigil", 0.01)
                    )
            )
        .Init("Fishman Warrior",
                new State(
                    new Prioritize(
                        new Follow(0.5, 12, 2),
                        new Wander(0.3)
                        ),
                    new Shoot(8, 3, 10, projectileIndex: 0, coolDown: 1000),
                    new Shoot(11, projectileIndex: 1, coolDown: 1600, coolDownOffset: 500),
                    new Shoot(9, 12, 30, projectileIndex: 2, coolDown: 4000, coolDownOffset: 2000)
                    ),
                OceanMinionLoot(false)
            )
        .Init("Deep Sea Beast",
                new State(
                    new Prioritize(
                        new StayCloseToSpawn(0.6, 4),
                        new Follow(0.6, 8, 1)
                        ),
                    new Shoot(5, projectileIndex: 3, predictive: 1, coolDown: 2400),
                    new Shoot(5, projectileIndex: 2, predictive: 1, coolDown: 2400, coolDownOffset: 200),
                    new Shoot(5, projectileIndex: 1, predictive: 1, coolDown: 2400, coolDownOffset: 400),
                    new Shoot(5, projectileIndex: 0, predictive: 1, coolDown: 2400, coolDownOffset: 600)
                    )
            )
        .Init("Coral Bomb Big",
                new State(
                    new State("fuse",
                        new TimedTransition(400, "big burst")
                        ),
                    new State("big burst",
                        new Shoot(10, 10, 36, projectileIndex: 0, fixedAngle: 0, coolDown: 999999),
                        new TossObject("Coral Bomb Small", 2.5, 0, coolDown: 999999),
                        new TossObject("Coral Bomb Small", 2.5, 60, coolDown: 999999),
                        new TossObject("Coral Bomb Small", 2.5, 120, coolDown: 999999),
                        new TossObject("Coral Bomb Small", 2.5, 180, coolDown: 999999),
                        new TossObject("Coral Bomb Small", 2.5, 240, coolDown: 999999),
                        new TossObject("Coral Bomb Small", 2.5, 300, coolDown: 999999),
                        new TimedTransition(200, "big gone")
                        ),
                    new State("big gone",
                        new Decay(0)
                        )
                    )
            )
        .Init("Coral Bomb Small",
                new State(
                    new State("fuse",
                        new TimedTransition(400, "small burst")
                        ),
                    new State("small burst",
                        new Shoot(10, 6, 60, projectileIndex: 0, fixedAngle: 30, coolDown: 999999),
                        new TimedTransition(200, "small gone")
                        ),
                    new State("small gone",
                        new Decay(0)
                        )
                    )
            )
            .Init("Fishman",
                new State(
                    new Prioritize(
                        new Follow(1, 8, 5),
                        new Wander(0.25)
                        ),
                    new Shoot(8, 3, shootAngle: 10, projectileIndex: 0, coolDown: 1000),
                    new State("far",
                        new Shoot(12, projectileIndex: 1, coolDown: 1600),
                        new PlayerWithinTransition(3, "near")
                        ),
                    new State("near",
                        new NoPlayerWithinTransition(3, "far")
                        )
                    ),
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.1),
                new ItemLoot("Coral Juice", 0.15)
            )
            .Init("Sea Horse",
                new State(
                    new Prioritize(
                        new Follow(1, 8, 5),
                        new Wander(0.25)
                        ),
                    new Shoot(8, 1, shootAngle: 10, coolDown: 1000)
                    )
            )
            .Init("Grey Sea Slurp",
                new State(
                    new Prioritize(
                        new Follow(1, 8, 5),
                        new Wander(0.25)
                        ),
                    new Shoot(8, 3, shootAngle: 10, coolDown: 1000)
                    ),
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.1)
            )
        .Init("Sea Slurp Home",
                  new State(
                    new State("default",
                        new PlayerWithinTransition(4, "basic")
                        ),
                    new State("basic",
                new Reproduce("Grey Sea Slurp", densityMax: 1, spawnRadius: 1, coolDown: 1000)
                        )
                    ),
                OceanMinionLoot(true)
            )
        .Init("Sea Mare",
                new State(
                    new Prioritize(
                        new Follow(1, 8, 5),
                        new Wander(0.25)
                        ),
                    new Shoot(8, 3, shootAngle: 10, coolDown: 1000),

                    new Shoot(8, 2, shootAngle: 10, projectileIndex: 1, coolDown: 1000)

                    ),
                OceanMinionLoot(true)
            )
            .Init("Ink Bubble",
                new State(
                    new Prioritize(
                        new Follow(1.5, 8, 1),
                        new Wander(0.25)
                        ),
                    new Shoot(8, 3, shootAngle: 10, coolDown: 500)
                    )
            )
            .Init("Giant Squid",
                new State(
                    new Prioritize(

                        new Follow(1.5, 8, 1),
                        new Wander(0.25)
                        ),
                    new Shoot(8, 3, coolDown: 500)
                    ),
                OceanMinionLoot(true)
            );

        private static FixedBursts Tridents(int bursts, int firstGapMs, int gapMs)
        {
            return new FixedBursts(2, bursts, gapMs, new double[] { 0, 90, 180, 270 }, 2, 8, 45, firstGapMs);
        }

        private static IStateChildren[] Swirls(int rings, int perRing, int gapMs)
        {
            return new IStateChildren[]
            {
                new Flash(0xffff66cc, 0.25, rings),
                new ConditionalEffect(ConditionEffectIndex.StunImmune),
                new FixedBursts(0, rings, gapMs, new double[] { 0 }, perRing, 360.0/perRing)
            };
        }

        private static IStateChildren[] Walls()
        {
            return new IStateChildren[]
            {
                new ConditionalEffect(ConditionEffectIndex.StunImmune),
                new FixedBursts(3, 3, 600, new double[] { 0 }, 24, 15)
            };
        }

        private static IStateChildren[] CoralBombs(int aimedMs, int randomMs, int randomCount)
        {
            var all = new List<IStateChildren> { new TossObject("Coral Bomb Big", 10, coolDown: aimedMs) };
            double[] reach = { 5, 8, 3 };
            for (int i = 0; i < randomCount; i++)
                all.Add(new TossObject("Coral Bomb Big", reach[i], coolDown: randomMs, coolDownOffset: i*300, randomToss: true));
            return all.ToArray();
        }

        private static ILootDef[] OceanMinionLoot(bool coralJuice)
        {
            var loot = new List<ILootDef>
            {
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.15),
                new Threshold(0.1,
                    new TierLoot(9, ItemType.Weapon, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.05),
                    new TierLoot(4, ItemType.Ability, 0.03),
                    new TierLoot(4, ItemType.Ring, 0.03),
                    new ItemLoot("2WizardST2", 0.005),
                    new ItemLoot("2WizardST3", 0.005)
                    )
            };
            if (coralJuice)
                loot.Add(new ItemLoot("Coral Juice", 0.2));
            return loot.ToArray();
        }
        }
}
        	      	          
// Last modified by raymond at 1:10 AM EST December 14th, 2026
