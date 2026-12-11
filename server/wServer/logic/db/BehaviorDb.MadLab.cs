using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static ILootDef[] LabMinionPotions()
        {
            return new ILootDef[] { new ItemLoot("Health Potion", 0.2), new ItemLoot("Magic Potion", 0.2) };
        }

        private _ MadLab = () => Behav()
            .Init("Dr Terrible",
                new State(
                    new DrTerribleFight(),
                    new LabDeath((lab, host) => lab.DrTerribleDied())
                    ),
                new Threshold(0.01,
                    new ItemLoot("Mark of Dr Terrible", 1),
                    new ItemLoot("Potion of Wisdom", 1),
                    new ItemLoot("Potion of Attack", 0.5),
                    new TierLoot(8, ItemType.Weapon, 0.2),
                    new TierLoot(9, ItemType.Weapon, 0.15),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(7, ItemType.Armor, 0.2),
                    new TierLoot(8, ItemType.Armor, 0.15),
                    new TierLoot(4, ItemType.Ring, 0.15),
                    new TierLoot(10, ItemType.Weapon, 0.06),
                    new TierLoot(11, ItemType.Weapon, 0.04),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.06),
                    new TierLoot(10, ItemType.Armor, 0.04),
                    new TierLoot(5, ItemType.Ring, 0.04),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new ItemLoot("Tarot Card Pack", 0.05),
                    new ItemLoot("Blueprint_118", 0.01),
                    new ItemLoot("Robobuddy Pet Stone", 0.004),
                    new ItemLoot("SorcererST1", 0.01),
                    new ItemLoot("Scepter of Fulmination", 0.01),
                    new ItemLoot("Robe of the Mad Scientist", 0.01),
                    new ItemLoot("Experimental Ring", 0.01)
                    )
            )
            .Init("Horrific Creation",
                new State(
                    new CreationFight(),
                    new LabDeath((lab, host) => lab.CreationDied())
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Defense", 1),
                    new ItemLoot("Potion of Wisdom", 0.5),
                    new TierLoot(8, ItemType.Weapon, 0.2),
                    new TierLoot(9, ItemType.Weapon, 0.15),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(7, ItemType.Armor, 0.2),
                    new TierLoot(8, ItemType.Armor, 0.15),
                    new TierLoot(10, ItemType.Weapon, 0.06),
                    new TierLoot(11, ItemType.Weapon, 0.04),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.06),
                    new TierLoot(10, ItemType.Armor, 0.04),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new ItemLoot("Tarot Card Pack", 0.05),
                    new ItemLoot("SorcererST0", 0.01),
                    new ItemLoot("Conducting Wand", 0.01),
                    new ItemLoot("Experimental Ring", 0.01)
                    )
            )
            .Init("Hexxer", new State(new VatHex(true)))
            .Init("DeHexxer", new State(new VatHex(false)))
            .Init("Green Potion",
                new State(
                    new Flash(0xF44336, 0.1, 15),
                    new Shoot(0, 6, 60, 0, fixedAngle: 150, coolDownOffset: 1000, coolDown: 100000),
                    new Decay(1200)
                    )
            )
            .Init("Turret Attack",
                new State(
                    new Shoot(12, 2, 60, 0, coolDown: 1000),
                    new Decay(15000)
                    )
            )
            .Init("Mini Bot", MiniBot(), LabMinionPotions())
            .Init("Dr Terrible Mini Bot", MiniBot())
            .Init("Rampage Cyborg", RampageCyborg(),
                new Threshold(0.01,
                    new TierLoot(3, ItemType.Ability, 0.05),
                    new TierLoot(4, ItemType.Ring, 0.025)
                    ))
            .Init("Dr Terrible Rampage Cyborg", RampageCyborg())
            .Init("Escaped Experiment",
                new State(
                    new Prioritize(
                        new Follow(0.41, 10, 3),
                        new Wander(0.41)
                        ),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 600),
                    new Heal(8, "Mad Lab", coolDown: 3000, amount: 300, kind: "Crusher Abomination")
                    ),
                new Threshold(0.01,
                    new ItemLoot("SorcererST2", 0.01),
                    new ItemLoot("SorcererST3", 0.01)
                    ))
            .Init("Dr Terrible Escaped Experiment",
                new State(
                    new Prioritize(
                        new Follow(0.41, 12, 3),
                        new Wander(0.41)
                        ),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 600)
                    ))
            .Init("Enforcer Bot 3000",
                new State(
                    new Prioritize(
                        new Follow(0.41, 10, 4),
                        new Wander(0.41)
                        ),
                    new Shoot(8, 3, 30, 0, coolDown: 1600),
                    new Shoot(2.4, 3, 45, 1, coolDown: 1600),
                    new SpawnOnDeath("Mini Bot", 1),
                    new SpawnOnDeath("Mini Bot", 0.5),
                    new SpawnOnDeath("Mini Bot", 0.5)
                    ))
            .Init("Crusher Abomination",
                new State(
                    new Prioritize(
                        new Follow(0.41, 10, 4),
                        new Wander(0.41)
                        ),
                    new State("full",
                        new Shoot(10, 3, 30, 0, coolDown: 1000),
                        new HpLessTransition(0.75, "hurt")
                        ),
                    new State("hurt",
                        new ChangeSize(1, 223),
                        new Shoot(10, 3, 30, 1, coolDown: 1200),
                        new HpLessTransition(0.5, "half")
                        ),
                    new State("half",
                        new ChangeSize(1, 223),
                        new Shoot(10, 3, 30, 2, coolDown: 1200),
                        new HpLessTransition(0.25, "last")
                        ),
                    new State("last",
                        new ChangeSize(1, 223),
                        new Shoot(10, 3, 30, 3, coolDown: 1000)
                        )
                    ),
                new Threshold(0.01,
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(9, ItemType.Weapon, 0.025),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(8, ItemType.Armor, 0.025),
                    new TierLoot(4, ItemType.Ability, 0.025),
                    new ItemLoot("SorcererST2", 0.01),
                    new ItemLoot("SorcererST3", 0.01)
                    ))
            ;

        private static State MiniBot()
        {
            return new State(
                new Prioritize(
                    new Follow(0.41, 12, 2),
                    new Wander(0.41)
                    ),
                new Shoot(10, 2, 30, 0, coolDown: 1600)
                );
        }

        private static State RampageCyborg()
        {
            return new State(
                new Prioritize(
                    new Follow(0.32, 12, 1),
                    new Wander(0.32)
                    ),
                new State("chase",
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 800),
                    new HpLessTransition(0.4, "fuse"),
                    new HpLessTransition(0.65, "rage")
                    ),
                new State("rage",
                    new Flash(0xFF0000, 0.1, 15),
                    new Shoot(10, 1, projectileIndex: 1, coolDown: 1000),
                    new HpLessTransition(0.4, "fuse")
                    ),
                new State("fuse",
                    new Flash(0xFF0000, 0.1, 10),
                    new TimedTransition(1000, "blow")
                    ),
                new State("blow",
                    new Shoot(0, 8, 45, 2, fixedAngle: 0),
                    new Suicide()
                    )
                );
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
