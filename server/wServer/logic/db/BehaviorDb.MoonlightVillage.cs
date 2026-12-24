using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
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

        private static ILootDef[] FishingLoot(int grade)
        {
            var all = new System.Collections.Generic.List<ILootDef>
            {
                new OneOfLoot(1, "Greater Potion of Attack", "Greater Potion of Defense", "Greater Potion of Dexterity", "Greater Potion of Life",
                    "Greater Potion of Mana", "Greater Potion of Speed", "Greater Potion of Vitality", "Greater Potion of Wisdom"),
                new OneOfLoot(System.Math.Min(1, 0.1 + 0.15 * grade), "Akuma Ramen", "Barbecued Shrimp", "Grilled Fish", "Onigiri", "Salmon Roe",
                    "Seafood Bento", "Sizzled Tentacle", "Steamed Clam", "Sushi Roll", "Takoyaki", "Tuna Nigiri", "Unadon"),
                new ItemLoot("MV Emote Dropper", 0.02 * grade)
            };
            if (grade >= 2) all.Add(new ItemLoot("MV Intermediate Fishing Rod", grade == 2 ? 0.05 : 0.15));
            if (grade >= 3) all.Add(new OneOfLoot(0.01 * (grade - 2), "Sage's Wakibiki", "Ethereal Happi", "Flowering Kimono"));
            if (grade >= 4) all.Add(new ItemLoot("MV Expert Fishing Rod", 0.1));
            if (grade >= 5) all.Add(new ItemLoot("MV Master Fishing Rod", 0.05));
            if (grade == 7) all.Add(new ItemLoot("MV Fish Token", 1));
            return new ILootDef[] { new Threshold(0.001, all.ToArray()) };
        }

        private static State MvListen(bool ready = false)
        {
            return ready ? new State("Listen", new ChatTransition(12, "Heard", "yes"), new ChatTransition(12, "Ready", "ready"))
                : new State("Listen", new ChatTransition(12, "Heard", "yes"));
        }

        private static State MvHearsReady()
        {
            return new State("Ready", new MvHeardReady(), new TimedTransition(200, "Listen"));
        }

        private static State MvHears()
        {
            return new State("Heard", new MvHeard(), new TimedTransition(200, "Listen"));
        }

        private _ Moonlight = () => Behav()
            .Init("MV Tutorial System", new State(new MvTutorial()))
            .Init("MV Main Control System", new State(new MvDance()))
            .Init("MV Kitsune Umi", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true), new MvFishing(), MvListen(true), MvHears(), MvHearsReady()))
            .Init("MV Dancer Miko", new State(new MvDancerHealth(), MvListen(), MvHears()))
            .Init("MV Drummer Kaguya", new State(new MvDancerHealth(), MvListen(), MvHears()))
            .Init("MV Sage Genji", new State(new MvDancerHealth(), MvListen(), MvHears()))
            .Init("MV Regular Loot 1", new State(new MvIdle()), MoonlightLoot(1))
            .Init("MV Regular Loot 2", new State(new MvIdle()), MoonlightLoot(2))
            .Init("MV Regular Loot 3", new State(new MvIdle()), MoonlightLoot(3))
            .Init("MV Regular Loot 4", new State(new MvIdle()), MoonlightLoot(4))
            .Init("MV Basic Bait", new State(new MvBait()))
            .Init("MV Intermediate Bait", new State(new MvBait()))
            .Init("MV Expert Bait", new State(new MvBait()))
            .Init("MV Master Bait", new State(new MvBait()))
            .Init("MV Legendary Bait", new State(new MvBait()))
            .Init("MV Fishing Loot 1", new State(new MvFishingLoot()), FishingLoot(1))
            .Init("MV Fishing Loot 2", new State(new MvFishingLoot()), FishingLoot(2))
            .Init("MV Fishing Loot 3", new State(new MvFishingLoot()), FishingLoot(3))
            .Init("MV Fishing Loot 4", new State(new MvFishingLoot()), FishingLoot(4))
            .Init("MV Fishing Loot 5", new State(new MvFishingLoot()), FishingLoot(5))
            .Init("MV Fishing Loot 6", new State(new MvFishingLoot()), FishingLoot(6))
            .Init("MV Fishing Loot 7", new State(new MvFishingLoot()), FishingLoot(7));
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
