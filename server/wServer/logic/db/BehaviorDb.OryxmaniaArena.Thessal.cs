using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        static partial void OryxmaniaThessalForms()
        {
            ArenaForm("Thessal the Mermaid Goddess",
                new State(new ArenaThessal(), new HeroicHealthScale(BossShare)),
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
                ),
                new MarkLoot("Mark of Thessal", InitGameData.BossMarkThreshold)
            );
            ArenaForm("Deep Sea Beast",
                new State(
                    new ArenaDeepSeaBeast(),
                    new HeroicHealthScale(MinionShare),
                    new Prioritize(new StayCloseToSpawn(TrenchTps(3.25), 6), new Follow(TrenchTps(3.25), 8, 1)),
                    new Shoot(5, 1, projectileIndex: 0, coolDown: 800),
                    new Shoot(5, 1, projectileIndex: 1, coolDown: 800),
                    new Shoot(5, 1, projectileIndex: 2, coolDown: 800),
                    new Shoot(5, 1, projectileIndex: 3, coolDown: 800)
                )
            );
            ArenaForm("Coral Bomb Big", new State(new ArenaCoralBomb(true)));
            ArenaForm("Coral Bomb Small", new State(new ArenaCoralBomb(false)));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
