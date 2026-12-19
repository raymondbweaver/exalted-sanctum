using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string HudlSeptavius = "HUDL Septavius the Ghost God";

        private const int HsWhite = 0, HsRing = 4, HsBlueBig = 6, HsArrow = 7, HsSpiral = 8, HsBlue = 10, HsArrow2 = 11, HsQuad = 12,
            HsRingA = 13, HsRingB = 14, HsRingC = 15, HsSlash = 16, HsStab = 17, HsSlash2 = 18, HsStab2 = 19;

        private static Shoot ArrowCross(int projectile, int coolDown, int offset = 1)
        {
            return new Shoot(25, 4, 90, projectile, angleOffset: 45, coolDownOffset: offset, coolDown: coolDown);
        }

        private static IStateChildren[] EAttack(params IStateChildren[] more)
        {
            return With(TimedShots(3, 800, 3600, HsArrow, 4, 90, angleOffset: 45),
                With(TimedShots(8, 200, 3200, HsArrow2, 4, 90, angleOffset: 45),
                    With(TimedShots(8, 200, 3200, HsArrow2, 4, 90, angleOffset: 45 - 110),
                        With(more,
                            new Shoot(25, 12, 30, HsRing, fixedAngle: RingFirstAt(-90), coolDownOffset: 1, coolDown: 3000),
                            new Shoot(25, 12, 30, HsRing, fixedAngle: RingFirstAt(-165), coolDownOffset: 400, coolDown: 3000)))));
        }

        private static IStateChildren[] FStars()
        {
            int[,] stars = { { 200, 342 }, { 400, 234 }, { 600, 18 }, { 1000, 54 }, { 1000, 198 }, { 1400, 90 }, { 1600, 162 }, { 1800, 126 } };
            var list = new IStateChildren[stars.GetLength(0)];
            for (int i = 0; i < list.Length; i++)
                list[i] = new Shoot(25, 5, 72, HsStab, fixedAngle: stars[i, 1] + 144, coolDownOffset: stars[i, 0], coolDown: 99999);
            return list;
        }

        private static IStateChildren[] BoneSquare(double middle, int offset, int period)
        {
            var off = new[] { 11.31, 21.80, 30.96, 38.66 };
            var list = new System.Collections.Generic.List<IStateChildren>();
            for (int i = 0; i < off.Length; i++)
            {
                list.Add(new Shoot(25, 4, 90, 2 + i, fixedAngle: middle - off[i] + 135, coolDownOffset: offset, coolDown: period));
                list.Add(new Shoot(25, 4, 90, 2 + i, fixedAngle: middle + off[i] + 135, coolDownOffset: offset, coolDown: period));
            }
            list.Add(new Shoot(25, 4, 90, 6, fixedAngle: middle + 45 + 135, coolDownOffset: offset, coolDown: period));
            return list.ToArray();
        }

        private _ HeroicUndeadLair = () => Behav()
            .Init(HudlSeptavius,
                new State(
                    new HeroicHealthScale(0.5),
                    new SpawnAtHomeOnDeath("Realm Portal"),
                    new OpenHeroicArenaOnDeath(),
                    new PassDamageOnDeath("Heroic UDL Dropper", 30),
                    new State("waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(11, "spiral")
                        ),
                    new State("spiral",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Spin(HsSpiral, 3, 120, -105, 15, 400),
                        new EntitiesNotExistsTransition(30, "rise 1", "Lair Ghost Archer", "Lair Ghost Knight", "Lair Ghost Mage",
                            "Lair Ghost Paladin", "Lair Ghost Rogue", "Lair Ghost Warrior")
                        ),
                    new State("rise 1",
                        new Flash(0x4F94CD, 0.2, 10),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new SpawnAt("HUDL Spirit Orb", 3, 0),
                        new SpawnAt("HUDL Spirit Orb", 0, 3),
                        new SpawnAt("HUDL Spirit Orb", -3, 0),
                        new SpawnAt("HUDL Spirit Orb", 0, -3),
                        new CloseHeroicArena(),
                        new TimedTransition(3000, "B shield")
                        ),
                    new State("B",
                        new Spin(HsWhite, 4, 90, -173, 7, 200),
                        new Spin(HsQuad, 4, 90, 0, 0, 600, offset: 100, random: true),
                        new Order(30, "HUDL Spirit Orb", "B"),
                        new State("B shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "B open")
                            ),
                        new State("B open",
                            new HpLessTransition(0.8, "rise 2"),
                            new TimedTransition(8000, "B over")
                            )
                        ),
                    new State("B over",
                        new State("B over shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "B over fire")
                            ),
                        new State("B over fire", EAttack(new HpLessTransition(0.8, "rise 2")))
                        ),
                    new State("C",
                        new Shoot(25, 12, 30, HsRingA, fixedAngle: RingFirstAt(-75), coolDownOffset: 2000, coolDown: 9000),
                        new Shoot(25, 12, 30, HsRingC, fixedAngle: RingFirstAt(-75), coolDownOffset: 2400, coolDown: 9000),
                        new Shoot(25, 12, 30, HsRingB, fixedAngle: RingFirstAt(-75), coolDownOffset: 2800, coolDown: 9000),
                        new Shoot(25, 12, 30, HsRingA, fixedAngle: RingFirstAt(-60), coolDownOffset: 5000, coolDown: 9000),
                        new Shoot(25, 12, 30, HsRingC, fixedAngle: RingFirstAt(-60), coolDownOffset: 5400, coolDown: 9000),
                        new Shoot(25, 12, 30, HsRingB, fixedAngle: RingFirstAt(-60), coolDownOffset: 5800, coolDown: 9000),
                        new Shoot(25, 12, 30, HsRingA, fixedAngle: RingFirstAt(-45), coolDownOffset: 8000, coolDown: 9000),
                        new Shoot(25, 12, 30, HsRingC, fixedAngle: RingFirstAt(-45), coolDownOffset: 8400, coolDown: 9000),
                        new Shoot(25, 12, 30, HsRingB, fixedAngle: RingFirstAt(-45), coolDownOffset: 8800, coolDown: 9000),
                        new Order(30, "HUDL Spirit Orb", "C"),
                        new State("rise 2",
                            new Flash(0x4F94CD, 0.2, 10),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new TimedTransition(2000, "C shield")
                            ),
                        new State("C shield",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "C open")
                            ),
                        new State("C open",
                            new TimedTransition(2000, "C late")
                            ),
                        new State("C late",
                            new HpLessTransition(0.65, "rise 3")
                            )
                        ),
                    new State("phase 3",
                        new State("rise 3",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Order(30, "HUDL Spirit Orb", "D"),
                            new TimedTransition(1000, "D", randomized: false)
                            ),
                        new State("D",
                            With(TimedShots(4, 200, 2400, HsBlueBig, 8, 45, -180 + 157.5),
                                ArrowCross(HsArrow, 600),
                                new Order(30, "HUDL Spirit Orb", "D"),
                                new HpLessTransition(0.45, "rise 4"),
                                new TimedTransition(7500, "G"))
                            ),
                        new State("G",
                            new Spin(HsBlue, 8, 45, -80, 10, 200, burst: 9, pause: 1000),
                            new Order(30, "HUDL Spirit Orb", "G"),
                            new HpLessTransition(0.45, "rise 4"),
                            new TimedTransition(7500, "D")
                            )
                        ),
                    new State("phase 4",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        ArrowCross(HsArrow, 1000, 2000),
                        new Order(30, "HUDL Spirit Orb", "E"),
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
                            new EntitiesNotExistsTransition(30, "E", "Ghost Warrior of Septavius", "Ghost Mage of Septavius",
                                "Ghost Rogue of Septavius")
                            )
                        ),
                    new State("E", EAttack(new HpLessTransition(0.25, "rise 5"))),
                    new State("rise 5",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Order(30, "HUDL Spirit Orb", "F"),
                        new Shoot(25, 6, 60, HsSlash, fixedAngle: -180 + 150, coolDownOffset: 2000, coolDown: 99999),
                        new Shoot(25, 6, 60, HsStab, fixedAngle: -150 + 150, coolDownOffset: 2000, coolDown: 99999),
                        new TimedTransition(2400, "F0")
                        ),
                    new State("F",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new State("F0",
                            new Follow(0.77, 20, 3),
                            new TimedTransition(900, "F1")
                            ),
                        new State("F1",
                            new Follow(0.95, 20, 3),
                            new Shoot(25, 3, 18, HsSlash, coolDownOffset: 1, coolDown: 1200),
                            new Shoot(25, 3, 18, HsStab, coolDownOffset: 1, coolDown: 1200),
                            new Shoot(25, 3, 18, HsSlash2, coolDownOffset: 1, coolDown: 1200),
                            new Shoot(25, 2, 110, HsSlash, coolDownOffset: 1, coolDown: 1200),
                            new Shoot(25, 2, 110, HsStab, coolDownOffset: 1, coolDown: 1200),
                            new Shoot(25, 2, 110, HsSlash2, coolDownOffset: 1, coolDown: 1200),
                            new TimedTransition(3100, "F2")
                            ),
                        new State("F2", With(FStars(),
                            new Follow(0.14, 20, 3),
                            new Shoot(25, 12, 30, HsSlash, fixedAngle: RingFirstAt(-90), coolDown: 99999),
                            new TimedTransition(1900, "F3"))
                            ),
                        new State("F3",
                            new Follow(1.04, 20, 3),
                            new Shoot(25, 3, 18, HsSlash2, coolDownOffset: 1, coolDown: 400),
                            new Shoot(25, 2, 18, HsStab2, coolDownOffset: 300, coolDown: 400),
                            new Shoot(25, 2, 180, HsSlash, coolDownOffset: 300, coolDown: 400),
                            new TimedTransition(4000, "F4")
                            ),
                        new State("F4",
                            new Follow(1.67, 20, 3),
                            new Shoot(25, 2, 180, HsSlash, coolDownOffset: 300, coolDown: 400),
                            new TimedTransition(2200, "F1")
                            )
                        )
                    )
            )
            .Init("Heroic UDL Dropper",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new SuicideAfterAbsorbing(1)
                    ),
                new Threshold(0.000025,
                    new ItemLoot("Mark of Septavius", 1),
                    new ItemLoot("Greater Potion of Wisdom", 1),
                    new ItemLoot("Greater Potion of Wisdom", 1),
                    new ItemLoot("Potion of Wisdom", 0.5),
                    new TierLoot(10, ItemType.Weapon, 0.15),
                    new TierLoot(10, ItemType.Armor, 0.15),
                    new TierLoot(4, ItemType.Ring, 0.15),
                    new TierLoot(5, ItemType.Ring, 0.15),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new ItemLoot("Tarot Card Pack", 0.05),
                    new ItemLoot("Possessed Staff Pet Stone", 0.01),
                    new ItemLoot("Doom Bow", 0.01),
                    new ItemLoot("Wandering Souls Spell", 0.01),
                    new ItemLoot("Spirit's Bane", 0.01),
                    new ItemLoot("Bow of the Morning Star", 0.005)
                    )
            )
            .Init("HUDL Spirit Orb",
                new State(
                    new State("alive",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new HeroicOrbit(15, 5, HudlSeptavius, reverse: true, home: true),
                        new EntityNotExistsTransition(HudlSeptavius, 50, "gone"),
                        new State("forming", new SetStyle("SetAlt1"), new TimedTransition(2000, "whole")),
                        new State("whole", new SetStyle("SetAlt2")),
                        new State("B", new Shoot(25, 3, 15, 0, coolDownOffset: 1, coolDown: 1400)),
                        new State("C",
                            new Shoot(25, 3, 20, 2, coolDownOffset: 1, coolDown: 2800),
                            new Shoot(25, 2, 30, 1, coolDownOffset: 1400, coolDown: 2800)),
                        new State("D",
                            new Shoot(25, 5, 25, 2, coolDownOffset: 1, coolDown: 3200),
                            new Shoot(25, 4, 25, 1, coolDownOffset: 1600, coolDown: 3200)),
                        new State("G", new Shoot(25, 2, 9, 0, coolDownOffset: 1, coolDown: 2000)),
                        new State("E", new Shoot(25, 1, projectileIndex: 0, coolDownOffset: 1, coolDown: 800)),
                        new State("F", new Shoot(25, 1, projectileIndex: 0, coolDownOffset: 1, coolDown: 400))
                        ),
                    new State("gone",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new SetStyle("SetAlt3"),
                        new Decay(1200))
                    )
            )
            .Init("Heroic Lair Spectral Skeleton",
                new State(
                    new HeroicHealthScale(0.5),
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
                    new State("half",
                        new SetStyle(""),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                        new Flash(0xFFFFFF, 0.2, 10),
                        new TimedTransition(2000, "again")
                        ),
                    new State("fight", With(BoneSquare(-180, 1, 2400), With(BoneSquare(-135, 1200, 2400),
                        new Spin(7, 4, 90, -113, -7.5, 200, offset: 200),
                        new SetStyle("SetAnim1"),
                        new State("first",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1200, "open")
                            ),
                        new State("open",
                            new HpLessTransition(0.5, "half")
                            ),
                        new State("again",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(1200, "rest")
                            ),
                        new State("rest")
                        )))
                    ),
                new Threshold(0.000025,
                    new ItemLoot("Potion of Wisdom", 0.5),
                    new ItemLoot("Ring of Skeletal Specters", 0.02),
                    new ItemLoot("Doom Bow", 0.005),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(10, ItemType.Armor, 0.1)
                    )
            )
            .Init("HUDL Ghost God",
                new State(
                    new Prioritize(new Follow(0.23, 15, 8), new Wander(0.23)),
                    new Shoot(16, 7, 25, 0, coolDown: 900)
                    ),
                new ItemLoot("Potion of Wisdom", 0.05)
            )
            .Init("HUDL Spectre God",
                new State(
                    new Prioritize(new Follow(0.77, 15, 4), new Wander(0.23)),
                    new Shoot(12, 2, 0, 0, coolDown: 600),
                    new Shoot(12, 1, projectileIndex: 1, coolDownOffset: 600, coolDown: 1200)
                    ),
                new ItemLoot("Potion of Wisdom", 0.05)
            )
            .Init("HUDL Phantom God",
                new State(
                    new Prioritize(new Follow(0.77, 15, 3), new Wander(0.23)),
                    new Shoot(12, 1, projectileIndex: 0, coolDown: 200),
                    new Shoot(12, 1, projectileIndex: 1, coolDownOffset: 800, coolDown: 1200)
                    ),
                new ItemLoot("Potion of Wisdom", 0.05)
            )
            .Init("HUDL Wraith",
                new State(
                    new Prioritize(
                        new Orbit(1.22, 5, 12, null),
                        new Wander(0.5)
                        ),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 200),
                    new Shoot(10, 2, 25, 1, coolDownOffset: 200, coolDown: 800)
                    ),
                new ItemLoot("Potion of Wisdom", 0.05)
            )
            .Init("HUDL Giant Bat",
                new State(
                    new State("dash",
                        new Prioritize(
                            new Follow(1.49, 12, 1),
                            new Wander(0.23)
                            ),
                        new TimedTransition(1200, "shuffle")
                        ),
                    new State("shuffle",
                        new Wander(0.23),
                        new TimedTransition(1200, "dash")
                        ),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 600),
                    new Shoot(10, 10, 36, 1, coolDownOffset: 1800, coolDown: 9000)
                    ),
                new ItemLoot("Potion of Wisdom", 0.05)
            )
            .Init("HUDL Construct Colossus",
                new State(
                    new Prioritize(new Follow(0.41, 12, 4), new Wander(0.05)),
                    new Shoot(12, 3, 15, 0, coolDown: 1000),
                    new Shoot(12, 16, 22.5, 1, coolDownOffset: 600, coolDown: 1800)
                    ),
                new ItemLoot("Potion of Wisdom", 0.05)
            )
            .Init("HUDL Hulking Mummy",
                new State(
                    new State("fans",
                        new Follow(1.13, 12, 1),
                        new Shoot(12, 3, 24, 1, coolDownOffset: 1, coolDown: 400),
                        new Shoot(12, 2, 18, 0, coolDownOffset: 1, coolDown: 800),
                        new TimedTransition(1100, "rings")
                        ),
                    new State("rings",
                        new Wander(0.23),
                        new Shoot(12, 10, 36, 0, coolDownOffset: 600, coolDown: 800),
                        new TimedTransition(3100, "fans")
                        )
                    ),
                new ItemLoot("Potion of Wisdom", 0.05)
            )
            .Init("HUDL Skeletal Magistrate",
                new State(
                    new Prioritize(
                        new StayBack(0.59, 6),
                        new StayCloseToSpawn(0.23, 5),
                        new Wander(0.23)
                        ),
                    new Shoot(25, 10, 36, 1, fixedAngle: 270 + 162, coolDownOffset: 1, coolDown: 4400),
                    new Shoot(25, 10, 36, 2, fixedAngle: 288 + 162, coolDownOffset: 200, coolDown: 4400),
                    new Shoot(12, 1, projectileIndex: 0, coolDown: 400)
                    ),
                new ItemLoot("Potion of Wisdom", 0.05)
            )
            .Init("HUDL Brown Slime",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.23, 6), new Wander(0.23)),
                    new Shoot(12, 3, 9, 0, coolDown: 1000),
                    new Shoot(12, 2, 50, 1, coolDown: 2000),
                    new SpawnOnDeath("Lair Big Brown Slime", 1.0, 3)
                    ),
                new ItemLoot("Potion of Wisdom", 0.05)
            )
            .Init("HUDL Black Slime",
                new State(
                    new StayCloseToSpawn(0.05, 3),
                    new Wander(0.05),
                    new Spin(0, 1, 0, 0, 0, 800, random: true),
                    new Spin(1, 2, 20, 0, 0, 1600, random: true),
                    new SpawnOnDeath("Lair Big Black Slime", 1.0, 2)
                    ),
                new ItemLoot("Potion of Wisdom", 0.05)
            )
            .Init("HUDL Living Armor Trigger",
                new State(
                    new State("still", new PlayerWithinTransition(4, "wake")),
                    new State("wake", new Transform("HUDL Living Armor Animation"))
                    )
            )
            .Init("HUDL Living Armor Animation",
                new State(new State("rising", new TimedTransition(1800, "rise")), new State("rise", new Transform("HUDL Living Armor")))
            )
            .Init("HUDL Living Armor",
                new State(
                    new Follow(0.72, 12, 3),
                    new Shoot(12, 3, 18, 0, coolDown: 1200),
                    new Shoot(12, 3, 18, 1, coolDown: 1200),
                    new Shoot(12, 3, 18, 2, coolDown: 1200)
                    )
            )
            .Init("UDL Living Skeleton Trigger",
                new State(
                    new State("still", new PlayerWithinTransition(4.2, "wake")),
                    new State("wake", new Transform("UDL Living Skeleton Animation"))
                    )
            )
            .Init("UDL Living Skeleton Animation",
                new State(new State("rising", new TimedTransition(1000, "rise")), new State("rise", new Transform("UDL Living Skeleton")))
            )
            .Init("UDL Living Skeleton",
                new State(
                    new Follow(0.59, 12, 3),
                    new Shoot(12, 3, 18, 0, coolDown: 1400),
                    new Shoot(12, 3, 18, 1, coolDown: 1400),
                    new Shoot(12, 3, 18, 2, coolDown: 1400)
                    )
            )
            .Init("HUDL Blast Trap", Trap(0, new Shoot(10, 6, 15, 0, coolDownOffset: 200, coolDown: 10000)))
            .Init("HUDL Boomerang Trap", Trap(0, new Shoot(10, 8, 45, 0, fixedAngle: 0 + 157.5, coolDownOffset: 200, coolDown: 10000)))
            .Init("HUDL Burst Trap", Trap(0, new Shoot(10, 12, 30, 0, fixedAngle: 0 + 165, coolDownOffset: 200, coolDown: 10000)))
            .Init("HUDL Silence Trap", Trap(0, new Shoot(10, 10, 36, 0, fixedAngle: 0 + 162, coolDownOffset: 200, coolDown: 10000)))
            .Init("HUDL Spiral Trap", Trap(1800, new Spin(0, 2, 180, 298, 28, 200, burst: 10, pause: 99999, offset: 200)))
            .Init("HUDL Split Trap", Trap(1000,
                new Spin(0, 2, 180, 315, 90, 600, burst: 2, pause: 99999, offset: 200),
                new Spin(0, 2, 30, 285, 90, 600, burst: 2, pause: 99999, offset: 400),
                new Spin(0, 2, 30, 105, 90, 600, burst: 2, pause: 99999, offset: 400)))
            ;

        private static State Trap(int last, params IStateChildren[] shots)
        {
            var fire = new System.Collections.Generic.List<IStateChildren>(shots) { new SetStyle("SetAlt2"), new Decay(400 + last) };
            return new State(
                new State("armed", new PlayerWithinTransition(4, "lit")),
                new State("lit", new SetStyle("SetAlt1"), new TimedTransition(400, "fire")),
                new State("fire", fire.ToArray())
                );
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
