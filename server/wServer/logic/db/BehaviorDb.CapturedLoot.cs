using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ CapturedLoot = () => Behav()
            .AddLoot("3D Archer 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("3D Artificial 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1),
                    new TierLoot(5, ItemType.Ring, 0.02),
                    new TierLoot(10, ItemType.Armor, 0.02)))
            .AddLoot("3D Blaster 2",
                new Threshold(0.0001,
                    new TierLoot(4, ItemType.Ability, 0.04),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1),
                    new TierLoot(9, ItemType.Weapon, 0.04),
                    new TierLoot(4, ItemType.Ring, 0.02)))
            .AddLoot("3D Built Block",
                new Threshold(0.0001,
                    new ItemLoot("Potion of Vitality", 0.0167)))
            .AddLoot("3D Cube God 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("3D Cube Sprite 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("3D Defender 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("3D Matriarch 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("3D Mimic",
                new Threshold(0.0001,
                    new TierLoot(11, ItemType.Armor, 0.045),
                    new TierLoot(10, ItemType.Armor, 0.02)))
            .AddLoot("3D Overseer 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1)))
            .AddLoot("3D Paladin 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("3D Rectangular Prism",
                new Threshold(0.0001,
                    new ItemLoot("2NecroST3", 0.004)))
            .AddLoot("3D Rogue 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("3D Sprite 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("3D Trickster 2",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Basilisk",
                new Threshold(0.0001,
                    new TierLoot(5, ItemType.Armor, 0.1)))
            .AddLoot("Beacon Guardian Dead Church Minion",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("City Djinn",
                new Threshold(0.0001,
                    new ItemLoot("Potion of Speed", 0.018)))
            .AddLoot("City Medusa",
                new Threshold(0.0001,
                    new ItemLoot("Potion of Speed", 0.018)))
            .AddLoot("City Paper Bot",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Armor, 0.04),
                    new TierLoot(8, ItemType.Armor, 0.04)))
            .AddLoot("City Steel Bot",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Armor, 0.04)))
            .AddLoot("Dead Church Bat",
                new Threshold(0.0001,
                    new TierLoot(6, ItemType.Armor, 0.05),
                    new ItemLoot("Potion of Wisdom", 0.02),
                    new TierLoot(7, ItemType.Armor, 0.04)))
            .AddLoot("Dead Church Skeleton",
                new Threshold(0.0001,
                    new TierLoot(6, ItemType.Weapon, 0.05),
                    new TierLoot(6, ItemType.Armor, 0.05),
                    new TierLoot(8, ItemType.Armor, 0.04)))
            .AddLoot("Dr Terrible Escaped Experiment",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1)))
            .AddLoot("Enforcer Bot 3000",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Escaped Experiment",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Hallows Ghost God",
                new Threshold(0.0001,
                    new ItemLoot("Potion of Wisdom", 0.02)))
            .AddLoot("Haunted Cemetery Boss Troll",
                new Threshold(0.0001,
                    new TierLoot(9, ItemType.Armor, 0.03)))
            .AddLoot("Haunted Cemetery Graves Large Mummy",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Weapon, 0.04)))
            .AddLoot("Infernal Malphas Hound",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Lair Big Black Slime",
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Lair Construct Giant",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Lair Construct Titan",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Lair Reaper",
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Lair White Spectre",
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Library Maggot",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("MW Sek",
                new Threshold(0.0001,
                    new ItemLoot("Fairy Dust", 0.1)))
            .AddLoot("Mini Bot",
                new Threshold(0.0001,
                    new TierLoot(7, ItemType.Armor, 0.04)))
            .AddLoot("New Pentaract Eye",
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Oryxmas Presents Golem",
                new Threshold(0.0001,
                    new ItemLoot("Potion of Wisdom", 0.02)))
            .AddLoot("Rampage Cyborg",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Resurrected Corpse",
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("Sprite Forest Child",
                new Threshold(0.0001,
                    new TierLoot(6, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.03)))
            .AddLoot("Treasure Enemy",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1)))
            .AddLoot("pD Bows",
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("pD Daggers",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("pD Pterasite Bomb",
                new Threshold(0.0001,
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("pD Staves",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)))
            .AddLoot("pD Swords",
                new Threshold(0.0001,
                    new ItemLoot("Health Potion", 0.1),
                    new ItemLoot("Magic Potion", 0.1)));
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
