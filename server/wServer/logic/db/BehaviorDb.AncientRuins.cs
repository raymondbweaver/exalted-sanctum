using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string Titan = "Ruins Boss Golem", Spirit = "Ruins Boss Spirit", SandBomb = "Ruins Boss Sand Bomb", Lamp = "Ruins Lamp";

        private const int Arrow1 = 0, Shock1 = 1, Bash1 = 2, Spinner1 = 3, Arrow2 = 4, Shock2 = 5, Bash2 = 6, Spinner2 = 7,
            Arrow3 = 8, Shock3 = 9, Bash3 = 10, Spinner3 = 11;

        private static ILootDef[] RuinsLoot(bool elemental = false)
        {
            var loot = new System.Collections.Generic.List<ILootDef>
            {
                new TierLoot(6, ItemType.Weapon, 0.06),
                new TierLoot(5, ItemType.Armor, 0.06),
                new TierLoot(7, ItemType.Weapon, 0.03),
                new TierLoot(3, ItemType.Ability, 0.03),
                new TierLoot(6, ItemType.Armor, 0.03),
                new TierLoot(2, ItemType.Ring, 0.03),
                new TierLoot(3, ItemType.Ring, 0.02),
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.03)
            };
            if (elemental)
            {
                loot.Add(new TierLoot(8, ItemType.Weapon, 0.02));
                loot.Add(new TierLoot(4, ItemType.Ability, 0.02));
                loot.Add(new TierLoot(7, ItemType.Armor, 0.02));
                loot.Add(new ItemLoot("2ArcherST2", 0.004));
                loot.Add(new ItemLoot("2ArcherST3", 0.004));
            }
            return loot.ToArray();
        }

        private static ILootDef[] RuinsBossLoot()
        {
            return new ILootDef[]
            {
                new TierLoot(8, ItemType.Weapon, 0.25),
                new TierLoot(9, ItemType.Weapon, 0.15),
                new TierLoot(4, ItemType.Ability, 0.2),
                new TierLoot(7, ItemType.Armor, 0.25),
                new TierLoot(8, ItemType.Armor, 0.15),
                new TierLoot(3, ItemType.Ring, 0.2),
                new TierLoot(4, ItemType.Ring, 0.1),
                new TierLoot(10, ItemType.Weapon, 0.04),
                new TierLoot(9, ItemType.Armor, 0.04),
                new ItemLoot("Amber Encrusted Helmet", 0.08),
                new ItemLoot("Sandstone Seal", 0.08),
                new ItemLoot("Wine Cellar Incantation", 0.01),
                new OneOfLoot(1, "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Dexterity", "Potion of Vitality",
                    "Potion of Wisdom"),
                new ItemLoot("Sand Wanderer Trickster Skin", 0.002),
                new ItemLoot("2ArcherST0", 0.006),
                new ItemLoot("2ArcherST1", 0.006),
                new ItemLoot("Arcane Rapier", 0.005)
            };
        }

        private _ AncientRuins = () => Behav()
            .Init("Ruins Scorpion",
                new State(
                    new Prioritize(
                        new Charge(1.49, 6, 2400),
                        new Follow(0.41, 12, 1),
                        new Wander(0.41)
                        ),
                    new Shoot(8, 1, projectileIndex: 1, coolDown: 1210),
                    new Shoot(8, 3, 15, 0, coolDown: 2420),
                    new Shoot(8, 2, 15, 0, coolDown: 2420, coolDownOffset: 1210)
                    ),
                RuinsLoot()
            )
            .Init("Ruins Antlion",
                new State(
                    new Prioritize(
                        new Charge(1.49, 7, 2000),
                        new Follow(0.32, 12, 1),
                        new Wander(0.32)
                        ),
                    new Shoot(8, 1, projectileIndex: 0, coolDown: 1160)
                    ),
                RuinsLoot()
            )
            .Init("Ruins Warrior",
                new State(
                    new Prioritize(
                        new Follow(1.08, 12, 1),
                        new Wander(0.5)
                        ),
                    new Shoot(6, 2, 10, 0, coolDown: 1214)
                    ),
                RuinsLoot()
            )
            .Init("Ruins Knight",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Armored, true),
                    new Prioritize(
                        new Follow(0.77, 12, 1.5),
                        new Wander(0.5)
                        ),
                    new Shoot(6, 1, projectileIndex: 0, coolDown: 1212)
                    ),
                RuinsLoot()
            )
            .Init("Ruins Paladin",
                new State(
                    new Prioritize(
                        new StayBack(0.45, 3),
                        new Follow(0.45, 12, 4),
                        new Wander(0.4)
                        ),
                    new Shoot(6, 4, 12, 0, coolDown: 1500),
                    new Heal(8, "Terracotta", 1000, 75)
                    ),
                RuinsLoot()
            )
            .Init("Ruins Vulture",
                new State(
                    new Prioritize(
                        new StayAbove(0.77, 3),
                        new Follow(0.77, 12, 5),
                        new Wander(0.6)
                        ),
                    new State("Fans",
                        new Shoot(8, 4, 12, 0, coolDown: 1010),
                        new TimedTransition(3030, "Pairs")
                        ),
                    new State("Pairs",
                        new Shoot(8, 2, 6, 0, coolDown: 810),
                        new TimedTransition(2430, "Fans")
                        )
                    ),
                RuinsLoot()
            )
            .Init("Ruins Elemental",
                new State(
                    new Prioritize(
                        new StayBack(0.32, 5),
                        new Follow(0.32, 12, 6),
                        new Wander(0.32)
                        ),
                    new Shoot(9, 2, 12, 0, coolDown: 1414),
                    new ShootRandomDirection(8, 1, 808, 12)
                    ),
                RuinsLoot(true)
            )
            .Init("Ruins Monolith",
                new State(
                    new RuinsPulse(7.2, 0, ConditionEffectIndex.Silenced, 3000, 1010, 9),
                    new HealOthers(10.5, 200, 1020)
                    ),
                new TierLoot(4, ItemType.Ring, 0.05),
                new ItemLoot("2ArcherST2", 0.006),
                new ItemLoot("2ArcherST3", 0.006)
            )
            .Init("Ruins Cactus",
                new State(
                    new State("Still",
                        new RuinsPulse(1, 80, ConditionEffectIndex.Bleeding, 5000, 1010, 12),
                        new HpFloor(0.99995, "Swell"),
                        new HpLessTransition(0.99999, "Swell")
                        ),
                    new State("Swell",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Flash(0xffe0bf48, 1, 1),
                        new ChangeSize(5, 125),
                        new TimedTransition(1000, "Burst")
                        ),
                    new State("Burst",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new CactusBurst(),
                        new TimedTransition(200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    ),
                new ItemLoot("Health Potion", 0.1),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Cactus Juice", 0.04)
            )
            .Init("Ruins Cactus Burst",
                new State(
                    new Shoot(10, 10, 36, 0, fixedAngle: 270, coolDown: 100000),
                    new Decay(400)
                    )
            )

            .Init(Titan,
                new State(
                    new HeroicHealthScale(0.2),
                    new SpawnAtHomeOnDeath("Realm Portal"),
                    new State("Dormant",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new SpawnAt(Spirit, 2.5, 0), new SpawnAt(Spirit, 1.9, 1.6), new SpawnAt(Spirit, 0.4, 2.5),
                        new SpawnAt(Spirit, -1.25, 2.2), new SpawnAt(Spirit, -2.35, 0.85), new SpawnAt(Spirit, -2.35, -0.85),
                        new SpawnAt(Spirit, -1.25, -2.2), new SpawnAt(Spirit, 0.4, -2.5), new SpawnAt(Spirit, 1.9, -1.6),
                        new PlayerWithinTransition(8, "Wake")
                        ),
                    new State("Wake",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ConditionalEffect(ConditionEffectIndex.StunImmune),
                        new Order(20, Spirit, "Hidden"),
                        new TimedTransition(2000, "Fight")
                        ),
                    new State("Fight",
                        new TitanExposed(),
                        new State("Choose",
                            new TitanSpiritsTransition(9, "1A"),
                            new TitanSpiritsTransition(8, "1B"),
                            new TitanSpiritsTransition(7, "1C"),
                            new TitanSpiritsTransition(6, "2A"),
                            new TitanSpiritsTransition(5, "2B"),
                            new TitanSpiritsTransition(4, "2C"),
                            new TitanSpiritsTransition(3, "3A"),
                            new TitanSpiritsTransition(2, "3B"),
                            new TitanSpiritsTransition(1, "3C"),
                            new TitanSpiritsTransition(0, "Spent")
                            ),
                        new State("1A",
                            new Order(20, Spirit, "Hidden"),
                            new Prioritize(new Follow(0.59, 20, 2), new Wander(0.4)),
                            new ShootTurning(15, 12, 30, Shock1, startAngle: -100, turn: -10, coolDown: 1820, coolDownOffset: 600),
                            new Shoot(15, 4, 18, Bash1, coolDown: 3240, coolDownOffset: 600),
                            new Shoot(15, 3, 18, Bash1, coolDown: 3240, coolDownOffset: 1610),
                            new TossObject(SandBomb, 7, coolDown: 2020, randomToss: true),
                            new TitanThresholdTransition("Spirits")
                            ),
                        new State("1B",
                            new Order(20, Spirit, "Hidden"),
                            new Prioritize(new StayBack(0.59, 7), new Wander(0.4)),
                            new Shoot(15, 3, 20, Spinner1, coolDown: 1600),
                            new Shoot(15, 2, 10, Arrow1, coolDown: 800, coolDownOffset: 400),
                            new TitanThresholdTransition("Spirits")
                            ),
                        new State("1C",
                            new Order(20, Spirit, "Hidden"),
                            new Prioritize(new Follow(0.59, 20, 2), new Wander(0.4)),
                            new Shoot(15, 5, 12, Arrow1, coolDown: 1000),
                            new ShootTurning(15, 12, 30, Shock1, turn: -10, coolDown: 1820, coolDownOffset: 900),
                            new RuinsLob(3, 60, ConditionEffectIndex.Silenced, 2000, 12, 2400),
                            new TitanThresholdTransition("Spirits")
                            ),
                        new State("2A",
                            new Order(20, Spirit, "Hidden"),
                            new CircleHome(2.5, 3),
                            new ShootTurning(15, 2, 180, Shock2, startAngle: -80, turn: 10, coolDown: 202),
                            new Shoot(15, 5, 20, Spinner2, coolDown: 2030),
                            new TossObject(SandBomb, 7, coolDown: 2020, randomToss: true),
                            new TitanThresholdTransition("Spirits")
                            ),
                        new State("2B",
                            new Order(20, Spirit, "Hidden"),
                            new Prioritize(new StayCloseToSpawn(0.4, 5), new Wander(0.4)),
                            new ShootTurning(15, 16, 22.5, Arrow2, turn: 11, coolDown: 1500),
                            new ShootTurning(15, 8, 45, Spinner2, startAngle: 22.5, turn: -11, coolDown: 1500, coolDownOffset: 750),
                            new TitanThresholdTransition("Spirits")
                            ),
                        new State("2C",
                            new Order(20, Spirit, "Hidden"),
                            new CircleHome(2.5, 4, true),
                            new ShootTurning(15, 12, 30, Shock2, turn: 10, coolDown: 1820),
                            new Shoot(15, 2, 15, Bash2, coolDown: 1200, coolDownOffset: 600),
                            new RuinsLob(3, 60, ConditionEffectIndex.Silenced, 2000, 12, 2400),
                            new TitanThresholdTransition("Spirits")
                            ),
                        new State("3A",
                            new Order(20, Spirit, "Hidden"),
                            new Prioritize(new Follow(0.59, 20, 2), new Wander(0.4)),
                            new Shoot(15, 5, 20, Arrow3, coolDown: 810),
                            new TossObject(SandBomb, 7, coolDown: 2020, randomToss: true),
                            new TitanThresholdTransition("Spirits")
                            ),
                        new State("3B",
                            new Order(20, Spirit, "Hidden"),
                            new BackAndForth(0.6, 6),
                            new ShootTurning(15, 10, 36, Spinner3, turn: 18, coolDown: 1500),
                            new Shoot(15, 1, projectileIndex: Bash3, coolDown: 1000),
                            new TitanThresholdTransition("Spirits")
                            ),
                        new State("3C",
                            new Order(20, Spirit, "Hidden"),
                            new StayCloseToSpawn(0.3, 3),
                            new ShootTurning(15, 8, 45, Arrow3, startAngle: -68, turn: 22, coolDown: 810),
                            new TitanThresholdTransition("Spirits")
                            ),
                        new State("Spirits",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.StunImmune),
                            new ReturnToSpawn(false, 1.2),
                            new Order(20, Spirit, "Shown"),
                            new TitanSpiritPhase(),
                            new TitanPhaseOverTransition("Choose")
                            ),
                        new State("Spent",
                            new ConditionalEffect(ConditionEffectIndex.ArmorBroken, true),
                            new ConditionalEffect(ConditionEffectIndex.StunImmune)
                            )
                        )
                    ),
                new Threshold(0.01, RuinsBossLoot()),
                new Threshold(0.01,
                    new ItemLoot("Tarot Card Pack", 0.01),
                    new ItemLoot("Titan's Heart", 0.005)
                    )
            )
            .Init(Spirit,
                new State(
                    new State("Dormant",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Orbit(0.15, 2.5, 20, Titan, 0.05, 0.3)
                        ),
                    new State("Hidden",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ChangeSize(-21, 0),
                        new Orbit(0.86, 1, 20, Titan, 0.1, 0.3)
                        ),
                    new State("Shown",
                        new ChangeSize(20, 100),
                        new Orbit(0.86, 2, 20, Titan, 0.1, 0.8),
                        new State("Rising", new TimedTransition(2000, "Blasting")),
                        new State("Blasting", new RuinsPulse(2, 20, ConditionEffectIndex.Silenced, 3000, 1020, 20))
                        )
                    )
            )
            .Init(SandBomb,
                new State(
                    new Shoot(10, 8, 45, 0, fixedAngle: 270, coolDown: 100000),
                    new Wander(0.45),
                    new QuicksandTrail(),
                    new Decay(2830)
                    )
            )

            .Init(Lamp,
                new State(
                    new State("Shut",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("Sealed",
                            new PlayerWithinTransition(6, "Release")
                            ),
                        new State("Release",
                            new Flash(0xffa61e1e, 1, 5),
                            new TimedTransition(5000, "Genie")
                            ),
                        new State("Genie",
                            new SpawnAt("Ruins Genie", 0, 0)
                            ),
                        new State("Corners",
                            new LampBurst(6, 2, false, 800)
                            ),
                        new State("Inside",
                            new LampBurst(1, 0, true, 1610)
                            ),
                        new State("Waiting")
                        ),
                    new State("Open",
                        new Flash(0xfff7d46b, 1, 1)
                        )
                    ),
                new Threshold(0.01, RuinsBossLoot())
            )
            .Init("Ruins Genie",
                new State(
                    new HeroicHealthScale(0.2),
                    new State("Taunts",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new State("First",
                            new Taunt("Oh, adventurers! You have my gratitude for releasing me from that prison."),
                            new TimedTransition(3000, "Second")
                            ),
                        new State("Second",
                            new Taunt("You see, however, I do not give rewards out to just anyone. You'll have to prove yourselves against me!"),
                            new TimedTransition(2000, "Circle")
                            )
                        ),
                    new State("Circle",
                        new Order(20, Lamp, "Corners"),
                        new CircleHome(5.3, 1.6),
                        new ShootTurning(15, 4, 90, 0, startAngle: 135, turn: 15, coolDown: 202),
                        new HpLessTransition(0.55, "Shift")
                        ),
                    new State("Shift",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Order(20, Lamp, "Inside"),
                        new CircleHome(5.3, 6),
                        new State("Moving", new TimedTransition(3000, "Firing")),
                        new State("Firing",
                            new Shoot(15, 4, 9, 0, coolDown: 404),
                            new TimedTransition(1400, "Edge")
                            )
                        ),
                    new State("Edge",
                        new CircleHome(5.3, 6),
                        new Shoot(15, 4, 9, 0, coolDown: 404),
                        new HpLessTransition(0.1, "Enough")
                        ),
                    new State("Enough",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Order(20, Lamp, "Waiting"),
                        new Taunt("Enough! You've proved yourself quite capable. There's some treasure within that lamp. You're free to take whatever you find, adventurers."),
                        new TimedTransition(4000, "Leave")
                        ),
                    new State("Leave",
                        new Order(20, Lamp, "Open"),
                        new TimedTransition(200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            );
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
