using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ InfernalAbyss = () => Behav()
            .Init(MalphasFight.Name,
                new State(
                    new MalphasDeath(),
                    new MalphasFight()
                    ),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Vitality", 1),
                    new ItemLoot("Greater Potion of Defense", 1),
                    new ItemLoot("Potion of Defense", 0.5),
                    new TierLoot(9, ItemType.Weapon, 0.2),
                    new TierLoot(10, ItemType.Weapon, 0.25),
                    new TierLoot(9, ItemType.Armor, 0.2),
                    new TierLoot(10, ItemType.Armor, 0.25),
                    new TierLoot(4, ItemType.Ability, 0.2),
                    new TierLoot(4, ItemType.Ring, 0.25),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Tarot Card Pack", 0.02),
                    new ItemLoot("Adamantine Ingot x1", 0.01),
                    new ItemLoot("Horned Wyrm Pet Stone", 0.002),
                    new ItemLoot("Demon Frog Pet Stone", 0.002),
                    new ItemLoot("2MysticST0", 0.005),
                    new ItemLoot("2MysticST1", 0.005),
                    new ItemLoot("Demon Blade", 0.01),
                    new ItemLoot("Volcanic Sheath", 0.01),
                    new ItemLoot("Sword of Illumination", 0.01),
                    new ItemLoot("Berserker's Breastplate", 0.01),
                    new ItemLoot("Adamantine Helm", 0.01)
                    )
            )
            .Init("Infernal Malphas Protector",
                new State(
                    new EntityNotExistsTransition(MalphasFight.Name, 60, "gone"),
                    new State("ring",
                        new MalphasRing(10, 23, 4),
                        new MalphasProtectorFire(false)
                        ),
                    new State("gone", new Suicide())
                    )
            )
            .Init("Infernal Far Malphas Protector",
                new State(
                    new EntityNotExistsTransition(MalphasFight.Name, 60, "gone"),
                    new State("ring",
                        new MalphasRing(17, 25.3, 7),
                        new MalphasProtectorFire(true)
                        ),
                    new State("gone", new Suicide())
                    )
            )
            .Init("Infernal Malphas Hound",
                new State(
                    new EntityNotExistsTransition(MalphasFight.Name, 60, "gone"),
                    new State("hunt",
                        new Prioritize(
                            new Follow(0.95, acquireRange: 20, range: 1),
                            new Wander(0.4)
                            ),
                        new ShootVolleys(6, new[] { V(0) }, 400, 400)
                        ),
                    new State("gone", new Suicide())
                    )
            )
            .Init("Infernal Red Demon",
                new State(
                    new Prioritize(
                        new Follow(0.77, acquireRange: 12, range: 4),
                        new Wander(0.37)
                        ),
                    new ShootVolleys(12, new[] { V(0, 5, 5) }, 1200, 400),
                    new ShootVolleys(12, new[] { V(1) }, 800, 200)
                    ),
                AbyssMinionLoot()
            )
            .Init("Infernal Brute Berserker",
                new State(
                    new Prioritize(
                        new Follow(1.04, acquireRange: 10, range: 1),
                        new Wander(0.37)
                        ),
                    new BerserkerBlock(1, 1200),
                    new ShootVolleys(8, new[] { V(0, 2, 60) }, 1200, 400),
                    new Shoot(8, 8, 45, 2, fixedAngle: 0, coolDown: 4800, coolDownOffset: 800)
                    ),
                AbyssMinionLoot()
            )
            .Init("Infernal Demon Warrior",
                new State(
                    new Prioritize(
                        new Follow(0.86, acquireRange: 10, range: 3),
                        new Wander(0.37)
                        ),
                    new ShootVolleys(10, new[] { V(1) }, 200, 200),
                    new ShootVolleys(10, new[] { V(0, 4, 25) }, 1000, 400),
                    new ShootVolleys(10, new[] { V(2, 7, 9) }, 10000, 1000)
                    ),
                AbyssMinionLoot()
            )
            .Init("Infernal Magus",
                new State(
                    new Prioritize(
                        new Follow(0.37, acquireRange: 10, range: 5),
                        new Wander(0.25)
                        ),
                    new State("skulls",
                        new ShootVolleys(10, new[] { V(1, 5, 12) }, 200),
                        new TimedTransition(1400, "dragons")
                        ),
                    new State("dragons",
                        new ShootVolleys(12, new[] { V(0) }, 1400),
                        new ShootVolleys(12, new[] { V(0, 2, 20) }, 1400, 200),
                        new ShootVolleys(12, new[] { V(0, 2, 40) }, 1400, 400),
                        new TimedTransition(5600, "skulls")
                        )
                    ),
                AbyssMinionLoot()
            )
            .Init("Infernal Sorceress",
                new State(
                    new Wander(0.0),
                    new State("blasts",
                        new ShootVolleys(12, new[] { V(0, 3, 15) }, 800),
                        new ShootVolleys(12, new[] { V(0, 2, 15) }, 800, 400),
                        new TimedTransition(2400, "spiral")
                        ),
                    new State("spiral",
                        new ShootTurning(12, 3, 120, 1, startAngle: 0, turn: 22, coolDown: 200),
                        new TimedTransition(1200, "blasts")
                        )
                    ),
                AbyssMinionLoot()
            )
            ;
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
