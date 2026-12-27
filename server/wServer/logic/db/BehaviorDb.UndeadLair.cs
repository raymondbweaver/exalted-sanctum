﻿using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.logic.loot;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int SeptWhite = 0, SeptBoomerang = 1, SeptStar = 2, SeptRing = 4, SeptFast = 5, SeptBlueBig = 6, SeptArrow = 7,
            SeptSpiral = 8, SeptTriple = 9, SeptBlue = 10;

        private static IStateChildren[] TimedShots(int n, int step, int period, int projectile, int count = 1, double gap = 0,
            double? firstAngle = null, double turn = 0, double angleOffset = 0, int start = 0)
        {
            return Enumerable.Range(0, n).Select(i => (IStateChildren) new Shoot(25, count, gap, projectile,
                fixedAngle: firstAngle == null ? (double?) null : firstAngle.Value + turn * i, angleOffset: angleOffset,
                coolDownOffset: start + step * i + 1, coolDown: period)).ToArray();
        }

        private static double RingFirstAt(double first) { return first + 165; }

        private _ UndeadLair = () => Behav()
            .Init("Septavius the Ghost God",
                new State(
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new State("look",
                            new EntityExistsTransition("Lair Ghost Knight", 14, "room set"),
                            new TimedTransition(600, "place")
                            ),
                        new State("place",
                            new TossObject("Lair Ghost Knight", 2.83, 135, coolDown: 999999),
                            new TossObject("Lair Ghost Knight", 2.83, 315, coolDown: 999999),
                            new TossObject("Lair Ghost Paladin", 2.83, 45, coolDown: 999999),
                            new TossObject("Lair Ghost Paladin", 2.83, 225, coolDown: 999999),
                            new Spawn("Lair Ghost Archer", 2, 1),
                            new Spawn("Lair Ghost Mage", 2, 1),
                            new Spawn("Lair Ghost Rogue", 2, 1),
                            new Spawn("Lair Ghost Warrior", 2, 1),
                            new TimedTransition(200, "room set")
                            ),
                        new State("room set",
                            new PlayerWithinTransition(10, "spiral")
                            )
                        ),
                    new State("spiral", With(TimedShots(8, 400, 3200, SeptSpiral, 3, 120, 255 + 120, 15),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new EntitiesNotExistsTransition(30, "1A", "Lair Ghost Archer", "Lair Ghost Knight", "Lair Ghost Mage",
                            "Lair Ghost Paladin", "Lair Ghost Rogue", "Lair Ghost Warrior"))
                        ),
                    new State("phase 1",
                        new HpLessTransition(0.7, "rise 2"),
                        new State("1A", With(TimedShots(8, 400, 3200, SeptWhite, 3, 120, 255 + 120, 15),
                            new Shoot(25, 3, 120, SeptTriple, coolDownOffset: 1, coolDown: 800),
                            new StayCloseToSpawn(0.37, 4),
                            new Wander(0.37),
                            new State("1A shield",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2000, "1A open")
                                ),
                            new State("1A open",
                                new TimedTransition(7300, "1B")
                                ))
                            ),
                        new State("1B",
                            With(TimedShots(4, 610, 4060, SeptArrow, 3, 15),
                                With(TimedShots(10, 200, 4060, SeptArrow, start: 2030),
                                    new Shoot(25, 12, 30, SeptRing, fixedAngle: RingFirstAt(270), coolDown: 2030),
                                    new Follow(0.46, 15, 3),
                                    new TimedTransition(7300, "1A")))
                            )
                        ),
                    new State("phase 2",
                        new Shoot(25, 12, 30, SeptRing, fixedAngle: RingFirstAt(285), coolDownOffset: 2000, coolDown: 4830),
                        new Shoot(25, 12, 30, SeptRing, fixedAngle: RingFirstAt(300), coolDownOffset: 3610, coolDown: 4830),
                        new Shoot(25, 12, 30, SeptRing, fixedAngle: RingFirstAt(315), coolDownOffset: 5220, coolDown: 4830),
                        new StayCloseToSpawn(0.23, 3),
                        new Wander(0.23),
                        new State("rise 2",
                            new Flash(0x4F94CD, 0.2, 10),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new TimedTransition(2000, "2 shield")
                            ),
                        new State("2 shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "2 open")
                            ),
                        new State("2 open",
                            new HpLessTransition(0.5, "3B")
                            )
                        ),
                    new State("phase 3",
                        new HpLessTransition(0.33, "rise 4"),
                        new ReturnToSpawn(speed: 0.5),
                        new State("3B",
                            With(TimedShots(7, 200, 2220, SeptBlue, 8, 45, 280 + 157.5, 10),
                                new TimedTransition(8880, "3A"))
                            ),
                        new State("3A",
                            new Shoot(25, 8, 45, SeptBlueBig, fixedAngle: 202.5 + 157.5, coolDownOffset: 1, coolDown: 3620),
                            new Shoot(25, 8, 45, SeptBlueBig, fixedAngle: 225 + 157.5, coolDownOffset: 1811, coolDown: 3620),
                            new Shoot(25, 4, 90, SeptArrow, angleOffset: 45, coolDownOffset: 400, coolDown: 1000),
                            new TimedTransition(8880, "3B")
                            )
                        ),
                    new State("phase 4",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Shoot(25, 4, 90, SeptArrow, angleOffset: 45, coolDownOffset: 2400, coolDown: 1000),
                        new State("rise 4",
                            new Flash(0x4F94CD, 0.2, 10),
                            new TimedTransition(2000, "summon")
                            ),
                        new State("summon",
                            new Spawn("Ghost Warrior of Septavius", 3, 1),
                            new Spawn("Ghost Mage of Septavius", 2, 1),
                            new Spawn("Ghost Rogue of Septavius", 2, 1),
                            new TimedTransition(400, "guarded")
                            ),
                        new State("guarded",
                            new EntitiesNotExistsTransition(30, "5", "Ghost Warrior of Septavius", "Ghost Mage of Septavius",
                                "Ghost Rogue of Septavius")
                            )
                        ),
                    new State("5",
                        new Shoot(25, 12, 30, SeptRing, fixedAngle: RingFirstAt(270), coolDownOffset: 1, coolDown: 1610),
                        new Shoot(25, 4, 90, SeptArrow, angleOffset: 45, coolDownOffset: 1000, coolDown: 1000),
                        new Wander(0.05)
                        )
                    ),
                new Threshold(0.000025,
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1),
                    new TierLoot(3, ItemType.Ring, 0.05),
                    new TierLoot(8, ItemType.Weapon, 0.05),
                    new TierLoot(4, ItemType.Ability, 0.05),
                    new TierLoot(4, ItemType.Ring, 0.025),
                    new TierLoot(7, ItemType.Armor, 0.1),
                    new TierLoot(8, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.01),
                    new ItemLoot("Potion of Wisdom", 1),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Doom Bow", 0.01),
                    new ItemLoot("Sword of Light", 0.01),
                    new ItemLoot("Wandering Souls Spell", 0.01),
                    new ItemLoot("NecroST0", 0.01),
                    new ItemLoot("NecroST2", 0.01),
                    new ItemLoot("Tarot Card Pack", 0.01),
                    new ItemLoot("Spectral Arrowhead x5", 0.01),
                    new ItemLoot("Blueprint_279", 0.01),
                    new ItemLoot("Possessed Staff Pet Stone", 0.01)
                    )
            )
            .Init("Ghost Mage of Septavius",
                new State(
                    new Prioritize(
                        new Protect(0.72, "Septavius the Ghost God", 12, 6, 3),
                        new Follow(0.72, 10, 5)
                        ),
                    new Wander(0.35),
                    new Shoot(10, 1, coolDown: 200)
                    ),
                new ItemLoot("Health Potion", 0.25),
                new ItemLoot("Magic Potion", 0.25)
            )
            .Init("Ghost Rogue of Septavius",
                new State(
                    new Prioritize(
                        new Protect(0.77, "Septavius the Ghost God", 12, 6, 3),
                        new Follow(0.77, 10, 4)
                        ),
                    new Wander(0.46),
                    new Shoot(8, 1, coolDown: 1000)
                    ),
                new ItemLoot("Health Potion", 0.25),
                new ItemLoot("Magic Potion", 0.25)
            )
            .Init("Ghost Warrior of Septavius",
                new State(
                    new Prioritize(
                        new Protect(0.68, "Septavius the Ghost God", 12, 6, 3),
                        new Follow(0.68, 10, 4)
                        ),
                    new Wander(0.26),
                    new Shoot(8, 1, coolDown: 1000)
                    ),
                new ItemLoot("Health Potion", 0.25),
                new ItemLoot("Magic Potion", 0.25)
            )
            .Init("Lair Ghost Archer",
                new State(
                    new Follow(0.41, 10, 7),
                    new Wander(0.25),
                    new Shoot(10, 1, coolDown: 600)
                    ),
                new ItemLoot("Health Potion", 0.25),
                new ItemLoot("Magic Potion", 0.25)
            )
            .Init("Lair Ghost Knight",
                new State(
                    new Shoot(10, 1, coolDown: 600)
                    ),
                new ItemLoot("Health Potion", 0.25),
                new ItemLoot("Magic Potion", 0.25)
            )
            .Init("Lair Ghost Mage",
                new State(
                    new Follow(0.41, 10, 6),
                    new Wander(0.25),
                    new Shoot(10, 1, coolDown: 200)
                    ),
                new ItemLoot("Health Potion", 0.25),
                new ItemLoot("Magic Potion", 0.25)
            )
            .Init("Lair Ghost Paladin",
                new State(
                    new Shoot(10, 1, coolDown: 600)
                    ),
                new ItemLoot("Health Potion", 0.25),
                new ItemLoot("Magic Potion", 0.25)
            )
            .Init("Lair Ghost Rogue",
                new State(
                    new Follow(0.59, 10, 5),
                    new Wander(0.3),
                    new Shoot(10, 1, coolDown: 400)
                    ),
                new ItemLoot("Health Potion", 0.25),
                new ItemLoot("Magic Potion", 0.25)
            )
            .Init("Lair Ghost Warrior",
                new State(
                    new Follow(0.45, 10, 5),
                    new Wander(0.25),
                    new Shoot(10, 1, coolDown: 800)
                    ),
                new ItemLoot("Health Potion", 0.25),
                new ItemLoot("Magic Potion", 0.25)
            )

            .Init("Lair Skeleton",
                new State(
                    new Shoot(6, coolDown: 1000),
                    new Prioritize(
                        new Follow(0.86, 10, 3),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair Skeleton King",
                new State(
                    new Shoot(10, 3, 9, coolDown: 1000),
                    new Prioritize(
                        new Follow(0.95, 10, 6),
                        new Wander(0.37)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.01,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    )
            )
            .Init("Lair Skeleton Mage",
                new State(
                    new Shoot(10, coolDown: 600),
                    new Prioritize(
                        new Follow(0.95, 10, 6),
                        new Wander(0.37)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair Skeleton Swordsman",
                new State(
                    new Shoot(5, coolDown: 600),
                    new Prioritize(
                        new Follow(0.86, 10, 3),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair Skeleton Veteran",
                new State(
                    new Shoot(5, 5, 25, coolDown: 2000),
                    new Prioritize(
                        new Follow(0.77, 10, 3),
                        new Wander(0.4)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair Mummy",
                new State(
                    new ShootVolleys(10, new[] { new ShootVolleys.Volley(0), new ShootVolleys.Volley(1) }, 1000),
                    new Prioritize(
                        new Follow(0.77, 12.2, 2.6, skip: 0.49),
                        new Wander(0.37)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair Mummy King",
                new State(
                    new Shoot(10, coolDown: 600),
                    new Prioritize(
                        new Follow(0.461, 12.25, 1.25, skip: 0.40),
                        new Wander(0.45)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair Mummy Pharaoh",
                new State(
                    new Shoot(10, 2, 15, coolDown: 800),
                    new Prioritize(
                        new Follow(0.77, 10, 5),
                        new Wander(0.37)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.01,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    )
            )

            .Init("Lair Big Brown Slime",
                new State(
                    new Shoot(10, 3, 9, coolDown: 2000),
                    new Prioritize(
                        new Follow(0.34, 10, 5),
                        new Wander(0.34)
                        ),
                    new SpawnOnDeath("Lair Little Brown Slime", 1.0, 3)
                    )
            )
            .Init("Lair Little Brown Slime",
                new State(
                    new Shoot(10, 2, 9, coolDown: 2400),
                    new Prioritize(
                        new Follow(0.36, 10, 5),
                        new Wander(0.36)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair Big Black Slime",
                new State(
                    new ShootTurning(10, scatter: true, coolDown: 1400),
                    new Wander(0.05),
                    new SpawnOnDeath("Lair Medium Black Slime", 1.0, 2)
                    )
            )
            .Init("Lair Medium Black Slime",
                new State(
                    new ShootTurning(10, scatter: true, coolDown: 1600),
                    new Wander(0.12),
                    new SpawnOnDeath("Lair Little Black Slime", 1.0, 2)
                    )
            )
            .Init("Lair Little Black Slime",
                new State(
                    new ShootTurning(10, scatter: true, coolDown: 1800),
                    new Wander(0.05)
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )

            .Init("Lair Construct Giant",
                new State(
                    new Prioritize(
                        new Follow(0.77, 12, 6),
                        new Wander(0.37)
                        ),
                    new Shoot(12, 7, 25, coolDown: 1800),
                    new Shoot(10, projectileIndex: 1, predictive: 1, coolDown: 5000)
                    ),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.01,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    )
            )
            .Init("Lair Construct Titan",
                new State(
                    new Prioritize(
                        new Follow(0.77, 12, 6),
                        new Wander(0.23)
                        ),
                    new Shoot(10, 5, 35, coolDown: 1400),
                    new Shoot(10, projectileIndex: 1, predictive: 1, coolDown: 1000)
                    ),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.01,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    )
            )

            .Init("Lair Brown Bat",
                new State(
                    new Prioritize(
                        new Follow(1.13, 15, 5),
                        new Wander(1.13)
                        ),
                    new Shoot(8, coolDown: 800)
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair Ghost Bat",
                new State(
                    new Prioritize(
                        new Follow(1.13, 15, 6),
                        new Wander(1.13)
                        ),
                    new Shoot(8, coolDown: 800)
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )

            .Init("Lair Reaper",
                new State(
                    new Shoot(4, coolDown: 200),
                    new Prioritize(
                        new Follow(1.04, 12, 2),
                        new Wander(0.3)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.01,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    )
            )
            .Init("Lair Vampire",
                new State(
                    new Shoot(10, predictive: 1, coolDown: 600),
                    new Shoot(8, projectileIndex: 1, coolDown: 1000),
                    new Prioritize(
                        new Follow(0.37, 10, 4),
                        new Wander(0.3)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair Vampire King",
                new State(
                    new Shoot(10, predictive: 1, coolDown: 600),
                    new Shoot(8, 3, 9, 1, coolDown: 1000),
                    new Prioritize(
                        new Follow(0.72, 10, 4),
                        new Wander(0.3)
                        )
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05),
                new TierLoot(5, ItemType.Armor, 0.2),
                new Threshold(0.01,
                    new TierLoot(6, ItemType.Weapon, 0.2),
                    new TierLoot(7, ItemType.Weapon, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.1)
                    )
            )

            .Init("Lair Grey Spectre",
                new State(
                    new Wander(0.23),
                    new Shoot(10, coolDown: 1200)
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair Blue Spectre",
                new State(
                    new Wander(0.23),
                    new Shoot(10, coolDown: 1200)
                    ),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05)
            )
            .Init("Lair White Spectre",
                new State(
                    new Wander(0.23),
                    new Shoot(10, coolDown: 1200)
                    )
            )
            .Init("Lair Blast Trap", Trap(0, new Shoot(10, 6, 15, 0, coolDownOffset: 200, coolDown: 10000)))
            .Init("Lair Boomerang Trap", Trap(0, new Shoot(10, 8, 45, 0, fixedAngle: 0 + 157.5, coolDownOffset: 200, coolDown: 10000)))
            .Init("Lair Burst Trap", Trap(0, new Shoot(10, 12, 30, 0, fixedAngle: 0 + 165, coolDownOffset: 200, coolDown: 10000)))
            .Init("Lair Silence Trap", Trap(0, new Shoot(10, 10, 36, 0, fixedAngle: 0 + 162, coolDownOffset: 200, coolDown: 10000)))

            .Init("Lair Spectral Skeleton",
                new State(
                    new State("asleep",
                        new SetStyle("SetAlt1"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                        new PlayerWithinTransition(9, "wake")
                        ),
                    new State("wake",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                        new Flash(0xFFFFFF, 0.2, 5),
                        new TimedTransition(1000, "wake 2")
                        ),
                    new State("wake 2",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                        new Flash(0xFFFFFF, 0.2, 5),
                        new TimedTransition(1000, "first")
                        ),
                    new State("fight", With(BoneSquare(45, 1, 2400), With(BoneSquare(90, 1200, 2400),
                        new LairBomb(3, 90, 1600, 15, 1200, 1),
                        new SetStyle("SetAnim1"),
                        new State("first",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1200, "open")
                            ),
                        new State("open",
                            new HpLessTransition(0.5, "half")
                            )
                        ))),
                    new State("half",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                        new Flash(0xFFFFFF, 0.2, 10),
                        new TimedTransition(2000, "again")
                        ),
                    new State("faster", With(BoneSquare(45, 1, 4000), With(BoneSquare(67.5, 1000, 4000), With(BoneSquare(90, 2000, 4000),
                        With(BoneSquare(112.5, 3000, 4000),
                        new LairBomb(2.5, 90, 1000, 15, 1200, 1),
                        new State("again",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1200, "rest")
                            ),
                        new State("rest")
                        )))))
                    ),
                SeptaviusRows().Concat(new ILootDef[]
                {
                    new Threshold(0.000025,
                        new TierLoot(7, ItemType.Weapon, 0.1),
                        new TierLoot(8, ItemType.Weapon, 0.05),
                        new TierLoot(7, ItemType.Armor, 0.1),
                        new TierLoot(8, ItemType.Armor, 0.05),
                        new ItemLoot("Potion of Wisdom", 1),
                        new ItemLoot("Wine Cellar Incantation", 0.01),
                        new ItemLoot("Doom Bow", 0.01),
                        new ItemLoot("Ring of Skeletal Specters", 0.01),
                        new ItemLoot("Blueprint_277", 0.005)
                        )
                }).ToArray()
            )
            ;
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
