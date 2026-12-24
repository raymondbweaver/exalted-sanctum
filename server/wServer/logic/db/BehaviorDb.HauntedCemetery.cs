using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const uint CemeteryWhite = 0xffffffff, CemeteryRed = 0xffff0000, CemeteryYellow = 0xffffff00, CemeteryGreen = 0xff33ff33;

        private static double CemeterySpeed(double tilesPerSecond)
        {
            return (tilesPerSecond - 0.74) / 5.55;
        }

        private static ILootDef[] CemeteryWaveLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.15),
                new ItemLoot("Magic Potion", 0.15),
                new Threshold(0.01,
                    new TierLoot(3, ItemType.Weapon, 0.04),
                    new TierLoot(3, ItemType.Armor, 0.04))
            };
        }

        private static ILootDef[] CemeteryBossLoot(string stat, params ILootDef[] own)
        {
            var all = new System.Collections.Generic.List<ILootDef>
            {
                new ItemLoot("Potion of Speed", 1),
                new ItemLoot(stat, 1),
                new Threshold(0.01,
                    new TierLoot(9, ItemType.Weapon, 0.15),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.15),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.1),
                    new TierLoot(5, ItemType.Ring, 0.1),
                    new ItemLoot("Wine Cellar Incantation", 0.01))
            };
            all.AddRange(own);
            return all.ToArray();
        }

        private _ HauntedCemetery = () => Behav()
            .Init("Haunted Cemetery Gates Anchor",
                new State(
                    new State("wait", new PlayerWithinTransition(20, "greet", inGrace: true)),
                    new State("greet", new TimedTransition(1400, "show")),
                    new State("show",
                        new SetStyle("appear"),
                        new TimedTransition(1200, "welcome")),
                    new State("welcome",
                        new SetStyle("talk"),
                        new Taunt("Welcome to my domain, warrior! I challenge you to defeat my undead hordes and claim your prize..."),
                        new TimedTransition(3500, "ask")),
                    new State("ask",
                        new Taunt("Prepare yourself... and say 'READY' when you wish the battle to begin!"),
                        new ChatTransition(20, "heard", "ready"),
                        new State("asking", new TimedTransition(3600, "quiet")),
                        new State("quiet", new SetStyle(""))),
                    new State("heard",
                        new Taunt("Now that's what I like to hear!", "Now that's what I like to hear!", "Marvelous! Let's begin."),
                        new TimedTransition(1800, "vanish")),
                    new State("vanish",
                        new SetStyle("disappear"),
                        new TimedTransition(1800, "perform")),
                    new State("perform",
                        new SetStyle("gone"),
                        new Taunt("I expect nothing but a spectacular performance!"),
                        new TimedTransition(800, "go")),
                    new State("go", new CemeteryReady())))
            .Init("Haunted Cemetery Graves Anchor",
                new State(
                    new State("wait", new PlayerWithinTransition(20, "greet", inGrace: true)),
                    new State("greet",
                        new State("arrived", new TimedTransition(200, "shown")),
                        new State("shown", new SetStyle("appear")),
                        new TimedTransition(1400, "welcome")),
                    new State("welcome",
                        new SetStyle("talk"),
                        new Taunt("Your prowess has earned you a place in my second gauntlet! Your prize awaits beyond this challenge..."),
                        new TimedTransition(2100, "ask")),
                    new State("ask",
                        new Taunt("Say 'READY' when you are prepared to be relentlessly crushed."),
                        new ChatTransition(20, "heard", "ready"),
                        new State("asking", new TimedTransition(2400, "quiet")),
                        new State("quiet", new SetStyle(""))),
                    new State("heard",
                        new SetStyle("disappear"),
                        new TimedTransition(1200, "vanished")),
                    new State("vanished",
                        new SetStyle("gone"),
                        new TimedTransition(800, "go")),
                    new State("go", new CemeteryReady())))
            .Init("Haunted Cemetery Mausoleum Anchor",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible)))

            .Init("Haunted Cemetery Gates Small Skeleton",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(5.5), 12, 2), new Wander(CemeterySpeed(1.5))),
                    new Shoot(10, projectileIndex: 0, coolDown: 800)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Gates Small Gray Ghost",
                new State(
                    new Prioritize(new Charge(CemeterySpeed(15), 8, coolDown: 3000), new Wander(CemeterySpeed(0.7))),
                    new Shoot(8, count: 3, shootAngle: 20, projectileIndex: 0, coolDown: 1600)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Gates Small Blue Ghost",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(2.5), 12, 4), new Wander(CemeterySpeed(1.0))),
                    new Shoot(12, projectileIndex: 0, coolDown: 1000)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Gates Small Werewolf",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(5.0), 12, 2), new Wander(CemeterySpeed(1.5))),
                    new Shoot(6, projectileIndex: 0, coolDown: 1000),
                    new Shoot(6, count: 2, shootAngle: 15, projectileIndex: 1, coolDown: 1000)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Gates Small White Ghost",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(2.8), 12, 3), new Wander(CemeterySpeed(1.0))),
                    new Shoot(5, projectileIndex: 0, coolDown: 1000)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Gates Large Troll",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(4.5), 12, 3), new Wander(CemeterySpeed(1.5))),
                    new Shoot(12, projectileIndex: 0, coolDown: 1000),
                    new Shoot(6, count: 5, shootAngle: 72, projectileIndex: 1, coolDown: 1800)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Gates Large Pathfinder",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(5.5), 12, 4), new Wander(CemeterySpeed(1.5))),
                    new Shoot(12, projectileIndex: 0, coolDown: 1600),
                    new Grenade(3, 85, range: 8, coolDown: 4000, flightMs: 1600)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Gates Large Possessed Child",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(6.5), 12, 3), new Wander(CemeterySpeed(2.0))),
                    new ShootTurning(10, count: 2, shootAngle: 180, projectileIndex: 0, turn: 54, coolDown: 200),
                    new Shoot(10, count: 3, shootAngle: 30, projectileIndex: 0, coolDown: 1200)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Gates Large Werewolf",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(5.0), 12, 2), new Wander(CemeterySpeed(1.5))),
                    new Shoot(7, count: 3, shootAngle: 20, projectileIndex: 0, coolDown: 1600)),
                CemeteryWaveLoot())

            .Init("Haunted Cemetery Graves Large Warrior",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(6.5), 12, 2), new Wander(CemeterySpeed(1.5))),
                    new Shoot(12, projectileIndex: 0, coolDown: 1200)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Graves Small Vampire",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(2.1), 12, 4), new Wander(CemeterySpeed(1.0))),
                    new Shoot(10, count: 3, shootAngle: 10, projectileIndex: 0, coolDown: 1800)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Graves Small Spider",
                new State(
                    new Prioritize(new Charge(CemeterySpeed(10), 8, coolDown: 3000), new Follow(CemeterySpeed(2.0), 12, 4)),
                    new Shoot(5, count: 2, shootAngle: 9, projectileIndex: 0, coolDown: 1000)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Graves Small Mage",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(3.0), 12, 6), new Wander(CemeterySpeed(1.0))),
                    new Shoot(12, projectileIndex: 0, coolDown: 1000)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Graves Small Archer",
                new State(
                    new Prioritize(new StayBack(CemeterySpeed(3.0), 6), new Follow(CemeterySpeed(3.0), 12, 8)),
                    new Shoot(13, projectileIndex: 1, coolDown: 1800),
                    new Shoot(7, count: 3, shootAngle: 33, projectileIndex: 0, coolDown: 3000)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Graves Large Brawler",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(5.5), 12, 2), new Wander(CemeterySpeed(1.5))),
                    new Shoot(6, count: 3, shootAngle: 11, projectileIndex: 0, coolDown: 2000)),
                CemeteryWaveLoot())
            .Init("Haunted Cemetery Graves Large Mummy",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(8.0), 12, 1), new Wander(CemeterySpeed(1.5))),
                    new Shoot(12, projectileIndex: 0, coolDown: 1000)),
                CemeteryWaveLoot())

            .Init("Haunted Cemetery Boss Bride",
                new State(
                    new CemeteryHealthScale(),
                    new CemeteryBossDeath(),
                    new State("rise",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ChangeSize(19, 150),
                        new TimedTransition(1400, "fly")),
                    new State("fly",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new MoveTo(67.5f, 90.5f, CemeterySpeed(10), isMapPosition: true),
                        new TimedTransition(1800, "fade")),
                    new State("fade",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ChangeSize(-15, 0),
                        new TimedTransition(1900, "right")),
                    new State("right",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new BridePossess("Haunted Cemetery Gates Statue Right", "Haunted Cemetery Boss Bride Statue Right", 67.5f, 90.5f),
                        new EntitiesNotExistsTransition(40, "show", "Haunted Cemetery Boss Bride Statue Right")),
                    new State("show",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ChangeSize(38, 150),
                        new TimedTransition(1800, "fade2")),
                    new State("fade2",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ChangeSize(-38, 0),
                        new TimedTransition(600, "left")),
                    new State("left",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new BridePossess("Haunted Cemetery Gates Statue Left", "Haunted Cemetery Boss Bride Statue Left", 60.5f, 90.5f),
                        new EntitiesNotExistsTransition(40, "grow", "Haunted Cemetery Boss Bride Statue Left")),
                    new State("grow",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ChangeSize(38, 150),
                        new TimedTransition(600, "fight")),
                    new State("fight",
                        new HpLessTransition(2.0 / 6000, "dying"),
                        new Orbit(CemeterySpeed(6.0), 5, 20, "Haunted Cemetery Gates Anchor"),
                        new State("streams",
                            new ShootTurning(12, count: 3, shootAngle: 120, projectileIndex: 1, startAngle: 267, turn: -16, coolDown: 400, unseen: true),
                            new ShootTurning(12, count: 3, shootAngle: 120, projectileIndex: 1, startAngle: 319, turn: -16, coolDownOffset: 200, coolDown: 400, unseen: true),
                            new TimedTransition(4400, "flash")),
                        new State("flash",
                            new Flash(CemeteryWhite, 0.4, 2),
                            new TimedTransition(800, "triples")),
                        new State("triples",
                            new ShootTurning(12, count: 3, shootAngle: 90, projectileIndex: 2, startAngle: 335, turn: 41, coolDown: 1200, unseen: true, abreast: 4),
                            new TimedTransition(4800, "flash2")),
                        new State("flash2",
                            new Flash(CemeteryWhite, 0.4, 2),
                            new TimedTransition(800, "long")),
                        new State("long",
                            new ShootTurning(12, count: 3, shootAngle: 120, projectileIndex: 1, startAngle: 272, turn: -16, coolDown: 400, unseen: true),
                            new ShootTurning(12, count: 3, shootAngle: 120, projectileIndex: 1, startAngle: 324, turn: -16, coolDownOffset: 200, coolDown: 400, unseen: true),
                            new TimedTransition(20000, "flash"))
                        ),
                    new State("dying",
                        new MoveTo(64f, 100f, CemeterySpeed(10), isMapPosition: true),
                        new TimedTransition(2000, "dead")),
                    new State("dead", new Suicide())),
                CemeteryBossLoot("Potion of Vitality",
                    new Threshold(0.01,
                        new ItemLoot("Amulet of Resurrection", 0.01),
                        new ItemLoot("RogueST2", 0.005),
                        new ItemLoot("Resurrected Warrior's Armor", 0.01)))
            )
            .Init("Haunted Cemetery Boss Bride Statue Right",
                new State(
                    new CemeteryHealthScale(),
                    new State("wake",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(1000, "fight")),
                    new State("fight",
                        new Follow(CemeterySpeed(3.5), 15, 2),
                        new Flash(CemeteryWhite, 0.2, 5),
                        new Shoot(12, count: 3, shootAngle: 45, projectileIndex: 0, coolDown: 600),
                        new Shoot(12, count: 3, shootAngle: 45, projectileIndex: 1, coolDown: 600),
                        new TimedTransition(7000, "fight"))))
            .Init("Haunted Cemetery Boss Bride Statue Left",
                new State(
                    new CemeteryHealthScale(),
                    new State("wake",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(200, "fight")),
                    new State("fight",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Follow(CemeterySpeed(3.0), 15, 2),
                        new ShootTurning(12, count: 4, shootAngle: 90, projectileIndex: 0, startAngle: 288, turn: 18, coolDown: 200, unseen: true),
                        new Shoot(12, projectileIndex: 1, coolDown: 400))))

            .Init("Haunted Cemetery Boss Troll",
                new State(
                    new CemeteryHealthScale(),
                    new CemeteryBossDeath(),
                    new State("rise",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new MoveTo(64f, 100f, CemeterySpeed(7), isMapPosition: true),
                        new TimedTransition(1200, "toss")),
                    new State("toss",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new MoveTo(64f, 100f, CemeterySpeed(7), isMapPosition: true),
                        new CemeteryToss("Haunted Cemetery Boss Troll Minion Spawn", 67.031f, 98.25f, 1400, 64f, 100f),
                        new CemeteryToss("Haunted Cemetery Boss Troll Minion Spawn", 60.969f, 98.25f, 1400, 64f, 100f),
                        new CemeteryToss("Haunted Cemetery Boss Troll Minion Spawn", 64f, 103.5f, 1400, 64f, 100f),
                        new TimedTransition(1200, "opening")),
                    new State("opening",
                        new HpLessTransition(0.5, "rage"),
                        new State("firstRun",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new MoveTo(56f, 100f, CemeterySpeed(8), isMapPosition: true),
                            new CemeteryArrivedTransition(56f, 100f, "landed")),
                        new State("landed",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TimedTransition(200, "west")),
                        TrollWest("west", "toSouth", false),
                        new State("toSouth",
                            new MoveTo(64f, 108f, CemeterySpeed(8), isMapPosition: true),
                            new CemeteryArrivedTransition(64f, 108f, "south")),
                        new State("south", new TimedTransition(400, "toWest")),
                        new State("toWest",
                            new MoveTo(56f, 100f, CemeterySpeed(8), isMapPosition: true),
                            new CemeteryArrivedTransition(56f, 100f, "west"))),
                    new State("rage",
                        new TimedEffect(ConditionEffectIndex.Invulnerable, 3000),
                        new TimedEffect(ConditionEffectIndex.Armored, 800),
                        new State("rageSouth",
                            new MoveTo(64f, 108f, CemeterySpeed(10), isMapPosition: true),
                            new CemeteryArrivedTransition(64f, 108f, "rageAtSouth")),
                        new State("rageAtSouth", new TimedTransition(400, "rageWest")),
                        new State("rageWest",
                            new MoveTo(56f, 100f, CemeterySpeed(10), isMapPosition: true),
                            new CemeteryArrivedTransition(56f, 100f, "rageAtWest")),
                        TrollWest("rageAtWest", "rageSouth", true))),
                new ILootDef[]
                {
                    new ItemLoot("Potion of Speed", 1),
                    new ItemLoot("Potion of Wisdom", 1),
                    new Threshold(0.01,
                        new TierLoot(6, ItemType.Weapon, 0.2),
                        new TierLoot(7, ItemType.Weapon, 0.15),
                        new TierLoot(8, ItemType.Weapon, 0.1),
                        new TierLoot(9, ItemType.Weapon, 0.05),
                        new TierLoot(5, ItemType.Armor, 0.2),
                        new TierLoot(6, ItemType.Armor, 0.15),
                        new TierLoot(7, ItemType.Armor, 0.1),
                        new TierLoot(8, ItemType.Armor, 0.05),
                        new TierLoot(3, ItemType.Ability, 0.15),
                        new TierLoot(4, ItemType.Ability, 0.1),
                        new TierLoot(5, ItemType.Ability, 0.05),
                        new TierLoot(3, ItemType.Ring, 0.15),
                        new TierLoot(4, ItemType.Ring, 0.1),
                        new ItemLoot("Amulet of Resurrection", 0.01),
                        new ItemLoot("Wine Cellar Incantation", 0.01),
                        new ItemLoot("RogueST3", 0.005),
                        new ItemLoot("Resurrected Warrior's Armor", 0.01))
                })
            .Init("Haunted Cemetery Boss Troll Minion Spawn",
                new State(
                    new State("spore", new TimedTransition(1200, "rise", randomized: true)),
                    new State("rise", new Transform("Haunted Cemetery Boss Troll Minion"))))
            .Init("Haunted Cemetery Boss Troll Minion",
                new State(
                    new State("grow",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ChangeSize(15, 100),
                        new TimedTransition(1200, "fight")),
                    new State("fight",
                        new ChangeSize(15, 100),
                        new Prioritize(new Follow(CemeterySpeed(3.5), 12, 2), new Wander(CemeterySpeed(1.0))),
                        new Shoot(10, projectileIndex: 0, coolDown: 1000))))

            .Init("Haunted Cemetery Boss Pumpkin",
                new State(
                    new CemeteryHealthScale(),
                    new CemeteryBossDeath(),
                    new State("rise",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new MoveTo(64f, 65f, CemeterySpeed(6), isMapPosition: true),
                        new TimedTransition(1400, "throw")),
                    new State("throw",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TossObject("Haunted Cemetery Boss Pumpkin Minion", 3.5, 90, coolDown: 100000),
                        new TossObject("Haunted Cemetery Boss Pumpkin Minion", 3.5, 330, coolDown: 100000),
                        new TossObject("Haunted Cemetery Boss Pumpkin Minion", 3.5, 210, coolDown: 100000),
                        new TimedTransition(1800, "guarded")),
                    new State("guarded",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(12, count: 2, shootAngle: 0, projectileIndex: 0, coolDown: 1600),
                        new EntitiesNotExistsTransition(40, "rage", "Haunted Cemetery Boss Pumpkin Minion")),
                    new State("rage",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(CemeteryRed, 2.0, 1),
                        new TimedTransition(2200, "ring")),
                    new State("fight",
                        new Prioritize(new Follow(CemeterySpeed(3.0), 12, 5), new Wander(CemeterySpeed(1.0))),
                        new Shoot(12, count: 2, shootAngle: 0, projectileIndex: 0, coolDown: 1600),
                        new State("ring",
                            new Shoot(12, count: 10, shootAngle: 36, projectileIndex: 2, fixedAngle: 270, coolDown: 1000),
                            new TimedTransition(9000, "warn")),
                        new State("warn",
                            new Flash(CemeteryYellow, 0.2, 5),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TimedTransition(1000, "burst")),
                        new State("burst",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new ShootTurning(12, count: 3, projectileIndex: 1, scatter: true, aimCone: 20, coolDown: 200),
                            new TimedTransition(4000, "ring")))),
                CemeteryBossLoot("Potion of Attack",
                    new Threshold(0.01,
                        new ItemLoot("RogueST1", 0.005),
                        new ItemLoot("Soul's Guidance", 0.01),
                        new ItemLoot("Plague Poison", 0.01)))
            )
            .Init("Haunted Cemetery Boss Pumpkin Minion",
                new State(
                    new State("wake",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(5000, "fight")),
                    new State("fight",
                        new Orbit(CemeterySpeed(4.5), 6, 20, "Haunted Cemetery Boss Pumpkin"),
                        new ShootTurning(14, count: 2, shootAngle: 180, projectileIndex: 0, turn: 15, coolDown: 800))))

            .Init("Haunted Cemetery Boss Caretaker",
                new State(
                    new CemeteryHealthScale(),
                    new CemeteryBossDeath(),
                    new State("rise",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new MoveTo(64f, 65f, CemeterySpeed(7), isMapPosition: true),
                        new CemeteryArrivedTransition(64f, 65f, "middle")),
                    new State("middle",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new CaretakerPoints(),
                        new TimedTransition(1600, "cornerNE")),
                    CaretakerCorner("cornerNE", 72, 57, 2.5, 8, "cornerNW", "backNE"),
                    CaretakerCorner("cornerNW", 56, 57, 2.5, 8, "cornerSW", "backNW"),
                    CaretakerCorner("cornerSW", 56, 73, 2.5, 8, "cornerSE", "backSW"),
                    CaretakerCorner("cornerSE", 72, 73, 2.5, 8, "cornerNE", "backSE"),
                    CaretakerBack("backNE", "fastNW"),
                    CaretakerBack("backNW", "fastSW"),
                    CaretakerBack("backSW", "fastSE"),
                    CaretakerBack("backSE", "fastNE"),
                    CaretakerCorner("fastNE", 72, 57, 3.75, 10, "fastNW"),
                    CaretakerCorner("fastNW", 56, 57, 3.75, 10, "fastSW"),
                    CaretakerCorner("fastSW", 56, 73, 3.75, 10, "fastSE"),
                    CaretakerCorner("fastSE", 72, 73, 3.75, 10, "fastNE")),
                new ILootDef[]
                {
                    new ItemLoot("Potion of Speed", 1),
                    new ItemLoot("Potion of Attack", 1),
                    new Threshold(0.01,
                        new TierLoot(8, ItemType.Weapon, 0.2),
                        new TierLoot(9, ItemType.Weapon, 0.15),
                        new TierLoot(10, ItemType.Weapon, 0.1),
                        new TierLoot(11, ItemType.Weapon, 0.05),
                        new TierLoot(7, ItemType.Armor, 0.2),
                        new TierLoot(8, ItemType.Armor, 0.15),
                        new TierLoot(9, ItemType.Armor, 0.1),
                        new TierLoot(10, ItemType.Armor, 0.05),
                        new TierLoot(4, ItemType.Ability, 0.15),
                        new TierLoot(5, ItemType.Ability, 0.05),
                        new TierLoot(3, ItemType.Ring, 0.15),
                        new TierLoot(4, ItemType.Ring, 0.1),
                        new ItemLoot("Wine Cellar Incantation", 0.01),
                        new ItemLoot("RogueST0", 0.005),
                        new ItemLoot("Soul's Guidance", 0.01),
                        new ItemLoot("Plague Poison", 0.01))
                })
            .Init("Haunted Cemetery Boss Caretaker Soul Spiral",
                new State(
                    new State("alive",
                        new EntitiesNotExistsTransition(40, "fade", "Haunted Cemetery Boss Caretaker"),
                        new State("land",
                            new Flash(CemeteryWhite, 0.2, 10),
                            new TimedTransition(2000, "spin")),
                        new State("spin",
                            new ShootTurning(20, count: 4, shootAngle: 90, projectileIndex: 0, startAngle: 82, turn: 18, coolDown: 600, unseen: true))),
                    new State("fade",
                        new ChangeSize(-25, 0),
                        new TimedTransition(900, "gone")),
                    new State("gone", new Suicide())))

            .Init("Haunted Cemetery Boss Skuld",
                new State(
                    new CemeteryHealthScale(),
                    new HpFloor(SkuldCap, "powers"),
                    new CemeteryBossDeath(),
                    new State("rise",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(1400, "hello")),
                    new State("hello",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PartyTaunt("Congratulations on your victory, warrior. For your efforts in the gauntlet, your reward shall be...",
                            "Congratulations on your victory, warriors. For your efforts in the gauntlet, your reward shall be..."),
                        new TimedTransition(3600, "swift")),
                    new State("swift",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Taunt("A SWIFT DEATH!"),
                        new TimedTransition(2000, "swiftring")),
                    new State("swiftring",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Shoot(20, count: 50, shootAngle: 7.2, projectileIndex: 0, fixedAngle: 270, coolDown: 10000),
                        new TimedTransition(1200, "open")),
                    new State("open",
                        new Shoot(15, count: 3, shootAngle: 15, projectileIndex: 1, coolDownOffset: 600, coolDown: 1600),
                        new ShootTurning(20, count: 2, shootAngle: 90, projectileIndex: 2, startAngle: 90, turn: 45, coolDownOffset: 800, coolDown: 6050, unseen: true),
                        new AnyHitTransition("challenge")),
                    new State("challenge",
                        new Taunt("Hmph, you dare challenge me directly? This shall put down your stubborn hopes in succeeding!"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TossObject("Haunted Cemetery Boss Skuld Large Zombie", 6, 0, coolDown: 100000),
                        new TossObject("Haunted Cemetery Boss Skuld Large Zombie", 6, 180, coolDown: 100000),
                        new TimedTransition(5050, "blinkN")),
                    new State("hulks",
                        new EntitiesNotExistsTransition(40, "powers", "Haunted Cemetery Boss Skuld Large Zombie"),
                        SkuldBlinkTo("blinkN", 64, 21, "atN"),
                        SkuldHulkSpot("atN", "blinkE"),
                        SkuldBlinkTo("blinkE", 71, 28, "atE"),
                        SkuldHulkSpot("atE", "blinkN"),
                        new State("capped")),
                    new State("powers",
                        new HpLessTransition(0.03, "enough"),
                        new SkuldZombies(12, 8, 8000),
                        new State("speech",
                            new Taunt("My powers cannot be matched by mere mortals!"),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TossObject("Haunted Cemetery Boss Skuld Large Skull", 3, 45, coolDown: 100000),
                            new TossObject("Haunted Cemetery Boss Skuld Large Skull", 3, 135, coolDown: 100000),
                            new TimedTransition(4800, "outE")),
                        SkuldBlinkTo("outE", 71, 28, "pairsE"),
                        SkuldPairs("pairsE", "inA"),
                        SkuldBlinkTo("inA", 64, 28, "spiralA"),
                        SkuldSpiral("spiralA", "outW"),
                        SkuldBlinkTo("outW", 57, 28, "crossW"),
                        SkuldCrosses("crossW", "inB"),
                        SkuldBlinkTo("inB", 64, 28, "spiralB"),
                        SkuldSpiral("spiralB", "outS"),
                        SkuldBlinkTo("outS", 64, 35, "pairsS"),
                        SkuldPairs("pairsS", "inC"),
                        SkuldBlinkTo("inC", 64, 28, "spiralC"),
                        SkuldSpiral("spiralC", "outN"),
                        SkuldBlinkTo("outN", 64, 21, "crossN"),
                        SkuldCrosses("crossN", "inD"),
                        SkuldBlinkTo("inD", 64, 28, "spiralD"),
                        SkuldSpiral("spiralD", "outE")),
                    new State("enough",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Flash(CemeteryWhite, 0.4, 4),
                        new Taunt("Enough!"),
                        new SkuldClear(),
                        new TimedTransition(4700, "fought")),
                    new State("fought",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Taunt("Though you've hardly exhausted my powers in combat, I believe that you fought well enough for your prize."),
                        new TimedTransition(3200, "rematch")),
                    new State("rematch",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Taunt("When you become stronger, do come back for a rematch! Next time, you won't be able to stop me from claiming your soul."),
                        new TimedTransition(1000, "gone")),
                    new State("gone", new Suicide())),
                CemeteryBossLoot("Potion of Defense",
                    new ItemLoot("Mark of Skuld", 1),
                    new Threshold(0.01,
                        new ItemLoot("Amulet of Resurrection", 0.01),
                        new ItemLoot("Werewolf Cub Pet Stone", 0.004),
                        new ItemLoot("Tarot Card Pack", 0.01),
                        new ItemLoot("RogueST0", 0.006),
                        new ItemLoot("RogueST1", 0.006),
                        new ItemLoot("RogueST2", 0.006),
                        new ItemLoot("RogueST3", 0.006),
                        new ItemLoot("Soul's Guidance", 0.01),
                        new ItemLoot("Plague Poison", 0.01),
                        new ItemLoot("Resurrected Warrior's Armor", 0.01)))
            )
            .Init("Haunted Cemetery Boss Skuld Large Zombie",
                new State(
                    new HulkDeath(),
                    new State("wake",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Flash(CemeteryGreen, 0.4, 4),
                        new TimedTransition(1000, "fight")),
                    new State("fight",
                        new Prioritize(new Follow(CemeterySpeed(2.5), 15, 3), new Wander(CemeterySpeed(1.0))),
                        new Shoot(10, count: 3, shootAngle: 50, projectileIndex: 0, coolDown: 800),
                        new State("walk",
                            new TimedTransition(3800, "warn")),
                        new State("warn",
                            new Flash(CemeteryRed, 0.2, 6),
                            new TimedTransition(1400, "waves")),
                        new State("waves",
                            new Shoot(12, count: 6, shootAngle: 30, projectileIndex: 1, coolDown: 5200),
                            new Shoot(12, count: 4, shootAngle: 30, projectileIndex: 2, coolDown: 5200),
                            new Shoot(12, count: 2, shootAngle: 30, projectileIndex: 3, coolDown: 5200),
                            new TimedTransition(200, "walk")))))
            .Init("Haunted Cemetery Boss Skuld Zombie Spawn",
                new State(
                    new State("hole", new TimedTransition(2500, "rise")),
                    new State("rise", new Transform("Haunted Cemetery Boss Skuld Zombie"))))
            .Init("Haunted Cemetery Boss Skuld Zombie",
                new State(
                    new Prioritize(new Follow(CemeterySpeed(1.2), 20, 1), new Wander(CemeterySpeed(0.5))),
                    new Shoot(10, projectileIndex: 0, coolDown: 1100)))
            .Init("Haunted Cemetery Boss Skuld Large Skull",
                new State(
                    new State("fly",
                        new Wander(CemeterySpeed(4.0)),
                        new TimedTransition(1500, "sit")),
                    new State("sit",
                        new Shoot(15, projectileIndex: 0, coolDown: 800),
                        new State("calm", new TimedTransition(5000, "burst")),
                        new State("burst",
                            new Shoot(12, projectileIndex: 1, coolDown: 200),
                            new TimedTransition(1000, "calm")))))
            ;

        private static State TrollWest(string name, string next, bool blast)
        {
            return blast
                ? new State(name,
                    new Shoot(20, projectileIndex: 0, fixedAngle: 90, coolDown: 200),
                    new Shoot(12, count: 6, shootAngle: 12.5, projectileIndex: 1, coolDownOffset: 400, coolDown: 10000),
                    new TimedTransition(1400, next))
                : new State(name,
                    new Shoot(20, projectileIndex: 0, fixedAngle: 90, coolDown: 200),
                    new TimedTransition(1000, next));
        }

        private static State CaretakerCorner(string name, float x, float y, double speed, int ring, string next, string half = null)
        {
            return new State(name,
                new MoveTo(x, y, CemeterySpeed(speed), isMapPosition: true),
                new State(name + "guard",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new CemeteryArrivedTransition(x, y, name + "fire"),
                    new TimedTransition(3000, name + "walk")),
                new State(name + "walk",
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new CemeteryArrivedTransition(x, y, name + "fire")),
                new State(name + "fire",
                    new TimedEffect(ConditionEffectIndex.Armored, 200),
                    new Shoot(12, count: 2, shootAngle: 0, projectileIndex: 0, coolDown: 400),
                    new Shoot(12, count: ring, shootAngle: 360.0 / ring, projectileIndex: 1, coolDown: 800),
                    new TimedTransition(1400, name + "flash")),
                new State(name + "flash",
                    new Flash(0xff000000, 1.0, 3),
                    new TimedTransition(200, name + "shut")),
                half == null
                    ? new State(name + "shut",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(200, next))
                    : new State(name + "shut",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new CemeteryHurtTransition(200, 0.5, half),
                        new TimedTransition(200, next)));
        }

        private static State CaretakerBack(string name, string next)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new Orbit(CemeterySpeed(5), 2.7, 20, "Haunted Cemetery Graves Anchor"),
                new State(name + "circle", new TimedTransition(1800, name + "throw")),
                new State(name + "throw",
                    new CemeteryToss("Haunted Cemetery Boss Caretaker Soul Spiral", 64f, 65f, 1000, fromHost: true, onlyIfNone: true),
                    new TimedTransition(1000, name + "red")),
                new State(name + "red",
                    new Flash(CemeteryRed, 1.0, 3),
                    new TimedTransition(200, next)));
        }

        private static State SkuldBlinkTo(string name, float x, float y, string next)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new SkuldBlink(x, y),
                new TimedTransition(1800, next));
        }

        private const double SkuldCap = 0.6;

        private static State SkuldHulkSpot(string name, string next)
        {
            return new State(name,
                new Shoot(15, count: 2, shootAngle: 0, projectileIndex: 4, angleOffset: -30, coolDownOffset: 600, coolDown: 1000),
                new Shoot(15, count: 2, shootAngle: 0, projectileIndex: 4, angleOffset: -90, coolDownOffset: 600, coolDown: 1000),
                new Shoot(15, count: 2, shootAngle: 0, projectileIndex: 4, angleOffset: -150, coolDownOffset: 600, coolDown: 1000),
                new HpLessTransition(SkuldCap + 0.0001, "capped"),
                new TimedTransition(8200, next));
        }

        private static State SkuldPairs(string name, string next)
        {
            return new State(name,
                new Shoot(15, count: 2, shootAngle: 0, projectileIndex: 5, angleOffset: -30, coolDownOffset: 600, coolDown: 800),
                new Shoot(15, count: 2, shootAngle: 0, projectileIndex: 5, angleOffset: -90, coolDownOffset: 600, coolDown: 800),
                new Shoot(15, count: 2, shootAngle: 0, projectileIndex: 5, angleOffset: -150, coolDownOffset: 600, coolDown: 800),
                new State(name + "fire", new TimedTransition(4800, name + "ring")),
                new State(name + "ring",
                    new Shoot(20, count: 50, shootAngle: 7.2, projectileIndex: 0, fixedAngle: 270, coolDown: 10000),
                    new TimedTransition(200, next)));
        }

        private static State SkuldCrosses(string name, string next)
        {
            return new State(name,
                new Shoot(15, count: 4, shootAngle: 9, projectileIndex: 1, coolDownOffset: 600, coolDown: 1000),
                new Shoot(15, count: 4, shootAngle: 9, projectileIndex: 1, angleOffset: 90, coolDownOffset: 600, coolDown: 1000),
                new Shoot(15, count: 4, shootAngle: 9, projectileIndex: 1, angleOffset: 180, coolDownOffset: 600, coolDown: 1000),
                new Shoot(15, count: 4, shootAngle: 9, projectileIndex: 1, angleOffset: 270, coolDownOffset: 600, coolDown: 1000),
                new State(name + "fire", new TimedTransition(6200, name + "ring")),
                new State(name + "ring",
                    new Shoot(20, count: 50, shootAngle: 7.2, projectileIndex: 0, fixedAngle: 270, coolDown: 10000),
                    new TimedTransition(200, next)));
        }

        private static State SkuldSpiral(string name, string next)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Armored),
                new State(name + "flash",
                    new Flash(CemeteryWhite, 0.4, 4),
                    new TimedTransition(1600, name + "spin")),
                new State(name + "spin",
                    new ShootTurning(20, count: 5, shootAngle: 72, projectileIndex: 3, startAngle: 310, turn: 3.5, coolDown: 200, unseen: true),
                    new TimedTransition(14000, name + "ring")),
                new State(name + "ring",
                    new Shoot(20, count: 50, shootAngle: 7.2, projectileIndex: 0, fixedAngle: 270, coolDown: 10000),
                    new TimedTransition(200, next)));
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
