using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ OryxmaniaCnidaria = () => Behav()
            .Init(Reef.KoKing, ReefBossState(),
                new Threshold(0.0001,
                    new ItemLoot("Greater Potion of Attack", 1),
                    new ItemLoot("Greater Potion of Defense", 1),
                    new ItemLoot("Potion of Mana", 1),
                    new ItemLoot("Tincture of Speed", 1),
                    new ItemLoot("Effusion of Speed", 0.05),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Shield Rune", 0.02),
                    new ItemLoot("Jellyhead Trickster Skin", 0.005),
                    new ItemLoot("Bottled Medusozoan", 0.01),
                    new ItemLoot("Cnidaria Rod", 0.01)
                )
            );
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
