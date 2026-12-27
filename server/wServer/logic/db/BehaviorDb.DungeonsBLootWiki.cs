using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ DungeonsBLootWiki = () => Behav()
            .AddLoot("Stheno the Snake Queen",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04)))
            .AddLoot("shtrs The Forgotten King",
                new Threshold(0.0001,
                    new ItemLoot("Shatters A20", 0.005)))
            .AddLoot("shtrs Loot Balloon King",
                new Threshold(0.0001,
                    new ItemLoot("Shatters A20", 0.005)))
            .AddLoot("OT Fishman",
                new Threshold(0.0001,
                    new ItemLoot("Coral Juice", 0.2)))
            .AddLoot("OT Sea Mare",
                new Threshold(0.0001,
                    new ItemLoot("Coral Juice", 0.2)))
            .AddLoot("OT Giant Squid",
                new Threshold(0.0001,
                    new ItemLoot("Coral Juice", 0.2)));
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
