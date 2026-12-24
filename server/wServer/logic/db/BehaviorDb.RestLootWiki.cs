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
                    new ItemLoot("Demon Frog Pet Stone", 0.002)))
            .AddLoot("Crystal Boomer",
                new Threshold(0.0001,
                    new ItemLoot("2NinjaST2", 0.025),
                    new ItemLoot("2NinjaST3", 0.025)))
            .AddLoot("Crystal Charger",
                new Threshold(0.0001,
                    new ItemLoot("2NinjaST2", 0.025),
                    new ItemLoot("2NinjaST3", 0.025)))
            .AddLoot("Crystal Shrieker",
                new Threshold(0.0001,
                    new ItemLoot("2NinjaST2", 0.025),
                    new ItemLoot("2NinjaST3", 0.025)))
            .AddLoot("Crystal Splitter",
                new Threshold(0.0001,
                    new ItemLoot("2NinjaST2", 0.025),
                    new ItemLoot("2NinjaST3", 0.025)))
            .AddLoot("Crystal Watcher",
                new Threshold(0.0001,
                    new ItemLoot("2NinjaST2", 0.025),
                    new ItemLoot("2NinjaST3", 0.025)))
            .AddLoot("F.E.R.A.L.",
                new Threshold(0.0001,
                    new ItemLoot("Blizzard Pet Stone", 0.005)))
            .AddLoot("FR Boss",
                new Threshold(0.0001,
                    new ItemLoot("Snowball x 1", 0.035),
                    new OneOfLoot(0.023, "Cranberry Punch", "Gluhwein", "Grog"),
                    new OneOfLoot(0.0343, "Mistletoe", "Candy Cane", "Blue Ice Candy", "Egg Nog", "Figgy Pudding", "Frost Cake", "Fruitcake", "Santa's Sleigh"),
                    new ItemLoot("Snowflake Generator", 0.023),
                    new OneOfLoot(0.01, "Advent Seal", "Cloak of Winter", "Coalbearing Quiver", "Greedsnatcher Trap", "Holly Poison", "Ilex Star", "Mace of the North Pole", "Nativity Tome", "Ornamental Prism", "Oryxmas Carol", "Pathfinder's Helm", "Peppermint Wakizashi", "Resounding Shield", "Scepter of Sainthood", "Sigil of the Reindeer", "Skull of Krampus", "Snowbound Orb", "Snowman's Sheath", "Vigil Spell"),
                    new OneOfLoot(0.01, "Frost Drake Hide Armor", "Frost Elementalist Robe", "Frost Citadel Armor")))
            .AddLoot("FR God",
                new Threshold(0.0001,
                    new ItemLoot("Snowball x 1", 0.035),
                    new ItemLoot("Potion of Defense", 0.0306)))
            .AddLoot("Heroic Ghost Mage of Septavius",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Heroic Ghost Rogue of Septavius",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Heroic Ghost Warrior of Septavius",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Heroic Lair Ghost Archer",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Heroic Lair Ghost Knight",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Heroic Lair Ghost Mage",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Heroic Lair Ghost Paladin",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Heroic Lair Ghost Rogue",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Heroic Lair Ghost Warrior",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Heroic Malphas Protector",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Shatters Hollow Brigand",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Vest of Abandoned Shadows", 0.0019)))
            .AddLoot("Shatters Hollow Gypsy",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Mantle of the Monarchy", 0.005)))
            .AddLoot("Shatters Hollow Huntsman",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Vest of Abandoned Shadows", 0.0019)))
            .AddLoot("Shatters Hollow Importer",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Vest of Abandoned Shadows", 0.0019)))
            .AddLoot("Shatters Hollow Mason",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Royal Guard's Cuirass", 0.005)))
            .AddLoot("Shatters Hollow Oracle",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Mantle of the Monarchy", 0.005)))
            .AddLoot("Shatters Hollow Peasant",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Vest of Abandoned Shadows", 0.0019)))
            .AddLoot("Shatters Hollow Serf",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Vest of Abandoned Shadows", 0.0019)))
            .AddLoot("Shatters Hollow Smith",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Royal Guard's Cuirass", 0.005)))
            .AddLoot("Shatters Hollow Tracker",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Vest of Abandoned Shadows", 0.0019)))
            .AddLoot("Shatters Hollow Trader",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("Vest of Abandoned Shadows", 0.0019)))
            .AddLoot("Shatters Stone Gargoyle",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("2PaladinST0", 0.005),
                    new ItemLoot("Royal Guard's Cuirass", 0.005)))
            .AddLoot("Shatters Stone Ranger",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("2PaladinST3", 0.0032),
                    new ItemLoot("Vest of Abandoned Shadows", 0.0019)))
            .AddLoot("Shatters Stone Warrior",
                new Threshold(0.0001,
                    new ItemLoot("Herbal Tincture", 0.02),
                    new ItemLoot("2PaladinST2", 0.005),
                    new ItemLoot("Royal Guard's Cuirass", 0.005)))
            .AddLoot("Shatters Village Switch",
                new Threshold(0.0001,
                    new ItemLoot("The Forgotten Ring", 0.0019)))
            .AddLoot("mc",
                new Threshold(0.0001,
                    new ItemLoot("3BardSTToken", 0.0833),
                    new ItemLoot("Crystal Cobra Pet Stone", 0.0167)));
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
