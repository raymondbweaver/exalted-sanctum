using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static ILootDef[] DragonLoot(string potion, string cloth, string white, string skin, params string[] set)
        {
            return new ILootDef[]
            {
                new Threshold(0.001,
                    new ItemLoot(potion, 1),
                    new ItemLoot(potion, 0.5),
                    new ItemLoot("LOD Draconis Potion", 0.5),
                    new ItemLoot("Small " + cloth, 0.05),
                    new ItemLoot("Large " + cloth, 0.02),
                    new ItemLoot(white, 0.005),
                    new ItemLoot(skin ?? white, skin == null ? 0 : 0.002),
                    new ItemLoot(set[0], 0.02),
                    new ItemLoot(set[1], 0.02),
                    new ItemLoot(set[2], 0.02),
                    new ItemLoot(set[3], 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(12, ItemType.Weapon, 0.02),
                    new TierLoot(4, ItemType.Ability, 0.1),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(6, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.05),
                    new TierLoot(12, ItemType.Armor, 0.02),
                    new TierLoot(4, ItemType.Ring, 0.1),
                    new TierLoot(5, ItemType.Ring, 0.05),
                    new TierLoot(6, ItemType.Ring, 0.02))
            };
        }

        private _ LairOfDraconisLoot = () =>
        {
            var b = Behav();
            for (int n = 1; n <= 4; n++)
            {
                b.AddLoot("LOD Pyyr Soul " + n, DragonLoot("Greater Potion of Vitality", "Red Dragon Scale Cloth", "Fire Dragon Battle Armor",
                    "Wicked Dragon Wizard Skin", "WarriorST0", "WarriorST1", "WarriorST2", "WarriorST3"));
                b.AddLoot("LOD Nikao Soul " + n, DragonLoot("Greater Potion of Wisdom", "Blue Dragon Scale Cloth", "Water Dragon Silk Robe",
                    "Mini Nikao Pet Stone", "KenseiST0", "KenseiST1", "KenseiST2", "KenseiST3"));
                b.AddLoot("LOD Limoz Soul " + n, DragonLoot("Greater Potion of Speed", "Green Dragon Scale Cloth", "Leaf Dragon Hide Armor",
                    null, "2SummonerST0", "2SummonerST1", "2SummonerST2", "2SummonerST3"));
                b.AddLoot("LOD Feargus Soul " + n, DragonLoot("Greater Potion of Attack", "Midnight Dragon Scale Cloth", "Celestial Blade",
                    null, "2BardST0", "2BardST1", "2BardST2", "2BardST3"));
            }
            b.AddLoot("LOD Ivory Wyvern",
                new Threshold(0.001,
                    new ItemLoot("Mark of the Wyvern", 1),
                    new ItemLoot("Greater Potion of Defense", 1),
                    new ItemLoot("Greater Potion of Defense", 0.5),
                    new ItemLoot("Greater Potion of Dexterity", 1),
                    new ItemLoot("Greater Potion of Dexterity", 0.5),
                    new ItemLoot("Greater Potion of Mana", 0.25),
                    new ItemLoot("LOD Draconis Potion", 0.5),
                    new ItemLoot("Small Ivory Dragon Scale Cloth", 0.05),
                    new ItemLoot("Large Ivory Dragon Scale Cloth", 0.02),
                    new ItemLoot("Ivory Heart x5", 0.1),
                    new ItemLoot("Sigil of the Dragon Blueprint", 0.005),
                    new ItemLoot("Blueprint_127", 0.005),
                    new ItemLoot("Midnight Star", 0.005),
                    new ItemLoot("Vision of Draconis", 0.005),
                    new ItemLoot("Draconic Insignia", 0.005),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(12, ItemType.Weapon, 0.02),
                    new TierLoot(4, ItemType.Ability, 0.1),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(6, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.05),
                    new TierLoot(12, ItemType.Armor, 0.02),
                    new TierLoot(4, ItemType.Ring, 0.1),
                    new TierLoot(5, ItemType.Ring, 0.05),
                    new TierLoot(6, ItemType.Ring, 0.02)));
            return b;
        };
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
