using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm.worlds;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ Ocean = () => Behav()
            .Init("Thessal the Mermaid Goddess",
                new State(
                    new ArenaThessal(),
                    new HeroicHealthScale(BossShare),
                    new SpawnOnDeath("Thessal the Mermaid Goddess Wounded", OceanTrench.DyingChance)
                    ),
                ThessalLoot()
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
        .Init("Deep Sea Beast",
                new State(
                    new ArenaDeepSeaBeast(),
                    new HeroicHealthScale(MinionShare),
                    new Prioritize(new StayCloseToSpawn(TrenchTps(3.25), 6), new Follow(TrenchTps(3.25), 8, 1)),
                    new Shoot(5, 1, projectileIndex: 0, coolDown: 800),
                    new Shoot(5, 1, projectileIndex: 1, coolDown: 800),
                    new Shoot(5, 1, projectileIndex: 2, coolDown: 800),
                    new Shoot(5, 1, projectileIndex: 3, coolDown: 800)
                    )
            )
        .Init("Coral Bomb Big", new State(new ArenaCoralBomb(true)))
        .Init("Coral Bomb Small", new State(new ArenaCoralBomb(false)))
        .Init("Fishman Warrior", new State(new LegacyFishman(true)), OceanMinionLoot(false))
        .Init("Fishman", new State(new LegacyFishman(false)),
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.1),
                new ItemLoot("Coral Juice", 0.15)
            )
        .Init("Sea Horse", new State(new LegacySeaHorse()))
        .Init("Sea Mare", new State(new LegacySeaMare(), new Spawn("Sea Horse", 8, 1, refill: 5000)), OceanMinionLoot(true))
        .Init("Grey Sea Slurp", new State(new LegacySlurp()),
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.1)
            )
        .Init("Sea Slurp Home", new State(new LegacySlurpHome(), new Spawn("Grey Sea Slurp", 4, 0, refill: 800)), OceanMinionLoot(true))
        .Init("Giant Squid", new State(new LegacyGiantSquid()), OceanMinionLoot(true))
        .Init("Ink Bubble", new State())
        .Init("Barrier Reef", new State());

        private static ILootDef[] ThessalLoot(params ILootDef[] more)
        {
            var loot = new List<ILootDef>
            {
                new GuaranteedLoot(3, 0.0001, 0,
                    new ItemLoot("Potion of Mana", 1)
                ),
                new Threshold(0.0001,
                    new ItemLoot("Coral Juice", 1),
                    new ItemLoot("Coral Juice", 1),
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
            };
            loot.AddRange(more);
            return loot.ToArray();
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
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
