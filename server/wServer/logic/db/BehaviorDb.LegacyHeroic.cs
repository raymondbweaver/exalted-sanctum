using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int HmWhite = 0, HmShield = 2, HmBig = 3, HmShieldBig = 4, HmBreath = 5, HmStorm = 7;

        private const int HsvWhite = 0, HsvSpirit = 1, HsvStar = 2, HsvLarge = 4, HsvOrb = 5, HsvEther = 6, HsvPurple = 7;

        private _ LegacyHeroic = () => Behav()
            .Init("Heroic Archdemon Malphas",
                new State(
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(10, "rise")
                        ),
                    new State("rise",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Spawn("Heroic Malphas Protector", 4, 1),
                        new TimedTransition(8000, "1 flash")
                        ),
                    new State("cycle",
                        new Spawn("Heroic Malphas Protector", 4, 0, coolDown: 4000),
                        new State("1 flash",
                            new ChangeSize(20, 100),
                            new Flash(0xffffffff, 0.3, 5),
                            new TimedTransition(3000, "1")
                            ),
                        new State("1",
                            new Spawn("Heroic Malphas Missile", 3, 1, coolDown: 1500),
                            new Shoot(15, 1, projectileIndex: HmWhite, coolDown: 600),
                            new Follow(0.14, 15, 2),
                            new TimedTransition(8000, "1 rest")
                            ),
                        new State("1 rest", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "2")),
                        new State("2",
                            new ChangeSize(20, 70),
                            new Wander(0.6),
                            new StayCloseToSpawn(0.6, 8),
                            new Shoot(25, 6, 60, HmShield, coolDown: 1200),
                            new Shoot(15, 1, projectileIndex: HmWhite, coolDown: 800),
                            new TimedTransition(8000, "2 rest")
                            ),
                        new State("2 rest", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "3")),
                        new State("3",
                            new ChangeSize(20, 140),
                            new Wander(0.15),
                            new StayCloseToSpawn(0.15, 2),
                            new Shoot(25, 3, 120, HmShieldBig, coolDown: 1400),
                            new Shoot(15, 1, projectileIndex: HmBig, coolDown: 2000),
                            new Shoot(15, 1, projectileIndex: HmBig, coolDownOffset: 300, coolDown: 2000),
                            new TimedTransition(8000, "3 rest")
                            ),
                        new State("3 rest", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "4")),
                        new State("4",
                            new ChangeSize(20, 100),
                            new TossObject("Heroic Malphas Flamer", 5, 45, coolDown: 999999),
                            new TossObject("Heroic Malphas Flamer", 5, 135, coolDown: 999999),
                            new TossObject("Heroic Malphas Flamer", 5, 225, coolDown: 999999),
                            new TossObject("Heroic Malphas Flamer", 5, 315, coolDown: 999999),
                            new Spawn("Heroic Malphas Flamer", 4, 0, coolDown: 2000),
                            new Shoot(15, 1, projectileIndex: HmWhite, coolDown: 1500),
                            new TimedTransition(8000, "4 rest")
                            ),
                        new State("4 rest",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Order(30, "Heroic Malphas Flamer", "gone"),
                            new HpLessTransition(0.65, "5"),
                            new TimedTransition(1000, "1 flash")
                            ),
                        new State("5",
                            new ChangeSize(20, 100),
                            new ShootTurning(25, 4, 90, HmStorm, 0, 17, coolDown: 200),
                            new TimedTransition(8000, "5 rest")
                            ),
                        new State("5 rest",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new HpLessTransition(0.3, "6"),
                            new TimedTransition(1000, "1 flash")
                            ),
                        new State("6",
                            new ShootTurning(25, 3, 120, HmBreath, 0, 8, coolDown: 300),
                            new Shoot(25, 3, 20, HmBig, coolDown: 1800),
                            new TimedTransition(8000, "6 rest")
                            ),
                        new State("6 rest", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "1 flash"))
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Vitality", 1),
                    new ItemLoot("Greater Potion of Vitality", 0.5),
                    new ItemLoot("Greater Potion of Defense", 0.5),
                    new TierLoot(10, ItemType.Weapon, 0.2),
                    new TierLoot(11, ItemType.Weapon, 0.1),
                    new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.2),
                    new TierLoot(11, ItemType.Armor, 0.1),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(4, ItemType.Ability, 0.2),
                    new TierLoot(5, ItemType.Ability, 0.1),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(4, ItemType.Ring, 0.2),
                    new TierLoot(5, ItemType.Ring, 0.1),
                    new ItemLoot("Demon Frog Egg", 0.01),
                    new ItemLoot("2MysticST0", 0.01),
                    new ItemLoot("2MysticST1", 0.01),
                    new ItemLoot("2MysticST2", 0.01),
                    new ItemLoot("2MysticST3", 0.01),
                    new ItemLoot("Demon Blade", 0.02),
                    new ItemLoot("Sword of Illumination", 0.01)
                    )
            )
            .Init("Heroic Malphas Protector",
                new State(
                    new Shoot(19, 1, projectileIndex: 0, coolDown: 800),
                    new State("circle",
                        new EntityNotExistsTransition("Heroic Archdemon Malphas", 60, "still"),
                        new OrbitSlots(1.22, 5, 4, "Heroic Archdemon Malphas")
                        ),
                    new State("still")
                    )
            )
            .Init("Heroic Malphas Missile",
                new State(
                    new State("chase",
                        new Follow(1.27, acquireRange: 20, range: 0),
                        new TimedTransition(1600, "flash")
                        ),
                    new State("flash",
                        new Flash(0xffffffff, 0.15, 3),
                        new TimedTransition(600, "explode")
                        ),
                    new State("explode",
                        new Shoot(10, 8, 45, 0, fixedAngle: 157.5, coolDown: 10000),
                        new Decay(200)
                        )
                    )
            )
            .Init("Heroic Malphas Flamer",
                new State(
                    new State("chase",
                        new Follow(0.6, 15, 2),
                        new TimedTransition(2000, "flame")
                        ),
                    new State("flame",
                        new Shoot(8, 1, projectileIndex: 0, coolDown: 100),
                        new TimedTransition(1500, "chase")
                        ),
                    new State("gone", new Decay(100))
                    )
            )
            .Init("Heroic White Demon of the Abyss",
                new State(
                    new State("idle",
                        new PlayerWithinTransition(10, "fight")
                        ),
                    new State("fight",
                        new Follow(0.5, 12, 3),
                        new Shoot(15, 5, 10, 0, coolDown: 1000),
                        new Shoot(20, 1, projectileIndex: 1, coolDown: 2400),
                        new TimedTransition(5000, "lunge")
                        ),
                    new State("lunge",
                        new Charge(2.5, 10, coolDown: 3000),
                        new Shoot(6, 12, 30, 2, coolDownOffset: 600, coolDown: 10000),
                        new TimedTransition(1200, "fight")
                        )
                    ),
                new ItemLoot("Greater Potion of Defense", 0.05),
                new ItemLoot("Greater Potion of Vitality", 0.05)
            )

            .Init("Heroic Septavius the Ghost God",
                new State(
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Spawn("Heroic Lair Ghost Archer", 2, 1, coolDown: 999999),
                        new Spawn("Heroic Lair Ghost Knight", 2, 1, coolDown: 999999),
                        new Spawn("Heroic Lair Ghost Mage", 2, 1, coolDown: 999999),
                        new Spawn("Heroic Lair Ghost Paladin", 2, 1, coolDown: 999999),
                        new Spawn("Heroic Lair Ghost Rogue", 2, 1, coolDown: 999999),
                        new Spawn("Heroic Lair Ghost Warrior", 2, 1, coolDown: 999999),
                        new PlayerWithinTransition(10, "rise")
                        ),
                    new State("rise",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(8000, "A")
                        ),
                    new State("cycle",
                        new State("A",
                            new Flash(0xffffffff, 0.2, 3),
                            new TossObject("Heroic Ghost Warrior of Septavius", 3, randomToss: true, coolDown: 999999),
                            new TossObject("Heroic Ghost Warrior of Septavius", 3, randomToss: true, coolDown: 999999),
                            new TossObject("Heroic Ghost Mage of Septavius", 3, randomToss: true, coolDown: 999999),
                            new TossObject("Heroic Ghost Mage of Septavius", 3, randomToss: true, coolDown: 999999),
                            new TossObject("Heroic Ghost Rogue of Septavius", 3, randomToss: true, coolDown: 999999),
                            new Shoot(25, 3, 15, HsvOrb, coolDownOffset: 600, coolDown: 600),
                            new TimedTransition(8000, "A rest")
                            ),
                        new State("A rest", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "B")),
                        new State("B",
                            new Shoot(25, 4, 90, HsvStar, fixedAngle: 45, coolDown: 1600),
                            new Shoot(25, 1, projectileIndex: HsvSpirit, coolDown: 400),
                            new Follow(0.1, 15, 1),
                            new TimedTransition(8000, "B rest")
                            ),
                        new State("B rest", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "C")),
                        new State("C",
                            new ReturnToSpawn(speed: 0.5),
                            new ShootTurning(25, 3, 120, HsvWhite, 0, 12, coolDown: 200),
                            new Shoot(25, 1, projectileIndex: HsvLarge, coolDown: 1500),
                            new TimedTransition(8000, "C rest")
                            ),
                        new State("C rest",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new HpLessTransition(0.65, "D"),
                            new TimedTransition(1000, "A")
                            ),
                        new State("D",
                            new ShootTurning(25, 4, 90, HsvEther, 0, 3, coolDown: 200),
                            new ShootTurning(25, 3, projectileIndex: HsvStar, scatter: true, coolDown: 1200),
                            new TimedTransition(8000, "D rest")
                            ),
                        new State("D rest",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new HpLessTransition(0.3, "E"),
                            new TimedTransition(1000, "A")
                            ),
                        new State("E",
                            new Shoot(25, 4, 90, HsvLarge, coolDown: 2400),
                            new Shoot(25, 4, 90, HsvPurple, coolDownOffset: 400, coolDown: 150),
                            new TimedTransition(8000, "E rest")
                            ),
                        new State("E rest", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "A"))
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Wisdom", 1),
                    new ItemLoot("Greater Potion of Wisdom", 0.5),
                    new TierLoot(10, ItemType.Weapon, 0.2),
                    new TierLoot(11, ItemType.Weapon, 0.1),
                    new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.2),
                    new TierLoot(11, ItemType.Armor, 0.1),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(4, ItemType.Ability, 0.2),
                    new TierLoot(5, ItemType.Ability, 0.1),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(4, ItemType.Ring, 0.2),
                    new TierLoot(5, ItemType.Ring, 0.1),
                    new ItemLoot("NecroST0", 0.01),
                    new ItemLoot("NecroST1", 0.01),
                    new ItemLoot("NecroST2", 0.01),
                    new ItemLoot("NecroST3", 0.01),
                    new ItemLoot("Doom Bow", 0.02),
                    new ItemLoot("Bow of the Morning Star", 0.01)
                    )
            )
            .Init("Heroic Lair Ghost Archer",
                new State(new Wander(0.5), new StayCloseToSpawn(0.5, 6), new Shoot(15, 1, coolDown: 1000)))
            .Init("Heroic Lair Ghost Knight",
                new State(new Charge(3, 10, coolDown: 1500), new Shoot(5, 1, coolDown: 1000)))
            .Init("Heroic Lair Ghost Mage",
                new State(new Follow(0.5, 15, 3), new Shoot(15, 1, coolDown: 1000)))
            .Init("Heroic Lair Ghost Paladin",
                new State(new Follow(0.6, 12, 1), new Shoot(5, 1, coolDown: 1000)))
            .Init("Heroic Lair Ghost Rogue",
                new State(new Follow(0.7, 12, 1), new Shoot(5, 1, coolDown: 1000)))
            .Init("Heroic Lair Ghost Warrior",
                new State(new Follow(0.6, 12, 1), new Shoot(5, 1, coolDown: 1000)))
            .Init("Heroic Ghost Mage of Septavius",
                new State(new Wander(0.5), new StayCloseToSpawn(0.5, 6), new Shoot(18, 1, coolDown: 200)))
            .Init("Heroic Ghost Rogue of Septavius",
                new State(new Follow(0.8, 15, 1), new Shoot(6, 1, coolDown: 1000)))
            .Init("Heroic Ghost Warrior of Septavius",
                new State(new Follow(0.7, 15, 1), new Shoot(5, 1, coolDown: 1000)));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
