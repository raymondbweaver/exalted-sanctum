using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ InfestedLootWiki = () => Behav()
            .AddLoot("Infested pD Blob Colony",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.07),
                    new ItemLoot("Magic Potion", 0.09),
                    new ItemLoot("Potion of Attack", 0.1),
                    new ItemLoot("AssassinST3", 0.0015)))
            .AddLoot("Infested pD Pterasite Colony",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.07),
                    new ItemLoot("Magic Potion", 0.09),
                    new ItemLoot("Potion of Attack", 0.1),
                    new ItemLoot("AssassinST3", 0.0015)))
            .AddLoot("Infested pD Swarm Colony",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.07),
                    new ItemLoot("Magic Potion", 0.09),
                    new ItemLoot("Potion of Attack", 0.1),
                    new ItemLoot("AssassinST3", 0.0015)))
            .AddLoot("pD Katanas",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.07),
                    new ItemLoot("Magic Potion", 0.09),
                    new ItemLoot("Jewel Eye Katana", 0.025)))
            .AddLoot("pD Wands",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.07),
                    new ItemLoot("Magic Potion", 0.09),
                    new ItemLoot("Wand of Deep Sorcery", 0.025)))
            .AddLoot("Infested Suit of Armor",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.07),
                    new ItemLoot("Magic Potion", 0.09),
                    new OneOfLoot(0.02, "Fire Water", "Cream Spirit", "Chardonnay", "Melon Liqueur", "Cabernet", "Vintage Port", "Sauvignon Blanc", "Muscat", "Rice Wine", "Shiraz"),
                    new ItemLoot("2PriestST2", 0.001)));
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
