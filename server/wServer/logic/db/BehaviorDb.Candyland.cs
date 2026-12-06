﻿using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        static Threshold Candyloot =
            new Threshold(0.0001,
                    new TierLoot(6, ItemType.Weapon, 0.1),
                    new TierLoot(7, ItemType.Weapon, 0.05),
                    new TierLoot(3, ItemType.Ability, 0.1),
                    new TierLoot(4, ItemType.Ability, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.05),
                    new TierLoot(4, ItemType.Ring, 0.025),
                    new ItemLoot("Purple Gumball", 0.05),
                    new ItemLoot("Blue Gumball", 0.05),
                    new ItemLoot("Green Gumball", 0.05),
                    new ItemLoot("Yellow Gumball", 0.05),
                    new ItemLoot("Red Gumball", 0.05),
                    new ItemLoot("Rock Candy", 0.05),
                    new ItemLoot("Candy Ring", 0.01),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Bubblegum Bucket Blueprint", 0.005),
                    new ItemLoot("PaladinST3", 0.01),
                    new ItemLoot("Bubblegum Bucket", 0.01),
                    new ItemLoot("Candy-Coated Armor", 0.01)
                );

        private _ Candyland = () => Behav()
            .Init("Gigacorn",
                CandyBoss(
                    new Prioritize(
                        new Charge(1.61, 10, coolDown: 5000),
                        new Follow(0.373, 15, 3),
                        new Wander(0.373)
                        ),
                    new State("horns",
                        new CandyWobble(0, 14, 52, 200),
                        new CandyRun(1200, 4400, "bricks")
                        ),
                    new State("bricks",
                        new Shoot(6.5, 3, 10, projectileIndex: 1, coolDown: 400),
                        new CandyRun(400, 1200, "horns")
                        )
                    ),
                Candyloot,
                  new Threshold(0.0001,
                    new ItemLoot("Potion of Attack", 0.5),
                    new ItemLoot("Potion of Wisdom", 0.5),
                    new ItemLoot("PaladinST0", 0.01),
                    new ItemLoot("Peppermint Snail Pet Stone", 0.002)
                    )
            )
        .Init("Spoiled Creampuff",
                CandyBoss(
                    new Prioritize(
                        new Charge(1.67, 9, coolDown: 4000),
                        new Follow(0.434, 15, 3),
                        new Wander(0.434)
                        ),
                    new CandyWobble(0, 16, 59, 1410),
                    new Shoot(6, 5, 12, projectileIndex: 1, coolDown: new Cooldown(2000, 400)),
                    new CandyKeepOne("Big Creampuff", 4800, 6000)
                    ),
                Candyloot,
                new Threshold(0.0001,
                    new ItemLoot("Potion of Attack", 0.5),
                    new ItemLoot("Potion of Defense", 0.5),
                    new ItemLoot("PaladinST1", 0.01)
                    )
            )
        .Init("MegaRototo",
                CandyBoss(
                    new State("bursts",
                        new Shoot(10, 4, 90, projectileIndex: 0, fixedAngle: 0, coolDown: 1400),
                        new Shoot(10, 4, 90, projectileIndex: 1, fixedAngle: 45, coolDown: 1400),
                        new TimedTransition(4600, "breath"),
                        new HpLessTransition(0.667, "walk")
                        ),
                    new State("breath",
                        new Shoot(9.9, projectileIndex: 3, coolDown: 200),
                        new Shoot(9, 2, 16, projectileIndex: 2, coolDown: 400, coolDownOffset: 200),
                        new TimedTransition(6400, "bursts"),
                        new HpLessTransition(0.667, "walk")
                        ),
                    new State("walk",
                        new Prioritize(
                            new Follow(0.319, 15, 2),
                            new Wander(0.319)
                            ),
                        new TimedTransition(12000, "bursts again")
                        ),
                    new State("bursts again",
                        new Shoot(10, 4, 90, projectileIndex: 0, fixedAngle: 0, coolDown: 1400),
                        new Shoot(10, 4, 90, projectileIndex: 1, fixedAngle: 45, coolDown: 1400),
                        new TimedTransition(4600, "breath again")
                        ),
                    new State("breath again",
                        new Shoot(9.9, projectileIndex: 3, coolDown: 200),
                        new Shoot(9, 2, 16, projectileIndex: 2, coolDown: 400, coolDownOffset: 200),
                        new TimedTransition(6400, "bursts again")
                        )
                    ),
                Candyloot,
                new Threshold(0.0001,
                    new ItemLoot("PaladinST2", 0.01)
                    )
            )
        .Init("Rototo",
                new State(
                    new CandylandKill(),
                    new State("passive",
                        new StayBack(0.587, 4),
                        new HpLessTransition(0.667, "angry")
                        ),
                    new State("angry",
                        new Prioritize(
                            new Follow(0.587, 12, 1),
                            new Wander(0.3)
                            ),
                        new Shoot(8, 4, 90, projectileIndex: 0, fixedAngle: 0, coolDown: 1410),
                        new Shoot(8, 4, 90, projectileIndex: 0, fixedAngle: 45, coolDown: 1410)
                        )
                    )
            )
        .Init("Tiny Rototo",
                new State(
                    new Shoot(4, 4, 90, projectileIndex: 0, fixedAngle: 45, coolDown: 1410),
                    new Shoot(4, 4, 90, projectileIndex: 1, fixedAngle: 0, coolDown: 1410),
                    new Prioritize(
                        new Orbit(0.6, 2, 8, "Rototo", radiusVariance: 0.5),
                        new Charge(1.2, 6, coolDown: 3000),
                        new Wander(0.3)
                        )
                    )
            )
        .Init("Big Creampuff",
                new State(
                    new CandylandKill(),
                    new Shoot(12, projectileIndex: 0, coolDown: 1410),
                    new Shoot(6, 5, 12, projectileIndex: 1, coolDown: 810),
                    new Reproduce("Small Creampuff", 8, 3, coolDown: 7000, spawnRadius: 2),
                    new Prioritize(
                        new Charge(1.4, 10, coolDown: 3000),
                        new StayBack(0.5, 7)
                        )
                    )
            )
        .Init("Small Creampuff",
                new State(
                    new Shoot(4, 3, 12, projectileIndex: 1, coolDown: 1010),
                    new Prioritize(
                        new Charge(1.2, 7, coolDown: 3000),
                        new Wander(0.3)
                        )
                    )
            )
        .Init("Desire Troll",
                CandyBoss(
                    new Prioritize(
                        new Follow(0.227, 15, 2),
                        new Wander(0.227)
                        ),
                    new Shoot(11.2, 3, 15, projectileIndex: 0, coolDown: 1410),
                    new Shoot(16, projectileIndex: 1, coolDown: new Cooldown(1600, 400)),
                    new Shoot(7, 5, 10, projectileIndex: 2, coolDown: 2000),
                    new CandyBomb(5, 200, 3000, 0, 7.5, 1600, 0xff0000),
                    new CandyBomb(3, 160, 3000, 3200, 7.5, 1600, 0xff0000)
                    ),
                Candyloot,
                new Threshold(0.0001,
                    new ItemLoot("Potion of Attack", 0.5),
                    new ItemLoot("Potion of Wisdom", 0.5),
                    new ItemLoot("PaladinST1", 0.01),
                    new ItemLoot("Mini Desire Troll Pet Stone", 0.002)
                    )
            )
        .Init("Swoll Fairy",
                CandyBoss(
                    new Prioritize(
                        new Follow(0.184, 15, 2),
                        new Wander(0.184)
                        ),
                    new Spawn("Fairy", maxChildren: 3, initialSpawn: 0, coolDown: 8000),
                    new State("ready",
                        new RandomTransition(5800, "rings", "pairs")
                        ),
                    new State("rings",
                        new Shoot(15.4, 8, 45, projectileIndex: 1, fixedAngle: 67.5, coolDown: 1000),
                        new TimedTransition(4000, "rest")
                        ),
                    new State("rest",
                        new TimedTransition(2000, "rings 2")
                        ),
                    new State("rings 2",
                        new Shoot(15.4, 8, 45, projectileIndex: 1, fixedAngle: 67.5, coolDown: 1000),
                        new TimedTransition(4000, "rest 2")
                        ),
                    new State("rest 2",
                        new TimedTransition(2000, "pairs")
                        ),
                    new State("pairs",
                        new Shoot(15.3, 2, 30, projectileIndex: 0, coolDown: 600),
                        new CandyRun(2400, 3600, "rest 3")
                        ),
                    new State("rest 3",
                        new TimedTransition(2400, "rings")
                        )
                    ),
                Candyloot,
                new Threshold(0.0001,
                    new ItemLoot("Potion of Defense", 0.5),
                    new ItemLoot("Potion of Wisdom", 0.5),
                    new ItemLoot("PaladinST2", 0.01)
                    )
            )
        .Init("Fairy",
                new State(
                    new Prioritize(
                        new Orbit(0.8, 4, 12),
                        new Wander(0.4)
                        ),
                    new State("one",
                        new Shoot(6, coolDown: 1000),
                        new CandyRun(1000, 3000, "two")
                        ),
                    new State("two",
                        new Shoot(6, 2, 30, coolDown: 1000),
                        new CandyRun(1000, 3000, "one")
                        )
                    )
            )
        .Init("Cupcake",
                new State(
                    new CandylandKill(),
                    new State("still",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(10850, "waking")
                        ),
                    new State("waking",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Prioritize(
                            new Follow(0.373, 20, 1),
                            new Wander(0.373)
                            ),
                        new TimedTransition(5000, "fight")
                        ),
                    new State("fight",
                        new Prioritize(
                            new Charge(1.36, 9, coolDown: 4000),
                            new Follow(0.373, 20, 1),
                            new Wander(0.373)
                            ),
                        new CandyArms(1, 0, 3, 3, 25, 25, 1810, 1200)
                        )
                    ),
                new Threshold(0.0001,
                    new ItemLoot("Purple Gumball", 0.1),
                    new ItemLoot("Blue Gumball", 0.1),
                    new ItemLoot("Green Gumball", 0.1),
                    new ItemLoot("Yellow Gumball", 0.1),
                    new ItemLoot("Red Gumball", 0.1),
                    new ItemLoot("Rock Candy", 0.1),
                    new ItemLoot("Candy Ring", 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new OneOfLoot(1, "Potion of Life", "Potion of Mana", "Potion of Attack", "Potion of Defense", "Potion of Speed",
                        "Potion of Dexterity", "Potion of Vitality", "Potion of Wisdom"),
                    new ItemLoot("Bubblegum Bucket Blueprint", 0.01),
                    new ItemLoot("PaladinST0", 0.02),
                    new ItemLoot("PaladinST1", 0.02),
                    new ItemLoot("PaladinST2", 0.02),
                    new ItemLoot("PaladinST3", 0.02),
                    new ItemLoot("Bubblegum Bucket", 0.02),
                    new ItemLoot("Candy-Coated Armor", 0.02)
                    )
            )
        .Init("Gumball Machine",
                new State(),
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.15),
                new Threshold(0.0001,
                    new ItemLoot("Purple Gumball", 0.05),
                    new ItemLoot("Blue Gumball", 0.05),
                    new ItemLoot("Green Gumball", 0.05),
                    new ItemLoot("Yellow Gumball", 0.05),
                    new ItemLoot("Red Gumball", 0.05),
                    new ItemLoot("Rock Candy", 0.05),
                    new ItemLoot("Candy Ring", 0.01)
                    )
            )
        .Init("Unicorn",
                new State(
                    new CandylandKill(),
                    new State("wander",
                        new Wander(0.373),
                        new CandyWobble(0, 14, 52, 200),
                        new TimedTransition(3000, "charge")
                        ),
                    new State("charge",
                        new Charge(1.53, 12, coolDown: 2000),
                        new Shoot(6.5, 3, 10, projectileIndex: 1, coolDown: 400),
                        new TimedTransition(1200, "wander")
                        )
                    )
            )
        .Init("Wishing Troll",
                new State(
                    new CandylandKill(),
                    new Prioritize(
                        new Follow(0.5, 12, 2),
                        new Wander(0.3)
                        ),
                    new Shoot(6, 3, 15, projectileIndex: 0, coolDown: 1410),
                    new DeadwaterBlast(4, 150, 3000, range: 7.5, flightMs: 1600, color: 0xff0000)
                    )
            )
        .Init("Beefy Fairy",
                new State(
                    new CandylandKill(),
                    new Wander(0.178),
                    new Spawn("Fairy", maxChildren: 3, initialSpawn: 1, coolDown: 6000),
                    new State("rest",
                        new TimedTransition(3000, "beam")
                        ),
                    new State("beam",
                        new CandyWobble(0, 7.7, 52, 200, 2, 30),
                        new TimedTransition(2000, "rest")
                        )
                    )
            )
        .Init("Hard Candy",
                new State(
                    new Prioritize(
                        new StayBack(0.5, 6),
                        new Wander(0.3)
                        ),
                    new State("one",
                        new Shoot(12, projectileIndex: 0, coolDown: 1600),
                        new CandyRun(1600, 6400, "three")
                        ),
                    new State("three",
                        new Shoot(12, 3, 6, projectileIndex: 0, coolDown: 1600),
                        new TimedTransition(1600, "one")
                        )
                    )
            )
        .Init("Spilled Icecream",
                new State(
                    new Prioritize(
                        new StayBack(0.5, 4),
                        new Wander(0.3)
                        ),
                    new Shoot(7, 3, 6, projectileIndex: 0, coolDown: 1410)
                    )
            )
        .Init("Butterfly",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new Wander(0.117)
                    )
            );

        private static State CandyBoss(params IStateChildren[] fight)
        {
            return new State(
                new CandylandKill(),
                new State("arrive",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new CandyArrival("fight")
                    ),
                new State("fight", fight)
                );
        }
     }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
