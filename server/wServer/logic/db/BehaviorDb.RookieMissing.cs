using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ RookieMissing = () => Behav()
            .Init("Scout Bee",
                new State(
                    new Prioritize(
                        new Follow(0.77, acquireRange: 10, range: 4),
                        new Orbit(0.77, 3, acquireRange: 12, target: "Warrior Bee"),
                        new Wander(0.542)
                        ),
                    new Shoot(9, coolDown: 4000)
                    ),
                new ItemLoot("Health Potion", 0.03)
            )
            .Init("Fighter Bee",
                new State(
                    new Prioritize(
                        new Follow(0.8, acquireRange: 10, range: 2),
                        new Orbit(0.8, 3, acquireRange: 12, target: "Warrior Bee"),
                        new Wander(0.542)
                        ),
                    new Shoot(9, coolDown: 1000)
                    ),
                new ItemLoot("Magic Potion", 0.03)
            )
            .Init("Warrior Bee",
                new State(
                    new Prioritize(
                        new Follow(0.56, acquireRange: 10, range: 5),
                        new Wander(0.36)
                        ),
                    new Shoot(9, coolDown: 1600),
                    new Spawn("Scout Bee", 5, 1, refill: 17700),
                    new Spawn("Fighter Bee", 2, 1, coolDown: 999999),
                    new State("Whole", new HpLessTransition(0.55, "Hurt")),
                    new State("Hurt", new Spawn("Fighter Bee", 1, 1, coolDown: 999999))
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("New Low Skeleton",
                new State(
                    new Prioritize(
                        new Follow(0.633, acquireRange: 9.9, range: 2.4),
                        new Wander(0.23)
                        ),
                    new Shoot(6.5, coolDown: 1500)
                    )
            )
            .Init("Dark Elf Scout",
                new State(
                    new Prioritize(
                        new Protect(0.77, "Dark Elf Queen", acquireRange: 12, protectionRange: 6, reprotectRange: 3),
                        new Follow(0.38, acquireRange: 12, range: 8),
                        new Wander(0.23)
                        ),
                    new Shoot(12, coolDown: 1000)
                    ),
                new ItemLoot("Health Potion", 0.03)
            )
            .Init("Dark Elf Swordsman",
                new State(
                    new Prioritize(
                        new Protect(0.95, "Dark Elf Queen", acquireRange: 12, protectionRange: 6, reprotectRange: 3),
                        new Follow(0.633, acquireRange: 10, range: 3),
                        new Wander(0.23)
                        ),
                    new Shoot(6, coolDown: 1000)
                    ),
                new ItemLoot("Health Potion", 0.03)
            )
            .Init("Dark Elf Cleric",
                new State(
                    new Prioritize(
                        new Protect(0.86, "Dark Elf Queen", acquireRange: 12, protectionRange: 4, reprotectRange: 2),
                        new Follow(0.38, acquireRange: 10, range: 6),
                        new Wander(0.23)
                        ),
                    new Shoot(11, coolDown: 600)
                    ),
                new ItemLoot("Magic Potion", 0.03)
            )
            .Init("Dark Elf Royal Guard",
                new State(
                    new Prioritize(
                        new Protect(1.32, "Dark Elf Queen", acquireRange: 12, protectionRange: 3, reprotectRange: 1.5),
                        new Follow(0.75, acquireRange: 12, range: 4),
                        new Wander(0.632)
                        ),
                    new Shoot(12, coolDown: 1000)
                    ),
                new ItemLoot("Health Potion", 0.03),
                new ItemLoot("Magic Potion", 0.03)
            )
            .Init("Dark Elf Queen",
                new State(
                    new SpawnOnDeath("Ancient Ruins Portal", 0.05),
                    new Prioritize(
                        new Follow(0.41, acquireRange: 12, range: 6),
                        new Wander(0.23)
                        ),
                    new Shoot(12, 5, 14, coolDown: 4000),
                    new Shoot(12, 5, 18, coolDown: 4000, coolDownOffset: 2000),
                    new Spawn("Dark Elf Cleric", 1, 1),
                    new Spawn("Dark Elf Royal Guard", 1, 1),
                    new Spawn("Dark Elf Scout", 2, 1),
                    new Spawn("Dark Elf Swordsman", 2, 1)
                    ),
                new TierLoot(5, ItemType.Weapon, 0.15),
                new TierLoot(5, ItemType.Armor, 0.15)
            )
            .Init("Hunter Centaur",
                new State(
                    new SpawnOnDeath("Ancient Ruins Portal", 0.05),
                    new Prioritize(
                        new Follow(0.768, acquireRange: 12, range: 4.9),
                        new Wander(0.137)
                        ),
                    new Shoot(20, coolDown: 1200),
                    new Shoot(9, 4, 35, projectileIndex: 1, coolDown: 1000)
                    ),
                new TierLoot(5, ItemType.Weapon, 0.2),
                new TierLoot(6, ItemType.Weapon, 0.05),
                new TierLoot(5, ItemType.Armor, 0.2),
                new TierLoot(6, ItemType.Armor, 0.05),
                new ItemLoot("Health Potion", 0.1)
            );
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
