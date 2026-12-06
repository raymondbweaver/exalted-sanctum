using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static ILootDef[] LairGodLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.1),
                new ItemLoot("Magic Potion", 0.1),
                new Threshold(0.000025,
                    new TierLoot(10, ItemType.Weapon, 0.04),
                    new TierLoot(10, ItemType.Armor, 0.04),
                    new TierLoot(5, ItemType.Ability, 0.03),
                    new TierLoot(5, ItemType.Ring, 0.03)
                    )
            };
        }

        private static ILootDef[] SeptaviusRows()
        {
            return new ILootDef[]
            {
                new Threshold(0.000025,
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(3, ItemType.Ability, 0.1),
                    new TierLoot(4, ItemType.Ability, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.03),
                    new TierLoot(7, ItemType.Armor, 0.1),
                    new TierLoot(8, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.05),
                    new TierLoot(4, ItemType.Ring, 0.025),
                    new ItemLoot("NecroST0", 0.01),
                    new ItemLoot("NecroST2", 0.01),
                    new ItemLoot("Sword of Light", 0.005),
                    new ItemLoot("Blueprint_279", 0.005)
                    )
            };
        }

        private _ LootDungeonsA = () => Behav()
            .AddLoot("Archdemon Malphas", new Threshold(0.01, new ItemLoot("Adamantine Ingot x1", 0.01)))
            .AddLoot("Malphas Hound", new ItemLoot("Health Potion", 0.1), new ItemLoot("Magic Potion", 0.1))

            .AddLoot("Oryx the Mad God 2",
                new Threshold(0.0001,
                    new TierLoot(10, ItemType.Armor, 0.08),
                    new TierLoot(6, ItemType.Ring, 0.03),
                    new ItemLoot("KnightST0", 0.01),
                    new ItemLoot("KnightST1", 0.01),
                    new ItemLoot("KnightST2", 0.01),
                    new ItemLoot("KnightST3", 0.01),
                    new ItemLoot("Tome of Holy Furor", 0.005)
                    ))
            .AddLoot("Henchman of Oryx",
                new Threshold(0.1,
                    new TierLoot(6, ItemType.Weapon, 0.05),
                    new TierLoot(4, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Armor, 0.05),
                    new TierLoot(7, ItemType.Weapon, 0.02),
                    new TierLoot(3, ItemType.Ability, 0.02),
                    new TierLoot(6, ItemType.Armor, 0.02),
                    new TierLoot(3, ItemType.Ring, 0.02),
                    new TierLoot(3, ItemType.Potion, 0.05)
                    ))
            .AddLoot("Monstrosity of Oryx", new Threshold(0.1, new TierLoot(3, ItemType.Potion, 0.05)))
            .AddLoot("Vintner of Oryx", new Threshold(0.1, new TierLoot(3, ItemType.Potion, 0.05)))
            .AddLoot("Aberrant of Oryx", new Threshold(0.1, new TierLoot(3, ItemType.Potion, 0.05)))
            .AddLoot("Abomination of Oryx", new Threshold(0.1, new TierLoot(3, ItemType.Potion, 0.05)))

            .AddLoot("DWD Admiral", DeadwaterEliteRows())
            .AddLoot("DWD Captain", DeadwaterEliteRows())
            .AddLoot("DWD Lieutenant", DeadwaterEliteRows())
            .AddLoot("DWD Mr Krabs", new Threshold(0.01, new ItemLoot("Calamity Crab Pet Stone", 0.002)))
            .AddLoot("DWD Mini Krabs",
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Dexterity", 0.3),
                    new ItemLoot("Greater Potion of Speed", 0.3),
                    new ItemLoot("Potion of Life", 0.1),
                    new ItemLoot("Calamity Crab Pet Stone", 0.002),
                    new ItemLoot("2WarriorST0", 0.01),
                    new ItemLoot("2WarriorST1", 0.01),
                    new ItemLoot("Pirate King's Cutlass", 0.005),
                    new ItemLoot("Wavecrest Concertina", 0.005),
                    new ItemLoot("Big Berdtha", 0.005)
                    ))

            .AddLoot("Mama Megamoth", new Threshold(0.01, new OneTierLoot(1, ItemType.Ability)))

            .AddLoot("Heroic UDL Dropper",
                new Threshold(0.000025,
                    new ItemLoot("Spectral Arrowhead x1", 0.01),
                    new ItemLoot("Blueprint_287", 0.005)
                    ))
            .AddLoot("Heroic UDL Dropper", SeptaviusRows())
            .AddLoot("Heroic Lair Spectral Skeleton",
                new Threshold(0.000025,
                    new ItemLoot("Greater Potion of Wisdom", 0.3),
                    new ItemLoot("Blueprint_277", 0.005)
                    ))
            .AddLoot("Heroic Lair Spectral Skeleton", SeptaviusRows())
            .AddLoot("HUDL Ghost God", LairGodLoot())
            .AddLoot("HUDL Spectre God", LairGodLoot())
            .AddLoot("HUDL Phantom God", LairGodLoot())
            .AddLoot("HUDL Wraith", LairGodLoot())
            .AddLoot("HUDL Giant Bat", LairGodLoot())
            .AddLoot("HUDL Construct Colossus", LairGodLoot())
            .AddLoot("HUDL Hulking Mummy", LairGodLoot())
            .AddLoot("HUDL Skeletal Magistrate", LairGodLoot())
            .AddLoot("HUDL Brown Slime", LairGodLoot())
            .AddLoot("HUDL Black Slime", LairGodLoot())
            .AddLoot("HUDL Living Armor", LairGodLoot())
            .AddLoot("HUDL Living Armor", new ItemLoot("Potion of Wisdom", 0.05))
            .AddLoot("UDL Living Skeleton",
                new Threshold(0.1,
                    new TierLoot(6, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Armor, 0.05),
                    new TierLoot(7, ItemType.Weapon, 0.02),
                    new TierLoot(3, ItemType.Ability, 0.02),
                    new TierLoot(6, ItemType.Armor, 0.02),
                    new TierLoot(7, ItemType.Armor, 0.02),
                    new TierLoot(3, ItemType.Ring, 0.02)
                    ))

            .AddLoot("TH Queen Bee", new Threshold(0.01, new TierLoot(6, ItemType.Armor, 0.05), new ItemLoot("Bee Pet Stone", 0.002)))
            .AddLoot("TH Fat Bees", new TierLoot(2, ItemType.Armor, 0.02))
            .AddLoot("TH Fat Bees 2", new TierLoot(2, ItemType.Armor, 0.02))
            .AddLoot("TH Red Fat Bees", new TierLoot(5, ItemType.Weapon, 0.01))
            .AddLoot("TH Red Fat Bees 2", new TierLoot(5, ItemType.Weapon, 0.01))

            .AddLoot("MW Itani", GreaterFairyRows())
            .AddLoot("MW Eendi", GreaterFairyRows())
            .AddLoot("MW Oeti", GreaterFairyRows())
            .AddLoot("MW Queq", GreaterFairyRows())
            .AddLoot("MW Rayr", GreaterFairyRows())
            .AddLoot("MW Darq", GreaterFairyRows())
            .AddLoot("MW Idrae", GreaterFairyRows())
            .AddLoot("MW Oshyu", GreaterFairyRows())
            .AddLoot("MW Iri", GreaterFairyRows())
            .AddLoot("MW Vorv", GreaterFairyRows())
            .AddLoot("MW Utanu", GreaterFairyRows())
            .AddLoot("MW Urake", GreaterFairyRows())
            .AddLoot("MW Oalei", GreaterFairyRows())
            .AddLoot("MW Eashy", GreaterFairyRows());

        private static ILootDef[] DeadwaterEliteRows()
        {
            return new ILootDef[]
            {
                new Threshold(0.1,
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(8, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ability, 0.03)
                    )
            };
        }

        private static ILootDef[] GreaterFairyRows()
        {
            return new ILootDef[]
            {
                new ItemLoot("Fairy Dust", 0.1),
                new TierLoot(2, ItemType.Ability, 0.03),
                new TierLoot(3, ItemType.Ability, 0.02),
                new TierLoot(2, ItemType.Ring, 0.03),
                new TierLoot(3, ItemType.Ring, 0.02)
            };
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
