using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static ILootDef[] MoonlightLoot(int tier)
        {
            double k = tier * 0.5;
            return new ILootDef[]
            {
                new Threshold(0.001,
                    new ItemLoot("Greater Potion of Life", 0.5 * k),
                    new ItemLoot("Greater Potion of Wisdom", 0.5 * k),
                    new ItemLoot("Greater Potion of Vitality", 0.5 * k),
                    new ItemLoot("Mark of Moonlight", 1),
                    new ItemLoot("Sage's Wakibiki", 0.01 * k),
                    new ItemLoot("Ethereal Happi", 0.01 * k),
                    new ItemLoot("Flowering Kimono", 0.01 * k),
                    new ItemLoot("Rain Maker", 0.01 * k),
                    new ItemLoot("Taiko Drums", 0.01 * k),
                    new ItemLoot("Elegant Parasol", 0.01 * k),
                    new ItemLoot("Festival Enjoyer Kensei Skin", 0.005 * k),
                    new ItemLoot("Festival Enjoyer Bard Skin", 0.005 * k),
                    new OneOfLoot(0.1 * k, "MV Book 1", "MV Book 2", "MV Book 3", "MV Book 4", "MV Book 5", "MV Book 6"),
                    new ItemLoot("3NinjaSTShard x15", 0.05 * k),
                    new TierLoot(13, ItemType.Weapon, 0.1 * k))
            };
        }

        private _ Moonlight = () => Behav()
            .Init("MV Tutorial System", new State(new MvTutorial()))
            .Init("MV Main Control System", new State(new MvDance()))
            .Init("MV Kitsune Umi", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true)))
            .Init("MV Dancer Miko", new State(new MvDancerHealth()))
            .Init("MV Drummer Kaguya", new State(new MvDancerHealth()))
            .Init("MV Sage Genji", new State(new MvDancerHealth()))
            .Init("MV Regular Loot 1", new State(new MvIdle()), MoonlightLoot(1))
            .Init("MV Regular Loot 2", new State(new MvIdle()), MoonlightLoot(2))
            .Init("MV Regular Loot 3", new State(new MvIdle()), MoonlightLoot(3))
            .Init("MV Regular Loot 4", new State(new MvIdle()), MoonlightLoot(4));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
