using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ InfestedLoot = () => Behav()
            .SameLootAs("Infested Oryx the Mad God 2", "Oryx the Mad God 2")
            .AddLoot("Infested Oryx the Mad God 2",
                new Threshold(0.0001,
                    new ItemLoot("Helm of the Jack-o'-naut", 0.0005),
                    new ItemLoot("Spooky Smasher", 0.0005),
                    new ItemLoot("Cloak of Eerie Trepidation", 0.0005),
                    new ItemLoot("Phantasm Dirk", 0.0005),
                    new ItemLoot("Trap of the Blood Spirit", 0.0005),
                    new ItemLoot("Orb of Terror", 0.0005)))

            .SameLootAs("Infested Oryx Stone Guardian Left", "Oryx Stone Guardian Left")
            .SameLootAs("Infested Oryx Stone Guardian Right", "Oryx Stone Guardian Right")
            .AddLoot("Infested Oryx Stone Guardian Left", InfestedGuardianLoot())
            .AddLoot("Infested Oryx Stone Guardian Right", InfestedGuardianLoot());

        private static ILootDef[] InfestedGuardianLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.0001,
                    new TierLoot(10, ItemType.Armor, 0.02),
                    new TierLoot(5, ItemType.Ability, 0.02),
                    new TierLoot(5, ItemType.Ring, 0.02))
            };
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
