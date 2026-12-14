﻿using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static IStateChildren[] FireballRun(int n, int step, int period, int projectile)
        {
            return Enumerable.Range(0, n).Select(i => (IStateChildren) new Shoot(25, 1, 0, projectile, coolDownOffset: step * i + 1,
                coolDown: period, leadMs: LeadMs)).ToArray();
        }

        private const int LeadMs = 1100;

        private static IStateChildren[] MixcoatlSpiral()
        {
            return Enumerable.Range(0, 8).Select(i => (IStateChildren) new Shoot(25, 3, 11, 1, fixedAngle: i * 45, coolDownOffset: i * 200 + 1,
                coolDown: 100000)).ToArray();
        }

        private _ ForbiddenJungle = () => Behav()
            .Init("Great Coil Snake",
                new State(
                    new SpawnOnDeath("Forbidden Jungle Portal", 1.0),
                    new Prioritize(
                        new StayCloseToSpawn(0.8, 5),
                        new Wander(0.4)
                        ),
                    new State("Waiting",
                        new PlayerWithinTransition(15, "Attacking")
                        ),
                    new State("Attacking",
                        new Shoot(10, projectileIndex: 0, coolDown: 700, coolDownOffset: 600),
                        new Shoot(10, 10, 36, 1, coolDown: 2000),
                        new TossObject("Great Snake Egg", 4, 0, 5000, coolDownOffset: 0),
                        new TossObject("Great Snake Egg", 4, 90, 5000, 600),
                        new TossObject("Great Snake Egg", 4, 180, 5000, 1200),
                        new TossObject("Great Snake Egg", 4, 270, 5000, 1800),
                        new NoPlayerWithinTransition(30, "Waiting")
                        )
                    )
            )
            .Init("Great Snake Egg",
                new State(
                    new TransformOnDeath("Great Temple Snake", 1, 2),
                    new State("Wait",
                        new TimedTransition(2500, "Explode"),
                        new PlayerWithinTransition(2, "Explode")
                        ),
                    new State("Explode",
                        new Suicide()
                        )
                    )
            )
            .Init("Great Temple Snake",
                new State(
                    new Prioritize(
                        new Follow(0.6),
                        new Wander(0.4)
                        ),
                    new Shoot(10, 2, 7, 0, coolDown: 1000, coolDownOffset: 0),
                    new Shoot(10, 6, 60, 1, coolDown: 2000, coolDownOffset: 600)
                    )
            )

            .Init("Basilisk",
                new State(
                    new Prioritize(
                        new StayBack(0.18, 6),
                        new Follow(0.18, 10, 7)
                        ),
                    new State("acid",
                        new Shoot(10, coolDownOffset: 1, coolDown: 400),
                        new TimedTransition(1200, "beam")
                        ),
                    new State("beam",
                        new ShootVolleys(10, new[] { new ShootVolleys.Volley(1), new ShootVolleys.Volley(2), new ShootVolleys.Volley(3) }, 800),
                        new TimedTransition(2400, "acid")
                        )
                    )
            )
            .Init("Basilisk Baby",
                new State(
                    new Prioritize(
                        new Protect(0.95, "Basilisk", 12, 6, 3),
                        new Follow(0.95, 10, 3.5),
                        new Wander(0.31)
                        ),
                    new Shoot(8, coolDownOffset: 1, coolDown: 1200),
                    new Shoot(8, coolDownOffset: 401, coolDown: 1200)
                    )
            )
            .Init("Jungle Fire",
                new State(
                    new Shoot(15, fixedAngle: 0, coolDown: 5000),
                    new State("fire", FireballRun(6, 200, 1800, 1)),
                    new Heal(5, "Jungle Men", 3000, amount: 30)
                    )
            )
            .Init("Jungle Totem",
                new State(
                    new Shoot(10, 9, 20, coolDown: 1600),
                    new Reproduce("Totem Spirit", 8, 5, 3600, spawnRadius: 0)
                    )
            )
            .Init("Totem Spirit",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.18, 3), new Wander(0.18)),
                    new Shoot(8, coolDownOffset: 1, coolDown: 800),
                    new Shoot(8, coolDownOffset: 201, coolDown: 800)
                    )
            )
            .Init("Mask Hunter",
                new State(
                    new Prioritize(
                        new Orbit(0.31, 3, 10, "Jungle Fire"),
                        new Follow(0.31, 10, 3),
                        new Wander(0.3)
                        ),
                    new Shoot(10, coolDownOffset: 1, coolDown: 1000),
                    new Shoot(10, coolDownOffset: 201, coolDown: 1000)
                    )
            )
            .Init("Mask Shaman",
                new State(
                    new Prioritize(
                        new Orbit(0.19, 3, 10, "Jungle Fire"),
                        new Follow(0.19, 15, 6),
                        new Wander(0.19)
                        ),
                    new Shoot(10, 8, 45, fixedAngle: 180 + 157.5, coolDown: 600),
                    new Heal(5, "Jungle Men", 3000, amount: 30)
                    )
            )
            .Init("Mask Warrior",
                new State(
                    new Prioritize(
                        new Orbit(0.38, 3, 10, "Jungle Fire"),
                        new Orbit(0.38, 2.5, 10),
                        new Wander(0.24)
                        ),
                    new Shoot(5, 8, 45, coolDown: 600)
                    )
            )

            .Init("Mixcoatl the Masked God",
                new State(
                    new SpawnAtSpawnOnDeath("Realm Portal"),
                    new State("Totems",
                        new EntityExistsTransition("Boss Totem", 15, "Asleep"),
                        new TossObject("Boss Totem", 8.49, 45, coolDown: 100000, coolDownOffset: 200),
                        new TossObject("Boss Totem", 8.49, 135, coolDown: 100000, coolDownOffset: 200),
                        new TossObject("Boss Totem", 8.49, 225, coolDown: 100000, coolDownOffset: 200),
                        new TossObject("Boss Totem", 8.49, 315, coolDown: 100000, coolDownOffset: 200),
                        new TimedTransition(1000, "Asleep")
                        ),
                    new State("Asleep",
                        new HpLessTransition(0.9995, "Dance")
                        ),
                    new State("Dance",
                        new StyleCycle(200, "SetAlt3", "SetAlt4", "SetAlt5", "SetAlt6"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(speed: 1),
                        new Order(20, "Boss Totem", "Spirits"),
                        new TimedTransition(4000, "Fight")
                        ),
                    new State("Fight",
                        new SetStyle(""),
                        new Order(20, "Boss Totem", "Still"),
                        new Prioritize(new StayCloseToSpawn(0.14, 6), new Wander(0.14)),
                        new HpLessTransition(0.5, "Rally"),
                        new TimedTransition(10300, "Dance"),
                        new State("Pick", new RandomTransition(0, "Spiral", "Fireballs")),
                        new State("Spiral", MixcoatlSpiral().Concat(new IStateChildren[] { new TimedTransition(3200, "Pick") }).ToArray()),
                        new State("Fireballs", FireballRun(6, 200, 100000, 2).Concat(new IStateChildren[] { new TimedTransition(1600, "Pick") }).ToArray())
                        ),
                    new State("Rally",
                        new StyleCycle(200, "SetAlt1", "SetAlt2"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(speed: 1),
                        new Order(20, "Boss Totem", "Walls"),
                        new Shoot(25, 8, 45, 0, fixedAngle: 22.5, coolDownOffset: 600, coolDown: 400),
                        new TimedTransition(4000, "Charge")
                        ),
                    new State("Charge",
                        new SetStyle(""),
                        new Order(20, "Boss Totem", "Slow walls"),
                        new Prioritize(new StayCloseToSpawn(0.43, 6), new Follow(0.43, 12, 1), new Wander(0.43)),
                        new State("Pick 2", new RandomTransition(0, "Ring", "Ring", "Spiral 2")),
                        new State("Ring", new Shoot(25, 8, 45, 0, coolDownOffset: 1, coolDown: 100000), new TimedTransition(1000, "Pick 2")),
                        new State("Spiral 2", MixcoatlSpiral().Concat(new IStateChildren[] { new TimedTransition(3200, "Pick 2") }).ToArray())
                        )
                    ),
                new Threshold(0.01,
                    new TierLoot(5, ItemType.Weapon, 0.25),
                    new TierLoot(6, ItemType.Weapon, 0.15),
                    new TierLoot(4, ItemType.Armor, 0.25),
                    new TierLoot(5, ItemType.Armor, 0.15),
                    new ItemLoot("Pollen Powder", 0.2),
                    new ItemLoot("Staff of the Crystal Serpent", 0.01),
                    new ItemLoot("Cracked Crystal Skull", 0.01),
                    new ItemLoot("Robe of the Tlatoani", 0.01),
                    new ItemLoot("Crystal Bone Ring", 0.01),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Baby Basilisk Pet Stone", 0.001)
                    )
            )
            .Init("Boss Totem",
                new State(
                    new State("Still"),
                    new State("Spirits",
                        new TossObject("Totem Spirit", 0, 0, coolDown: 3000, coolDownOffset: 800),
                        new TimedTransition(4400, "Still")
                        ),
                    new State("Walls",
                        new EntityNotExistsTransition("Mixcoatl the Masked God", 40, "Still"),
                        new Shoot(25, 6, 60, fixedAngle: 30, coolDownOffset: 800, coolDown: 600),
                        new Shoot(25, 6, 60, fixedAngle: 0, coolDownOffset: 1000, coolDown: 600)
                        ),
                    new State("Slow walls",
                        new EntityNotExistsTransition("Mixcoatl the Masked God", 40, "Still"),
                        new Shoot(25, 6, 60, fixedAngle: 30, coolDownOffset: 2200, coolDown: 3000),
                        new Shoot(25, 6, 60, fixedAngle: 0, coolDownOffset: 2800, coolDown: 3000)
                        )
                    )
            )
            ;
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
