using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ Shore = () => Behav()
            .Init("Pirate",
                new State(
                    new Prioritize(
                        new Follow(0.85, range: 1, duration: 5000, coolDown: 0),
                        new Wander(0.4)
                        ),
                    new Shoot(3, coolDown: 2500)
                    ),
                new TierLoot(1, ItemType.Weapon, 0.2),
                new ItemLoot("Health Potion", 0.03)
            )
            .Init("Piratess",
                new State(
                    new Prioritize(
                        new Follow(0.858, acquireRange: 9.5, range: 1.3),
                        new Wander(0.41)
                        ),
                    new Shoot(3, coolDown: 2500),
                    new Reproduce("Pirate", densityMax: 5),
                    new Reproduce("Piratess", densityMax: 5)
                    ),
                new ItemLoot("Health Potion", 0.03)
            )
            .Init("Snake",
                new State(
                    new Wander(0.8),
                    new Shoot(10, coolDown: 2000),
                    new Reproduce(densityMax: 5)
                    ),
                new ItemLoot("Health Potion", 0.03),
                new ItemLoot("Magic Potion", 0.02)
            )
            .Init("Poison Scorpion",
                new State(
                    new Prioritize(
                        new Protect(0.59, "Scorpion Queen", protectionRange: 3, reprotectRange: 3),
                        new Wander(0.23)
                        ),
                    new Shoot(8, coolDown: 2000)
                    )
            )
            .Init("Scorpion Queen",
                new State(
                    new Wander(0.047),
                    new Spawn("Poison Scorpion", 10, 1, 10000),
                    new Reproduce(densityMax: 2, densityRadius: 40)
                    ),
                new ItemLoot("Health Potion", 0.03),
                new ItemLoot("Magic Potion", 0.02)
            )
            .Init("Bandit Enemy",
                new State(
                    new State("fast_follow",
                        new Shoot(3),
                        new Prioritize(
                            new Protect(0.407, "Bandit Leader", 10.5, 9, 9),
                            new Follow(0.768, range: 1),
                            new Wander(0.77)
                            ),
                        new TimedTransition(3000, "scatter1")
                        ),
                    new State("scatter1",
                        new Prioritize(
                            new Protect(0.407, "Bandit Leader", 10.5, 9, 9),
                            new Wander(0.77)
                            ),
                        new TimedTransition(2000, "slow_follow")
                        ),
                    new State("slow_follow",
                        new Shoot(4.5),
                        new Prioritize(
                            new Protect(0.407, "Bandit Leader", 10.5, 9, 9),
                            new Follow(0.317, 9, 3.5),
                            new Wander(0.77)
                            ),
                        new TimedTransition(3000, "scatter2")
                        ),
                    new State("scatter2",
                        new Prioritize(
                            new Protect(0.407, "Bandit Leader", 10.5, 9, 9),
                            new Wander(0.77)
                            ),
                        new TimedTransition(2000, "fast_follow")
                        ),
                    new State("escape",
                        new StayBack(0.5, 8),
                        new TimedTransition(15000, "fast_follow")
                        )
                    )
            )
            .Init("Bandit Leader",
                new State(
                    new Spawn("Bandit Enemy", 3, 1),
                    new State("bold",
                        new State("warn_about_grenades",
                            new Taunt(0.15, "Catch!"),
                            new TimedTransition(400, "wimpy_grenade1")
                            ),
                        new State("wimpy_grenade1",
                            new Grenade(1.4, 12, coolDown: 10000),
                            new Prioritize(
                                new StayAbove(0.3, 7),
                                new Wander(0.317)
                                ),
                            new TimedTransition(2000, "wimpy_grenade2")
                            ),
                        new State("wimpy_grenade2",
                            new Grenade(1.4, 12, coolDown: 10000),
                            new Prioritize(
                                new StayAbove(0.5, 7),
                                new Wander(0.317)
                                ),
                            new TimedTransition(3000, "slow_follow")
                            ),
                        new State("slow_follow",
                            new Shoot(13, coolDown: 1000),
                            new Prioritize(
                                new StayAbove(0.4, 7),
                                new Follow(0.227, 9, 3.5),
                                new Wander(0.317)
                                ),
                            new TimedTransition(4000, "warn_about_grenades")
                            ),
                        new HpLessTransition(0.45, "meek")
                        ),
                    new State("meek",
                        new Taunt(0.5, "Forget this... run for it!"),
                        new StayBack(0.5, 6),
                        new Order(10, "Bandit Enemy", "escape"),
                        new TimedTransition(12000, "bold")
                        )
                    ),
                new TierLoot(1, ItemType.Weapon, 0.2),
                new TierLoot(1, ItemType.Armor, 0.2),
                new TierLoot(2, ItemType.Weapon, 0.12),
                new ItemLoot("Health Potion", 0.12),
                new ItemLoot("Magic Potion", 0.14)
            )
            .Init("Red Gelatinous Cube",
                new State(
                    new SpawnOnDeath("Pirate Cave Portal", 0.02),
                    new Shoot(8, 2, 10, predictive: 0.2, coolDown: 1000),
                    new Wander(0.23),
                    new Reproduce(densityMax: 5)
                    ),
                new ItemLoot("Health Potion", 0.04),
                new ItemLoot("Magic Potion", 0.04)
            )
            .Init("Purple Gelatinous Cube",
                new State(
                    new SpawnOnDeath("Pirate Cave Portal", 0.02),
                    new Shoot(8, predictive: 0.2, coolDown: 600),
                    new Wander(0.23),
                    new Reproduce(densityMax: 5)
                    ),
                new ItemLoot("Health Potion", 0.04),
                new ItemLoot("Magic Potion", 0.04)
            )
            .Init("Green Gelatinous Cube",
                new State(
                    new SpawnOnDeath("Pirate Cave Portal", 0.02),
                    new Shoot(8, 5, 72, predictive: 0.2, coolDown: 1800),
                    new Wander(0.23),
                    new Reproduce(densityMax: 5)
                    ),
                new ItemLoot("Health Potion", 0.04),
                new ItemLoot("Magic Potion", 0.04)
            )
            ;
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
