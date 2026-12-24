using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ TheVoid = () => Behav()
            .Init("LH Void Entity",
                new State(
                    new VoidEntityFight()
                    )
            )
            .Init("LH Void Entity N", VoidCopy())
            .Init("LH Void Entity E", VoidCopy())
            .Init("LH Void Entity S", VoidCopy())
            .Init("LH Void Entity W", VoidCopy())
            .Init("LH Void Fragment",
                new State(
                    new MinionHealthScale(true),
                    new VoidMinionWalk(3.1),
                    new Shoot(25, 8, 45, projectileIndex: 1, fixedAngle: 67.5, coolDown: 800),
                    new Shoot(10, projectileIndex: 0, coolDown: 1800),
                    new State("young",
                        new TimedTransition(17190, "flash")
                        ),
                    new State("flash",
                        new Flash(0xFF0000, 1.5, 2),
                        new TimedTransition(3000, "grow")
                        ),
                    new State("grow",
                        new Transform("LH Void Shade")
                        )
                    )
            )
            .Init("LH Void Shade",
                new State(
                    new MinionHealthScale(true),
                    new VoidMinionWalk(4.0),
                    new Shoot(25, 8, 45, projectileIndex: 1, fixedAngle: 67.5, coolDown: 800),
                    new Shoot(10, 3, 20, projectileIndex: 0, coolDown: 1000),
                    new State("young",
                        new TimedTransition(17190, "flash")
                        ),
                    new State("flash",
                        new Flash(0xFF0000, 1.5, 2),
                        new TimedTransition(3000, "grow")
                        ),
                    new State("grow",
                        new Transform("LH Greater Void Shade")
                        )
                    )
            )
            .Init("LH Greater Void Shade",
                new State(
                    new MinionHealthScale(true),
                    new VoidMinionWalk(4.2),
                    new Shoot(25, 8, 45, projectileIndex: 1, fixedAngle: 67.5, coolDown: 800),
                    new Shoot(20, projectileIndex: 0, coolDown: 600)
                    )
            )
            .AddLoot("LH Void Entity",
                new GuaranteedLoot(4, 0.01, 1, new ItemLoot("Potion of Life", 1)),
                new GuaranteedLoot(4, 0.01, 1, new ItemLoot("Potion of Mana", 1)),
                new Threshold(0.01,
                    new ItemLoot("Ancient Schematic x1", 0.02),
                    new ItemLoot("Helmet Rune", 0.05),
                    new TierLoot(12, ItemType.Weapon, 0.25),
                    new TierLoot(12, ItemType.Armor, 0.25),
                    new TierLoot(13, ItemType.Weapon, 0.1),
                    new TierLoot(13, ItemType.Armor, 0.1),
                    new ItemLoot("Blueprint_101", 0.02),
                    new ItemLoot("Blueprint_80", 0.02),
                    new ItemLoot("Blueprint_102", 0.02),
                    new ItemLoot("Blueprint_121", 0.02),
                    new ItemLoot("Blueprint_6", 0.02)
                    ),
                new Threshold(0.01,
                    new ItemLoot("Bow of the Void", 0.01),
                    new ItemLoot("Quiver of the Shadows", 0.01),
                    new ItemLoot("Armor of Nil", 0.01),
                    new ItemLoot("Sourcestone", 0.01),
                    new ItemLoot("Omnipotence Ring", 0.005)
                    )
            );

        private static State VoidCopy()
        {
            return new State(
                new VoidCopyFight(),
                new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)
                );
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
