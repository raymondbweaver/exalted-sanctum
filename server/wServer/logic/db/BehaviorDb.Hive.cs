using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int QueenStinger = 0, QueenHoney = 1;

        private static ILootDef[] HiveMinionLoot(ItemType kind)
        {
            return new ILootDef[]
            {
                new TierLoot(3, kind, 0.02),
                new TierLoot(4, kind, 0.01)
            };
        }

        private _ Hive = () => Behav()
            .Init("TH Queen Bee",
                new State(
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("idle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(7, "first rings")
                        ),
                    new State("fight",
                        new Prioritize(
                            new StayCloseToSpawn(0.76, 6),
                            new Wander(0.76)
                            ),
                        new HiveThrow(3, 100, ConditionEffectIndex.Slowed, 2000, 1600, 15, 5030, 400),
                        new HiveThrow("TH Maggot Egg1", 1600, 15, 10050, 3500),
                        new State("first rings",
                            new Shoot(15, count: 8, shootAngle: 45, projectileIndex: QueenStinger, coolDownOffset: 1400, coolDown: 1400),
                            new TimedTransition(3000, "armored 1")
                            ),
                        new State("rings",
                            new Shoot(15, count: 8, shootAngle: 45, projectileIndex: QueenStinger, coolDown: 1400),
                            new TimedTransition(3000, "armored 1")
                            ),
                        new State("armored 1",
                            new Flash(0x00ff00, 0.2, 10),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TimedTransition(2000, "honey")
                            ),
                        new State("honey",
                            new Shoot(15, count: 3, shootAngle: 35, projectileIndex: QueenHoney, coolDown: 600),
                            new TimedTransition(3600, "armored 2")
                            ),
                        new State("armored 2",
                            new Flash(0x00ff00, 0.2, 10),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TimedTransition(2000, "rings")
                            )
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("TH Honey bottle", 1),
                    new ItemLoot("Potion of Dexterity", 0.1),
                    new ItemLoot("Wine Cellar Incantation", 0.005),
                    new ItemLoot("HoneyScepter", 0.01),
                    new ItemLoot("Orb of Sweet Demise", 0.01),
                    new TierLoot(5, ItemType.Weapon, 0.1),
                    new TierLoot(6, ItemType.Weapon, 0.05),
                    new TierLoot(4, ItemType.Armor, 0.2),
                    new TierLoot(5, ItemType.Armor, 0.1),
                    new TierLoot(2, ItemType.Ability, 0.1),
                    new TierLoot(2, ItemType.Ring, 0.1)
                    )
            )
            .Init("TH Fat Bees",
                new State(
                    new Wander(0.68),
                    new Shoot(7, projectileIndex: 0, coolDown: 1000),
                    new TransformOnDeath("TH Red Fat Bees", probability: 0.054)
                    ),
                HiveMinionLoot(ItemType.Armor)
            )
            .Init("TH Fat Bees 2",
                new State(
                    new Wander(0.68),
                    new Shoot(7, projectileIndex: 0, coolDown: 1000),
                    new TransformOnDeath("TH Red Fat Bees 2", probability: 0.094)
                    ),
                HiveMinionLoot(ItemType.Armor)
            )
            .Init("TH Red Fat Bees",
                new State(
                    new Prioritize(
                        new Follow(0.82, acquireRange: 12, range: 1),
                        new Wander(0.68)
                        ),
                    new Shoot(7, projectileIndex: 0, coolDown: 1000)
                    ),
                HiveMinionLoot(ItemType.Weapon)
            )
            .Init("TH Red Fat Bees 2",
                new State(
                    new Prioritize(
                        new Follow(0.87, acquireRange: 12, range: 1),
                        new Wander(0.68)
                        ),
                    new Shoot(7, projectileIndex: 0, coolDown: 1000)
                    ),
                HiveMinionLoot(ItemType.Weapon)
            )
            .Init("TH Small Bees",
                new State(
                    new Prioritize(
                        new Follow(1.09, acquireRange: 10, range: 0),
                        new Wander(0.68)
                        ),
                    new Shoot(100, projectileIndex: 0, fixedAngle: 0, coolDown: 1000)
                    )
            )
            .Init("TH Maggots",
                new State(
                    new Wander(0.68),
                    new Shoot(7, projectileIndex: 0, coolDown: 1000),
                    new State("larva",
                        new TimedTransition(10000, "grown")
                        ),
                    new State("grown",
                        new Transform("TH Fat Bees 2")
                        )
                    )
            )
            .Init("TH Maggot Egg1", new State(new TransformOnDeath("TH Maggots", 2, 6)))
            .Init("TH Maggot Egg2", new State(new TransformOnDeath("TH Maggots", 2, 6)))
            .Init("TH Maggot Egg3", new State(new TransformOnDeath("TH Maggots", 2, 6)))
            .Init("TH Mini Hive",
                new State(
                    new TransformOnDeath("TH Small Bees", 1, 3, 0.33),
                    new State("waiting",
                        new PlayerWithinTransition(16.5, "breeding")
                        ),
                    new State("breeding",
                        new Reproduce("TH Small Bees", densityRadius: 6, densityMax: 8, coolDown: 1600, spawnRadius: 1),
                        new NoPlayerWithinTransition(16.5, "waiting")
                        )
                    ),
                new ItemLoot("TH Honey bottle", 0.93)
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
