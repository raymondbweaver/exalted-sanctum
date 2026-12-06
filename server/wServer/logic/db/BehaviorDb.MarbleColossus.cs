using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double PillarShare = 0.21;

        private _ MarbleColossus = () => Behav()
            .Init("LH Marble Defender",
                new State(new MarbleDefenderFight(), new HeroicHealthScale(BossShare), new MarbleDefenderDeath()),
                new Threshold(0.0001,
                    new OneOfLoot(0.5, "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Dexterity", "Potion of Vitality",
                        "Potion of Wisdom")))
            .Init("LH Marble Colossus",
                new State(new MarbleColossusFight(), new HeroicHealthScale(BossShare), new MarbleColossusDeath()),
                new Threshold(0.0001,
                    new ItemLoot("Potion of Attack", 1),
                    new ItemLoot("Potion of Defense", 1),
                    new ItemLoot("Potion of Mana", 0.5),
                    new ItemLoot("Potion of Life", 0.15),
                    new ItemLoot("Helmet Rune", 0.05),
                    new TierLoot(12, ItemType.Weapon, 0.1),
                    new TierLoot(13, ItemType.Weapon, 0.05),
                    new TierLoot(13, ItemType.Armor, 0.05),
                    new ItemLoot("Sword of the Colossus", 0.01),
                    new ItemLoot("Marble Seal", 0.01),
                    new ItemLoot("Breastplate of New Life", 0.01),
                    new ItemLoot("Magical Lodestone", 0.01),
                    new ItemLoot("Blueprint_145", 0.005),
                    new ItemLoot("Blueprint_146", 0.005),
                    new ItemLoot("Blueprint_72", 0.005),
                    new ItemLoot("Blueprint_73", 0.005)))
            .Init("LH Colossus Pillar", new State(new ColossusPillar(), new HeroicHealthScale(PillarShare)))
            .Init("LH Colossus Rock 1", new State(new PopRock()))
            .Init("LH Colossus Rock 2", new State(new PopRock()))
            .Init("LH Colossus Rock 3", new State(new PopRock()))
            .Init("LH Colossus Rock 4", new State(new PopRock()))
            .Init("LH Colossus Rock 5", new State(new PopRock()))
            .Init("LH Colossus Rock 6", new State(new PopRock()))
            .Init("LH Colossus Rock 7", new State(new PopRock()))
            .Init("LH Colossus Rock 8", new State(new PopRock()))
            .Init("LH Colossus Rock 9", new State(new PopRock()))
            .Init("LH Colossus Rock 10", new State(new ColouredRock()))
            .Init("LH Colossus Rock 11", new State(new ColouredRock()))
            .Init("LH Colossus Rock 12", new State(new ColouredRock()))
            .Init("LH Colossus Rock 13", new State(new ColouredRock()))
            .Init("LH Colossus Rock 14", new State(new ColouredRock()))
            .Init("LH Marble Core 1", new State(new MarbleCore(), new HeroicHealthScale(BossShare)))
            .Init("LH Marble Core 2", new State(new MarbleCore(), new HeroicHealthScale(BossShare)))
            .Init("LH Marble Core 3", new State(new MarbleCore(), new HeroicHealthScale(BossShare)))
            .Init("LH Marble Core 4", new State(new MarbleCore(), new HeroicHealthScale(BossShare)))
            .Init("LH Marble Core 5", new State(new MarbleCore(), new HeroicHealthScale(BossShare)))
            .Init("LH Marble Core 6", new State(new MarbleCore(), new HeroicHealthScale(BossShare)))
            .Init("LH Marble Core 7", new State(new MarbleCore(), new HeroicHealthScale(BossShare)))
            .Init("LH Marble Core 8", new State(new MarbleCore(), new HeroicHealthScale(BossShare)));
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
