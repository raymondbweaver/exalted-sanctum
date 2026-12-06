using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ JungleLootWiki = () => Behav()
            .AddLoot("Great Coil Snake",
                new Threshold(0.0001,
                    new TierLoot(1, ItemType.Ability, 0.38),
                    new TierLoot(2, ItemType.Ability, 0.035),
                    new TierLoot(5, ItemType.Armor, 0.12),
                    new TierLoot(2, ItemType.Ring, 0.03),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(6, ItemType.Armor, 0.05)))
            .AddLoot("Basilisk",
                new Threshold(0.0001,
                    new ItemLoot("Basilisk Hide Armor", 0.02),
                    new ItemLoot("Pollen Powder", 0.15)))
            .AddLoot("Basilisk Baby",
                new Threshold(0.0001,
                    new ItemLoot("Basilisk Hide Armor", 0.02)))
            .AddLoot("Jungle Fire",
                new Threshold(0.0001,
                    new TierLoot(5, ItemType.Weapon, 0.05)))
            .AddLoot("Jungle Totem",
                new Threshold(0.0001,
                    new ItemLoot("Pollen Powder", 0.15)))
            .AddLoot("Mask Hunter",
                new Threshold(0.0001,
                    new ItemLoot("Pollen Powder", 0.15)))
            .AddLoot("Mask Shaman",
                new Threshold(0.0001,
                    new ItemLoot("Pollen Powder", 0.15)))
            .AddLoot("Mask Warrior",
                new Threshold(0.0001,
                    new ItemLoot("Pollen Powder", 0.15)))
            .AddLoot("Totem Spirit",
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.08)));
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
