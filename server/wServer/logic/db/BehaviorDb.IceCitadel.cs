using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ IceCitadel = () => Behav()
            .Init("Citadel Snow Bat",
                new State(
                    new Prioritize(
                        new Orbit(0.9, 7, 15, radiusVariance: 3),
                        new Wander(0.5)),
                    new Shoot(15, 1, fixedAngle: 90, coolDown: 1200)),
                IcRoomLoot())
            .Init("Citadel Snow Bat Mama",
                new State(
                    new Prioritize(
                        new Orbit(0.65, 7, 15, radiusVariance: 3),
                        new Wander(0.5)),
                    new Shoot(12, 1, projectileIndex: 0, coolDown: 2840),
                    new Shoot(12, 1, projectileIndex: 1, coolDown: 2840),
                    new Shoot(12, 1, projectileIndex: 2, coolDown: 2840),
                    new Shoot(12, 2, 100, projectileIndex: 0, coolDown: 2840, coolDownOffset: 1420),
                    new Shoot(12, 2, 100, projectileIndex: 1, coolDown: 2840, coolDownOffset: 1420),
                    new Shoot(12, 2, 100, projectileIndex: 2, coolDown: 2840, coolDownOffset: 1420),
                    new Shoot(12, 1, projectileIndex: 3, coolDown: 2840, coolDownOffset: 1420)),
                IcRoomLoot())
            .Init("Citadel Mini Yeti",
                new State(
                    new Prioritize(
                        new Follow(0.95, 8, 2),
                        new Follow(0.1, 15, 2)),
                    new Shoot(12, 1, projectileIndex: 0, coolDown: new Cooldown(1200, 400))),
                IcRoomLoot())
            .Init("Citadel Big Yeti",
                new State(
                    new Follow(0.32, 12, 4),
                    new Shoot(12, 4, 20, projectileIndex: 0, coolDown: 1250),
                    new Shoot(12, 2, 20, projectileIndex: 1, coolDown: 1250),
                    new DeadwaterBlast(3, 200, new Cooldown(4000, 1000), range: 11, flightMs: 1400, color: 0xF0FFFF)),
                IcRoomLoot())
            .Init("Citadel Lizicle",
                new State(
                    new Wander(0.05),
                    new Shoot(12, 4, 90, projectileIndex: 1, angleOffset: 45, coolDown: 1600),
                    new Shoot(12, 4, 90, projectileIndex: 2, angleOffset: 45, coolDown: 1600),
                    new Shoot(12, 4, 90, projectileIndex: 3, angleOffset: 45, coolDown: 1600),
                    new Shoot(12, 5, 30, projectileIndex: 4, coolDown: 1600, coolDownOffset: 800)),
                IcRoomLoot())
            .Init("Citadel Lilzicle",
                new State(
                    new Wander(0.01),
                    new Shoot(12, 4, 90, projectileIndex: 1, angleOffset: 45, coolDown: 1600),
                    new Shoot(12, 4, 90, projectileIndex: 2, angleOffset: 45, coolDown: 1600),
                    new Shoot(12, 5, 30, projectileIndex: 4, coolDown: 1600, coolDownOffset: 800)))
            .Init("Citadel Rolly Polly Head",
                new State(
                    new IcPollyChain("Citadel Rolly Polly Body", "Citadel Rolly Polly Tail", 9, 0.8),
                    new Prioritize(
                        new Follow(0.77, 4, 0.5),
                        new Follow(0.4, 15, 0.5))))
            .Init("Citadel Rolly Polly Body",
                new State(
                    new IcPollySegment(),
                    new Shoot(12, 1, projectileIndex: 0, coolDown: new Cooldown(600, 200)),
                    new DeadwaterBlast(1.2, 0, 1015, effect: ConditionEffectIndex.Slowed, effectMs: 1000, color: 0xFFFFFF)))
            .Init("Citadel Rolly Polly Tail",
                new State(
                    new IcPollySegment(609),
                    new DeadwaterBlast(1.2, 0, 1015, effect: ConditionEffectIndex.Slowed, effectMs: 1000, color: 0xFFFFFF)))
            .Init("Citadel Snom Polly Head",
                new State(
                    new MinionHealthScale(),
                    new IcPollyChain("Citadel Snom Polly Body", "Citadel Snom Polly Tail", 4, 0.6),
                    new Prioritize(
                        new Follow(1.11, 8, 0.5),
                        new Follow(0.55, 15, 0.5)),
                    new Shoot(8.4, 2, 25, projectileIndex: 0, coolDown: 200)))
            .Init("Citadel Snom Polly Body", new State(new MinionHealthScale(), new IcPollySegment()))
            .Init("Citadel Snom Polly Tail", new State(new MinionHealthScale(), new IcPollySegment()))
            .Init("Minor Creepy Weird Dark Spirit Mental Manifestation 1", IcMinorSpirit(), IcRoomLoot())
            .Init("Minor Creepy Weird Dark Spirit Mental Manifestation 2", IcMinorSpirit(), IcRoomLoot())
            .Init("Minor Creepy Weird Dark Spirit Mental Manifestation 3", IcMinorSpirit(), IcRoomLoot())
            .Init("Creepy Weird Dark Spirit Mental Manifestation 1", IcSpirit(0.14), IcRoomLoot())
            .Init("Creepy Weird Dark Spirit Mental Manifestation 2", IcSpirit(0.5), IcRoomLoot())
            .Init("Creepy Weird Dark Spirit Mental Manifestation 3", IcSpirit(0.3), IcRoomLoot())
            .Init("Creepy Weird Dark Spirit Mental Manifestation 4", IcSpirit(0.14), IcRoomLoot())
            .Init("Creepy Weird Dark Spirit Mental Manifestation 5", IcSpirit(0.5), IcRoomLoot())
            .Init("ic Esben the Neurotic",
                new State(
                    new SpawnOnDeath("Realm Portal", 1),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(25, "wake")),
                    new State("wake",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(2200, "taunt")),
                    new State("taunt",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("GO AWAY! GO AWAY", "Åse is that...is that you", "Åse... did you forget the way home?") { BubbleTime = 3 },
                        new TimedTransition(2620, "p1")),
                    new State("p1",
                        new InvulnerableFor(2620),
                        new Wander(0.05),
                        new Taunt("The light flickers... oh, it's the same trick every day, isn't it?",
                            "Quiet, yes… I'll carve out the noise, slice it clean until only silence listens.") { BubbleTime = 3 },
                        new PhaseFloor(0.85),
                        new HpLessTransition(0.85, "p1end"),
                        new State("bat",
                            new Shoot(20, 36, 10, projectileIndex: 0, fixedAngle: 0, coolDown: 60000),
                            new Shoot(20, 36, 10, projectileIndex: 0, fixedAngle: 355, coolDown: 60000, coolDownOffset: 400),
                            new ShootTurning(20, 2, 180, projectileIndex: 1, startAngle: 270, turn: 10, coolDown: 200, coolDownOffset: 600),
                            new TimedTransition(6640, "bone")),
                        new State("bone",
                            new ShootTurning(20, 8, 5.6, projectileIndex: 3, startAngle: 357.1, turn: 45, coolDown: 600),
                            new ShootTurning(20, 8, 5.6, projectileIndex: 3, startAngle: 177.1, turn: 45, coolDown: 600),
                            new TimedTransition(6640, "bat"))),
                    new State("p1end",
                        new PhaseFloor(0.65),
                        new State("hit", new TimedTransition(750, "shut")),
                        new State("shut", new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                        new IcShutDoors(),
                        new Taunt(EsbenLines) { BubbleTime = 3 },
                        new Shoot(20, 8, 45, projectileIndex: 1, fixedAngle: 337.5, coolDown: 60000, coolDownOffset: 2200),
                        new TimedTransition(2620, "bear")),
                    new State("bear",
                        new InvulnerableFor(2000),
                        new PhaseFloor(0.65),
                        new HpLessTransition(0.65, "p2start"),
                        new Shoot(20, 5, 72, projectileIndex: 0, coolDown: 600),
                        new State("charge",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new IcBearCharge(),
                            new IcBearStopTransition("stop")),
                        new State("stop",
                            new ConditionalEffect(ConditionEffectIndex.ArmorBroken),
                            new TossObject("Ice Citadel Ceiling Crash", 6, coolDown: 200, randomToss: true),
                            new TimedTransition(3000, "charge"))),
                    new State("p2start",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(true, 1),
                        new State("revert", new TimedTransition(1820, "form")),
                        new State("form",
                            new Taunt("They think they're clever, hiding in my head—but I'll dig them out, root and all.",
                                "I don't know what's worse—the silence or the cold... both are swallowing me whole.") { BubbleTime = 3 },
                            new TimedTransition(3390, "call")),
                        new State("call",
                            new Taunt(EsbenLines) { BubbleTime = 3 },
                            new Shoot(20, 8, 45, projectileIndex: 1, fixedAngle: 337.5, coolDown: 60000),
                            new TimedTransition(2430, "p2"))),
                    new State("p2",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new IcPlace("ic Neurotic CreepyTime", 13, 0, 90, 180, 270),
                        new IcEsbenP2Attacks(),
                        new EntitiesNotExistsTransition(30, "p2open", "ic Neurotic CreepyTime")),
                    new State("p2open",
                        new IcEsbenP2Attacks(),
                        new PhaseFloor(0.45),
                        new HpLessTransition(0.45, "p2end")),
                    new State("p2end",
                        new PhaseFloor(0.25),
                        new Taunt(EsbenLines) { BubbleTime = 3 },
                        new State("exit",
                            new State("hit2", new TimedTransition(800, "shut2")),
                            new State("shut2", new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                            new TimedTransition(2410, "out")),
                        new State("out",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new IcPlace("ic Esben the Neurotic Munin", 0, 0),
                            new TimedTransition(2600, "munin"))),
                    new State("munin",
                        new PhaseFloor(0.12),
                        new Wander(0.6),
                        new State("both", new HpLessTransition(0.25, "calls")),
                        new State("calls", new TimedTransition(1700, "sends")),
                        new State("sends", new Order(60, "ic Esben the Neurotic Munin", "leave")),
                        new Shoot(20, 5, 72, projectileIndex: 14, coolDown: 5030),
                        new Shoot(20, 5, 72, projectileIndex: 15, coolDown: 5030, coolDownOffset: 2515),
                        new Grenade(3, 60, 12, coolDown: 670, flightMs: 2600, effect: ConditionEffectIndex.Slowed, effectMs: 4000),
                        new EntitiesNotExistsTransition(40, "p3start", "ic Esben the Neurotic Munin")),
                    new State("p3start",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(6810, "p3")),
                    new State("p3",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new IcPlace("ic Neurotic CreepyTime N", 3, 0),
                        new IcPlace("ic Neurotic CreepyTime S", 3, 180),
                        new IcPlace("ic Neurotic CreepyTime E", 3, 90),
                        new IcPlace("ic Neurotic CreepyTime W", 3, 270),
                        new Wander(1.3),
                        new ShootTurning(20, 2, 180, projectileIndex: 1, startAngle: 5, turn: 5, coolDown: 200),
                        new IcChevron(1200),
                        new EntitiesNotExistsTransition(40, "p3open", "ic Neurotic CreepyTime N", "ic Neurotic CreepyTime S",
                            "ic Neurotic CreepyTime E", "ic Neurotic CreepyTime W")),
                    new State("p3open",
                        new ReturnToSpawn(true, 0.75),
                        new Shoot(20, 5, 72, projectileIndex: 1, coolDown: 200),
                        new IcIceBolts(),
                        new Grenade(3, 60, 12, coolDown: 500, flightMs: 2200, effect: ConditionEffectIndex.ArmorBroken, effectMs: 4000),
                        new PhaseFloor(0.12),
                        new HpLessTransition(0.12, "final")),
                    new State("final",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(true, 0.75),
                        new Taunt("The whispers say they're my thoughts, but I've met my thoughts...these aren't them.",
                            "The walls are liars, and liars must burn...every stone, every lie, it all goes to ash...") { BubbleTime = 2 },
                        new Taunt("If they're not my blood, then why do I still hear lullabies in the screams?! WHY DO I STILL LOVE THEM?!") { BubbleTime = 2 },
                        new ShootTurning(20, 6, 60, projectileIndex: 20, startAngle: 87, turn: 27, coolDown: 800),
                        new IcHordeWaves(),
                        new State("f1", new TimedTransition(6010, "f2")),
                        new State("f2",
                            new Taunt("I set fire to the shapes that stared too long—they wore my face wrong.",
                                "They built this place out of whispers and mirrors... so I broke every surface I could see.") { BubbleTime = 2 },
                            new Shoot(30, 12, 30, projectileIndex: 21, fixedAngle: 75, coolDown: 5000),
                            new Shoot(30, 12, 30, projectileIndex: 22, fixedAngle: 75, coolDown: 5000, coolDownOffset: 1000),
                            new Shoot(30, 12, 30, projectileIndex: 21, fixedAngle: 75, coolDown: 5000, coolDownOffset: 2000),
                            new TimedTransition(14620, "f3")),
                        new State("f3",
                            new Taunt("I don't recognize their voices anymore... but mine's still here, quieter, waiting.",
                                "They're fading... not gone, but shrinking—and I'm still standing.") { BubbleTime = 2 },
                            new Shoot(30, 16, 22.5, projectileIndex: 23, fixedAngle: 78.75, coolDown: 60000),
                            new Shoot(30, 12, 30, projectileIndex: 21, fixedAngle: 75, coolDown: 5000, coolDownOffset: 400),
                            new Shoot(30, 12, 30, projectileIndex: 22, fixedAngle: 75, coolDown: 5000, coolDownOffset: 1400),
                            new Shoot(30, 12, 30, projectileIndex: 21, fixedAngle: 75, coolDown: 5000, coolDownOffset: 2400),
                            new ShootTurning(20, 2, 180, projectileIndex: 39, startAngle: 292.8, turn: -22.2, coolDown: 3000, coolDownOffset: 400),
                            new IcPillarsFall(),
                            new TimedTransition(15030, "free"))),
                    new State("free",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new IcClear("ic Broken Flame", "Minor Creepy Weird Dark Spirit Mental Manifestation Horde 1",
                            "Minor Creepy Weird Dark Spirit Mental Manifestation Horde 2", "Minor Creepy Weird Dark Spirit Mental Manifestation Horde 3",
                            "Creepy Weird Dark Spirit Mental Manifestation Horde 1", "Creepy Weird Dark Spirit Mental Manifestation Horde 2",
                            "Creepy Weird Dark Spirit Mental Manifestation Horde 3", "Creepy Weird Dark Spirit Mental Manifestation Horde 4",
                            "Creepy Weird Dark Spirit Mental Manifestation Horde 5"),
                        new Taunt("Freedom...at last.") { BubbleTime = 2 },
                        new Shoot(30, 12, 30, projectileIndex: 24, coolDown: 60000, coolDownOffset: 3000),
                        new TimedTransition(3210, "gone")),
                    new State("gone", new Suicide())),
                IcEsbenLoot())
            .Init("ic Ase's Soul", new State(new IcSoul()))
            .Init("ic Broken Flame",
                new State(
                    new Wander(0.05),
                    new Shoot(1, 1, projectileIndex: 0, fixedAngle: 90, coolDown: 200)))
            .Init("Minor Creepy Weird Dark Spirit Mental Manifestation Horde 1", IcHordeMinor(0.6))
            .Init("Minor Creepy Weird Dark Spirit Mental Manifestation Horde 2", IcHordeMinor(0.3))
            .Init("Minor Creepy Weird Dark Spirit Mental Manifestation Horde 3", IcHordeMinor(0.3))
            .Init("Creepy Weird Dark Spirit Mental Manifestation Horde 1", IcHordeSpirit(0.6))
            .Init("Creepy Weird Dark Spirit Mental Manifestation Horde 2", IcHordeSpirit(0.6))
            .Init("Creepy Weird Dark Spirit Mental Manifestation Horde 3", IcHordeSpirit(0.4))
            .Init("Creepy Weird Dark Spirit Mental Manifestation Horde 4", IcHordeSpirit(0.4))
            .Init("Creepy Weird Dark Spirit Mental Manifestation Horde 5", IcHordeSpirit(0.4))
            .Init("Citadel Iceion",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(
                        new Follow(0.38, 10, 3),
                        new Wander(0.2)),
                    new State("pick", new RandomTransition(200, "four", "three")),
                    new State("four",
                        new Shoot(12, 3, 45, projectileIndex: 1, coolDown: 1000),
                        new Shoot(12, 3, 45, projectileIndex: 2, coolDown: 1000),
                        new ShootTurning(12, 4, 90, projectileIndex: 0, startAngle: 60, turn: -15, coolDown: 400),
                        new TimedTransition(18500, "three")),
                    new State("three",
                        new Shoot(12, 3, 45, projectileIndex: 1, coolDown: 2000),
                        new Shoot(12, 3, 45, projectileIndex: 2, coolDown: 2000),
                        new ShootTurning(12, 3, 120, projectileIndex: 0, startAngle: 120, turn: 30, coolDown: 800),
                        new TimedTransition(18500, "four"))),
                IcRoomLoot())
            .Init("ic Esben the Neurotic Munin",
                new State(
                    new MinionHealthScale(percent: 40),
                    new PhaseFloor(0.05),
                    new Orbit(1.45, 7, 20, "ic Esben the Neurotic"),
                    new State("fly",
                        new Shoot(20, 6, 60, projectileIndex: 9, coolDown: 4030),
                        new Shoot(20, 6, 60, projectileIndex: 10, coolDown: 4030, coolDownOffset: 1210),
                        new Shoot(20, 6, 60, projectileIndex: 11, coolDown: 4030, coolDownOffset: 2420),
                        new Shoot(20, 6, 60, projectileIndex: 12, coolDown: 4030, coolDownOffset: 3220),
                        new IcDrop("TM Nightmare Air Strike", 400),
                        new HpLessTransition(0.10, "hides")),
                    new State("hides",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(20, 6, 60, projectileIndex: 9, coolDown: 4030),
                        new Shoot(20, 6, 60, projectileIndex: 10, coolDown: 4030, coolDownOffset: 1210),
                        new Shoot(20, 6, 60, projectileIndex: 11, coolDown: 4030, coolDownOffset: 2420),
                        new Shoot(20, 6, 60, projectileIndex: 12, coolDown: 4030, coolDownOffset: 3220),
                        new IcDrop("TM Nightmare Air Strike", 400)),
                    new State("leave",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Decay(800))))
            .Init("ic Neurotic CreepyTime",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new ShootTurning(20, 3, 20, projectileIndex: 0, startAngle: 0, turn: 20, coolDown: 400),
                    new ShootTurning(20, 3, 20, projectileIndex: 0, startAngle: 180, turn: 20, coolDown: 400),
                    new SpawnOnDeath("ic Ase's Soul", 1)))
            .Init("ic Neurotic CreepyTime N", IcCreepyCompass())
            .Init("ic Neurotic CreepyTime S", IcCreepyCompass())
            .Init("ic Neurotic CreepyTime E", IcCreepyCompass())
            .Init("ic Neurotic CreepyTime W", IcCreepyCompass())
            .Init("Ice Citadel Ceiling Crash",
                new State(
                    new State("wait", new TimedTransition(2200, "fall")),
                    new State("fall",
                        new Shoot(30, 6, 60, projectileIndex: 0, fixedAngle: 150, coolDown: 60000),
                        new TimedTransition(400, "gone")),
                    new State("gone", new Decay(0))))
            .Init("TM Nightmare Air Strike",
                new State(
                    new State("wait", new TimedTransition(600, "hit")),
                    new State("hit",
                        new DeadwaterBlast(2, 60, 60000, color: 0x808080),
                        new TimedTransition(600, "gone")),
                    new State("gone", new Decay(0))));

        private static State IcCreepyCompass()
        {
            return new State(
                new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                new Orbit(1, 6, 20, "ic Esben the Neurotic"),
                new SpawnOnDeath("ic Ase's Soul", 1),
                new State("hold",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(4230, "fire")),
                new State("fire", new IcCompassVolley()));
        }

        private static readonly string[] EsbenLines =
        {
            "Quiet, QUIET! I told them to stop—stop crawling up my spine—why don't they ever listen?",
            "H... help...",
            "I've met my thoughts...these aren't them.",
        };

        private static ILootDef[] IcEsbenLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.001,
                    new ItemLoot("Mark of Esben", 1),
                    new ItemLoot("Sword Rune", 0.01),
                    new ItemLoot("Potion of Life", 0.5),
                    new ItemLoot("Greater Potion of Mana", 1), new ItemLoot("Greater Potion of Defense", 1),
                    new ItemLoot("Greater Potion of Wisdom", 1), new ItemLoot("Greater Potion of Speed", 1),
                    new TierLoot(12, ItemType.Weapon, 0.1),
                    new TierLoot(12, ItemType.Armor, 0.1),
                    new TierLoot(6, ItemType.Ability, 0.1),
                    new TierLoot(6, ItemType.Ring, 0.05),
                    new TierLoot(13, ItemType.Weapon, 0.05),
                    new TierLoot(13, ItemType.Armor, 0.05),
                    new ItemLoot("2KnightST0", 0.002), new ItemLoot("2KnightST1", 0.002),
                    new ItemLoot("3PaladinST0", 0.002), new ItemLoot("3PaladinST1", 0.002),
                    new ItemLoot("3PaladinST2", 0.002), new ItemLoot("3PaladinST3", 0.002),
                    new ItemLoot("3SamuraiST0", 0.002), new ItemLoot("3SamuraiST1", 0.002),
                    new ItemLoot("3SamuraiST2", 0.002), new ItemLoot("3SamuraiST3", 0.002),
                    new ItemLoot("2KnightST2", 0.002), new ItemLoot("2KnightST3", 0.002),
                    new ItemLoot("Staff of Esben", 0.005),
                    new ItemLoot("Skullish Remains of Esben", 0.005),
                    new ItemLoot("Esben's Vows", 0.005),
                    new ItemLoot("Ase's Echo", 0.005),
                    new ItemLoot("Esben's Shattered Heart", 0.005),
                    new ItemLoot("Esben's Shaman Attire", 0.005),
                    new ItemLoot("Esben's Wedding Ring", 0.005))
            };
        }

        private static State IcMinorSpirit()
        {
            return new State(
                new Prioritize(
                    new Follow(0.23, 10, 3),
                    new Wander(0.1)),
                new State("open",
                    new ShootTurning(12, 1, projectileIndex: 0, randomEach: true, coolDown: 200),
                    new TimedTransition(1200, "loose")),
                new State("loose",
                    new ShootTurning(12, 1, projectileIndex: 0, randomEach: true, coolDown: new Cooldown(600, 400))));
        }

        private static State IcSpirit(double speed)
        {
            return new State(
                new Follow(speed, 10, 4),
                new State("wait", new PlayerWithinTransition(12, "ring")),
                new State("ring",
                    new Shoot(20, 15, 24, projectileIndex: 0, fixedAngle: 192, coolDown: 60000),
                    new Shoot(20, 15, 24, projectileIndex: 1, fixedAngle: 204, coolDown: 60000),
                    new TimedTransition(2000, "stream")),
                new State("stream", new Shoot(15, 1, projectileIndex: 2, coolDown: 400)));
        }

        private static State IcHordeMinor(double speed)
        {
            return new State(
                new SpawnOnDeath("ic Ase's Soul", 1),
                new Prioritize(
                    new Follow(speed, 20, 2),
                    new Wander(0.1)),
                new State("open",
                    new ShootTurning(12, 1, projectileIndex: 0, randomEach: true, coolDown: 200),
                    new TimedTransition(600, "loose")),
                new State("loose",
                    new ShootTurning(12, 1, projectileIndex: 0, randomEach: true, coolDown: new Cooldown(800, 600))));
        }

        private static State IcHordeSpirit(double speed)
        {
            return new State(
                new SpawnOnDeath("ic Ase's Soul", 1),
                new Follow(speed, 20, 4),
                new State("wait", new TimedTransition(2000, "ring")),
                new State("ring",
                    new Shoot(20, 7, 48, projectileIndex: 0, fixedAngle: 0, coolDown: 60000),
                    new Shoot(20, 7, 48, projectileIndex: 1, fixedAngle: 12, coolDown: 60000),
                    new TimedTransition(2000, "stream")),
                new State("stream", new Shoot(15, 1, projectileIndex: 2, coolDown: 400)));
        }

        private static ILootDef[] IcRoomLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.01,
                    new ItemLoot("Greater Health Potion", 0.05),
                    new ItemLoot("Greater Magic Potion", 0.05),
                    new ItemLoot("2KnightST2", 0.002),
                    new ItemLoot("2KnightST3", 0.002))
            };
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
