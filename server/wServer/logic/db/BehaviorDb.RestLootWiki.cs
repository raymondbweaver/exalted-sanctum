using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ RestLootWiki = () => Behav()
            .AddLoot("Infernal Archdemon Malphas",
                new Threshold(0.0001,
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new TierLoot(5, ItemType.Ring, 0.02),
                    new ItemLoot("Potion of Vitality", 0.0167),
                    new ItemLoot("Horned Wyrm Pet Stone", 0.002),
                    new ItemLoot("Blueprint_285", 0.005),
                    new ItemLoot("Blueprint_286", 0.005)))
            .AddLoot("Infernal Archdemon Malphas",
                new Threshold(0.0001,
                    new ItemLoot("Demon Frog Pet Stone", 0.002)));
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
