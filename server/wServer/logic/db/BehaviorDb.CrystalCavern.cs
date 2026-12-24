using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double CrystalBossShare = 0.5;

        private static State CrystalBatEnd(params IStateChildren[] last)
        {
            var l = new System.Collections.Generic.List<IStateChildren> { new ConditionalEffect(ConditionEffectIndex.Invincible) };
            l.AddRange(last);
            l.Add(new State("Fire", new TimedTransition(200, "Gone")));
            l.Add(new State("Gone", new Suicide()));
            return new State("End", l.ToArray());
        }

        private static State CrystalGuarded(string name, string next, string line, int callMs, params string[] guardians)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new State(name + "Line", new Taunt(line) { BubbleTime = 3 }, new TimedTransition(callMs, name + "Call")),
                new State(name + "Call", new CrystalCall(guardians), new TimedTransition(1000, name + "Prisms")),
                new State(name + "Prisms",
                    new Shoot(0, 8, 45, 10, fixedAngle: 180, coolDownOffset: 1, coolDown: 99999),
                    new Shoot(0, 10, 36, 10, fixedAngle: 195, coolDownOffset: 600, coolDown: 99999),
                    new Shoot(0, 12, 30, 10, fixedAngle: 210, coolDownOffset: 1000, coolDown: 99999),
                    new Shoot(0, 15, 24, 10, fixedAngle: 237, coolDownOffset: 1600, coolDown: 99999),
                    new EntitiesNotExistsTransition(40, next, guardians),
                    new TimedTransition(5000, name + "Fractal")
                    ),
                new State(name + "Fractal",
                    new CrystalFractal(),
                    new EntitiesNotExistsTransition(40, next, guardians),
                    new TimedTransition(7400, name + "Prisms")
                    )
                );
        }

        private static ILootDef[] CrystalGuardianLoot()
        {
            return new ILootDef[] { new Threshold(0.01, new ItemLoot("Irradiance Sheath", 0.01)) };
        }

        private _ CrystalCavern = () => Behav()
            .Init("mc",
                new State(
                    new HeroicHealthScale(CrystalBossShare),
                    new State("Asleep", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new PlayerWithinTransition(12, "Wake")),
                    new State("Wake",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("Come seeking treasures like the others? I'm afraid your efforts were in vain.") { BubbleTime = 2 },
                        new TimedTransition(4000, "Wake2")
                        ),
                    new State("Wake2",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("The perfect beauty of crystal is sought by all, it seems. How dare you consider yourselves more worthy than us?!") { BubbleTime = 3 },
                        new TimedTransition(7200, "Guard1")
                        ),
                    new State("Guard1",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("G1Call", new CrystalCall("Crystallised Cyclops", "Crystallised Lizard"), new TimedTransition(1000, "G1Prisms")),
                        new State("G1Prisms",
                            new Shoot(0, 8, 45, 10, fixedAngle: 180, coolDownOffset: 1, coolDown: 99999),
                            new Shoot(0, 10, 36, 10, fixedAngle: 195, coolDownOffset: 600, coolDown: 99999),
                            new Shoot(0, 12, 30, 10, fixedAngle: 210, coolDownOffset: 1000, coolDown: 99999),
                            new Shoot(0, 15, 24, 10, fixedAngle: 237, coolDownOffset: 1600, coolDown: 99999),
                            new EntitiesNotExistsTransition(40, "P2", "Crystallised Cyclops", "Crystallised Lizard"),
                            new TimedTransition(5000, "G1Fractal")
                            ),
                        new State("G1Fractal",
                            new CrystalFractal(),
                            new EntitiesNotExistsTransition(40, "P2", "Crystallised Cyclops", "Crystallised Lizard"),
                            new TimedTransition(7400, "G1Prisms")
                            )
                        ),
                    new State("P2",
                        new State("P2Rise",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Taunt("You have forced our hand…") { BubbleTime = 3 },
                            new TimedTransition(3200, "P2Fight")
                            ),
                        new State("P2Fight",
                            new TossObject("Pulse Lock", 9, coolDown: 600, randomToss: true),
                            new Shoot(20, 3, 25, 2, coolDown: 1200),
                            new Shoot(20, 3, 25, 2, angleOffset: 120, coolDown: 1200),
                            new Shoot(20, 3, 25, 2, angleOffset: 240, coolDown: 1200),
                            new HpLessTransition(0.75, "Guard2")
                            )
                        ),
                    CrystalGuarded("Guard2", "P4", "A guardian shall be prepared to cleanse this muck.", 3000,
                        "Crystallised Fish", "Crystallised Scorpion"),
                    new State("P4",
                        new State("P4Rest", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3000, "P4Fight")),
                        new State("P4Fight",
                            new Taunt("We have ascended!") { BubbleTime = 3 },
                            new ChangeSize(10, 110),
                            new TossObject("Pulse Lock P2", 9, coolDown: 500, randomToss: true),
                            new Shoot(20, 3, 25, 3, coolDownOffset: 200, coolDown: 400),
                            new Shoot(20, 3, 25, 3, angleOffset: 120, coolDownOffset: 200, coolDown: 400),
                            new Shoot(20, 3, 25, 3, angleOffset: 240, coolDownOffset: 200, coolDown: 400),
                            new HpLessTransition(0.5, "Guard3")
                            )
                        ),
                    CrystalGuarded("Guard3", "P6", "Your very presence tarnishes this chamber!", 3000, "Crystallised Monstrosity"),
                    new State("P6",
                        new State("P6Grow",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new State("P6Wait", new TimedTransition(6400, "P6Big")),
                            new State("P6Big", new ChangeSize(10, 200), new TimedTransition(1600, "P6Line"))
                            ),
                        new State("P6Line",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Taunt("You cannot... shatter... PERFECTION!") { BubbleTime = 3 },
                            new TimedTransition(5400, "P6Prisms")
                            ),
                        new State("P6Fight",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TossObject("Pulse Lock P3", 9, coolDown: 400, randomToss: true),
                            new TossObject("Crystal Flower", 8, coolDown: 6600, randomToss: true),
                            new State("P6Prisms",
                                new ShootTurning(0, 6, 60, 1, startAngle: 180, turn: 20, coolDownOffset: 1, coolDown: 400, unseen: true),
                                new ShootTurning(0, 12, 30, 1, startAngle: 210, turn: 20, coolDownOffset: 200, coolDown: 400, unseen: true),
                                new TimedTransition(2800, "P6Triples")
                                ),
                            new State("P6Triples",
                                new Shoot(20, 3, 25, 3, coolDownOffset: 1, coolDown: 400),
                                new Shoot(20, 3, 25, 3, angleOffset: 120, coolDownOffset: 1, coolDown: 400),
                                new Shoot(20, 3, 25, 3, angleOffset: 240, coolDownOffset: 1, coolDown: 400),
                                new TimedTransition(1200, "P6Prisms")
                                )
                            )
                        )
                    ),
                new Threshold(0.001,
                    new ItemLoot("Mark of the Crystal Entity", 1),
                    new ItemLoot("Potion of Life", 0.5),
                    new ItemLoot("Greater Potion of Attack", 0.2),
                    new ItemLoot("Greater Potion of Defense", 0.2),
                    new ItemLoot("Greater Potion of Speed", 0.2),
                    new ItemLoot("Greater Potion of Dexterity", 0.2),
                    new ItemLoot("Greater Potion of Vitality", 0.2),
                    new ItemLoot("Greater Potion of Wisdom", 0.2),
                    new ItemLoot("Sword Rune", 0.02),
                    new ItemLoot("Fractal Blades", 0.01),
                    new ItemLoot("Echoes Prism", 0.01),
                    new ItemLoot("Fractured Gemstone Wakizashi", 0.01),
                    new ItemLoot("Star of Enlightenment", 0.01),
                    new ItemLoot("Crystallised Mist", 0.01),
                    new ItemLoot("Crystalline Sigil", 0.01),
                    new ItemLoot("Refraction Cloak", 0.01),
                    new ItemLoot("Schematic x1", 0.02),
                    new ItemLoot("Blueprint_49", 0.005),
                    new ItemLoot("Blueprint_50", 0.005),
                    new ItemLoot("Blueprint_103", 0.005),
                    new ItemLoot("Blueprint_81", 0.005),
                    new ItemLoot("Blueprint_104", 0.005),
                    new ItemLoot("Crystalline Sigil Blueprint", 0.005),
                    new TierLoot(11, ItemType.Weapon, 0.1),
                    new TierLoot(12, ItemType.Weapon, 0.08),
                    new TierLoot(13, ItemType.Weapon, 0.03),
                    new TierLoot(13, ItemType.Armor, 0.03),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(6, ItemType.Ring, 0.05))
            )
            .Init("Pulse Lock", new State(new Shoot(20, 1, 0, 0, coolDownOffset: 1, coolDown: 100), new Shoot(20, 1, 0, 1, coolDownOffset: 300, coolDown: 9999), new Decay(1200)))
            .Init("Pulse Lock P2", new State(new Shoot(20, 1, 0, 0, coolDownOffset: 1, coolDown: 100), new Shoot(20, 1, 0, 1, coolDownOffset: 300, coolDown: 9999), new Decay(1200)))
            .Init("Pulse Lock P3", new State(new Shoot(20, 1, 0, 0, coolDownOffset: 1, coolDown: 100), new Shoot(20, 1, 0, 1, coolDownOffset: 300, coolDown: 9999), new Decay(1200)))

            .Init("Crystallised Cyclops",
                new State(
                    new HeroicHealthScale(CrystalBossShare),
                    new State("Dash",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new CyclopsDash(),
                        new TimedTransition(2800, "Barrage")
                        ),
                    new State("Barrage", new CyclopsBarrage(), new TimedTransition(4800, "Rest")),
                    new State("Rest", new TimedTransition(1200, "Dash"))
                    ),
                CrystalGuardianLoot()
            )
            .Init("Crystallised Fish",
                new State(
                    new HeroicHealthScale(CrystalBossShare),
                    new State("Sink", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ChangeSize(-60, 0), new TimedTransition(600, "Rise")),
                    new State("Rise", new CrystalBlink(5), new ChangeSize(60, 140), new TimedTransition(200, "Ring")),
                    new State("Ring",
                        new Shoot(0, 8, 45, 4, fixedAngle: 270, coolDownOffset: 1, coolDown: 9999),
                        new RandomTransition(600, "Beams", "Snipes")
                        ),
                    new State("Beams",
                        new Shoot(0, 4, 90, 1, fixedAngle: 0, coolDownOffset: 1, coolDown: 9999),
                        new Shoot(0, 4, 90, 2, fixedAngle: 0, coolDownOffset: 1, coolDown: 9999),
                        new Shoot(0, 4, 90, 3, fixedAngle: 0, coolDownOffset: 1, coolDown: 9999),
                        new Shoot(0, 4, 90, 1, fixedAngle: 45, coolDownOffset: 1000, coolDown: 9999),
                        new Shoot(0, 4, 90, 2, fixedAngle: 45, coolDownOffset: 1000, coolDown: 9999),
                        new Shoot(0, 4, 90, 3, fixedAngle: 45, coolDownOffset: 1000, coolDown: 9999),
                        new TimedTransition(2400, "Sink")
                        ),
                    new State("Snipes",
                        new TossObject("Crystal snipe", 2.2, 0, coolDown: 9999),
                        new TossObject("Crystal snipe", 2.2, 60, coolDown: 9999),
                        new TossObject("Crystal snipe", 2.2, 120, coolDown: 9999),
                        new TossObject("Crystal snipe", 2.2, 180, coolDown: 9999),
                        new TossObject("Crystal snipe", 2.2, 240, coolDown: 9999),
                        new TossObject("Crystal snipe", 2.2, 300, coolDown: 9999),
                        new TimedTransition(2400, "Sink")
                        )
                    ),
                CrystalGuardianLoot()
            )
            .Init("Crystal snipe", new State(new Shoot(20, 1, 0, 0, coolDownOffset: 1, coolDown: 9999), new Shoot(20, 1, 0, 1, coolDownOffset: 1000, coolDown: 9999), new Decay(1205)))
            .Init("Crystallised Monstrosity",
                new State(
                    new HeroicHealthScale(CrystalBossShare),
                    new Prioritize(new Follow(NestTps(3.0), 20, 1), new Wander(NestTps(1.0))),
                    new TossObject("Crystallised Follower", 0, 0, coolDown: 200),
                    new TossObject("Crystal Flower", 8, 0, coolDown: 6600, coolDownOffset: 1),
                    new TossObject("Crystal Flower", 8, 120, coolDown: 6600, coolDownOffset: 1),
                    new TossObject("Crystal Flower", 8, 240, coolDown: 6600, coolDownOffset: 1),
                    new State("Walk", new TimedTransition(4000, "Whip")),
                    new State("Whip", new TossObject("Crystal Whip", 0, 0, coolDown: 40), new TimedTransition(1000, "Ring")),
                    new State("Ring", new Shoot(20, 8, 45, 0, coolDownOffset: 1, coolDown: 9999), new Charge(NestTps(8), 8, 9999), new TimedTransition(1000, "Walk"))
                    ),
                CrystalGuardianLoot()
            )
            .Init("Crystallised Follower", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true), new Decay(2000)))
            .Init("Crystal Whip", new State(new Shoot(20, 1, 0, 0, coolDownOffset: 1, coolDown: 9999), new Shoot(20, 1, 0, 1, coolDownOffset: 400, coolDown: 9999), new Decay(600)))
            .Init("Crystal Flower",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new State("Creep", new Follow(NestTps(1.8), 20, 0.5), new Shoot(20, 1, 0, 1, coolDown: 200), new TimedTransition(6600, "Bloom")),
                    new State("Bloom", new TossObject("Crystal Bud 1", 0, 0, coolDown: 9999), new TossObject("Crystal Bud 1", 0, 72, coolDown: 9999),
                        new TossObject("Crystal Bud 1", 0, 144, coolDown: 9999), new TossObject("Crystal Bud 1", 0, 216, coolDown: 9999),
                        new TossObject("Crystal Bud 1", 0, 288, coolDown: 9999), new Decay(200))
                    )
            )
            .Init("Crystal Bud 1",
                new State(new ShootTurning(0, 1, 0, 0, coolDownOffset: 1, coolDown: 9999, unseen: true, randomEach: true),
                    new ShootTurning(0, 1, 0, 1, coolDownOffset: 200, coolDown: 800, unseen: true, randomEach: true), new Decay(3000)))
            .Init("Crystallised Lizard",
                new State(
                    new HeroicHealthScale(CrystalBossShare),
                    new LizardDance()
                    ),
                CrystalGuardianLoot()
            )
            .Init("Crystal Wall",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new CrystalWallBurst(),
                    new Shoot(1.5, 4, 90, 0, coolDown: 9999),
                    new Decay(3200)
                    )
            )
            .Init("Crystallised Scorpion",
                new State(
                    new State("Spin",
                        new ShootTurning(0, 4, 90, 1, startAngle: 215, turn: 20, coolDownOffset: 1400, coolDown: 200, unseen: true),
                        new State("Rise", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3000, "Fight")),
                        new State("Fight", new HpLessTransition(0.7, "Split"))
                        ),
                    new State("Split",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new ChangeSize(-140, 0),
                        new State("Hide", new TimedTransition(1000, "Throw")),
                        new State("Throw",
                            new CrystalScatter("Real Split Scorpion", 1, 2, 9),
                            new CrystalScatter("Split Scorpion", 17, 2, 9),
                            new TimedTransition(200, "Hunt")
                            ),
                        new State("Hunt", new EntitiesNotExistsTransition(40, "Return", "Real Split Scorpion")),
                        new State("Return", new TimedTransition(400, "Spin2"))
                        ),
                    new State("Spin2",
                        new ChangeSize(140, 140),
                        new ShootTurning(0, 4, 90, 1, startAngle: 215, turn: 20, coolDownOffset: 1, coolDown: 200, unseen: true),
                        new HpLessTransition(0.4, "Targets")
                        ),
                    new State("Targets",
                        new Shoot(20, 8, 15, 0, coolDownOffset: 1000, coolDown: 2400),
                        new Shoot(20, 8, 15, 0, coolDownOffset: 1800, coolDown: 2400),
                        new State("Hidden",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new ChangeSize(-140, 0),
                            new State("T0", new TimedTransition(800, "T1")),
                            new State("T1", new CrystalScatter("Target Scorpion", 11, 2, 9), new TimedTransition(200, "T2")),
                            new State("T2", new CrystalScatter("Target Scorpion", 1, 2, 9), new TimedTransition(200, "T3")),
                            new State("T3", new CrystalScatter("Target Scorpion", 1, 2, 9), new TimedTransition(200, "T4")),
                            new State("T4", new CrystalScatter("Target Scorpion", 1, 2, 9), new TimedTransition(3600, "Last"))
                            ),
                        new State("Last", new ChangeSize(140, 140))
                        )
                    ),
                CrystalGuardianLoot()
            )
            .Init("Real Split Scorpion",
                new State(
                    new MinionHealthScale(),
                    new StayBack(NestTps(3.0), 8),
                    new State("Shield", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(2000, "Run")),
                    new State("Run")
                    )
            )
            .Init("Split Scorpion",
                new State(
                    new MinionHealthScale(),
                    new SpawnOnDeath("Explosion Scorpion", 1),
                    new StayBack(NestTps(3.0), 8),
                    new State("Wait", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(2000, "Watch")),
                    new State("Watch", new EntitiesNotExistsTransition(40, "Gone", "Real Split Scorpion")),
                    new State("Gone", new Decay(0))
                    )
            )
            .Init("Target Scorpion",
                new State(
                    new State("Roam", new Wander(NestTps(3.0)), new PlayerWithinTransition(1.5, "Strike"), new TimedTransition(10300, "Gone")),
                    new State("Strike", new CrystalScatter("Crystal Spike", 1, 0, 0), new TimedTransition(800, "Gone")),
                    new State("Gone", new Decay(0))
                    )
            )
            .Init("Crystal Spike", new State(new CrystalSpikeHit(), new Decay(1200)))
            .Init("CC Crystal Worm Child", new State(new ChildFight("CC Crystal Worm Child Body", "CC Crystal Worm Child Tail"), new MinionHealthScale()))
            .Init("CC Crystal Worm Child Body", new State(new MinionHealthScale()))
            .Init("CC Crystal Worm Child Tail", new State(new MinionHealthScale()))
            .Init("Explosion Scorpion", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true), new FungalRing(0, 36, 10, 0), new Decay(200)))

            .Init("CC Crystal", new State(new MinionHealthScale(), new SpawnOnDeath("CC Destroyed Crystal Explo", 1)))
            .Init("CC Destroyed Crystal Explo", new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true), new FungalRing(1, 36, 10, 0), new Decay(200)))

            .Init("Crystal Shrieker",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(1.5), 14, 6), new Wander(NestTps(1.0))),
                    new ShootTurning(14, 2, 180, 3, turn: 45, coolDown: 1000),
                    new ShootTurning(14, 2, 180, 4, turn: 45, coolDown: 1000),
                    new ShootTurning(14, 4, 90, 8, turn: 45, coolDownOffset: 400, coolDown: 1000)
                    )
            )
            .Init("Crystal Watcher",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(4.0), 14, 7), new Wander(NestTps(2.0))),
                    new Shoot(14, 2, 10, 1, coolDown: 1400), new Shoot(14, 2, 10, 2, coolDown: 1400), new Shoot(14, 2, 10, 3, coolDown: 1400),
                    new Shoot(14, 2, 40, 1, coolDownOffset: 800, coolDown: 1400), new Shoot(14, 2, 40, 2, coolDownOffset: 800, coolDown: 1400),
                    new Shoot(14, 2, 40, 3, coolDownOffset: 800, coolDown: 1400)
                    )
            )
            .Init("Crystal Charger",
                new State(
                    new MinionHealthScale(),
                    new State("Charge",
                        new Charge(NestTps(7.5), 12, 0),
                        new ShootTurning(14, 2, 180, 0, startAngle: 86, coolDownOffset: 1, coolDown: 200),
                        new TimedTransition(800, "Wait")
                        ),
                    new State("Wait", new TimedTransition(700, "Rings")),
                    new State("Rings", new ShootTurning(14, 12, 88, 0, startAngle: 192, turn: 22.5, coolDownOffset: 1, coolDown: 200), new TimedTransition(600, "Rest")),
                    new State("Rest", new TimedTransition(700, "Charge"))
                    )
            )
            .Init("Crystal Splitter",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(2.0), 14, 8), new Wander(NestTps(1.0))),
                    new State("Burst",
                        new Shoot(14, 6, 60, 0, coolDownOffset: 1, coolDown: 9999),
                        new Shoot(14, 6, 60, 0, angleOffset: 15, coolDownOffset: 200, coolDown: 9999),
                        new Shoot(14, 6, 60, 0, angleOffset: -15, coolDownOffset: 200, coolDown: 9999),
                        new Shoot(14, 6, 60, 0, angleOffset: 60, coolDownOffset: 400, coolDown: 9999),
                        new TimedTransition(2600, "Burst2")
                        ),
                    new State("Burst2",
                        new Shoot(14, 6, 60, 0, coolDownOffset: 1, coolDown: 9999),
                        new Shoot(14, 6, 60, 0, angleOffset: 15, coolDownOffset: 200, coolDown: 9999),
                        new Shoot(14, 6, 60, 0, angleOffset: -15, coolDownOffset: 200, coolDown: 9999),
                        new Shoot(14, 6, 60, 0, angleOffset: 60, coolDownOffset: 400, coolDown: 9999),
                        new TimedTransition(5200, "Burst")
                        )
                    )
            )
            .Init("Crystal Boomer",
                new State(
                    new MinionHealthScale(),
                    new Prioritize(new Follow(NestTps(2.0), 14, 10), new Wander(NestTps(1.0))),
                    new ShootTurning(14, 5, 72, 1, startAngle: 216, turn: 36, coolDown: 1800),
                    new ShootTurning(14, 5, 72, 2, startAngle: 216, turn: 36, coolDown: 1800),
                    new ShootTurning(14, 5, 72, 3, startAngle: 216, turn: 36, coolDown: 1800),
                    new TossObject("Crystal Dark Flower", 6, coolDown: 5000, randomToss: true)
                    )
            )
            .Init("Crystal Dark Flower",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new State("Grow", new TimedTransition(800, "Bloom")),
                    new State("Bloom", new TossObject("Crystal Bud Dark", 0, 0, coolDown: 9999), new TossObject("Crystal Bud Dark", 0, 72, coolDown: 9999),
                        new TossObject("Crystal Bud Dark", 0, 144, coolDown: 9999), new TossObject("Crystal Bud Dark", 0, 216, coolDown: 9999),
                        new TossObject("Crystal Bud Dark", 0, 288, coolDown: 9999), new Decay(200))
                    )
            )
            .Init("Crystal Bud Dark",
                new State(new ShootTurning(0, 1, 0, 0, coolDownOffset: 1, coolDown: 9999, unseen: true, randomEach: true),
                    new ShootTurning(0, 1, 0, 1, coolDownOffset: 200, coolDown: 9999, unseen: true, randomEach: true), new Decay(800)))

            .Init("Emerald Bat",
                new State(
                    new MinionHealthScale(),
                    new State("Fly",
                        new Prioritize(new Follow(NestTps(5.0), 14, 4), new Wander(NestTps(2.0))),
                        new Shoot(14, 2, 35, 0, coolDown: 400),
                        new HpLessTransition(0.0011, "End")
                        ),
                    CrystalBatEnd(new ShootTurning(0, 2, 35, 0, coolDownOffset: 1, coolDown: 9999, unseen: true),
                        new ShootTurning(0, 2, 35, 0, startAngle: 45, coolDownOffset: 1, coolDown: 9999, unseen: true),
                        new ShootTurning(0, 2, 35, 0, startAngle: 90, coolDownOffset: 1, coolDown: 9999, unseen: true),
                        new ShootTurning(0, 2, 35, 0, startAngle: 135, coolDownOffset: 1, coolDown: 9999, unseen: true),
                        new ShootTurning(0, 2, 35, 0, startAngle: 180, coolDownOffset: 1, coolDown: 9999, unseen: true),
                        new ShootTurning(0, 2, 35, 0, startAngle: 225, coolDownOffset: 1, coolDown: 9999, unseen: true),
                        new ShootTurning(0, 2, 35, 0, startAngle: 270, coolDownOffset: 1, coolDown: 9999, unseen: true),
                        new ShootTurning(0, 2, 35, 0, startAngle: 315, coolDownOffset: 1, coolDown: 9999, unseen: true))
                    )
            )
            .Init("Sapphire Bat",
                new State(
                    new MinionHealthScale(),
                    new State("Fly",
                        new Prioritize(new Follow(NestTps(5.0), 14, 4), new Wander(NestTps(2.0))),
                        new ShootTurning(14, 1, 0, 0, coolDown: 1400, aimed: true, lanes: new[] { -1.0, 0, 1.0 }),
                        new HpLessTransition(0.0011, "End")
                        ),
                    CrystalBatEnd(new ShootTurning(0, 4, 90, 0, startAngle: 270, coolDownOffset: 1, coolDown: 9999, unseen: true, lanes: new[] { -1.0, 0, 1.0 }))
                    )
            )
            .Init("Topaze Bat",
                new State(
                    new MinionHealthScale(),
                    new State("Fly",
                        new Prioritize(new Follow(NestTps(2.5), 14, 4), new Wander(NestTps(1.0))),
                        new Shoot(14, 10, 36, 0, fixedAngle: 180, coolDown: 1200),
                        new HpLessTransition(0.0011, "End")
                        ),
                    CrystalBatEnd(new ShootTurning(0, 36, 10, 1, startAngle: 180, coolDownOffset: 1, coolDown: 9999, unseen: true))
                    )
            )
            .Init("Ruby Bat",
                new State(
                    new MinionHealthScale(),
                    new State("Fly",
                        new ShootTurning(14, 3, 120, 0, startAngle: 240, coolDown: 600),
                        new HpLessTransition(0.0011, "End")
                        ),
                    CrystalBatEnd(new ShootTurning(0, 5, 72, 1, coolDownOffset: 1, coolDown: 9999, unseen: true))
                    )
            )
            .Init("Amethyst Bat",
                new State(
                    new MinionHealthScale(),
                    new State("Fly",
                        new Prioritize(new Follow(NestTps(4.0), 14, 4), new Wander(NestTps(2.0))),
                        new Shoot(14, 1, 0, 0, coolDown: 800), new Shoot(14, 1, 0, 1, coolDown: 800),
                        new HpLessTransition(0.0011, "End")
                        ),
                    CrystalBatEnd(new ShootTurning(0, 8, 45, 0, coolDownOffset: 1, coolDown: 9999, unseen: true))
                    )
            )
            .Init("Amethyst Slime", new State(new MinionHealthScale(), new Prioritize(new Follow(NestTps(5.75), 14, 2), new Wander(NestTps(2.0))), new Shoot(14, 1, 0, 0, coolDown: 400)))
            .Init("Emerald Slime", new State(new MinionHealthScale(), new Prioritize(new Follow(NestTps(5.75), 14, 2), new Wander(NestTps(2.0))), new Shoot(14, 1, 0, 0, coolDown: 600)))
            .Init("Saphhire Slime", new State(new MinionHealthScale(), new Prioritize(new Follow(NestTps(5.75), 14, 2), new Wander(NestTps(2.0))), new Shoot(14, 1, 0, 0, coolDown: 600)))
            .Init("Ruby Slime", new State(new MinionHealthScale(), new Prioritize(new Follow(NestTps(5.75), 14, 2), new Wander(NestTps(2.0))), new Shoot(14, 1, 0, 0, coolDown: 600)))
            .Init("Topaze Slime", new State(new MinionHealthScale(), new Prioritize(new Follow(NestTps(5.75), 14, 2), new Wander(NestTps(2.0))), new Shoot(14, 1, 0, 0, coolDown: 600)));
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
