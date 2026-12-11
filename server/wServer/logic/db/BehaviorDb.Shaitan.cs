using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ Shaitan = () => Behav()
            .Init("md2 Head of Shaitan",
                new State(new ShaitanFight()),
                new GuaranteedLoot(1, 0.00001, 0.8, new ItemLoot("Potion of Life", 1)),
                new Threshold(0.00001,
                    new ItemLoot("Tincture of Vitality", 0.05),
                    new ItemLoot("Effusion of Vitality", 0.05),
                    new ItemLoot("Large Flame Cloth", 0.02),
                    new ItemLoot("Small Flame Cloth", 0.02),
                    new ItemLoot("Large Heavy Chainmail Cloth", 0.02),
                    new ItemLoot("Small Heavy Chainmail Cloth", 0.02),
                    new TierLoot(10, ItemType.Weapon, 0.07),
                    new TierLoot(11, ItemType.Weapon, 0.06),
                    new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.07),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.07),
                    new TierLoot(11, ItemType.Armor, 0.06),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.06),
                    new TierLoot(6, ItemType.Ring, 0.05),
                    new ItemLoot("Shield Rune", 0.05),
                    new ItemLoot("Potion of Attack", 1),
                    new ItemLoot("Potion of Vitality", 0.8),
                    new ItemLoot("Igneous Starblossom Blueprint", 0.005),
                    new ItemLoot("2KenseiST0", 0.012),
                    new ItemLoot("2KenseiST1", 0.012),
                    new ItemLoot("2KenseiST2", 0.012),
                    new ItemLoot("2KenseiST3", 0.012),
                    new ItemLoot("Skull of Endless Torment", 0.012),
                    new ItemLoot("Wakizashi of Crossing Fires", 0.012),
                    new ItemLoot("Igneous Starblossom", 0.012)
                )
            )
            .Init("md2 Left Hand of Shaitan", new State(new ShaitanHand(), new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("md2 Right Hand of Shaitan", new State(new ShaitanHand(), new HeroicHealthScale(HeroicHealthScale.DungeonBossShare)))
            .Init("md2 CreepyHands", new State(new ShaitanCreepy(false)))
            .Init("md2 CreepyHead", new State(new ShaitanCreepy(true)))
            .Init("md2 super hot jumping lava", new State(new ShaitanLava()));
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
