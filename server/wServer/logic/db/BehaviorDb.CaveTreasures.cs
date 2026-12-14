using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string Effigy = "Golden Oryx Effigy";

        private static ILootDef StatPotion(double chance)
        {
            return new OneOfLoot(chance, "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Dexterity", "Potion of Vitality",
                "Potion of Wisdom");
        }

        private _ CaveTreasures = () => Behav()
            .Init("Log Trap Clockwise",
                new State(
                    new TrackRoll(),
                    new Shoot(1, 4, 90, 0, fixedAngle: 270 + 135, coolDown: 400)
                    )
            )
            .Init("Boulder",
                new State(
                    new BoulderRoll(),
                    new Shoot(1, 6, 30, 0, fixedAngle: 75, coolDown: 200)
                    )
            )
            .Init("Treasure Flame Trap", new State(new FlameCycle(3000)))
            .Init("Treasure Flame Trap Fast", new State(new FlameCycle(2400)))

            .Init("Treasure Rat",
                new State(
                    new State("small",
                        new Prioritize(
                            new StayCloseToSpawn(0.14, 2),
                            new Wander(0.14)
                            ),
                        new AnyHitTransition("grow")
                        ),
                    new State("grow",
                        new SetStyle("SetAlt1"),
                        new ChangeSize(14, 160),
                        new TimedTransition(800, "angry")
                        ),
                    new State("angry",
                        new Prioritize(
                            new Follow(0.4, 12, 1),
                            new Wander(0.3)
                            ),
                        new Shoot(8, 1, projectileIndex: 0, coolDown: 1216)
                        )
                    ),
                new ItemLoot("Health Potion", 0.1),
                new ItemLoot("Magic Potion", 0.1)
            )
            .Init("Treasure Enemy",
                new State(
                    new State("chest",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(3, "awake")
                        ),
                    new State("awake",
                        new State("chase",
                            new NoPlayerWithinTransition(5, "stand"),
                            new Follow(0.32, 12, 0.5),
                            new Shoot(5, 1, projectileIndex: 0, coolDown: 1000, coolDownOffset: 200),
                            new Shoot(10, 2, 45, 1, coolDown: 1011)
                            ),
                        new State("stand",
                            new PlayerWithinTransition(5, "chase"),
                            new MimicGuard()
                            )
                        )
                    ),
                StatPotion(0.08)
            )
            .Init("Treasure Plunderer",
                new State(
                    new Prioritize(
                        new StayBack(0.32, 6),
                        new Wander(0.32)
                        ),
                    new Grenade(3, 75, 10, coolDown: 1600, flightMs: 1600),
                    new HealRobbers()
                    ),
                new ItemLoot("Health Potion", 0.1),
                new ItemLoot("Magic Potion", 0.1),
                StatPotion(0.06)
            )
            .Init("Treasure Robber",
                new State(
                    new Prioritize(
                        new Follow(0.5, 12, 3),
                        new Wander(0.4)
                        ),
                    new Shoot(6, 4, 30, 0, coolDown: 1013),
                    new RobberVanish()
                    ),
                new ItemLoot("Health Potion", 0.1),
                new ItemLoot("Magic Potion", 0.1),
                StatPotion(0.06)
            )
            .Init("Treasure Thief",
                new State(
                    new Prioritize(
                        new StayBack(0.59, 6),
                        new Wander(0.3)
                        ),
                    new ThiefDrops()
                    ),
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.15),
                StatPotion(0.1)
            )
            .Init("Treasure Dropper",
                new State(
                    new State("drop", new TimedTransition(400, "gone")),
                    new State("gone", new Suicide())
                    )
            )
            .Init("Treasure Pot",
                new State(),
                new ItemLoot("Health Potion", 0.12),
                new ItemLoot("Magic Potion", 0.12),
                new TierLoot(6, ItemType.Weapon, 0.04),
                new TierLoot(1, ItemType.Ability, 0.03),
                new TierLoot(2, ItemType.Ability, 0.03),
                new TierLoot(5, ItemType.Armor, 0.04),
                new TierLoot(1, ItemType.Ring, 0.03),
                new TierLoot(7, ItemType.Weapon, 0.015),
                new TierLoot(8, ItemType.Weapon, 0.01),
                new TierLoot(9, ItemType.Weapon, 0.005),
                new TierLoot(3, ItemType.Ability, 0.01),
                new TierLoot(4, ItemType.Ability, 0.005),
                new TierLoot(6, ItemType.Armor, 0.015),
                new TierLoot(7, ItemType.Armor, 0.01),
                new TierLoot(8, ItemType.Armor, 0.005),
                new TierLoot(2, ItemType.Ring, 0.01),
                new TierLoot(3, ItemType.Ring, 0.005),
                new TierLoot(10, ItemType.Weapon, 0.001),
                new TierLoot(5, ItemType.Ability, 0.001),
                new TierLoot(9, ItemType.Armor, 0.001),
                new TierLoot(5, ItemType.Ring, 0.001)
            )

            .Init(Effigy,
                new State(
                    new EffigyFight()
                    ),
                new Threshold(0.01,
                    StatPotion(0.5),
                    StatPotion(0.25),
                    new TierLoot(8, ItemType.Weapon, 0.25),
                    new TierLoot(9, ItemType.Weapon, 0.15),
                    new TierLoot(7, ItemType.Armor, 0.25),
                    new TierLoot(8, ItemType.Armor, 0.15),
                    new TierLoot(4, ItemType.Ability, 0.2),
                    new TierLoot(4, ItemType.Ring, 0.2),
                    new TierLoot(10, ItemType.Weapon, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.04),
                    new TierLoot(5, ItemType.Ring, 0.04),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Tarot Card Pack", 0.02),
                    new ItemLoot("Jewel Eye Katana Shiny", 0.002)
                    )
            )
            .Init("Gold Planet",
                new State(
                    new Shoot(1, 2, 180, 2, fixedAngle: 0, coolDown: 404),
                    new Shoot(1, 2, 180, 1, fixedAngle: 0, coolDown: 2015),
                    new State("Far",
                        new Orbit(0.32, 9.5, 30, Effigy, 0, 0, reverse: true)
                        ),
                    new State("Near",
                        new Orbit(0.32, 8, 30, Effigy, 0, 0, reverse: true)
                        )
                    )
            )
            .AddLoot("City Djinn", new PortalDrop("Treasure Cave Portal", PortalMinion))
            .AddLoot("Shipwreck Ghost", new PortalDrop("Treasure Cave Portal", PortalMinion))
            .AddLoot("Reef Narwhal", new PortalDrop("Treasure Cave Portal", PortalMinion))
            .AddLoot("Pirate's Tavern Washed Captain", new PortalDrop("Treasure Cave Portal", PortalHeavy))
            .Init("Treasure Oryx Defender",
                new State(
                    new Orbit(0.32, 3, 30, Effigy, 0, 0, reverse: true),
                    new Shoot(1, 8, 45, 1, fixedAngle: 270 + 157.5, coolDown: 2726)
                    )
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
