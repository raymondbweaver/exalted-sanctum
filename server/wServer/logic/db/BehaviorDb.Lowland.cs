using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ Lowland = () => Behav()
            .Init("Hobbit Mage",
                new State(
                    new State("idle",
                        new PlayerWithinTransition(12, "rings")
                        ),
                    new State("rings",
                        new Shoot(1, fixedAngle: 0, count: 15, shootAngle: 24, coolDown: 1400, projectileIndex: 0),
                        new Shoot(1, fixedAngle: 8, count: 15, shootAngle: 24, coolDown: 1400, projectileIndex: 1, coolDownOffset: 400),
                        new Shoot(1, fixedAngle: 16, count: 15, shootAngle: 24, coolDown: 1400, projectileIndex: 2, coolDownOffset: 800),
                        new NoPlayerWithinTransition(12, "idle")
                        ),
                    new Prioritize(
                        new StayAbove(0.4, 9),
                        new Follow(0.542, acquireRange: 10, range: 6),
                        new Wander(0.23)
                        ),
                    new Spawn("Hobbit Archer", 4, 1),
                    new Spawn("Hobbit Rogue", 3, 1)
                    ),
                new TierLoot(2, ItemType.Weapon, 0.3),
                new TierLoot(1, ItemType.Ring, 0.11),
                new TierLoot(1, ItemType.Ability, 0.39),
                new ItemLoot("Health Potion", 0.02),
                new ItemLoot("Magic Potion", 0.02)
            )
            .Init("Hobbit Archer",
                new State(
                    new Shoot(10),
                    new State("run1",
                        new Prioritize(
                            new Protect(1.1, "Hobbit Mage", 12, 10, reprotectRange: 1),
                            new Wander(0.4)
                            ),
                        new TimedTransition(400, "run2")
                        ),
                    new State("run2",
                        new Prioritize(
                            new StayBack(0.8, 4),
                            new Wander(0.4)
                            ),
                        new TimedTransition(600, "run3")
                        ),
                    new State("run3",
                        new Prioritize(
                            new Protect(1, "Hobbit Archer", 16, 2, 2),
                            new Wander(0.4)
                            ),
                        new TimedTransition(400, "run1")
                        )
                    ),
                new ItemLoot("Health Potion", 0.04)
            )
            .Init("Hobbit Rogue",
                new State(
                    new Shoot(3),
                    new Prioritize(
                        new Protect(1.2, "Hobbit Mage", 15, 9, 2.5),
                        new Follow(0.85, range: 1),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Health Potion", 0.04)
            )
            .Init("Undead Hobbit Mage",
                new State(
                    new Shoot(10, projectileIndex: 3),
                    new State("idle",
                        new PlayerWithinTransition(12, "rings")
                        ),
                    new State("rings",
                        new Shoot(1, fixedAngle: 0, count: 15, shootAngle: 24, coolDown: 1400, projectileIndex: 0),
                        new Shoot(1, fixedAngle: 8, count: 15, shootAngle: 24, coolDown: 1400, projectileIndex: 1, coolDownOffset: 400),
                        new Shoot(1, fixedAngle: 16, count: 15, shootAngle: 24, coolDown: 1400, projectileIndex: 2, coolDownOffset: 800),
                        new NoPlayerWithinTransition(12, "idle")
                        ),
                    new Prioritize(
                        new StayAbove(0.4, 20),
                        new Follow(0.542, acquireRange: 10, range: 6),
                        new Wander(0.23)
                        ),
                    new Spawn("Undead Hobbit Archer", 4, 1),
                    new Spawn("Undead Hobbit Rogue", 3, 1)
                    ),
                new TierLoot(3, ItemType.Weapon, 0.3),
                new TierLoot(1, ItemType.Ring, 0.12),
                new TierLoot(1, ItemType.Ability, 0.39),
                new ItemLoot("Magic Potion", 0.03)
            )
            .Init("Undead Hobbit Archer",
                new State(
                    new Shoot(10),
                    new State("run1",
                        new Prioritize(
                            new Protect(1.1, "Undead Hobbit Mage", 12, 10, reprotectRange: 1),
                            new Wander(0.4)
                            ),
                        new TimedTransition(400, "run2")
                        ),
                    new State("run2",
                        new Prioritize(
                            new StayBack(0.8, 4),
                            new Wander(0.4)
                            ),
                        new TimedTransition(600, "run3")
                        ),
                    new State("run3",
                        new Prioritize(
                            new Protect(1, "Undead Hobbit Archer", 16, 2, 2),
                            new Wander(0.4)
                            ),
                        new TimedTransition(400, "run1")
                        )
                    ),
                new ItemLoot("Magic Potion", 0.03)
            )
            .Init("Undead Hobbit Rogue",
                new State(
                    new Shoot(3),
                    new Prioritize(
                        new Protect(1.2, "Undead Hobbit Mage", 15, 9, 2.5),
                        new Follow(0.85, range: 1),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Health Potion", 0.04)
            )
            .Init("Sumo Master",
                new State(
                    new State("sleeping1",
                        new SetAltTexture(0),
                        new TimedTransition(1000, "sleeping2"),
                        new HpLessTransition(0.99, "hurt")
                        ),
                    new State("sleeping2",
                        new SetAltTexture(3),
                        new TimedTransition(1000, "sleeping1"),
                        new HpLessTransition(0.99, "hurt")
                        ),
                    new State("hurt",
                        new SetAltTexture(2),
                        new Spawn("Lil Sumo", coolDown: 200),
                        new TimedTransition(1000, "awake")
                        ),
                    new State("awake",
                        new SetAltTexture(1),
                        new Shoot(3, coolDown: 250),
                        new Prioritize(
                            new Follow(0.05, range: 1),
                            new Wander(0.05)
                            ),
                        new HpLessTransition(0.5, "rage")
                        ),
                    new State("rage",
                        new SetAltTexture(4),
                        new Taunt("Engaging Super-Mode!!!"),
                        new Order(12, "Lil Sumo", "charge"),
                        new Prioritize(
                            new Follow(0.6, range: 1),
                            new Wander(0.6)
                            ),
                        new State("shoot",
                            new Shoot(8, projectileIndex: 1, coolDown: 150),
                            new TimedTransition(700, "rest")
                            ),
                        new State("rest",
                            new TimedTransition(400, "shoot")
                            )
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lil Sumo",
                new State(
                    new Shoot(8),
                    new State("circle",
                        new Prioritize(
                            new Orbit(0.4, 2, target: "Sumo Master"),
                            new Wander(0.4)
                            )
                        ),
                    new State("charge",
                        new Prioritize(
                            new Follow(0.768, 10.5, 1),
                            new Wander(0.4)
                            )
                        )
                    ),
                new ItemLoot("Health Potion", 0.02),
                new ItemLoot("Magic Potion", 0.02)
            )
            .Init("Elf Wizard",
                new State(
                    new State("idle",
                        new Wander(0.23),
                        new PlayerWithinTransition(10, "move1")
                        ),
                    new State("move1",
                        new Shoot(10, 3, 14, predictive: 0.3),
                        new Prioritize(
                            new StayAbove(0.4, 14),
                            new BackAndForth(0.8)
                            ),
                        new TimedTransition(2000, "move2")
                        ),
                    new State("move2",
                        new Shoot(10, 3, 10, predictive: 0.5),
                        new Prioritize(
                            new StayAbove(0.4, 14),
                            new Follow(0.407, 10.5, 3),
                            new Wander(0.4)
                            ),
                        new TimedTransition(2000, "move3")
                        ),
                    new State("move3",
                        new Prioritize(
                            new StayAbove(0.4, 14),
                            new StayBack(0.6, 5),
                            new Wander(0.4)
                            ),
                        new TimedTransition(2000, "idle")
                        ),
                    new Spawn("Elf Archer", 2, 1),
                    new Spawn("Elf Swordsman", 4, 1, refill: 40500),
                    new Spawn("Elf Mage", 1, 1)
                    ),
                new TierLoot(2, ItemType.Weapon, 0.36),
                new TierLoot(1, ItemType.Ring, 0.11),
                new TierLoot(1, ItemType.Ability, 0.39),
                new ItemLoot("Health Potion", 0.02),
                new ItemLoot("Magic Potion", 0.02)
            )
            .Init("Elf Archer",
                new State(
                    new Shoot(10, predictive: 1),
                    new Prioritize(
                        new Orbit(0.5, 3, speedVariance: 0.1, radiusVariance: 0.5),
                        new Protect(1.2, "Elf Wizard", 30, 10, reprotectRange: 1),
                        new Follow(0.317, acquireRange: 16.5, range: 11.5),
                        new Wander(0.23)
                        )
                    ),
                new ItemLoot("Health Potion", 0.04)
            )
            .Init("Elf Swordsman",
                new State(
                    new Shoot(10, predictive: 1),
                    new Prioritize(
                        new Protect(1.2, "Elf Wizard", 15, 10, 5),
                        new Buzz(1, 1),
                        new Orbit(0.6, 3, speedVariance: 0.1, radiusVariance: 0.5),
                        new Wander(0.23)
                        )
                    ),
                new ItemLoot("Health Potion", 0.04)
            )
            .Init("Elf Mage",
                new State(
                    new Shoot(8, coolDown: 300),
                    new Prioritize(
                        new Orbit(0.5, 3),
                        new Protect(1.2, "Elf Wizard", 30, 10, reprotectRange: 1),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Magic Potion", 0.03)
            )
            .Init("Goblin Rogue",
                new State(
                    new State("protect",
                        new Protect(0.587, "Goblin Mage", 12, 1.5, 1.5),
                        new TimedTransition(1200, "scatter", true),
                        new EntityNotExistsTransition("Goblin Mage", 15, "alone")
                        ),
                    new State("scatter",
                        new Orbit(0.587, 7, target: "Goblin Mage", radiusVariance: 1),
                        new TimedTransition(2400, "protect"),
                        new EntityNotExistsTransition("Goblin Mage", 15, "alone")
                        ),
                    new Shoot(3),
                    new State("charge",
                        new Follow(0.587, acquireRange: 10, range: 0.5)
                        ),
                    new State("alone",
                        new Follow(0.407, acquireRange: 10, range: 3)
                        )
                    ),
                new ItemLoot("Health Potion", 0.04)
            )
            .Init("Goblin Warrior",
                new State(
                    new SpawnOnDeath("Pirate Cave Portal", 0.025),
                    new State("protect",
                        new Protect(0.587, "Goblin Mage", 12, 1.5, 1.5),
                        new TimedTransition(1200, "scatter", true),
                        new EntityNotExistsTransition("Goblin Mage", 15, "alone")
                        ),
                    new State("scatter",
                        new Orbit(0.587, 7, target: "Goblin Mage", radiusVariance: 1),
                        new TimedTransition(2400, "protect"),
                        new EntityNotExistsTransition("Goblin Mage", 15, "alone")
                        ),
                    new Shoot(3),
                    new State("charge",
                        new Follow(0.587, acquireRange: 10, range: 0.5)
                        ),
                    new State("alone",
                        new Follow(0.407, acquireRange: 10, range: 3)
                        )
                    ),
                new ItemLoot("Health Potion", 0.04)
            )
            .Init("Goblin Mage",
                new State(
                    new State("unharmed",
                        new Shoot(8, projectileIndex: 0, predictive: 0.35, coolDown: 1000),
                        new Shoot(8, projectileIndex: 1, predictive: 0.35, coolDown: 1300),
                        new Prioritize(
                            new StayAbove(0.4, 16),
                            new Follow(0.317, acquireRange: 10.5, range: 4.1)
                            ),
                        new HpLessTransition(0.5, "activate_horde")
                        ),
                    new State("activate_horde",
                        new Shoot(8, projectileIndex: 0, predictive: 0.25, coolDown: 1000),
                        new Shoot(8, projectileIndex: 1, predictive: 0.25, coolDown: 1000),
                        new Flash(0xff484848, 0.6, 5000),
                        new Order(15, "Goblin Rogue", "charge"),
                        new Order(15, "Goblin Warrior", "charge")
                        ),
                    new Spawn("Goblin Rogue", 7, 1, refill: 28000),
                    new Spawn("Goblin Warrior", 7, 1)
                    ),
                new TierLoot(3, ItemType.Weapon, 0.3),
                new TierLoot(1, ItemType.Ring, 0.09),
                new TierLoot(1, ItemType.Ability, 0.38),
                new ItemLoot("Health Potion", 0.02),
                new ItemLoot("Magic Potion", 0.02)
            )
            .Init("Easily Enraged Bunny",
                new State(
                    new Prioritize(
                        new StayAbove(0.4, 15),
                        new Follow(0.7, 9.5, 1)
                        ),
                    new TransformOnDeath("Enraged Bunny")
                    )
            )
            .Init("Enraged Bunny",
                new State(
                    new Shoot(9, predictive: 0.5, coolDown: 400),
                    new State("red",
                        new Flash(0xff0000, 1.5, 1),
                        new TimedTransition(1600, "yellow")
                        ),
                    new State("yellow",
                        new Flash(0xffff33, 1.5, 1),
                        new TimedTransition(1600, "orange")
                        ),
                    new State("orange",
                        new Flash(0xff9900, 1.5, 1),
                        new TimedTransition(1600, "red")
                        ),
                    new Prioritize(
                        new StayAbove(0.4, 15),
                        new Follow(0.85, 9, 2.5),
                        new Wander(0.85)
                        )
                    ),
                new ItemLoot("Health Potion", 0.01),
                new ItemLoot("Magic Potion", 0.02)
            )
            .Init("Forest Nymph",
                new State(
                    new SpawnOnDeath("Forest Maze Portal", 0.05),
                    new State("circle",
                        new Shoot(4, projectileIndex: 0, count: 1, predictive: 0.1, coolDown: 1800),
                        new Prioritize(
                            new StayAbove(0.4, 25),
                            new Follow(0.9, 11, 3.5, 1000, 5000),
                            new Orbit(1.3, 3.5, 12),
                            new Wander(0.23)
                            ),
                        new TimedTransition(4000, "dart_away")
                        ),
                    new State("dart_away",
                        new Shoot(9, projectileIndex: 1, count: 6, fixedAngle: 350, shootAngle: 60, coolDown: 1400),
                        new Wander(0.23),
                        new TimedTransition(2400, "circle")
                        )
                    ),
                new ItemLoot("Health Potion", 0.03),
                new ItemLoot("Magic Potion", 0.02)
            )
            .Init("Sandsman King",
                new State(
                    new Shoot(10, coolDown: 10000),
                    new Prioritize(
                        new StayAbove(0.4, 15),
                        new Follow(0.407, acquireRange: 9.9, range: 4.1),
                        new Wander(0.23)
                        ),
                    new Spawn("Sandsman Archer", 2, 1),
                    new Spawn("Sandsman Sorcerer", 3, 1)
                    ),
                new TierLoot(3, ItemType.Weapon, 0.3),
                new TierLoot(1, ItemType.Ring, 0.11),
                new TierLoot(1, ItemType.Ability, 0.39),
                new ItemLoot("Health Potion", 0.04)
            )
            .Init("Sandsman Sorcerer",
                new State(
                    new Shoot(10, projectileIndex: 0, coolDown: 5000),
                    new Shoot(5, projectileIndex: 1, coolDown: 400),
                    new Prioritize(
                        new Protect(1.2, "Sandsman King", 15, 6, 5),
                        new Wander(0.23)
                        )
                    ),
                new ItemLoot("Magic Potion", 0.03)
            )
            .Init("Sandsman Archer",
                new State(
                    new Shoot(10, predictive: 0.5),
                    new Prioritize(
                        new Orbit(0.8, 3.25, 15, "Sandsman King", radiusVariance: 0.5),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Magic Potion", 0.03)
            )
            .Init("Giant Crab",
                new State(
                    new SpawnOnDeath("Pirate Cave Portal", 0.05),
                    new State("idle",
                        new Prioritize(
                            new StayAbove(0.6, 13),
                            new StayCloseToSpawn(0.6, 10, true),
                            new Wander(0.407)
                            ),
                        new PlayerWithinTransition(11, "scuttle")
                        ),
                    new State("scuttle",
                        new Shoot(9, projectileIndex: 0, coolDown: 1000),
                        new Shoot(9, projectileIndex: 1, coolDown: 1000),
                        new Shoot(9, projectileIndex: 2, coolDown: 1000),
                        new Shoot(9, projectileIndex: 3, coolDown: 1000),
                        new State("scuttle move",
                            new Prioritize(
                                new Follow(0.768, 10.6, 2),
                                new StayAbove(1, 25),
                                new Wander(0.407)
                                ),
                            new TimedTransition(400, "scuttle pause")
                            ),
                        new State("scuttle pause",
                            new TimedTransition(200, "scuttle move")
                            ),
                        new TimedTransition(4000, "tri-spit")
                        ),
                    new State("tri-spit",
                        new Shoot(9, projectileIndex: 4, predictive: 0.5, coolDownOffset: 1100, coolDown: 90000),
                        new Shoot(9, projectileIndex: 4, predictive: 0.5, coolDownOffset: 1700, coolDown: 90000),
                        new Shoot(9, projectileIndex: 4, predictive: 0.5, coolDownOffset: 2300, coolDown: 90000),
                        new State("spit move",
                            new Prioritize(
                                new Follow(0.768, 10.6, 2),
                                new StayAbove(1, 25),
                                new Wander(0.407)
                                ),
                            new TimedTransition(400, "spit pause")
                            ),
                        new State("spit pause",
                            new TimedTransition(200, "spit move")
                            ),
                        new TimedTransition(3300, "idle")
                        )
                    ),
                new TierLoot(2, ItemType.Weapon, 0.14),
                new TierLoot(2, ItemType.Armor, 0.19),
                new TierLoot(1, ItemType.Ring, 0.05),
                new TierLoot(1, ItemType.Ability, 0.28),
                new ItemLoot("Health Potion", 0.02),
                new ItemLoot("Magic Potion", 0.02)
            )
            .Init("Sand Devil",
                new State(
                    new SpawnOnDeath("Pirate Cave Portal", 0.05),
                    new State("wander",
                        new Shoot(8, predictive: 0.3, coolDown: 700),
                        new Prioritize(
                            new StayAbove(0.7, 10),
                            new Follow(0.7, 10, 2.2),
                            new Wander(0.497)
                            ),
                        new TimedTransition(3000, "circle")
                        ),
                    new State("circle",
                        new Shoot(8, predictive: 0.3, coolDownOffset: 1000, coolDown: 1000),
                        new Orbit(0.7, 2, 9),
                        new TimedTransition(3100, "wander")
                        )
                    )
            );
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
