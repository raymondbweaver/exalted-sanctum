using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ BelladonnaGarden = () => Behav()
            .Init("vlntns Botany Bella",
                new State(
                    new BelladonnaFight(),
                    new HeroicHealthScale(BossShare),
                    new BellaFell(),
                    new SpawnOnDeath("Realm Portal", 1.0)
                ),
                new Threshold(0.01,
                    new OneOfLoot(0.1, "Heartfind Dagger", "Cupid's Bow", "Staff of Adoration", "Wand of Budding Romance", "Vinesword",
                        "Diamond Bladed Katana"),
                    new OneOfLoot(0.1, "Heart Jewel Blades", "Anteros Longbow", "Love Heart Spellblade", "Morning Star Of Sweet Miracles",
                        "Lovestruck Yoyo", "Sweetheart Taichi"),
                    new OneOfLoot(1, "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Dexterity", "Potion of Vitality",
                        "Potion of Wisdom"),
                    new OneOfLoot(0.02, "Mystery Cloth (Large)", "Mystery Cloth (Small)"),
                    new OneOfLoot(0.015, "Mystery Dye (Clothing)", "Mystery Dye (Accessory)"),
                    new OneOfLoot(0.01, "Bashing Bride Skin", "Eligible Bachelor Skin", "Heartseeker Huntress Skin", "Little Prince Rogue Skin",
                        "Sunflower Archer Skin"),
                    new OneOfLoot(0.01, "Little Fox Pet Stone", "Sprout Slime Pet Stone", "Mini 'Odonna Pet Stone"),
                    new ItemLoot("Perennial Cranium", 0.005),
                    new ItemLoot("Hanagasaku", 0.005)
                )
            )
            .Init("Bella Seed", new State(new HeroicHealthScale(MinionShare)))
            .Init("vlntns Bella Bud 1", new State(new HeroicHealthScale(MinionShare)))
            .Init("vlntns Bella Bud 2", new State(new HeroicHealthScale(MinionShare)))
            .Init("vlntns Bella Bud 3", new State(new HeroicHealthScale(MinionShare)))
            .Init("vlntns Bella Bud 4", new State(new HeroicHealthScale(MinionShare)))
            .Init("vlntns Red", new State(new BellaFlower(), new HeroicHealthScale(MinionShare)))
            .Init("vlntns White", new State(new BellaFlower(), new HeroicHealthScale(MinionShare)))
            .Init("vlntns Yellow", new State(new BellaFlower(), new HeroicHealthScale(MinionShare)));
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
