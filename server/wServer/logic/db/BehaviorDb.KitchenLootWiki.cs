using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ KitchenLootWiki = () => Behav()
            .AddLoot("Kitchen Guard Captain",
                new Threshold(0.01, new ItemLoot("Health Potion", 1)),
                new Threshold(0.01, new ItemLoot("Magic Potion", 1)),
                new Threshold(0.01, new ItemLoot("Robe of the Neophyte", 1)));
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
