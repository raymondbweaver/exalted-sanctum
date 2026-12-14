using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string Larva = "Epic Larva", Mammoth = "Epic Mama Megamoth", Murderous = "Murderous Megamoth";

        private static double Woods(double tilesPerSecond)
        {
            return (tilesPerSecond - 0.74) / 5.55;
        }

        private static ILootDef[] WoodsLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.06),
                new ItemLoot("Magic Potion", 0.08),
                new ItemLoot("Speed Sprout", 0.02),
                new TierLoot(9, ItemType.Weapon, 0.02),
                new TierLoot(10, ItemType.Weapon, 0.01),
                new TierLoot(9, ItemType.Armor, 0.02),
                new TierLoot(4, ItemType.Ability, 0.01),
                new TierLoot(4, ItemType.Ring, 0.015)
            };
        }

        private _ WoodlandLabyrinth = () => Behav()
            .Init("Woodland Paralyze Turret",
                new State(
                    new State("burst",
                        new ShootTurning(30, count: 4, shootAngle: 90, startAngle: 315, turn: 45, coolDown: 200),
                        new TimedTransition(800, "rest")),
                    new State("rest",
                        new TimedTransition(3200, "burst"))
                    ))
            .Init("Woodland Silence Turret",
                new State(
                    new State("burst",
                        new Shoot(30, count: 4, shootAngle: 8, coolDown: 200),
                        new Shoot(30, count: 4, shootAngle: 8, angleOffset: 120, coolDown: 200),
                        new Shoot(30, count: 4, shootAngle: 8, angleOffset: 240, coolDown: 200),
                        new TimedTransition(1200, "rest")),
                    new State("rest",
                        new TimedTransition(3600, "burst"))
                    ))
            .Init("Woodland Weakness Turret",
                new State(
                    new State("burst",
                        new ShootTurning(30, count: 2, shootAngle: 180, startAngle: 195, turn: 16, coolDown: 200),
                        new ShootTurning(30, count: 2, shootAngle: 180, startAngle: 345, turn: -16, coolDown: 200),
                        new TimedTransition(1200, "rest")),
                    new State("rest",
                        new TimedTransition(3100, "burst"))
                    ))
            .Init("Woodland Goblin",
                new State(
                    new Prioritize(
                        new Follow(Woods(2.83), 12, 1),
                        new Wander(Woods(1.5))),
                    new Shoot(12, projectileIndex: 0, coolDown: 2000),
                    new Shoot(12, projectileIndex: 3, coolDown: 2000),
                    new Shoot(12, projectileIndex: 1, coolDownOffset: 200, coolDown: 2000),
                    new Shoot(12, projectileIndex: 3, coolDownOffset: 200, coolDown: 2000),
                    new Shoot(12, projectileIndex: 2, coolDownOffset: 400, coolDown: 2000)
                    ),
                WoodsLoot())
            .Init("Woodland Goblin Mage",
                new State(
                    new Prioritize(
                        new StayBack(Woods(2.46), 5),
                        new Follow(Woods(2.46), 12, 6),
                        new Wander(Woods(1.5))),
                    new Shoot(10, count: 2, shootAngle: 9, coolDown: 800)
                    ),
                WoodsLoot())
            .Init("Wooland Armor Squirrel",
                new State(
                    new Prioritize(
                        new Charge(Woods(8.1), 8, 2000),
                        new Follow(Woods(4.21), 10, 2),
                        new Wander(Woods(2))),
                    new Shoot(8, count: 3, shootAngle: 30, projectileIndex: 0, coolDown: 1200),
                    new Shoot(8, projectileIndex: 1, coolDownOffset: 600, coolDown: 1400)
                    ),
                WoodsLoot())
            .Init("Woodland Ultimate Squirrel",
                new State(
                    new Prioritize(
                        new Follow(Woods(2.12), 10, 3),
                        new Wander(Woods(1.2))),
                    new Shoot(9, coolDown: 800),
                    new Shoot(9, count: 2, shootAngle: 25, coolDownOffset: 400, coolDown: 2000)
                    ),
                WoodsLoot())
            .Init("Woodland Mini Megamoth",
                new State(
                    new EvolveOnDeath("Woodland Guardian Megamoth", Murderous),
                    new Shoot(8, coolDown: 800),
                    new State("room",
                        new Prioritize(
                            new StayBack(Woods(3.17), 3),
                            new Follow(Woods(3.17), 10, 5),
                            new Wander(Woods(2))),
                        new HealOthers(6, 500, 4000),
                        new EntityExistsTransition(Mammoth, 20, "attend"),
                        new EntityExistsTransition(Murderous, 20, "attend")),
                    new State("attend",
                        new Prioritize(
                            new Orbit(Woods(3.17), 4, 20, Mammoth, 0.2, 1),
                            new Orbit(Woods(3.17), 4, 20, Murderous, 0.2, 1),
                            new Wander(Woods(2))))
                    ),
                WoodsLoot())
            .Init("Woodland Guardian Megamoth",
                new State(
                    new Prioritize(
                        new Orbit(Woods(2.88), 4, 20, Murderous, 0.2, 1),
                        new Follow(Woods(2.88), 10, 4),
                        new Wander(Woods(2))),
                    new Shoot(10, coolDown: 800)
                    ))
            .Init("Mini Larva",
                new State(
                    new EvolveOnDeath("Woodland Mini Megamoth", Mammoth, Murderous),
                    new Prioritize(
                        new Follow(Woods(3.51), 12, 2),
                        new Wander(Woods(2))),
                    new Shoot(8, count: 4, shootAngle: 75, projectileIndex: 0, coolDown: 800),
                    new Shoot(8, count: 8, shootAngle: 45, projectileIndex: 1, fixedAngle: 270, coolDownOffset: 400, coolDown: 800)
                    ))
            .Init("Woodland Butterfly",
                new State(
                    new Wander(Woods(4.0))
                    ))

            .Init(Larva,
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(9, "wake")),
                    new State("wake",
                        new SpawnAt("Mini Larva", -2, 1),
                        new SpawnAt("Mini Larva", 0, -1.5),
                        new SpawnAt("Mini Larva", -2, -1.3),
                        new SpawnAt("Mini Larva", -0.4, -1.2),
                        new TimedTransition(200, "attack")),
                    new State("attack",
                        new Prioritize(
                            new Follow(Woods(2.7), 25, 1),
                            new Wander(Woods(1))),
                        new HpLessTransition(1.0 / 3, "puke"),
                        new LastHitPointTransition("puke"),
                        new State("radial",
                            new Shoot(12, count: 6, shootAngle: 60, projectileIndex: 1, coolDown: 100000),
                            new Shoot(12, count: 4, shootAngle: 90, projectileIndex: 1, angleOffset: -20, coolDownOffset: 1200, coolDown: 100000),
                            new Shoot(12, count: 4, shootAngle: 90, projectileIndex: 1, coolDownOffset: 1200, coolDown: 100000),
                            new Shoot(12, count: 4, shootAngle: 90, projectileIndex: 1, angleOffset: 20, coolDownOffset: 1200, coolDown: 100000),
                            new TimedTransition(2000, "spiral")),
                        new State("spiral",
                            new ShootTurning(20, count: 3, shootAngle: 120, projectileIndex: 2, startAngle: 140, turn: -10, coolDown: 200),
                            new Shoot(12, count: 3, shootAngle: 30, projectileIndex: 1, coolDownOffset: 600, coolDown: 1200),
                            new TimedTransition(6000, "radial"))),
                    new State("puke",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xffebf725, 0.2, 10),
                        new ReturnToSpawn(false, Woods(4)),
                        new TimedTransition(1400, "throw")),
                    new State("throw",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new LarvaPuke(),
                        new Shoot(20, projectileIndex: 0, fixedAngle: 90, coolDown: 400),
                        new TimedTransition(3200, "after")),
                    new State("after",
                        new LastHitPointTransition("change"),
                        new Prioritize(
                            new Follow(Woods(2.7), 25, 1),
                            new Wander(Woods(1))),
                        new State("radial2",
                            new Shoot(12, count: 6, shootAngle: 60, projectileIndex: 1, coolDown: 100000),
                            new Shoot(12, count: 4, shootAngle: 90, projectileIndex: 1, angleOffset: -20, coolDownOffset: 1200, coolDown: 100000),
                            new Shoot(12, count: 4, shootAngle: 90, projectileIndex: 1, coolDownOffset: 1200, coolDown: 100000),
                            new Shoot(12, count: 4, shootAngle: 90, projectileIndex: 1, angleOffset: 20, coolDownOffset: 1200, coolDown: 100000),
                            new TimedTransition(2000, "spiral2")),
                        new State("spiral2",
                            new ShootTurning(20, count: 3, shootAngle: 120, projectileIndex: 2, startAngle: 140, turn: -10, coolDown: 200),
                            new Shoot(12, count: 3, shootAngle: 30, projectileIndex: 1, coolDownOffset: 600, coolDown: 1200),
                            new TimedTransition(6000, "radial2"))),
                    new State("change",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xfff7253d, 0.2, 20),
                        new ReturnToSpawn(false, Woods(4)),
                        new TimedTransition(2800, "become")),
                    new State("become",
                        new Transform(Mammoth))
                    ))
            .Init(Mammoth,
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new State("rising",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xfff7253d, 0.2, 10),
                        new TimedTransition(2000, "fight")),
                    new State("fight",
                        new KeepChildren("Mini Larva", 5, 12, 10000),
                        new HpLessTransition(0.5, "special"),
                        new State("corners",
                            new SpawnCorners(2.9, 9),
                            new Shoot(20, projectileIndex: 1, fixedAngle: 270, coolDown: 400),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 2, coolDownOffset: 3000, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 3, coolDownOffset: 3200, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 4, coolDownOffset: 3400, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 5, coolDownOffset: 3600, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 6, coolDownOffset: 3800, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 7, coolDownOffset: 4000, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 2, coolDownOffset: 4400, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 3, coolDownOffset: 4600, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 4, coolDownOffset: 4800, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 5, coolDownOffset: 5000, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 6, coolDownOffset: 5200, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 7, coolDownOffset: 5400, coolDown: 100000),
                            new TimedTransition(6000, "circle")),
                        new State("circle",
                            new CircleSpawn(2.9, 8, true),
                            new ShootTurning(20, count: 3, shootAngle: 15, projectileIndex: 0, startAngle: 51, turn: -8, coolDown: 400),
                            new ShootTurning(20, count: 3, shootAngle: 15, projectileIndex: 0, startAngle: 227, turn: -8, coolDown: 400),
                            new TimedTransition(6000, "corners"))),
                    new State("special",
                        new Flash(0xfff7253d, 0.2, 8),
                        new ReturnToSpawn(false, Woods(4)),
                        new TimedTransition(2000, "fans")),
                    new State("fans",
                        new MammothFans(),
                        new LastHitPointTransition("change"),
                        new TimedTransition(7200, "after")),
                    new State("after",
                        new KeepChildren("Mini Larva", 5, 12, 10000),
                        new LastHitPointTransition("change"),
                        new State("circle2",
                            new CircleSpawn(2.9, 8, true),
                            new ShootTurning(20, count: 3, shootAngle: 15, projectileIndex: 0, startAngle: 51, turn: -8, coolDown: 400),
                            new ShootTurning(20, count: 3, shootAngle: 15, projectileIndex: 0, startAngle: 227, turn: -8, coolDown: 400),
                            new TimedTransition(6000, "corners2")),
                        new State("corners2",
                            new SpawnCorners(2.9, 9),
                            new Shoot(20, projectileIndex: 1, fixedAngle: 270, coolDown: 400),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 2, coolDownOffset: 3000, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 3, coolDownOffset: 3200, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 4, coolDownOffset: 3400, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 5, coolDownOffset: 3600, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 6, coolDownOffset: 3800, coolDown: 100000),
                            new Shoot(14, count: 2, shootAngle: 0, projectileIndex: 7, coolDownOffset: 4000, coolDown: 100000),
                            new TimedTransition(6000, "circle2"))),
                    new State("change",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xfff7253d, 0.2, 15),
                        new ReturnToSpawn(false, Woods(4)),
                        new TimedTransition(3000, "become")),
                    new State("become",
                        new Transform(Murderous))
                    ))
            .Init(Murderous,
                new State(
                    new ClearPukeOnDeath(),
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("rising",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(2000, "fight")),
                    new State("fight",
                        new KeepChildren("Mini Larva", 7, 12, 6000),
                        new HpRandomLessTransition(0.2, 0.65, "special"),
                        new State("lunges",
                            new Prioritize(
                                new Charge(Woods(10), 12, 1000),
                                new Wander(Woods(0.7))),
                            new ShootTurning(20, count: 3, shootAngle: 8, projectileIndex: 5, startAngle: 0, turn: 45, coolDown: 1000),
                            new ShootTurning(20, count: 3, shootAngle: 8, projectileIndex: 5, startAngle: 90, turn: 45, coolDown: 1000),
                            new ShootTurning(20, count: 3, shootAngle: 8, projectileIndex: 5, startAngle: 180, turn: 45, coolDown: 1000),
                            new ShootTurning(20, count: 3, shootAngle: 8, projectileIndex: 5, startAngle: 270, turn: 45, coolDown: 1000),
                            new Shoot(20, projectileIndex: 4, coolDown: 1400),
                            new TimedTransition(6000, "circle")),
                        new State("circle",
                            new CircleSpawn(3, 8, true),
                            new Shoot(20, count: 3, shootAngle: 15, projectileIndex: 0, coolDown: 1000),
                            new ShootTurning(20, count: 2, shootAngle: 180, projectileIndex: 2, startAngle: 90, turn: 0, coolDown: 200),
                            new ShootTurning(20, count: 2, shootAngle: 180, projectileIndex: 3, startAngle: 90, turn: 0, coolDownOffset: 100, coolDown: 200),
                            new TimedTransition(6000, "lunges"))),
                    new State("special",
                        new Flash(0xfff7253d, 0.2, 8),
                        new ReturnToSpawn(false, Woods(10)),
                        new TimedTransition(1800, "leaves")),
                    new State("leaves",
                        new CircleSpawn(5.8, 5, false),
                        new Shoot(20, count: 6, shootAngle: 60, projectileIndex: 1, coolDown: 600),
                        new TimedTransition(8000, "after")),
                    new State("after",
                        new KeepChildren("Mini Larva", 7, 12, 6000),
                        new Prioritize(
                            new Charge(Woods(10), 12, 1000),
                            new Wander(Woods(0.7))),
                        new ShootTurning(20, count: 3, shootAngle: 8, projectileIndex: 5, startAngle: 0, turn: 45, coolDown: 1000),
                        new ShootTurning(20, count: 3, shootAngle: 8, projectileIndex: 5, startAngle: 90, turn: 45, coolDown: 1000),
                        new ShootTurning(20, count: 3, shootAngle: 8, projectileIndex: 5, startAngle: 180, turn: 45, coolDown: 1000),
                        new ShootTurning(20, count: 3, shootAngle: 8, projectileIndex: 5, startAngle: 270, turn: 45, coolDown: 1000),
                        new Shoot(20, projectileIndex: 4, coolDown: 1400))
                    ),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Attack", 1),
                    new ItemLoot("Greater Potion of Vitality", 0.5),
                    new ItemLoot("Potion of Life", 0.5),
                    new ItemLoot("Potion of Mana", 0.3),
                    new TierLoot(8, ItemType.Weapon, 0.3),
                    new TierLoot(9, ItemType.Weapon, 0.25),
                    new TierLoot(10, ItemType.Weapon, 0.12),
                    new TierLoot(11, ItemType.Weapon, 0.06),
                    new TierLoot(4, ItemType.Ability, 0.25),
                    new TierLoot(5, ItemType.Ability, 0.08),
                    new TierLoot(8, ItemType.Armor, 0.3),
                    new TierLoot(9, ItemType.Armor, 0.2),
                    new TierLoot(10, ItemType.Armor, 0.12),
                    new TierLoot(11, ItemType.Armor, 0.06),
                    new TierLoot(4, ItemType.Ring, 0.25),
                    new TierLoot(5, ItemType.Ring, 0.08),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new ItemLoot("Shield Rune", 0.02),
                    new ItemLoot("Uncommon Woodland Egg", 0.05),
                    new ItemLoot("Woodland Huntress Skin", 0.002),
                    new ItemLoot("Blueprint_284", 0.005),
                    new ItemLoot("Leaf Bow", 0.02),
                    new ItemLoot("Elder Staff", 0.01),
                    new ItemLoot("Wakizashi of Eastern Winds", 0.01)
                    )
            )
            .Init("Woodland Swarm Tree",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("dormant",
                        new AnyHitTransition("fight")),
                    new State("fight",
                        new SwarmBombs(20),
                        new SwarmStars(),
                        new Shoot(3, count: 8, shootAngle: 45, projectileIndex: 3, coolDown: 1000)
                        ),
                    new TransformOnDeath("Woodland Mini Megamoth", 6, 6)
                    ),
                new Threshold(0.01,
                    new ItemLoot("Speed Sprout", 0.3),
                    new ItemLoot("Greater Potion of Vitality", 0.5),
                    new ItemLoot("Greater Potion of Attack", 0.5),
                    new ItemLoot("Potion of Life", 0.2),
                    new ItemLoot("Potion of Mana", 0.2),
                    new ItemLoot("Woodland Huntress Skin", 0.002),
                    new ItemLoot("Blueprint_284", 0.005),
                    new ItemLoot("Leaf Bow", 0.02),
                    new ItemLoot("Elder Staff", 0.01),
                    new ItemLoot("Wakizashi of Eastern Winds", 0.01),
                    new ItemLoot("Labyrinth Dweller's Sheath", 0.01)
                    )
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
