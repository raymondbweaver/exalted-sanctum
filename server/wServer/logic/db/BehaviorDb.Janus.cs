using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State JanusState()
        {
            return new State(
                new JanusFight(),
                new HeroicHealthScale(BossShare),
                new JanusFell(),
                new SpawnOnDeath("Court of Oryx Portal", 1.0));
        }

        private static Threshold JanusTiers()
        {
            return new Threshold(0.0001,
                new TierLoot(7, ItemType.Weapon, 0.04),
                new TierLoot(8, ItemType.Weapon, 0.04),
                new TierLoot(9, ItemType.Weapon, 0.04),
                new TierLoot(10, ItemType.Weapon, 0.02),
                new TierLoot(11, ItemType.Weapon, 0.05),
                new TierLoot(3, ItemType.Ability, 0.04),
                new TierLoot(4, ItemType.Ability, 0.04),
                new TierLoot(5, ItemType.Ability, 0.02),
                new TierLoot(6, ItemType.Armor, 0.05),
                new TierLoot(7, ItemType.Armor, 0.04),
                new TierLoot(8, ItemType.Armor, 0.04),
                new TierLoot(9, ItemType.Armor, 0.03),
                new TierLoot(10, ItemType.Armor, 0.02),
                new TierLoot(11, ItemType.Armor, 0.045),
                new TierLoot(4, ItemType.Ring, 0.02),
                new TierLoot(5, ItemType.Ring, 0.02),
                new ItemLoot("Wine Cellar Incantation", 0.002),
                new ItemLoot("Potion of Attack", 0.1),
                new ItemLoot("Potion of Defense", 0.1),
                new ItemLoot("Potion of Vitality", 0.1),
                new ItemLoot("Stoneborn Key", 0.005),
                new ItemLoot("2PriestST0", 0.001),
                new ItemLoot("2PriestST1", 0.001),
                new ItemLoot("Spiteful Scutum", 0.0005));
        }

        private static State JanusKey() { return new State(new HeroicHealthScale(BossShare)); }

        private _ Janus = () => Behav()
            .Init("md Janus the Doorwarden", JanusState(), JanusTiers())
            .Init("Infested md Janus the Doorwarden", JanusState(), JanusTiers())
            .Init("md LightKey", JanusKey())
            .Init("md DarkKey", JanusKey())
            .Init("Infested md LightKey", JanusKey())
            .Init("Infested md DarkKey", JanusKey());
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
