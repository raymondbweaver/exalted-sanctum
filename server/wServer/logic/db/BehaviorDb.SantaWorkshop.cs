using wServer.logic.behaviors;
using wServer.logic.loot;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static ILootDef[] SwTutorialLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Snowball x 1", 0.44), new ItemLoot("Mystery Stat Pot", 0.17), new ItemLoot("Ice Castle 5", 0.11),
                new ItemLoot("Snowflake Item", 0.11), new ItemLoot("Frost Cake", 0.06)
            };
        }

        private static ILootDef[] SwRoom1Loot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Snowflake Item", 0.054), new ItemLoot("Ice Castle 5", 0.051), new ItemLoot("Blue Ice Candy", 0.047),
                new ItemLoot("Figgy Pudding", 0.047), new ItemLoot("Santa's Sleigh", 0.043), new ItemLoot("Snowball x 1", 0.035),
                new ItemLoot("Mistletoe", 0.031), new ItemLoot("Fruitcake", 0.027), new ItemLoot("Egg Nog", 0.027),
                new ItemLoot("Candy Cane", 0.023), new ItemLoot("Frost Cake", 0.012),
                new TierLoot(7, ItemType.Weapon, 0.023), new TierLoot(6, ItemType.Armor, 0.012), new TierLoot(7, ItemType.Armor, 0.012),
                new TierLoot(3, ItemType.Ability, 0.016), new TierLoot(3, ItemType.Ring, 0.012), new ItemLoot("Potion of Wisdom", 0.008)
            };
        }

        private static ILootDef[] SwRoom2Loot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Frost Cake", 0.060), new ItemLoot("Candy Cane", 0.046), new ItemLoot("Egg Nog", 0.041),
                new ItemLoot("Snowball x 1", 0.032), new ItemLoot("Santa's Sleigh", 0.032), new ItemLoot("Snowflake Item", 0.028),
                new ItemLoot("Figgy Pudding", 0.023), new ItemLoot("Blue Ice Candy", 0.018), new ItemLoot("Ice Castle 5", 0.018),
                new ItemLoot("Mistletoe", 0.009), new ItemLoot("Fruitcake", 0.009),
                new ItemLoot("Potion of Speed", 0.018), new ItemLoot("Potion of Dexterity", 0.005),
                new TierLoot(8, ItemType.Weapon, 0.018), new TierLoot(7, ItemType.Armor, 0.018), new TierLoot(4, ItemType.Ability, 0.028),
                new TierLoot(4, ItemType.Ring, 0.023)
            };
        }

        private static ILootDef[] SwRoom3Loot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Potion of Defense", 0.045), new ItemLoot("Potion of Attack", 0.022), new TierLoot(5, ItemType.Ring, 0.022),
                new ItemLoot("Agateclaw Dagger", 0.011)
            };
        }

        private _ SantaWorkshop = () => Behav()
            .Init("SW Gift Small TutoT1R1", new State(), SwTutorialLoot())
            .Init("SW Gift Medium TutoT2R1", new State(), SwTutorialLoot())
            .Init("SW Gift Large TutoT3R1", new State(), SwTutorialLoot())
            .Init("SW Gift Small TutoT1R2", new State(), SwTutorialLoot())
            .Init("SW Gift Medium TutoT2R2", new State(), SwTutorialLoot())
            .Init("SW Gift Large TutoT3R2", new State(), SwTutorialLoot())
            .Init("SW Gift Small TutoT1R3", new State(), SwTutorialLoot())
            .Init("SW Gift Medium TutoT2R3", new State(), SwTutorialLoot())
            .Init("SW Gift Large TutoT3R3", new State(), SwTutorialLoot())
            .Init("SW Gift Small R1T1", new State(), SwRoom1Loot())
            .Init("SW Gift Medium R1T2", new State(), SwRoom1Loot())
            .Init("SW Gift Large R1T3 RedYellow", new State(), SwRoom1Loot())
            .Init("SW Gift Large R1T3 BlueWhite", new State(), SwRoom1Loot())
            .Init("SW Gift Large R1T3 WhiteGreen", new State(), SwRoom1Loot())
            .Init("SW Gift Large R1T3 GreenRed", new State(), SwRoom1Loot())
            .Init("SW Gift Large R1T3 YellowGreen", new State(), SwRoom1Loot())
            .Init("SW Gift Large R1T3 RedWhite", new State(), SwRoom1Loot())
            .Init("SW Gift Small R2T1", new State(), SwRoom2Loot())
            .Init("SW Gift Medium R2T2", new State(), SwRoom2Loot())
            .Init("SW Gift Large R2T3 RedYellow", new State(), SwRoom2Loot())
            .Init("SW Gift Large R2T3 BlueWhite", new State(), SwRoom2Loot())
            .Init("SW Gift Large R2T3 WhiteGreen", new State(), SwRoom2Loot())
            .Init("SW Gift Large R2T3 GreenRed", new State(), SwRoom2Loot())
            .Init("SW Gift Large R2T3 YellowGreen", new State(), SwRoom2Loot())
            .Init("SW Gift Large R2T3 RedWhite", new State(), SwRoom2Loot())
            .Init("SW Gift Small R3T1", new State(), SwRoom3Loot())
            .Init("SW Gift Medium R3T2", new State(), SwRoom3Loot())
            .Init("SW Gift Large R3T3 RedYellow", new State(), SwRoom3Loot())
            .Init("SW Gift Large R3T3 BlueWhite", new State(), SwRoom3Loot())
            .Init("SW Gift Large R3T3 WhiteGreen", new State(), SwRoom3Loot())
            .Init("SW Gift Large R3T3 GreenRed", new State(), SwRoom3Loot())
            .Init("SW Gift Large R3T3 YellowGreen", new State(), SwRoom3Loot())
            .Init("SW Gift Large R3T3 RedWhite", new State(), SwRoom3Loot())
            .Init("SW Gift Boss", new State(), SwRoom3Loot())
            .Init("Strange Voice",
                new State(
                    new Prioritize(
                        new StayCloseToSpawn(0.77, 5),
                        new Wander(0.77)
                        )
                    )
            );
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
