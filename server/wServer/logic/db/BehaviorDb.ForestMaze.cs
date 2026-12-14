using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int MothDustTrail = 0, MothDustNova = 1, MothShotgun = 2;

        private static ILootDef[] ForestLoot(string potion, int weaponHigh, int armorLow, bool ability)
        {
            var loot = new System.Collections.Generic.List<ILootDef>
            {
                new ItemLoot(potion, 0.08),
                new ItemLoot("Speed Sprout", 0.04),
                new TierLoot(3, ItemType.Weapon, 0.06),
                new TierLoot((byte) weaponHigh, ItemType.Weapon, 0.03),
                new TierLoot((byte) armorLow, ItemType.Armor, 0.06),
                new TierLoot((byte) (armorLow + 1), ItemType.Armor, 0.03),
                new TierLoot(1, ItemType.Ring, 0.04)
            };
            if (ability) loot.Add(new TierLoot(2, ItemType.Ability, 0.03));
            return loot.ToArray();
        }

        private _ ForestMaze = () => Behav()
            .Init("Mama Megamoth",
                new State(
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("idle",
                        new PlayerWithinTransition(27, "fight")
                        ),
                    new State("fight",
                        new ShootRandomDirection(8, MothDustTrail, 200, 27),
                        new State("charge",
                            new KeepChildren("Mini Megamoth", 6, 12, 4600),
                            new Prioritize(
                                new Charge(0.95, 10, 1000),
                                new StayCloseToSpawn(0.12, 7),
                                new Wander(0.12)
                                ),
                            new HpLessTransition(0.5, "heal")
                            ),
                        new State("heal",
                            new Flash(0xff0000ff, 1.0, 60),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new SpawnAt("Mini Megamoth", 0, 0),
                            new SpawnAt("Mini Megamoth", 0.3, 0),
                            new SpawnAt("Mini Megamoth", -0.3, 0),
                            new SpawnAt("Mini Megamoth", 0, 0.3),
                            new SpawnAt("Mini Megamoth", 0, -0.3),
                            new SpawnAt("Mini Megamoth", 0.3, 0.3),
                            new Prioritize(
                                new ReturnToSpawn(false, 0.35),
                                new Wander(0.35)
                                ),
                            new EntitiesNotExistsTransition(12, "nova", "Mini Megamoth")
                            ),
                        new State("nova",
                            new Flash(0xffff0000, 0.2, 5),
                            new Shoot(30, count: 60, shootAngle: 6, projectileIndex: MothDustNova, fixedAngle: 180, coolDown: 100000),
                            new TimedTransition(1000, "shotguns")
                            ),
                        new State("shotguns",
                            new ShootTurning(20, 4, 90, MothShotgun, startAngle: -16, turn: 45, coolDown: 1005),
                            new ShootTurning(20, 4, 90, MothShotgun, startAngle: -8, turn: 45, coolDown: 1005),
                            new ShootTurning(20, 4, 90, MothShotgun, startAngle: 0, turn: 45, coolDown: 1005),
                            new Prioritize(
                                new Charge(0.95, 10, 3000),
                                new Follow(0.45, 20, 1),
                                new Wander(0.12)
                                )
                            )
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Speed Sprout", 0.5),
                    new TierLoot(3, ItemType.Weapon, 0.3),
                    new TierLoot(4, ItemType.Weapon, 0.2),
                    new TierLoot(5, ItemType.Weapon, 0.1),
                    new TierLoot(1, ItemType.Ability, 0.2),
                    new TierLoot(2, ItemType.Ability, 0.15),
                    new TierLoot(3, ItemType.Armor, 0.3),
                    new TierLoot(4, ItemType.Armor, 0.2),
                    new TierLoot(5, ItemType.Armor, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.05),
                    new TierLoot(2, ItemType.Ring, 0.2),
                    new TierLoot(3, ItemType.Ring, 0.08),
                    new ItemLoot("Common Woodland Egg", 0.08),
                    new ItemLoot("Common Reptile Egg", 0.04),
                    new ItemLoot("Bramble Bow", 0.03),
                    new ItemLoot("Cocoon Quiver", 0.03),
                    new ItemLoot("Sapling Buddy Pet Stone", 0.005)
                    )
            )
            .Init("Mini Megamoth",
                new State(
                    new State("roam",
                        new Prioritize(
                            new StayBack(0.43, 3),
                            new Follow(0.43, 9, 5),
                            new Wander(0.43)
                            ),
                        new Shoot(7, coolDown: 402),
                        new HealOthers(6, 10, 1000),
                        new EntityExistsTransition("Mama Megamoth", 12, "attend")
                        ),
                    new State("attend",
                        new ChooseRandom(
                            new Orbit(0.9, 3, 14, "Mama Megamoth", 0.2, 1),
                            new Follow(0.9, 14, 1)
                            ),
                        new Shoot(7, coolDown: 402),
                        new HealOthers(6, 5, 2300, 10),
                        new EntityNotExistsTransition("Mama Megamoth", 14, "roam")
                        )
                    ),
                new ItemLoot("Magic Potion", 0.08)
            )
            .Init("Forest Goblin",
                new State(
                    new State("wander",
                        new Prioritize(
                            new Follow(0.37, 9, 3),
                            new Wander(0.37)
                            ),
                        new Shoot(8, coolDown: 801),
                        new TimedTransition(5000, "rush", true)
                        ),
                    new State("rush",
                        new Charge(2.4, 10, 600),
                        new Shoot(8, coolDown: 203),
                        new TimedTransition(600, "wander")
                        )
                    ),
                ForestLoot("Magic Potion", 4, 3, false)
            )
            .Init("Forest Goblin Mage",
                new State(
                    new Prioritize(
                        new StayBack(0.31, 4),
                        new Follow(0.31, 10, 6),
                        new Wander(0.31)
                        ),
                    new Shoot(9, count: 2, shootAngle: 9, coolDown: 804)
                    ),
                ForestLoot("Magic Potion", 3, 3, true)
            )
            .Init("Armored Squirrel",
                new State(
                    new Prioritize(
                        new Follow(0.25, 9, 2),
                        new Wander(0.25)
                        ),
                    new Shoot(5, count: 2, shootAngle: 15, coolDown: 1050)
                    ),
                ForestLoot("Health Potion", 4, 3, false)
            )
            .Init("Ultimate Squirrel",
                new State(
                    new Prioritize(
                        new Follow(0.24, 9, 3),
                        new Wander(0.24)
                        ),
                    new Shoot(7, coolDown: 804),
                    new Shoot(7, count: 2, shootAngle: 25, coolDown: 2009)
                    ),
                ForestLoot("Health Potion", 4, 2, false)
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
