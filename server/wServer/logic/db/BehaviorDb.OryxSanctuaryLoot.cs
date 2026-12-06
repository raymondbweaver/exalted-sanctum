using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ OryxSanctuaryLoot = () => Behav()
            .AddLoot("O3B Boss",
                new MostDamagers(1,
                    new ItemLoot("Greater Potion of Life", 1),
                    new ItemLoot("Greater Potion of Mana", 1)
                    ),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Life", 0.25),
                    new ItemLoot("Greater Potion of Mana", 0.25),
                    new TierLoot(13, ItemType.Weapon, 0.25),
                    new TierLoot(13, ItemType.Armor, 0.25),
                    new TierLoot(6, ItemType.Ability, 0.2),
                    new TierLoot(6, ItemType.Ring, 0.2),
                    new ItemLoot("3KnightSTShard x15", 0.05),
                    new ItemLoot("Enforcer", 0.02),
                    new ItemLoot("Ballistic Star", 0.02),
                    new ItemLoot("Centaur's Shielding", 0.02),
                    new ItemLoot("Battalion Banner", 0.02),
                    new ItemLoot("Blueprint_68", 0.02),
                    new ItemLoot("Blueprint_69", 0.02),
                    new ItemLoot("Blueprint_70", 0.02),
                    new ItemLoot("Blueprint_71", 0.02),
                    new ItemLoot("Large Beisa Cloth", 0.02),
                    new ItemLoot("Small Beisa Cloth", 0.02),
                    new ItemLoot("Large Beisa Symbol Cloth", 0.02),
                    new ItemLoot("Small Beisa Symbol Cloth", 0.02)
                    )
            )
            .AddLoot("O3C Boss",
                new MostDamagers(1,
                    new ItemLoot("Greater Potion of Life", 1),
                    new ItemLoot("Greater Potion of Mana", 1)
                    ),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Life", 0.25),
                    new ItemLoot("Greater Potion of Mana", 0.25),
                    new TierLoot(13, ItemType.Weapon, 0.25),
                    new TierLoot(13, ItemType.Armor, 0.25),
                    new TierLoot(6, ItemType.Ability, 0.2),
                    new TierLoot(6, ItemType.Ring, 0.2),
                    new ItemLoot("3KnightSTShard x15", 0.05),
                    new ItemLoot("Superior", 0.02),
                    new ItemLoot("Genesis Spell", 0.02),
                    new ItemLoot("Diplomatic Robe", 0.02),
                    new ItemLoot("Chancellor's Cranium", 0.02),
                    new ItemLoot("Blueprint_64", 0.02),
                    new ItemLoot("Blueprint_65", 0.02),
                    new ItemLoot("Blueprint_66", 0.02),
                    new ItemLoot("Blueprint_67", 0.02),
                    new ItemLoot("Large Dammah Cloth", 0.02),
                    new ItemLoot("Small Dammah Cloth", 0.02),
                    new ItemLoot("Large Dammah Symbol Cloth", 0.02),
                    new ItemLoot("Small Dammah Symbol Cloth", 0.02)
                    )
            )
            .AddLoot("Archbishop Leucoryx",
                new MostDamagers(1,
                    new ItemLoot("Greater Potion of Life", 1),
                    new ItemLoot("Greater Potion of Mana", 1)
                    ),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Life", 0.25),
                    new ItemLoot("Greater Potion of Mana", 0.25),
                    new TierLoot(13, ItemType.Weapon, 0.25),
                    new TierLoot(13, ItemType.Armor, 0.25),
                    new TierLoot(6, ItemType.Ability, 0.2),
                    new TierLoot(6, ItemType.Ring, 0.2),
                    new ItemLoot("3NecroSTShard x15", 0.05),
                    new ItemLoot("Lumiaire", 0.02),
                    new ItemLoot("Chaotic Scripture", 0.02),
                    new ItemLoot("Vesture of Duality", 0.02),
                    new ItemLoot("Divine Coronation", 0.02),
                    new ItemLoot("Blueprint_60", 0.02),
                    new ItemLoot("Blueprint_61", 0.02),
                    new ItemLoot("Blueprint_62", 0.02),
                    new ItemLoot("Blueprint_63", 0.02),
                    new ItemLoot("Large Leucoryx Cloth", 0.02),
                    new ItemLoot("Small Leucoryx Cloth", 0.02),
                    new ItemLoot("Large Leucoryx Symbol Cloth", 0.02),
                    new ItemLoot("Small Leucoryx Symbol Cloth", 0.02)
                    )
            )
            .AddLoot("Treasurer Gemsbok",
                new MostDamagers(1,
                    new ItemLoot("Greater Potion of Life", 1),
                    new ItemLoot("Greater Potion of Mana", 1)
                    ),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Life", 0.25),
                    new ItemLoot("Greater Potion of Mana", 0.25),
                    new TierLoot(13, ItemType.Weapon, 0.25),
                    new TierLoot(13, ItemType.Armor, 0.25),
                    new TierLoot(6, ItemType.Ability, 0.2),
                    new TierLoot(6, ItemType.Ring, 0.2),
                    new ItemLoot("3NecroSTShard x15", 0.05),
                    new ItemLoot("Avarice", 0.02),
                    new ItemLoot("Gambler's Fate", 0.02),
                    new ItemLoot("Turncoat Cape", 0.02),
                    new ItemLoot("Collector's Monocle", 0.02),
                    new ItemLoot("Blueprint_56", 0.02),
                    new ItemLoot("Blueprint_57", 0.02),
                    new ItemLoot("Blueprint_58", 0.02),
                    new ItemLoot("Blueprint_59", 0.02),
                    new ItemLoot("Large Gemsbok Cloth", 0.02),
                    new ItemLoot("Small Gemsbok Cloth", 0.02),
                    new ItemLoot("Large Gemsbok Symbol Cloth", 0.02),
                    new ItemLoot("Small Gemsbok Symbol Cloth", 0.02)
                    )
            )
            .AddLoot("Oryx Minister", SanctuaryRoomLoot("BardST0"))
            .AddLoot("Oryx Ambassador", SanctuaryRoomLoot("BardST0"))
            .AddLoot("Oryx Judge", SanctuaryRoomLoot("BardST0"))
            .AddLoot("Oryx Officer", SanctuaryRoomLoot("BardST1"))
            .AddLoot("Oryx Sergeant", SanctuaryRoomLoot("BardST1"))
            .AddLoot("Oryx Major", SanctuaryRoomLoot("BardST1"))
            .AddLoot("Oryx Deacon", SanctuaryRoomLoot("BardST2"))
            .AddLoot("Oryx Cleric", SanctuaryRoomLoot("BardST2"))
            .AddLoot("Oryx Cardinal", SanctuaryRoomLoot("BardST2"))
            .AddLoot("Oryx Noble", SanctuaryRoomLoot("BardST3"))
            .AddLoot("Oryx Aristocrat", SanctuaryRoomLoot("BardST3"))
            .AddLoot("Oryx Patrician", SanctuaryRoomLoot("BardST3"))
            .AddLoot("Oryx the Mad God 3",
                new GuaranteedLoot(2, 0.01, 0, new ItemLoot("Ancient Schematic x1", 1)),
                new GuaranteedLoot(1, 0.01, 0.25, new OneTierLoot(14, ItemType.Weapon)),
                new GuaranteedLoot(1, 0.01, 0.2, new OneTierLoot(7, ItemType.Ability)),
                new GuaranteedLoot(1, 0.01, 0.25, new OneTierLoot(14, ItemType.Armor)),
                new GuaranteedLoot(1, 0.01, 0.2, new OneTierLoot(7, ItemType.Ring)),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Life", 1),
                    new ItemLoot("Greater Potion of Mana", 1),
                    new ItemLoot("Greater Potion of Life", 0.25),
                    new ItemLoot("Greater Potion of Mana", 0.25),
                    new ItemLoot("3MysticSTShard x15", 0.05),
                    new ItemLoot("Divinity", 0.02),
                    new ItemLoot("Oryx's Escutcheon", 0.02),
                    new ItemLoot("Gladiator Guard", 0.02),
                    new ItemLoot("Exalted God's Horn", 0.02),
                    new ItemLoot("Blueprint_1", 0.02),
                    new ItemLoot("Blueprint_2", 0.02),
                    new ItemLoot("Blueprint_3", 0.02),
                    new ItemLoot("Blueprint_4", 0.02),
                    new ItemLoot("Large Exalted Oryx Cloth", 0.02),
                    new ItemLoot("Small Exalted Oryx Cloth", 0.02),
                    new ItemLoot("Large Exalted Oryx Symbol Cloth", 0.02),
                    new ItemLoot("Small Exalted Oryx Symbol Cloth", 0.02)
                    )
            );

        private static ILootDef SanctuaryRoomLoot(string bardPiece)
        {
            return new Threshold(0.01,
                new ItemLoot("Tincture of Fear", 0.02),
                new ItemLoot("Tincture of Courage", 0.02),
                new ItemLoot("Fire Water", 0.02),
                new ItemLoot("Cream Spirit", 0.02),
                new ItemLoot("Chardonnay", 0.02),
                new ItemLoot("Melon Liqueur", 0.02),
                new ItemLoot("Cabernet", 0.02),
                new ItemLoot("Vintage Port", 0.02),
                new ItemLoot("Sauvignon Blanc", 0.02),
                new ItemLoot("Muscat", 0.02),
                new ItemLoot("Rice Wine", 0.02),
                new ItemLoot("Shiraz", 0.02),
                new ItemLoot("Large Sanctuary Cloth", 0.02),
                new ItemLoot("Small Sanctuary Cloth", 0.02),
                new ItemLoot("Large Steel Cloth", 0.02),
                new ItemLoot("Small Steel Cloth", 0.02),
                new ItemLoot("Large Plate Cloth", 0.02),
                new ItemLoot("Small Plate Cloth", 0.02),
                new ItemLoot(bardPiece, 0.02));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
