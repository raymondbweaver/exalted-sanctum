using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string LibraryMaggot = "Library Maggot", LibraryDeholder = "Library Deholder", LibraryEye = "Library Eye of the Edified";

        private const int BeholderBolt = 0, BeholderStar = 1;
        private const int HandGun = 0, HandGunBig = 1, HandGunMid = 2, HandGunSmall = 3, HandNail1 = 5, HandNail2 = 6, HandNail3 = 7,
            HandNail4 = 8;
        private const int SpecterHalberd = 0, SpecterHalberdBig = 1, SpecterHarbinger = 2;

        private static ILootDef LibraryMidRows()
        {
            return new Threshold(0.01,
                new TierLoot(5, ItemType.Armor, 0.1),
                new TierLoot(7, ItemType.Weapon, 0.05),
                new TierLoot(8, ItemType.Weapon, 0.05),
                new TierLoot(9, ItemType.Weapon, 0.025),
                new TierLoot(3, ItemType.Ability, 0.05),
                new TierLoot(4, ItemType.Ability, 0.025),
                new TierLoot(6, ItemType.Armor, 0.05),
                new TierLoot(3, ItemType.Ring, 0.05),
                new TierLoot(4, ItemType.Ring, 0.025)
                );
        }

        private static ILootDef[] LibraryBodyLoot()
        {
            return new ILootDef[]
            {
                LibraryMidRows(),
                new Threshold(0.01, new ItemLoot("Ronin's Wakizashi", 0.005))
            };
        }

        private static ILootDef[] LibraryLightLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.2),
                new ItemLoot("Magic Potion", 0.2),
                new Threshold(0.01,
                    new TierLoot(7, ItemType.Weapon, 0.02),
                    new TierLoot(7, ItemType.Armor, 0.02),
                    new TierLoot(3, ItemType.Ring, 0.01)
                    )
            };
        }

        private _ CursedLibrary = () => Behav()
            .Init("Library Beholder",
                new State(
                    new Prioritize(
                        new Follow(0.77, 10, 7),
                        new Wander(0.227)
                        ),
                    new Shoot(12, 5, 72, BeholderBolt, coolDown: 800),
                    new Shoot(12, projectileIndex: BeholderStar, predictive: 1, coolDown: 1010)
                    ),
                new Threshold(0.01,
                    new TierLoot(6, ItemType.Weapon, 0.1),
                    new TierLoot(5, ItemType.Armor, 0.1),
                    new TierLoot(7, ItemType.Weapon, 0.05),
                    new TierLoot(8, ItemType.Weapon, 0.025),
                    new TierLoot(3, ItemType.Ability, 0.05),
                    new TierLoot(4, ItemType.Ability, 0.025),
                    new TierLoot(6, ItemType.Armor, 0.05),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(8, ItemType.Armor, 0.025),
                    new TierLoot(3, ItemType.Ring, 0.05),
                    new TierLoot(4, ItemType.Ring, 0.025),
                    new ItemLoot("Potion of Defense", 0.1)
                    )
            )
            .Init(LibraryDeholder,
                new State(
                    new SpawnOnDeath(LibraryMaggot, 1, 6),
                    new State("dormant",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Wander(0.137),
                        new PlayerWithinTransition(12, "awake")
                        ),
                    new State("awake",
                        new Order(6, LibraryEye, "awake"),
                        new Prioritize(
                            new Follow(0.41, 12, 1, duration: 1000, coolDown: 1000),
                            new Wander(0.227)
                            ),
                        new Shoot(8, coolDown: 1210)
                        )
                    ),
                LibraryBodyLoot()
            )
            .Init(LibraryEye,
                new State(
                    new State("dormant",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Orbit(0.77, 2, 20, LibraryDeholder, 0, 0),
                        new EntityNotExistsTransition(LibraryDeholder, 20, "alone")
                        ),
                    new State("awake",
                        new PulseAoe(1.3, 70, 200),
                        new State("paired",
                            new Prioritize(
                                new LibraryDash(9, 7, 1000, 1800),
                                new Orbit(0.77, 2, 20, LibraryDeholder, 0, 0)
                                ),
                            new EntityNotExistsTransition(LibraryDeholder, 20, "alone")
                            ),
                        new State("alone",
                            new Prioritize(
                                new LibraryDash(9, 7, 1000, 1400),
                                new Wander(0.407)
                                )
                            )
                        )
                    ),
                LibraryBodyLoot()
            )
            .Init("Library Lips of the Lost",
                new State(
                    new SpawnOnDeath(LibraryMaggot, 1, 6),
                    new State("idle",
                        new Wander(0.047),
                        new PlayerWithinTransition(9, "spiral")
                        ),
                    new State("spiral",
                        new Spin(0, 1, 0, 285, 15, 200),
                        new State("first shot",
                            new Wander(0.137),
                            new TimedTransition(200, "armored")
                            ),
                        new State("armored",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new Wander(0.137),
                            new TimedTransition(3600, "stand")
                            ),
                        new State("stand",
                            new TimedTransition(800, "jump")
                            ),
                        new State("jump",
                            new LibraryDash(5, 12, 600, 10000),
                            new TimedTransition(1200, "armored")
                            )
                        )
                    ),
                LibraryBodyLoot()
            )
            .Init("Library Hand of the Helpless",
                new State(
                    new SpawnOnDeath(LibraryMaggot, 1, 6),
                    new State("idle",
                        new CircleSpot(0.32, -180),
                        new PlayerWithinTransition(9, "pick")
                        ),
                    new State("pick",
                        new PickUnusedTransition(0, "LibraryHand", "rock", "paper", "scissors")
                        ),
                    new State("shift 1",
                        new Flash(0x0000FF, 1, 3),
                        new TimedEffect(ConditionEffectIndex.Invulnerable, 2000),
                        new ConditionalEffect(ConditionEffectIndex.Armored, true),
                        new PickUnusedTransition(0, "LibraryHand", "rock", "paper", "scissors")
                        ),
                    new State("shift 2",
                        new Flash(0x0000FF, 1, 3),
                        new TimedEffect(ConditionEffectIndex.Invulnerable, 2000),
                        new ConditionalEffect(ConditionEffectIndex.Armored, true),
                        new PickUnusedTransition(0, "LibraryHand", "rock", "paper", "scissors")
                        ),
                    new State("rock",
                        new SetStyle("SetAlt0"),
                        new CircleSpot(0.54, -180),
                        new LibraryThrowSelf(2.3, 185, 1600, 11, 1610),
                        new HpLessOnceTransition(0.667, "shift 1"),
                        new HpLessOnceTransition(0.333, "shift 2")
                        ),
                    new State("paper",
                        new SetStyle("SetAlt1"),
                        new HpLessOnceTransition(0.667, "shift 1"),
                        new HpLessOnceTransition(0.333, "shift 2"),
                        new State("paper pick",
                            new RandomTransition(0, "paper v", "paper sweep")
                            ),
                        new State("paper v",
                            new Prioritize(
                                new Follow(1.22, 12, 2, duration: 400, coolDown: 800),
                                new Wander(0.047)
                                ),
                            new ShootVolleys(11, new[] { V(HandGunBig), V(HandGunMid, 2, 15), V(HandGunSmall, 2, 30) }, 1210)
                            ),
                        new State("paper sweep",
                            new Prioritize(
                                new Follow(1.22, 12, 2, duration: 400, coolDown: 600),
                                new Wander(0.317)
                                ),
                            new LibraryAimSweep(HandGun, 11, 400, -40, -20, 0, 20, 40, 20, 0, -20)
                            )
                        ),
                    new State("scissors",
                        new SetStyle("SetAlt2"),
                        new HpLessOnceTransition(0.667, "shift 1"),
                        new HpLessOnceTransition(0.333, "shift 2"),
                        new State("spray",
                            new ShootVolleys(11, new[] { V(HandNail1, 2, 11) }, 2600),
                            new ShootVolleys(11, new[] { V(HandNail2, 2, 11) }, 2600, 200),
                            new ShootVolleys(11, new[] { V(HandNail3, 2, 11) }, 2600, 400),
                            new ShootVolleys(11, new[] { V(HandNail4, 2, 11) }, 2600, 600),
                            new TimedTransition(1400, "lunge")
                            ),
                        new State("lunge",
                            new LibraryDash(10, 12, 1000, 10000, toSpot: true),
                            new TimedTransition(1200, "spray")
                            )
                        )
                    ),
                LibraryBodyLoot()
            )
            .Init(LibraryMaggot,
                new State(
                    new State("scatter",
                        new TimedEffect(ConditionEffectIndex.Invincible, 400),
                        new Wander(0.77),
                        new TimedTransition(400, "crawl")
                        ),
                    new State("crawl",
                        new Prioritize(
                            new Follow(-0.043, 12, 0),
                            new Wander(-0.025)
                            ),
                        new ShootVolleys(12, new[] { V(0) }, 200)
                        )
                    )
            )
            .Init("Library Poltergeist",
                new State(
                    new Prioritize(
                        new Follow(1.22, 10, 3),
                        new Wander(0.587)
                        ),
                    new Shoot(8, predictive: 1, coolDown: new Cooldown(700, 100)),
                    new State("seen",
                        new HpLessTransition(0.65, "fade")
                        ),
                    new State("fade",
                        new Flash(0x000000, 0.2, 5),
                        new LibraryPuff(0.8),
                        new TimedTransition(200, "fade 1")
                        ),
                    new State("fade 1",
                        new SetStyle("SetAlt1"),
                        new TimedTransition(200, "fade 2")
                        ),
                    new State("fade 2",
                        new SetStyle("SetAlt2"),
                        new TimedTransition(200, "fade 3")
                        ),
                    new State("fade 3",
                        new SetStyle("SetAlt3"),
                        new TimedTransition(200, "unseen")
                        ),
                    new State("unseen",
                        new SetStyle("SetAlt4")
                        )
                    ),
                LibraryLightLoot()
            )
            .Init("Library Soulless Scribe",
                new State(
                    new Prioritize(
                        new Follow(0.86, 12, 6),
                        new Wander(0.137)
                        ),
                    new Shoot(9, coolDown: 200)
                    ),
                LibraryLightLoot()
            )
            .Init("Library Soulless Scholar",
                new State(
                    new Prioritize(
                        new StayBack(0.587, 8),
                        new Follow(0.587, 12, 9),
                        new Wander(0.317)
                        ),
                    new Shoot(10, 2, 0, coolDown: 1010)
                    ),
                LibraryLightLoot()
            )
            .Init("Library Soulless Student",
                new State(
                    new Prioritize(
                        new Follow(1.22, 12, 1),
                        new Wander(0.317)
                        ),
                    new Shoot(8, 2, 7, coolDown: new Cooldown(1200, 600))
                    ),
                LibraryLightLoot()
            )
            .Init("Library Bookwyrm",
                new State(
                    new HealOthers(10, 200, new Cooldown(500, 100)),
                    new State("fight",
                        new Prioritize(
                            new Follow(0.77, 10, 1),
                            new Wander(0.317)
                            ),
                        new Shoot(8, 3, 8, coolDown: 3200),
                        new HpLessTransition(0.5, "rage")
                        ),
                    new State("rage",
                        new ChangeSize(4, 100),
                        new Prioritize(
                            new StayBack(1.22, 12),
                            new Wander(0.317)
                            ),
                        new State("north-south",
                            new Flash(0xFF0000, 0.1, 50),
                            new Shoot(0, 5, 8, fixedAngle: 90, coolDown: 10000),
                            new Shoot(0, 5, 8, fixedAngle: 270, coolDown: 10000),
                            new TimedTransition(1820, "east-west")
                            ),
                        new State("east-west",
                            new Flash(0xFF0000, 0.1, 50),
                            new Shoot(0, 5, 8, fixedAngle: 0, coolDown: 10000),
                            new Shoot(0, 5, 8, fixedAngle: 180, coolDown: 10000),
                            new TimedTransition(1820, "north-south")
                            )
                        )
                    ),
                LibraryMidRows()
            )
            .Init("Library Headless Specter",
                new State(
                    new State("idle",
                        new PlayerWithinTransition(11, "phase 1")
                        ),
                    new State("phase 1",
                        new Prioritize(
                            new Follow(0.5, 12, 1),
                            new Wander(0.317)
                            ),
                        new HpLessTransition(0.5, "phase 2"),
                        new State("nova 1",
                            new Shoot(0, 4, 90, SpecterHalberd, fixedAngle: 315, coolDown: 10000),
                            new Shoot(0, 4, 90, SpecterHalberdBig, fixedAngle: 0, coolDown: 10000),
                            new TimedTransition(1820, "nova 2")
                            ),
                        new State("nova 2",
                            new Shoot(0, 4, 90, SpecterHalberdBig, fixedAngle: 315, coolDown: 10000),
                            new Shoot(0, 4, 90, SpecterHalberd, fixedAngle: 0, coolDown: 10000),
                            new TimedTransition(1820, "nova 1")
                            )
                        ),
                    new State("phase 2",
                        new Prioritize(
                            new Follow(0.86, 12, 1),
                            new Wander(0.317)
                            ),
                        new Shoot(0, 12, 30, SpecterHarbinger, fixedAngle: 75, coolDown: 1820)
                        )
                    ),
                new ItemLoot("Health Potion", 0.2),
                new ItemLoot("Magic Potion", 0.2),
                LibraryMidRows(),
                new Threshold(0.01, new ItemLoot("Ronin's Wakizashi", 0.005))
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
