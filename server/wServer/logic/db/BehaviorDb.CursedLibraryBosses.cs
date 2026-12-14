using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ CursedLibraryBosses = () => Behav()
            .Init("Library Avalon the Archivist",
                new State(
                    new AvalonFight(),
                    new LibraryDeath((library, host) => library.AvalonDied())
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Vitality", 1),
                    new ItemLoot("Potion of Wisdom", 1),
                    new TierLoot(8, ItemType.Weapon, 0.2),
                    new TierLoot(9, ItemType.Weapon, 0.15),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(7, ItemType.Armor, 0.2),
                    new TierLoot(8, ItemType.Armor, 0.15),
                    new TierLoot(4, ItemType.Ring, 0.15),
                    new TierLoot(10, ItemType.Weapon, 0.06),
                    new TierLoot(11, ItemType.Weapon, 0.04),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.06),
                    new TierLoot(10, ItemType.Armor, 0.04),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new ItemLoot("Tarot Card Pack", 0.05),
                    new ItemLoot("Blueprint_195", 0.01),
                    new ItemLoot("Blueprint_281", 0.01),
                    new ItemLoot("Cultured Bookwyrm Pet Stone", 0.004),
                    new ItemLoot("Enlightened Bookwyrm Pet Stone", 0.001),
                    new ItemLoot("ArcherST1", 0.01),
                    new ItemLoot("ArcherST2", 0.01),
                    new ItemLoot("ArcherST3", 0.01),
                    new ItemLoot("Wand of Hidden Knowledge", 0.01),
                    new ItemLoot("Tome of Forbidden Knowledge", 0.01),
                    new ItemLoot("Scholar's Seal", 0.01)
                    )
            )
            .Init("Library Avalon Candle Helper",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new ShootTurning(30, 3, 120, 0, startAngle: 20, turn: 50, coolDown: 200)
                    )
            )
            .Init("Library Book Bomb",
                new State(
                    new BookBombFuse()
                    )
            )
            .Init("Library Corruption Phantom",
                new State(
                    new PhantomFight(),
                    new LibraryDeath((library, host) => library.PhantomDied(host.X, host.Y))
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Vitality", 1),
                    new ItemLoot("Potion of Attack", 0.5),
                    new TierLoot(8, ItemType.Weapon, 0.2),
                    new TierLoot(9, ItemType.Weapon, 0.15),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(7, ItemType.Armor, 0.2),
                    new TierLoot(8, ItemType.Armor, 0.15),
                    new TierLoot(4, ItemType.Ring, 0.15),
                    new TierLoot(10, ItemType.Weapon, 0.06),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.06),
                    new TierLoot(10, ItemType.Armor, 0.04),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new ItemLoot("Blueprint_281", 0.01),
                    new ItemLoot("ArcherST0", 0.01),
                    new ItemLoot("ArcherST2", 0.01),
                    new ItemLoot("ArcherST3", 0.01),
                    new ItemLoot("Wand of Hidden Knowledge", 0.01),
                    new ItemLoot("Corruption Cutter", 0.01),
                    new ItemLoot("Tome of Forbidden Knowledge", 0.01)
                    )
            )
            .Init("Library Corruption Phantom Wisp Charger",
                new State(
                    new WispGuard(),
                    new Prioritize(
                        new Charge(1.6, 10, coolDown: 2400),
                        new Follow(0.38, 10, 1)
                        ),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 1210),
                    new Shoot(10, 1, projectileIndex: 1, coolDown: 4800, coolDownOffset: 2400)
                    )
            )
            .Init("Library Corruption Phantom Wisp Stalker",
                new State(
                    new WispGuard(),
                    new Follow(0.68, 10, 2),
                    new Shoot(10, 5, 72, 0, coolDown: 1008)
                    )
            )
            .Init("Library Corruption Phantom Wisp Watcher",
                new State(
                    new WispGuard(),
                    new Prioritize(
                        new StayBack(0.25, 4),
                        new Follow(0.25, 10, 5)
                        ),
                    new Shoot(10, 2, 9, 0, coolDown: 807)
                    )
            )
            .Init("Library Corruption Phantom Wisp Ravager",
                new State(
                    new WispGuard(),
                    new Follow(0.23, 10, 1),
                    new ShootTurning(10, 1, 0, 0, startAngle: 0, turn: 90, coolDown: 605)
                    )
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
