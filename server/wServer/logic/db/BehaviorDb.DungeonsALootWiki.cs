using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ DungeonsALootWiki = () => Behav()
            .AddLoot("Heroic UDL Dropper",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04)))
            .AddLoot("Heroic Lair Spectral Skeleton",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04)));
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
