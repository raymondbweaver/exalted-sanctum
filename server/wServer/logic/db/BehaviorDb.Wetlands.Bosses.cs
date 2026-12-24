using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static readonly string[] WetlandsStatPots =
        {
            "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Dexterity", "Potion of Vitality", "Potion of Wisdom"
        };

        private _ WetlandsBosses = () => Behav()
            .Init("SulfW Boss",
                new State(new HeartOfTheWetlands()),
                new Threshold(0.001,
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.06),
                    new TierLoot(12, ItemType.Weapon, 0.03),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.06),
                    new TierLoot(12, ItemType.Armor, 0.03),
                    new TierLoot(5, ItemType.Ability, 0.06),
                    new TierLoot(6, ItemType.Ability, 0.03),
                    new TierLoot(4, ItemType.Ring, 0.1),
                    new TierLoot(5, ItemType.Ring, 0.06),
                    new TierLoot(6, ItemType.Ring, 0.03),
                    new OneOfLoot(1, "Greater Potion of Attack", "Greater Potion of Defense", "Greater Potion of Speed", "Greater Potion of Dexterity",
                        "Greater Potion of Vitality", "Greater Potion of Wisdom"),
                    new OneOfLoot(1, WetlandsStatPots),
                    new ItemLoot("Potion of Mana", 0.2),
                    new ItemLoot("SulfW Potion 2", 0.3),
                    new ItemLoot("SulfW Potion 1", 0.3),
                    new ItemLoot("Blueprint_237", 0.005),
                    new ItemLoot("Blueprint_238", 0.005),
                    new ItemLoot("Blueprint_234", 0.005),
                    new ItemLoot("Blueprint_236", 0.005),
                    new ItemLoot("Swamped Panda Pet Stone", 0.002),
                    new ItemLoot("Bogged Panda Pet Stone", 0.002),
                    new ItemLoot("Bogwood Crook", 0.005),
                    new ItemLoot("Brambletooth Tachi", 0.005),
                    new ItemLoot("Sulfuric Stone", 0.005),
                    new ItemLoot("Warped Mantle", 0.005)),
                new MarkLoot("Mark of the Wetlands", 0.01))
            .Init("SulfwGoldFruit",
                new State(
                    new State("closed",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable, false, true),
                        new PlayerWithinTransition(8, "flash", true)),
                    new State("flash",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable, false, true),
                        new Flash(0xFF0000, 0.5, 6),
                        new TimedTransition(3000, "open")),
                    new State("open")),
                new Threshold(0.001,
                    new ItemLoot("Health Potion", 0.3),
                    new ItemLoot("Magic Potion", 0.3),
                    new ItemLoot("SulfW Potion 2", 0.2)))
            .Init("SulfW Warped Ent",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new WarpedEntFight()),
                new Threshold(0.001,
                    new TierLoot(4, ItemType.Ability, 0.1),
                    new TierLoot(4, ItemType.Ring, 0.1),
                    new TierLoot(10, ItemType.Weapon, 0.08),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(12, ItemType.Weapon, 0.02),
                    new TierLoot(9, ItemType.Armor, 0.1),
                    new TierLoot(10, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("SulfW Potion 1", 0.3),
                    new ItemLoot("SulfW Potion 2", 0.3),
                    new OneOfLoot(0.5, WetlandsStatPots),
                    new ItemLoot("Blueprint_235", 0.005),
                    new ItemLoot("Bogwood Crook", 0.005),
                    new ItemLoot("Sulfuric Stone", 0.005),
                    new ItemLoot("Warped Mantle", 0.005),
                    new ItemLoot("Thistleleaf Necklace", 0.005)));
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
