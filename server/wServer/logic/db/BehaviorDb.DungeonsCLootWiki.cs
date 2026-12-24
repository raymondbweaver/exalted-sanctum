using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ DungeonsCLootWiki = () => Behav()
            .AddLoot("CR Blue Cnidarian",
                new Threshold(0.0001,
                    new ItemLoot("Potion of Wisdom", 0.05)))
            .AddLoot("CR Green Cnidarian",
                new Threshold(0.0001,
                    new ItemLoot("Potion of Speed", 0.02)))
            .AddLoot("CR Pink Cnidarian",
                new Threshold(0.0001,
                    new ItemLoot("Potion of Vitality", 0.0167)))
            .AddLoot("Son of Arachna",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new ItemLoot("Shield Rune", 0.002),
                    new ItemLoot("Blueprint_115", 0.005),
                    new ItemLoot("Silken Blueprint", 0.005),
                    new ItemLoot("Blueprint_283", 0.001)))
            .AddLoot("Green Son of Arachna Giant Egg Sac",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new ItemLoot("Blueprint_283", 0.001)))
            .AddLoot("Red Son of Arachna Giant Egg Sac",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new ItemLoot("Blueprint_283", 0.001)))
            .AddLoot("Silver Son of Arachna Giant Egg Sac",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new ItemLoot("Blueprint_283", 0.001)))
            .AddLoot("Blue Son of Arachna Giant Egg Sac",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new ItemLoot("Blueprint_283", 0.001)))
            .AddLoot("LH Malus 2",
                new Threshold(0.0001,
                    new ItemLoot("Schematic x1", 0.02)))
            .AddLoot("LH Red Cultist",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("LH Blue Cultist",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("LH Yellow Cultist",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("LH White Cultist",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("LH Purple Cultist",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("LH Black Cultist",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("LH Green Cultist",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("GC Red Worm",
                new Threshold(0.0001,
                    new ItemLoot("2NinjaST0", 0.025),
                    new ItemLoot("2NinjaST1", 0.025)))
            .AddLoot("GC Blue Worm",
                new Threshold(0.0001,
                    new ItemLoot("2NinjaST0", 0.025),
                    new ItemLoot("2NinjaST1", 0.025)))
            .AddLoot("GC Yellow Worm",
                new Threshold(0.0001,
                    new ItemLoot("2NinjaST0", 0.025),
                    new ItemLoot("2NinjaST1", 0.025)))
            .AddLoot("GC Boss",
                new Threshold(0.0001,
                    new ItemLoot("Schematic x1", 0.02)))
            .AddLoot("GC Boss Child",
                new Threshold(0.0001,
                    new ItemLoot("2NinjaST0", 0.025),
                    new ItemLoot("2NinjaST1", 0.025)))
            .AddLoot("Haunted Cemetery Boss Bride",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new TierLoot(4, ItemType.Ring, 0.02)))
            .AddLoot("Haunted Cemetery Boss Pumpkin",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new ItemLoot("Potion of Dexterity", 0.0167)))
            .AddLoot("Haunted Cemetery Boss Skuld",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(4, ItemType.Ring, 0.02)))
            .AddLoot("INT Merc D",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Mystery Cloth (Large)", "Mystery Cloth (Small)"),
                    new OneOfLoot(0.015, "Mystery Dye (Clothing)", "Mystery Dye (Accessory)"),
                    new ItemLoot("Evil Ozuchi Emote", 0.02),
                    new ItemLoot("Mystery Stat Pot", 0.55),
                    new ItemLoot("Black Blade Slurp Pet Stone", 0.005)))
            .AddLoot("INT Merc A",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Mystery Cloth (Large)", "Mystery Cloth (Small)"),
                    new OneOfLoot(0.015, "Mystery Dye (Clothing)", "Mystery Dye (Accessory)"),
                    new ItemLoot("Mystery Stat Pot", 0.55)))
            .AddLoot("INT Merc C",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Mystery Cloth (Large)", "Mystery Cloth (Small)"),
                    new OneOfLoot(0.015, "Mystery Dye (Clothing)", "Mystery Dye (Accessory)"),
                    new ItemLoot("Mystery Stat Pot", 0.55)))
            .AddLoot("MOTMG Wanderer Boss Hard",
                new Threshold(0.01, new ItemLoot("Mystery Stat Pot", 1)))
            .AddLoot("Infernal Red Demon",
                new Threshold(0.0001,
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(5, ItemType.Ring, 0.02),
                    new ItemLoot("Potion of Speed", 0.02)))
            .AddLoot("Infernal Brute Berserker",
                new Threshold(0.0001,
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(5, ItemType.Ring, 0.02)))
            .AddLoot("Infernal Demon Warrior",
                new Threshold(0.0001,
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(5, ItemType.Ring, 0.02)))
            .AddLoot("Infernal Magus",
                new Threshold(0.0001,
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(5, ItemType.Ring, 0.02)))
            .AddLoot("Infernal Sorceress",
                new Threshold(0.0001,
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(5, ItemType.Ring, 0.02)))
            .AddLoot("KSW Kogbold Flying Machine",
                new Threshold(0.0001,
                    new ItemLoot("Blueprint_240", 0.005),
                    new ItemLoot("Blueprint_239", 0.005)))
            .AddLoot("KSW Factory Control Core",
                new Threshold(0.0001,
                    new ItemLoot("Kogbold Multitool", 0.0005)))
            .AddLoot("LH Tormented Golem",
                new Threshold(0.0001,
                    new ItemLoot("TricksterST2", 0.025)))
            .AddLoot("LH Golem of Anger",
                new Threshold(0.0001,
                    new ItemLoot("TricksterST3", 0.025)))
            .AddLoot("LH Golem of Fear",
                new Threshold(0.0001,
                    new ItemLoot("TricksterST3", 0.025)))
            .AddLoot("LH Golem of Sorrow",
                new Threshold(0.0001,
                    new ItemLoot("TricksterST3", 0.025)))
            .AddLoot("LH Pot 1",
                new Threshold(0.0001,
                    new TierLoot(6, ItemType.Weapon, 0.05),
                    new TierLoot(1, ItemType.Ability, 0.38),
                    new TierLoot(2, ItemType.Ability, 0.035),
                    new TierLoot(5, ItemType.Armor, 0.1),
                    new TierLoot(1, ItemType.Ring, 0.11),
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(6, ItemType.Armor, 0.05),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(2, ItemType.Ring, 0.03),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(5, ItemType.Ring, 0.02)))
            .AddLoot("LH Pot 2",
                new Threshold(0.0001,
                    new TierLoot(6, ItemType.Weapon, 0.05),
                    new TierLoot(1, ItemType.Ability, 0.38),
                    new TierLoot(2, ItemType.Ability, 0.035),
                    new TierLoot(5, ItemType.Armor, 0.1),
                    new TierLoot(1, ItemType.Ring, 0.11),
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(6, ItemType.Armor, 0.05),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04),
                    new TierLoot(2, ItemType.Ring, 0.03),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(5, ItemType.Ring, 0.02)))
            .AddLoot("LH Agonized Titan",
                new Threshold(0.0001,
                    new ItemLoot("TricksterST0", 0.025)))
            .AddLoot("LH Marble Defender",
                new Threshold(0.0001,
                    new ItemLoot("TricksterST1", 0.025)))
            .AddLoot("LH Marble Colossus",
                new Threshold(0.0001,
                    new ItemLoot("Schematic x1", 0.02)))
            .AddLoot("Encore Huntress",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1),
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03)))
            .AddLoot("Encore Trickster",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1),
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03)))
            .AddLoot("Puppet Wizard 2",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new ItemLoot("2SorcererST3", 0.0005)))
            .AddLoot("Puppet Knight 2",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new ItemLoot("2SorcererST3", 0.0005)))
            .AddLoot("Puppet Priest",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new ItemLoot("2SorcererST3", 0.0005)))
            .AddLoot("Puppet Priest 2",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(3, ItemType.Ring, 0.03),
                    new ItemLoot("2SorcererST3", 0.0005)))
            .AddLoot("Tezcacoatl the Great Basilisk",
                new Threshold(0.0001,
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Shield Rune", 0.002),
                    new ItemLoot("Potion of Defense", 0.0279),
                    new ItemLoot("Potion of Attack", 0.0917),
                    new ItemLoot("NinjaST0", 0.0015),
                    new ItemLoot("Tezcacoatl's Tail", 0.0005)))
            .AddLoot("El Dorado",
                new Threshold(0.0001,
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new TierLoot(5, ItemType.Ring, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Shield Rune", 0.002),
                    new ItemLoot("Potion of Mana", 0.1),
                    new ItemLoot("NinjaST1", 0.0015),
                    new ItemLoot("Sealed Crystal Skull", 0.0005)))
            .AddLoot("Bird Tribesman",
                new Threshold(0.0001,
                    new ItemLoot("NinjaST3", 0.0015),
                    new ItemLoot("Tlatoani's Shroud", 0.0005)))
            .AddLoot("Insect Tribesman",
                new Threshold(0.0001,
                    new ItemLoot("NinjaST3", 0.0015),
                    new ItemLoot("Tlatoani's Shroud", 0.0005)))
            .AddLoot("Demon Tribesman",
                new Threshold(0.0001,
                    new ItemLoot("NinjaST3", 0.0015),
                    new ItemLoot("Tlatoani's Shroud", 0.0005)))
            .AddLoot("Xolotl the Lightning God",
                new Threshold(0.0001,
                    new ItemLoot("Tincture of Attack", 0.02),
                    new ItemLoot("Effusion of Attack", 0.02),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new TierLoot(12, ItemType.Armor, 0.055),
                    new TierLoot(5, ItemType.Ring, 0.02),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Shield Rune", 0.002),
                    new ItemLoot("Potion of Life", 0.1),
                    new ItemLoot("Good Mask Spirit Pet Stone", 0.005),
                    new ItemLoot("Evil Mask Spirit Pet Stone", 0.005),
                    new ItemLoot("NinjaST2", 0.0015),
                    new ItemLoot("Penetrating Blast Spell", 0.0005)))
            .AddLoot("AsiaSouthEast",
                new Threshold(0.0001,
                    new ItemLoot("Regal Ring", 0.005)))
            .AddLoot("EH King Bee",
                new Threshold(0.0001,
                    new ItemLoot("Schematic x1", 0.02),
                    new TierLoot(13, ItemType.Weapon, 0.125),
                    new ItemLoot("Combcutter Kunai", 0.005),
                    new ItemLoot("Swarmlord's Sigil", 0.005)),
                new Threshold(0.01, new ItemLoot("Mark of the Killer Bee Queen", 1)))
            .AddLoot("EH Beekeeper",
                new Threshold(0.0001,
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(4, ItemType.Ring, 0.02),
                    new ItemLoot("Schematic x1", 0.02)))
            .AddLoot("EH Large Yellow Bee",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Large Yellow Bee Cloth", "Small Yellow Bee Cloth")))
            .AddLoot("EH Large Red Bee",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Large Red Bee Cloth", "Small Red Bee Cloth")))
            .AddLoot("EH Large Blue Bee",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Large Blue Bee Cloth", "Small Blue Bee Cloth")))
            .AddLoot("Tavern Snake Brawler",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Fire Water", "Cream Spirit", "Chardonnay", "Melon Liqueur", "Cabernet", "Vintage Port", "Sauvignon Blanc", "Muscat", "Rice Wine", "Shiraz")))
            .AddLoot("Tavern Skeleton Brawler",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Fire Water", "Cream Spirit", "Chardonnay", "Melon Liqueur", "Cabernet", "Vintage Port", "Sauvignon Blanc", "Muscat", "Rice Wine", "Shiraz")))
            .AddLoot("Tavern Sprite Brawler",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Fire Water", "Cream Spirit", "Chardonnay", "Melon Liqueur", "Cabernet", "Vintage Port", "Sauvignon Blanc", "Muscat", "Rice Wine", "Shiraz")))
            .AddLoot("Tavern Pirate Brawler",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Fire Water", "Cream Spirit", "Chardonnay", "Melon Liqueur", "Cabernet", "Vintage Port", "Sauvignon Blanc", "Muscat", "Rice Wine", "Shiraz")))
            .AddLoot("Tavern Demon Brawler Brute",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Fire Water", "Cream Spirit", "Chardonnay", "Melon Liqueur", "Cabernet", "Vintage Port", "Sauvignon Blanc", "Muscat", "Rice Wine", "Shiraz")))
            .AddLoot("Tavern Demon Brawler Mage",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Fire Water", "Cream Spirit", "Chardonnay", "Melon Liqueur", "Cabernet", "Vintage Port", "Sauvignon Blanc", "Muscat", "Rice Wine", "Shiraz")))
            .AddLoot("Tavern Robot Brawler",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Fire Water", "Cream Spirit", "Chardonnay", "Melon Liqueur", "Cabernet", "Vintage Port", "Sauvignon Blanc", "Muscat", "Rice Wine", "Shiraz")))
            .AddLoot("Tavern Barkeep Boss",
                new Threshold(0.0001,
                    new OneOfLoot(0.02, "Fire Water", "Cream Spirit", "Chardonnay", "Melon Liqueur", "Cabernet", "Vintage Port", "Sauvignon Blanc", "Muscat", "Rice Wine", "Shiraz")))
            .AddLoot("3D Square",
                new Threshold(0.0001,
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Sprite 2",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125)))
            .AddLoot("3D Elemental",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Cube God 2",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125)))
            .AddLoot("3D Cube Sprite 2",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125)))
            .AddLoot("3D Puzzle Cube",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Puzzle Mini",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Brain",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Archer 2",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125)))
            .AddLoot("3D Pythagorean",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Artificial 2",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125)))
            .AddLoot("3D Cubic Core",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Dice",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Dice Mini",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Tree",
                new Threshold(0.0001,
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Boss Head",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(12, ItemType.Armor, 0.055),
                    new ItemLoot("Blueprint_208", 0.005),
                    new ItemLoot("Blueprint_282", 0.005)))
            .AddLoot("3D Tesseract Goddess",
                new Threshold(0.0001,
                    new TierLoot(10, ItemType.Weapon, 0.02),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new TierLoot(5, ItemType.Ring, 0.02),
                    new ItemLoot("Blueprint_282", 0.005),
                    new ItemLoot("Blueprint_288", 0.005)))
            .AddLoot("DS Gulpord the Slime God",
                new Threshold(0.0001,
                    new ItemLoot("Turtle Egg", 0.05),
                    new ItemLoot("Turtle Pet Stone", 0.0038)))
            .AddLoot("Woodland Goblin",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(6, ItemType.Armor, 0.05)))
            .AddLoot("Woodland Goblin Mage",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(6, ItemType.Armor, 0.05)))
            .AddLoot("Wooland Armor Squirrel",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(6, ItemType.Armor, 0.05)))
            .AddLoot("Woodland Ultimate Squirrel",
                new Threshold(0.0001,
                    new TierLoot(8, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Ability, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04)))
            .AddLoot("LH Malus 2",
                new Threshold(0.0001,
                    new ItemLoot("3SorcererSTShard x15", 0.0833)))
            .AddLoot("LH Marble Colossus",
                new Threshold(0.0001,
                    new ItemLoot("3RogueSTShard x15", 0.0833)))
            .AddLoot("EH King Bee",
                new Threshold(0.0001,
                    new ItemLoot("3WarriorSTShard x15", 0.0833)))
            .AddLoot("EH QLB Yellow",
                new Threshold(0.0001,
                    new ItemLoot("EH Yellow Bee Armor", 0.0125)))
            .AddLoot("EH QLB Red",
                new Threshold(0.0001,
                    new ItemLoot("EH Red Bee Armor", 0.0125)))
            .AddLoot("EH QLB Blue",
                new Threshold(0.0001,
                    new ItemLoot("EH Blue Bee Armor", 0.0125)))
            .AddLoot("EH Beekeeper",
                new Threshold(0.0001,
                    new ItemLoot("3HuntressSTShard x15", 0.0833)))
            .AddLoot("EH Large Yellow Bee",
                new Threshold(0.0001,
                    new ItemLoot("EH Yellow Bee Armor", 0.0125)))
            .AddLoot("EH Large Red Bee",
                new Threshold(0.0001,
                    new ItemLoot("EH Red Bee Armor", 0.0125)))
            .AddLoot("EH Large Blue Bee",
                new Threshold(0.0001,
                    new ItemLoot("EH Blue Bee Armor", 0.0125)))
            .AddLoot("GC Crystal",
                new Threshold(0.0001,
                    new ItemLoot("2NinjaST2", 0.025),
                    new ItemLoot("2NinjaST3", 0.025)))
            .AddLoot("3D Red Cube",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005),
                    new ItemLoot("Ring of Cubed Wisdom", 0.002)))
            .AddLoot("3D Purple Cube",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005),
                    new ItemLoot("Ring of Cubed Wisdom", 0.002)))
            .AddLoot("3D Green Cube",
                new Threshold(0.0001,
                    new ItemLoot("tD Consumable", 0.125),
                    new ItemLoot("Blueprint_289", 0.005),
                    new ItemLoot("Ring of Cubed Wisdom", 0.002)))
            .AddLoot("3D Octahedron",
                new Threshold(0.0001,
                    new ItemLoot("Blueprint_289", 0.005)))
            .AddLoot("3D Built Block",
                new Threshold(0.0001,
                    new ItemLoot("Blueprint_289", 0.005)));
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
