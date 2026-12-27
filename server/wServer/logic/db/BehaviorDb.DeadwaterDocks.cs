using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.logic.loot;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int JonCutlass = 0, JonCannonball = 1, JonCoinBronze = 2, JonSpike = 3, JonCoinSilver = 4, JonSkull = 5,
            JonCutlassSlow = 6, JonCutlassMid = 7, JonCutlassFast = 8, JonCoinGold = 9, JonSkullRed = 10;
        private const string Jon = "DWD Jon Bilgewater the Pirate King";

        private static State JonSwitch(string name, string next)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new Flash(0xffff0000, 0.5, 4),
                new TimedTransition(2000, next));
        }

        private static State JonOpen(string phase, int ms)
        {
            return new State(phase + " open",
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new TimedTransition(ms, "switch " + phase + " open"));
        }

        private static ILootDef[] DeadwaterCrewLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.1),
                new ItemLoot("Pirate Rum", 0.15),
                new Threshold(0.01,
                    new TierLoot(9, ItemType.Weapon, 0.03),
                    new TierLoot(9, ItemType.Armor, 0.03),
                    new TierLoot(4, ItemType.Ability, 0.02),
                    new TierLoot(4, ItemType.Ring, 0.02)
                    )
            };
        }

        private static ILootDef[] DeadwaterEliteLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.15),
                new ItemLoot("Pirate Rum", 0.2),
                new Threshold(0.01,
                    new TierLoot(9, ItemType.Weapon, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.05),
                    new TierLoot(4, ItemType.Ability, 0.03),
                    new TierLoot(4, ItemType.Ring, 0.03),
                    new ItemLoot("2WarriorST3", 0.005)
                    )
            };
        }

        private _ DeadwaterDocks = () => Behav()
            .Init(Jon,
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new State("waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(12, "greet")
                        ),
                    new State("greet",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "Avast! Are ye here to ruin me trades, or to loot me ship all by yerself?"),
                        new TimedTransition(5000, "phase 1")
                        ),
                    new State("phase 1",
                        new Taunt(true, "It's down to the drink with ye either way! Har har harrr!"),
                        new HpLessTransition(0.8, "phase 2"),
                        JonOpen("1", 1600),
                        JonSwitch("switch 1 open", "pick 1"),
                        new State("pick 1", new RandomTransition(0, "1A", "1B")),
                        new State("1A",
                            new StayBack(0.4, 8),
                            new Shoot(14, 6, 25, JonCannonball, coolDown: 1600),
                            new Shoot(14, 7, 25, JonCannonball, coolDown: 1600, coolDownOffset: 800),
                            new TimedTransition(6000, "switch 1B")
                            ),
                        JonSwitch("switch 1B", "1B"),
                        new State("1B",
                            new DeadwaterCircle(0.5, 6),
                            new Shoot(14, 4, 90, JonCoinBronze, coolDown: 600),
                            new Shoot(14, 1, projectileIndex: JonCutlass, coolDown: 200),
                            new TimedTransition(6000, "switch 1A")
                            ),
                        JonSwitch("switch 1A", "1A")
                        ),
                    new State("phase 2",
                        new Taunt(true, "Arrrrrghhh, ye won't last in the crossing firepower of two men-o-war!"),
                        new Order(30, "DWD Bilgewater Cannon 1", "fire"),
                        new DeadwaterSealExit(),
                        new DeadwaterShipBreak(14, 0),
                        new ReturnToSpawn(speed: 0.6),
                        new HpLessTransition(0.6, "phase 3"),
                        JonOpen("2", 3200),
                        JonSwitch("switch 2 open", "pick 2"),
                        new State("pick 2", new RandomTransition(0, "2A", "2B")),
                        new State("2A",
                            new Shoot(14, 16, 22.5, JonCoinSilver, coolDown: 3030),
                            new Shoot(14, 3, 15, JonSkull, coolDown: 810),
                            new TimedTransition(6000, "switch 2B")
                            ),
                        JonSwitch("switch 2B", "2B"),
                        new State("2B",
                            new ShootTurning(14, 10, 36, JonSpike, turn: 18, coolDown: 600),
                            new TimedTransition(6000, "switch 2A")
                            ),
                        JonSwitch("switch 2A", "2A")
                        ),
                    new State("phase 3",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "Ahoy, Bartholomew! Treat this bilge rat like yer mates in the gibbet cages!"),
                        new DeadwaterReleaseParrots(3250, 2),
                        new DeadwaterShipBreak(32, 40),
                        new ReturnToSpawn(speed: 0.6),
                        JonOpen("3", 3200),
                        JonSwitch("switch 3 open", "pick 3"),
                        new State("pick 3", new RandomTransition(0, "3A", "3B")),
                        new State("3A",
                            new Shoot(20, 1, projectileIndex: JonCannonball, coolDown: 400),
                            new EntityNotExistsTransition("DWD Massive Parrot", 40, "phase 4"),
                            new TimedTransition(5000, "3B")
                            ),
                        new State("3B",
                            new Shoot(12, 5, 20, JonCutlassSlow, coolDown: 3030),
                            new Shoot(12, 5, 20, JonCutlassMid, coolDown: 3030),
                            new Shoot(12, 5, 20, JonCutlassFast, coolDown: 3030),
                            new EntityNotExistsTransition("DWD Massive Parrot", 40, "phase 4"),
                            new TimedTransition(9090, "3A")
                            )
                        ),
                    new State("phase 4",
                        new Taunt(true, "Scurvy dog! Look what ye did to me ship! Yer blasted pieces will be shark bait!"),
                        new DeadwaterShipBreak(54, 47),
                        new HpLessTransition(1 / 3.0, "phase 5"),
                        JonOpen("4", 3200),
                        JonSwitch("switch 4 open", "pick 4"),
                        new State("pick 4", new RandomTransition(0, "4A", "4B", "4C")),
                        new State("4A",
                            new DeadwaterCircle(0.5, 6),
                            new Shoot(20, 1, projectileIndex: JonCannonball, coolDown: 410),
                            new Shoot(14, 6, 25, JonCannonball, coolDown: 1210),
                            new TimedTransition(6000, "switch 4")
                            ),
                        new State("4B",
                            new ReturnToSpawn(speed: 0.6),
                            new Shoot(14, 16, 22.5, JonCoinGold, coolDown: 3010),
                            new Shoot(20, 1, projectileIndex: JonCutlass, coolDown: 400),
                            new TimedTransition(6000, "switch 4")
                            ),
                        new State("4C",
                            new Wander(0.5),
                            new StayCloseToSpawn(0.5, 8, fromSpawn: true),
                            new Shoot(14, 5, 12, JonSkull, coolDown: 400),
                            new TimedTransition(6000, "switch 4")
                            ),
                        JonSwitch("switch 4", "pick 4")
                        ),
                    new State("phase 5",
                        new Taunt(true, "Ye won't get away with this! Deadwater will hound ye across the seas for the rest of yer days, savvy?"),
                        new DeadwaterShipBreak(0, -1),
                        new State("5 open",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(3200, "pick 5")
                            ),
                        new State("pick 5", new RandomTransition(0, "switch 5A", "switch 5A", "switch 5A", "switch 5A", "special")),
                        JonSwitch("switch 5A", "5A"),
                        new State("5A",
                            new StayBack(0.4, 8),
                            new State("5A cannonballs",
                                new Shoot(14, 6, 30, JonCannonball, coolDown: 800),
                                new TimedTransition(2000, "5A spikes")
                                ),
                            new State("5A spikes",
                                new Shoot(14, 3, 30, JonSpike, coolDown: 810),
                                new TimedTransition(2000, "5A skulls")
                                ),
                            new State("5A skulls",
                                new Shoot(14, 4, 30, JonSkull, coolDown: 10000),
                                new TimedTransition(400, "switch 5")
                                )
                            ),
                        new State("special",
                            new Taunt(true, "Shiver me timbers! No landlubber will best the Pirate King!",
                                "Dreadstump was a DreadCHUMP! Yer no match for a real Pirate King!"),
                            new State("special start",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(5000, "special ring")
                                ),
                            new State("special ring",
                                new DeadwaterCircle(0.8, 7),
                                new State("ring pick", new RandomTransition(0, "ring cannonballs", "ring spikes", "ring skulls")),
                                new State("ring cannonballs",
                                    new Shoot(14, 8, 45, JonCannonball, coolDown: 400),
                                    new TimedTransition(800, "ring pick")
                                    ),
                                new State("ring spikes",
                                    new Shoot(14, 8, 45, JonSpike, coolDown: 400),
                                    new TimedTransition(800, "ring pick")
                                    ),
                                new State("ring skulls",
                                    new Shoot(14, 8, 45, JonSkullRed, coolDown: 400),
                                    new TimedTransition(800, "ring pick")
                                    ),
                                new TimedTransition(8000, "special rest")
                                ),
                            new State("special rest",
                                new ConditionalEffect(ConditionEffectIndex.Confused),
                                new Wander(0.2),
                                new TimedTransition(4000, "switch 5")
                                )
                            ),
                        JonSwitch("switch 5", "next 5"),
                        new State("next 5", new RandomTransition(0, "5A", "5A", "5A", "5A", "special"))
                        ),
                    new SpawnOnDeath("Realm Portal", 1.0)
                    ),
                new Threshold(0.01,
                    new ItemLoot("Mark of Bilgewater", 1),
                    new TierLoot(8, ItemType.Weapon, 0.3),
                    new TierLoot(9, ItemType.Weapon, 0.2),
                    new TierLoot(4, ItemType.Ability, 0.2),
                    new TierLoot(8, ItemType.Armor, 0.3),
                    new TierLoot(4, ItemType.Ring, 0.2),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.15),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Shield Rune", 0.05),
                    new ItemLoot("Greater Potion of Dexterity", 0.5),
                    new ItemLoot("Greater Potion of Speed", 0.5),
                    new ItemLoot("Potion of Life", 0.2),
                    new ItemLoot("Potion of Mana", 0.2),
                    new ItemLoot("2WarriorST0", 0.01),
                    new ItemLoot("2WarriorST1", 0.01),
                    new ItemLoot("Pirate King's Cutlass", 0.005),
                    new ItemLoot("Wavecrest Concertina", 0.005),
                    new ItemLoot("Big Berdtha", 0.005)
                    )
            )
            .Init("DWD Bilgewater Cannon 1",
                new State(
                    new EntityNotExistsTransition(Jon, 40, "quiet"),
                    new State("quiet"),
                    new State("fire", new JonSideCannon(40))
                    )
            )
            .Init("DWD Cannon",
                new State(new DeadwaterCannon(800, -1, 35))
            )
            .Init("DWD Massive Parrot",
                new State(
                    new Prioritize(
                        new Follow(0.77, acquireRange: 20, range: 2),
                        new Wander(0.3)
                        ),
                    new Shoot(10, 4, 25, coolDown: 800)
                    )
            )
            .Init("DWD Parrot",
                new State(
                    new Prioritize(
                        new Orbit(0.6, 2.5, 20, "DWD Massive Parrot"),
                        new Follow(0.6, acquireRange: 20, range: 2),
                        new Wander(0.3)
                        ),
                    new Shoot(10, coolDown: 1000)
                    )
            )
            .Init("DWD Macaw",
                new State(
                    new Prioritize(
                        new Orbit(0.85, 4, 30, Jon),
                        new Wander(0.3)
                        ),
                    new Shoot(10, coolDown: 1500)
                    )
            )
            .Init("DWD Mr Krabs",
                CrabState(true),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Dexterity", 0.3),
                    new ItemLoot("Greater Potion of Speed", 0.3),
                    new ItemLoot("Potion of Life", 0.1),
                    new ItemLoot("2WarriorST0", 0.01),
                    new ItemLoot("2WarriorST1", 0.01),
                    new ItemLoot("Pirate King's Cutlass", 0.005),
                    new ItemLoot("Wavecrest Concertina", 0.005),
                    new ItemLoot("Big Berdtha", 0.005)
                    )
            )
            .Init("Special Chest A",
                new State(
                    new State("pick", new RandomTransition(0, "sealed", "silver", "gold")),
                    new State("silver", new Transform("Special Chest B")),
                    new State("gold", new Transform("Special Chest C")),
                    new State("sealed",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new EntitiesNotExistsTransition(20, "opening", "DWD Admiral", "DWD Captain", "DWD Lieutenant")
                        ),
                    new State("opening",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3080, "open")
                        ),
                    new State("open")
                    ),
                BootyLoot(0.5)
            )
            .Init("Special Chest B",
                new State(
                    new State("sealed",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new EntitiesNotExistsTransition(20, "opening", "DWD Admiral", "DWD Captain", "DWD Lieutenant")
                        ),
                    new State("opening",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3080, "open")
                        ),
                    new State("open")
                    ),
                BootyLoot(0.75)
            )
            .Init("Special Chest C",
                new State(
                    new State("sealed",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new EntitiesNotExistsTransition(20, "opening", "DWD Admiral", "DWD Captain", "DWD Lieutenant")
                        ),
                    new State("opening",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3080, "open")
                        ),
                    new State("open")
                    ),
                BootyLoot(1)
            )
            .Init("Kingdom Stowaway",
                new State(
                    new State("Mutter",
                        new Wander(0.1),
                        new StayCloseToSpawn(0.2, 2),
                        new Taunt(new Cooldown(8000, 2000), "The king's old guard...", "...hollowed by sin...", "...took a solemn oath...",
                            "...to protect their kin.", "At the mage's approach...", "...the blank expanse...", "...hides the kingdom's secret...",
                            "...if you take the chance.", "The royal plan...", "...is long concealed...", "...return from the thrones...",
                            "...to be revealed.", "The wizened poor...", "...will see no path...", "...yet enlightened few...",
                            "...may do the math.", "An ancient chant...", "...is a lock of the void...", "...its final barrier...",
                            "...you must avoid.", "Question the stars...", "...and study the stone...", "...their patterns combined...",
                            "...make secrets known.", "The strategist's game...", "...of plotting war...", "...leave only a queen...",
                            "...and nothing more.", "The kingdom you know...", "...is a grim illusion...", "...royalty's power...",
                            "...will be Oryx's conclusion."),
                        new HpLessTransition(0.75, "Struck")
                        ),
                    new State("Struck",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("Laugh",
                            new PlaySound(),
                            new Taunt("Heh... heh heh... heh hah HAH HAH HAAAAAH...", "Heh heh... heh...", "Now look what you've done, fool...",
                                "What, aren't you ready?", "It's all your fault... IT'S ALL YOUR FAULT!", "Oh, why fight it...",
                                "It draws near...", "Curse you...", "Oblivious wretch..."),
                            new Flash(0x000000, 0.6, 1),
                            new TimedTransition(600, "Flash2")
                            ),
                        new State("Flash2", new Flash(0x1F005B, 0.6, 1), new TimedTransition(600, "Flash3")),
                        new State("Flash3", new Flash(0x2E0068, 0.6, 1), new TimedTransition(600, "Flash4")),
                        new State("Flash4", new Flash(0x3D0075, 0.6, 1), new TimedTransition(600, "Flash5")),
                        new State("Flash5", new Flash(0x4B0082, 0.6, 1), new TimedTransition(600, "Vanished")),
                        new State("Vanished", new Suicide())
                        )
                    )
            )
            .Init("DWD Barrel Explosion",
                new State(new DeadwaterBarrelBlast())
            )
            .Init("DWD Mini Krabs",
                CrabState()
            )
            .Init("DWD Brawler",
                new State(
                    new Prioritize(new Follow(0.37, acquireRange: 10, range: 1), new Wander(0.25)),
                    new Shoot(6, coolDown: 600)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Sailor",
                new State(
                    new Prioritize(new Follow(0.38, acquireRange: 10, range: 2), new Wander(0.25)),
                    new Shoot(8, coolDown: 600)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Doctor",
                new State(
                    new Prioritize(new StayBack(0.23, 6), new Wander(0.2)),
                    new Shoot(12, coolDown: 600),
                    new Heal(8, "Deadwater Crew", coolDown: 5000)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Navigator",
                new State(
                    new Prioritize(new Follow(1.0, acquireRange: 10, range: 2), new Wander(0.4)),
                    new Shoot(8, 6, 60, coolDown: 1600)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Boatswain",
                new State(
                    new Prioritize(new Follow(0.45, acquireRange: 10, range: 4), new Wander(0.3)),
                    new ShootTurning(11, 3, 120, 0, turn: 15, coolDown: 600)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Helmsman",
                new State(
                    new Prioritize(new Follow(0.32, acquireRange: 12, range: 5), new Wander(0.25)),
                    new Shoot(13, coolDown: 1400),
                    new DeadwaterBlast(3.5, 120, new Cooldown(1420, 0), range: 7, flightMs: 1000, color: 0xff449cff,
                        effect: ConditionEffectIndex.Slowed, effectMs: 3000)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Swashbuckler",
                new State(
                    new Prioritize(new StayBack(0.05, 6), new Wander(0.05)),
                    new State("bursts",
                        new Shoot(11, 4, 45, coolDown: 200),
                        new TimedTransition(600, "rings")
                        ),
                    new State("rings",
                        new Shoot(11, 8, 45, coolDown: 800),
                        new TimedTransition(2400, "bursts")
                        )
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Sharpshooter",
                new State(
                    new Prioritize(new StayBack(0.77, 6), new Wander(0.3)),
                    new Shoot(15, coolDown: 1400)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Cook",
                new State(
                    new Prioritize(new Follow(0.25, acquireRange: 12, range: 4), new Wander(0.2)),
                    new Shoot(12, coolDown: 1200)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Buccaneer",
                new State(
                    new Charge(0.95, 10, coolDown: 3000),
                    new Shoot(10, 4, 90, coolDown: 1000)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Cutthroat",
                new State(
                    new Prioritize(new Follow(0.12, acquireRange: 10, range: 5), new Wander(0.1)),
                    new Shoot(14, 1, projectileIndex: 0, coolDown: 800),
                    new Shoot(14, 1, projectileIndex: 1, coolDown: 800)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Raider",
                new State(
                    new Prioritize(new Follow(0.3, acquireRange: 14, range: 7), new Wander(0.25)),
                    new Shoot(14, coolDown: 200)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Shipwright",
                new State(
                    new Prioritize(new StayBack(0.23, 6), new Wander(0.25)),
                    new Shoot(14, coolDown: 400),
                    new Shoot(14, 1, projectileIndex: 1, coolDown: 1000)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Veteran",
                new State(
                    new Prioritize(new Follow(0.37, acquireRange: 10, range: 2), new Wander(0.25)),
                    new Shoot(9, coolDown: 400)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Watchman",
                new State(
                    new Wander(0.01),
                    new Shoot(14, 3, 8, coolDown: 1000)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Commander",
                new State(
                    new Prioritize(new StayBack(0.37, 5), new Wander(0.25)),
                    new Shoot(8, 5, 15, coolDown: 2000)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Cannoneer",
                new State(
                    new Shoot(20, 1, projectileIndex: 0, coolDown: 1200),
                    new Shoot(20, 1, projectileIndex: 1, coolDown: 1200, coolDownOffset: 600)
                    ),
                DeadwaterCrewLoot()
            )
            .Init("DWD Captain",
                new State(
                    new Prioritize(new Follow(0.23, acquireRange: 12, range: 3), new Wander(0.25)),
                    new Shoot(15, 1, projectileIndex: 1, coolDown: 400),
                    new Shoot(15, 1, projectileIndex: 0, coolDown: 200)
                    ),
                DeadwaterEliteLoot()
            )
            .Init("DWD Lieutenant",
                new State(
                    new Prioritize(new Follow(1.27, acquireRange: 12, range: 2), new Wander(0.4)),
                    new Shoot(12, 3, 20, coolDown: 800),
                    new DeadwaterBlast(3, 120, new Cooldown(1630, 0))
                    ),
                DeadwaterEliteLoot()
            )
            .Init("DWD Admiral",
                new State(
                    new Prioritize(new Follow(0.38, acquireRange: 12, range: 2), new Wander(0.25)),
                    new State("wide",
                        new Shoot(11, 5, 30, 3, coolDown: 400),
                        new TimedTransition(4000, "rows")
                        ),
                    new State("rows",
                        new Shoot(12, 3, 15, 0, coolDown: 1000),
                        new Shoot(12, 3, 15, 1, coolDown: 1000),
                        new Shoot(12, 3, 15, 2, coolDown: 1000),
                        new TimedTransition(4000, "wide")
                        )
                    ),
                DeadwaterEliteLoot()
            )
            ;

        private static State CrabState(bool calamity = false)
        {
            return new State(
                new DeadwaterSandOnDeath(),
                new State("idle",
                    calamity ? (IStateChildren)new DeadwaterCrabPatrol(0.4) : new Wander(0.2),
                    new PlayerWithinTransition(10, "wake")
                    ),
                new State("wake",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(0xffff0000, 0.333, 6),
                    new RandomTransition(2000, "spin", "barrage", "rings")
                    ),
                new State("staggered",
                    new ConditionalEffect(ConditionEffectIndex.Stunned, ignoreImmunity: true),
                    new ConditionalEffect(ConditionEffectIndex.Confused),
                    new ConditionalEffect(ConditionEffectIndex.ArmorBroken),
                    new Wander(0.2),
                    new RandomTransition(4000, "spin", "barrage", "rings")
                    ),
                new State("fight", (calamity
                    ? new IStateChildren[] { new DeadwaterCrabChase(0.93, 25, 3), new DeadwaterShipRefugeTransition(25, 1000, "idle"), new DeadwaterFirstExposedTransition("staggered") }
                    : new IStateChildren[] { new Prioritize(new Follow(0.93, acquireRange: 25, range: 3), new Wander(0.4)) }).Concat(new IStateChildren[] {
                    new NoPlayerWithinTransition(25, "idle"),
                    new State("spin",
                        new Shoot(14, 5, 72, 9, coolDown: 400),
                        new Shoot(14, 5, 72, 8, coolDown: 400, coolDownOffset: 200),
                        new RandomTransition(7000, "barrage", "rings")
                        ),
                    new State("barrage",
                        new Shoot(14, 10, 36, 10, coolDown: 400),
                        new Shoot(14, 3, 18, 6, coolDown: 2000),
                        new Shoot(14, 1, projectileIndex: 2, coolDown: 2000, coolDownOffset: 1000),
                        new Shoot(14, 1, projectileIndex: 3, coolDown: 2000, coolDownOffset: 1000),
                        new Shoot(14, 1, projectileIndex: 4, coolDown: 2000, coolDownOffset: 1000),
                        new Shoot(14, 1, projectileIndex: 5, coolDown: 2000, coolDownOffset: 1000),
                        new RandomTransition(7000, "spin", "rings")
                        ),
                    new State("rings",
                        new Shoot(14, 4, 90, 11, coolDown: 400),
                        new Shoot(14, 6, 60, 12, coolDown: 500),
                        new RandomTransition(7000, "spin", "barrage")
                        )
                    }).ToArray())
                );
        }

        private static ILootDef[] BootyLoot(double colour)
        {
            return new ILootDef[]
            {
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Dexterity", 0.3 * colour),
                    new ItemLoot("Greater Potion of Speed", 0.3 * colour),
                    new ItemLoot("Potion of Speed", 0.6 * colour),
                    new ItemLoot("Potion of Dexterity", 0.6 * colour),
                    new ItemLoot("2WarriorST2", 0.02 * colour),
                    new ItemLoot("2WarriorST3", 0.02 * colour),
                    new ItemLoot("Pirate King's Cutlass", 0.005 * colour),
                    new ItemLoot("Wavecrest Concertina", 0.005 * colour),
                    new ItemLoot("Big Berdtha", 0.005 * colour)
                    )
            };
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
