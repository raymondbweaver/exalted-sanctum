using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string FloralShrine = "New MV Event Shrine", FloralWisp = "MV Event Helper", FloralLantern = "MV Event Lantern";
        private const string FloralSummoner = "New EH Event Hive Summoner", FloralNest = "EH Event Hive", FloralCorpse = "EH Event Hive Corpse",
            FloralBomber = "EH Event Grenade Summoner";
        private const string FloralYellow = "EH Yellow Guardian Bee", FloralRed = "EH Red Guardian Bee", FloralBlue = "EH Blue Guardian Bee";
        private const double FloralReach = 60;
        private const int FloralBlueBomb = 0x3060FF;

        private static IStateChildren[] FloralAll(IEnumerable<IStateChildren> list, params IStateChildren[] more)
        {
            var o = new List<IStateChildren>(list);
            o.AddRange(more);
            return o.ToArray();
        }

        private const string FloralRealmWisp = "MV Wisp Helper", FloralCounter = "MV Wisp Counter";
        private const string FloralMarkA = "MV Shoot Helper A", FloralMarkB = "MV Shoot Helper B";

        private static State[] FloralFlames(string next)
        {
            var o = new List<State> { new State("Colour", new RandomTransition(0, "Red", "Yellow", "Green", "Blue", "Purple")) };
            foreach (var c in new[] { "Red", "Yellow", "Green", "Blue", "Purple" })
                o.Add(new State(c, new SetStyle(c + "Flame"), new TimedTransition(200, next)));
            return o.ToArray();
        }

        private static IStateChildren FloralBeeChase(double speed)
        {
            return new Prioritize(new StayCloseToSpawn(1.2, 15, true), new Follow(speed, 15, 2), new Wander(0.3));
        }

        private static IStateChildren[] FloralBeeGuard()
        {
            return new IStateChildren[]
            {
                new Shoot(12, 8, 45, 1, coolDown: 1200),
                new Shoot(12, 10, 36, 2, coolDown: 2400, coolDownOffset: 600),
                new Shoot(12, 5, 12, 0, coolDown: 1800, coolDownOffset: 1200)
            };
        }

        private static State FloralBeeEnraging(string name, string next)
        {
            return new State(name,
                new Flash(0xff0000, 0.3, 5),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new TimedTransition(1500, next)
                );
        }

        private static IStateChildren[] FloralBeeRage(Func<IStateChildren[]> rage, string other1, string other2, string guard)
        {
            return FloralAll(rage(),
                FloralBeeChase(1.1),
                new ConditionalEffect(ConditionEffectIndex.ArmorBroken, true),
                new ConditionalEffect(ConditionEffectIndex.StunImmune, true),
                new Order(FloralReach, other1, guard),
                new Order(FloralReach, other2, guard));
        }

        private static State FloralBee(string other1, string other2, string fat, string chase, string burst, bool lastStunImmune,
            Func<IStateChildren[]> rage, IStateChildren[] lastA, IStateChildren[] lastB, IStateChildren[] lastC)
        {
            var arrows4 = new ShootVolleys(12, new[] { V(0, 2, 8, 0), V(0, 2, 8, 90), V(0, 2, 8, 180), V(0, 2, 8, 270) }, 2000, 500);
            return new State(
                new State("Three",
                    new EntityNotExistsTransition(other1, FloralReach, "Two"),
                    new EntityNotExistsTransition(other2, FloralReach, "Two"),
                    new Spawn(fat, 4, 1, 999999),
                    new Spawn(chase, 2, 1, 999999),
                    new Reproduce(fat, 12, 4, 8000, 1),
                    new Reproduce(chase, 12, 2, 8000, 1),
                    new State("Chase3",
                        FloralBeeChase(0.8),
                        new Shoot(12, 4, 15, 1, coolDown: 1000),
                        arrows4,
                        new HpLessTransition(0.25, "Enraging3")
                        ),
                    FloralBeeEnraging("Enraging3", "Rage3"),
                    new State("Rage3", FloralBeeRage(rage, other1, other2, "Guarded3")),
                    new State("Guarded3",
                        FloralAll(FloralBeeGuard(),
                            FloralBeeChase(0.8),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new HpLessTransition(0.25, "Retreat3"))
                        ),
                    new State("Retreat3",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Prioritize(new Orbit(0.6, 3, FloralReach, FloralNest), new Wander(0.3)),
                        new Heal(0, "Self", 1000, 1000)
                        )
                    ),
                new State("Two",
                    new EntitiesNotExistsTransition(FloralReach, "Last", other1, other2),
                    new State("TwoPick", new RandomTransition(0, "TwoLeft", "TwoRight")),
                    new State("TwoLeft", FloralAll(FloralBeeTwo(), new Orbit(0.6, 6, FloralReach, FloralNest),
                        new HpLessTransition(0.25, "Enraging2"))),
                    new State("TwoRight", FloralAll(FloralBeeTwo(), new Orbit(0.6, 6, FloralReach, FloralNest, reverse: true),
                        new HpLessTransition(0.25, "Enraging2"))),
                    FloralBeeEnraging("Enraging2", "Rage2"),
                    new State("Rage2", FloralBeeRage(rage, other1, other2, "Guarded2")),
                    new State("Guarded2",
                        FloralAll(FloralBeeGuard(),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Prioritize(new Protect(0.9, other1, FloralReach, 3, 2), new Protect(0.9, other2, FloralReach, 3, 2))))
                    ),
                new State("Last",
                    new State("Fly",
                        new Flash(0x00ff00, 0.3, 5),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Protect(1.2, FloralNest, FloralReach, 0.5, 0.5),
                        new EntityExistsTransition(FloralNest, 1, "Eat"),
                        new EntityNotExistsTransition(FloralNest, FloralReach, "Feast")
                        ),
                    new State("Eat",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Order(3, FloralNest, burst),
                        new TimedTransition(400, "Feast")
                        ),
                    new State("Feast",
                        FloralAll(lastStunImmune
                                ? new IStateChildren[] { new ConditionalEffect(ConditionEffectIndex.StunImmune, true) }
                                : new IStateChildren[0],
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Heal(0, "Self", 999999),
                            new ChangeSize(10, 180),
                            new Spawn(fat, 4, 1, 999999),
                            new Spawn(chase, 2, 1, 999999),
                            new TimedTransition(1500, "LastFight"))
                        ),
                    new State("LastFight",
                        new HpLessTransition(0.25, "Final"),
                        new State("LastA", FloralAll(lastA, new TimedTransition(8000, "LastB"))),
                        new State("LastB", FloralAll(lastB, new TimedTransition(8000, "LastC"))),
                        new State("LastC", FloralAll(lastC, new TimedTransition(8000, "LastA")))
                        ),
                    new State("Final",
                        new Order(FloralReach, FloralCorpse, "Spiral"),
                        new Protect(1.0, FloralCorpse, FloralReach, 0.5, 0.5),
                        new ShootTurning(16, 4, 90, 0, startAngle: 0, turn: 10, coolDown: 300),
                        new ShootTurning(16, 4, 90, 1, startAngle: 15, turn: 10, coolDown: 300, coolDownOffset: 100),
                        new ShootTurning(16, 4, 90, 2, startAngle: 30, turn: 10, coolDown: 300, coolDownOffset: 200)
                        )
                    )
                );
        }

        private static IStateChildren[] FloralBeeTwo()
        {
            return new IStateChildren[]
            {
                new Shoot(14, 2, 15, 0, coolDown: 1200),
                new Shoot(14, 10, 36, 1, coolDown: 2000, coolDownOffset: 600),
                new Shoot(14, 5, 10, 2, coolDown: 1600, coolDownOffset: 300)
            };
        }

        private static IStateChildren[] FloralCircleCorpse(string corpseState, params IStateChildren[] fire)
        {
            return FloralAll(fire, new Orbit(0.7, 5, FloralReach, FloralCorpse), new Order(FloralReach, FloralCorpse, corpseState));
        }

        private static IStateChildren[] FloralLunge(params IStateChildren[] fire)
        {
            return FloralAll(fire, new Prioritize(new StayCloseToSpawn(1.2, 15, true), new Charge(1.8, 12, 1500)),
                new Order(FloralReach, FloralCorpse, "Rings"));
        }

        private static IStateChildren[] FloralLastChase(params IStateChildren[] fire)
        {
            return FloralAll(fire, FloralBeeChase(0.9), new Order(FloralReach, FloralCorpse, "Rings"));
        }

        private static IStateChildren[] FloralNestRings()
        {
            return new IStateChildren[]
            {
                new WhileExists(FloralRed, FloralReach, new Shoot(12, 16, 22.5, 0, fixedAngle: 0, coolDown: 3000)),
                new WhileExists(FloralBlue, FloralReach, new Shoot(12, 16, 22.5, 1, fixedAngle: 11.25, coolDown: 3000, coolDownOffset: 1000)),
                new WhileExists(FloralYellow, FloralReach, new Shoot(12, 16, 22.5, 2, fixedAngle: 0, coolDown: 3000, coolDownOffset: 2000))
            };
        }

        private static SanctuaryBlast FloralNestBomb(SanctuaryBlast.Where where, int count, ConditionEffectIndex effect, int color,
            int coolDown, int offset, double minRange, double maxRange)
        {
            return new SanctuaryBlast(where, count, 2, 90, 1500, coolDown, minRange, maxRange, effect, 3000, offset, color);
        }

        private _ RealmEncountersFloral = () => Behav()
            .Init(FloralShrine,
                new State(
                    new SpawnOnDeath("Moonlight Village Portal", 1),
                    new ConditionalEffect(ConditionEffectIndex.ArmorBrokenImmune, true),
                    new ConditionalEffect(ConditionEffectIndex.CurseImmune, true),
                    new State("Alive",
                        OneHp(115000),
                        new State("Lay",
                            new WispRelease(FloralRealmWisp, 62, 40, 120),
                            new TimedTransition(5210, "Dormant")
                            ),
                        new State("Dormant",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new WispWakeTransition(FloralCounter, 600000, 3250, "Wake")
                            ),
                        new State("Wake",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new SetStyle("ShowHUD"),
                            new Order(200, FloralRealmWisp, "Restless"),
                            new SpawnAt(FloralLantern, 0.1, 0),
                            new SpawnAt(FloralMarkA, 0, 0),
                            new SpawnAt(FloralMarkB, 0, 0),
                            new SpawnAt(FloralWisp, 0, -5),
                            new SpawnAt(FloralWisp, -4.33, 2.5),
                            new SpawnAt(FloralWisp, 4.33, 2.5),
                            new SpawnAt(FloralWisp, 7.78, 7.78),
                            new SpawnAt(FloralWisp, -7.78, 7.78),
                            new SpawnAt(FloralWisp, -7.78, -7.78),
                            new SpawnAt(FloralWisp, 7.78, -7.78),
                            new TimedTransition(200, "Awaken")
                            ),
                        new State("Awaken",
                            new SetStyle("Awaken"),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new TimedTransition(610, "Armour")
                            ),
                        new State("Armour",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TimedTransition(4200, "Fight")
                            ),
                        new State("Fight",
                            new ShootAtMarker(FloralMarkB, 20, new[] { V(0, 4, 12, -12), V(1, 3, 12, -6), V(2, 2, 12) }, 3210, spokes: 3,
                                spread: 10),
                            new State("Rise",
                                new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new TimedTransition(200, "One")
                                ),
                            new State("One",
                                new SetStyle(""),
                                new HpLessTransition(0.85, "ToTwo")
                                ),
                            new State("ToTwo",
                                new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new Order(30, FloralWisp, "Active"),
                                new TimedTransition(3010, "Two")
                                ),
                            new State("Two", new HpLessTransition(0.40, "ToThree")),
                            new State("Late",
                                new ShootRingInward(20, 12, 3, 12, 0, 6020, 2410),
                                new ShootRingInward(20, 12, 4, 12, 15, 6020, 2410),
                                new State("ToThree",
                                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                                    new TimedTransition(3010, "Three")
                                    ),
                                new State("Three")
                                )
                            )
                        ),
                    new State("Dying",
                        new SetStyle("Death"),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Order(30, FloralWisp, "Idle"),
                        new Order(200, FloralRealmWisp, "Frantic"),
                        new ChangeSize(-8, 120),
                        new State("Fading", new TimedTransition(2810, "Dead")),
                        new State("Dead",
                            new RemoveEntity(FloralCounter, 2048, FloralCounter),
                            new Suicide())
                        )
                    )
            )
            .Init(FloralLantern,
                new State(
                    new State("Lit",
                        new EntityNotExistsTransition(FloralShrine, 30, "Gone"),
                        new Orbit(0.209, 7.2, 20, FloralShrine, 0, 0),
                        new LanternWard(FloralShrine, 2, 3810, firstStepMs: 4810)
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(FloralWisp,
                new State(
                    new State("Watched", FloralAll(FloralFlames("Grow"),
                        new EntityNotExistsTransition(FloralShrine, 30, "Gone"),
                        new RingRide(FloralShrine, 7, -25.84, 20.88),
                        new State("Grow", new ChangeSize(15, 140), new TimedTransition(200, "Idle")),
                        new State("Idle"),
                        new State("Active",
                            new Flash(0xFFFFFF, 0.8, 3),
                            new ShootAtMarker(null, 20, new[] { V(0) }, 400, fixedAngle: 90),
                            new ShootAtMarker(FloralMarkB, 20, new[] { V(1, 6, 60, 30) }, 1200, 2410, spread: 10)
                            ))
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(FloralMarkB,
                new State(
                    new State("Watched",
                        new EntityNotExistsTransition(FloralShrine, 30, "Gone"),
                        new Prioritize(new StayCloseToSpawn(0.68, 10, true), new Follow(0.68, 12, 1))
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(FloralMarkA,
                new State(
                    new State("Watched",
                        new EntityNotExistsTransition(FloralShrine, 30, "Gone"),
                        new Prioritize(new StayCloseToSpawn(2.43, 13, true), new Follow(2.43, 15, 5))
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(FloralRealmWisp,
                new State(
                    new State("Free", FloralAll(FloralFlames("Drift"),
                        new PlayerWithinTransition(3.5, "Caught"),
                        new EntityExistsTransition(FloralShrine, 5, "Caught"),
                        new DriftToward(FloralShrine, 0.6),
                        new Wander(0.21),
                        new State("Drift"),
                        new State("Restless", new FlashRepeat(0xFFFFFF, 0.4, 1, 1600)),
                        new State("Frantic", new FlashRepeat(0xFFFFFF, 0.4, 1, 200)))
                        ),
                    new State("Caught",
                        new SpawnAt(FloralCounter, 0, 0),
                        new TimedTransition(600, "Gone")
                        ),
                    new State("Gone", new Decay(0))
                    )
            )

            .Init(FloralSummoner,
                new State(
                    new State("Lay",
                        new SpawnAt(FloralNest, 0, 0),
                        new SpawnAt(FloralBomber, 0, 0),
                        new NestColonies(FloralColony, 7, 8),
                        new TimedTransition(1000, "Watch")
                        ),
                    new State("Watch",
                        new EntitiesNotExistsTransition(FloralReach, "Done", FloralNest, FloralCorpse, FloralYellow, FloralRed, FloralBlue)
                        ),
                    new State("Done", new Suicide())
                    )
            )
            .Init(FloralNest,
                new State(
                    new State("Asleep", new PlayerWithinTransition(10, "One")),
                    new State("One",
                        new HpLessTransition(0.66, "Two"),
                        new Order(5, FloralBomber, "Scatter"),
                        new State("SweepOut",
                            new ShootTurning(12, 1, projectileIndex: 0, startAngle: 0, turn: 10, coolDown: 200),
                            new ShootTurning(12, 1, projectileIndex: 1, startAngle: 120, turn: 10, coolDown: 200),
                            new ShootTurning(12, 1, projectileIndex: 2, startAngle: 240, turn: 10, coolDown: 200),
                            new TimedTransition(2000, "SweepBack")
                            ),
                        new State("SweepBack",
                            new ShootTurning(12, 1, projectileIndex: 0, startAngle: 100, turn: -10, coolDown: 200),
                            new ShootTurning(12, 1, projectileIndex: 1, startAngle: 220, turn: -10, coolDown: 200),
                            new ShootTurning(12, 1, projectileIndex: 2, startAngle: 340, turn: -10, coolDown: 200),
                            new TimedTransition(2000, "SweepOut")
                            )
                        ),
                    new State("Two",
                        new HpLessTransition(0.33, "Three"),
                        new Order(5, FloralBomber, "Scatter"),
                        new Order(20, FloralColony, "Streams"),
                        new Order(20, "EH Ev Fat Bees", "Defend"),
                        new Order(20, "EH Ev Red Fat Bees", "Defend"),
                        new Order(20, "EH Ev Blue Fat Bees", "Defend"),
                        new Order(20, "EH Ev Chase Fat Bees", "Defend"),
                        new Order(20, "EH Ev Chase Red Fat Bees", "Defend"),
                        new Order(20, "EH Ev Chase Blue Fat Bees", "Defend"),
                        new State("Dazers", FloralNestBurst(3), new TimedTransition(1000, "Breakers")),
                        new State("Breakers", FloralNestBurst(4), new TimedTransition(1000, "Quieters")),
                        new State("Quieters", FloralNestBurst(5), new TimedTransition(1000, "Dazers"))
                        ),
                    new State("Three", FloralAll(FloralNestRings(),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new SpawnAt(FloralYellow, 3, 0),
                        new SpawnAt(FloralRed, -1.5, 2.6),
                        new SpawnAt(FloralBlue, -1.5, -2.6),
                        new Order(5, FloralBomber, "Rings"))
                        ),
                    FloralNestBursting("BurstYellow", 4),
                    FloralNestBursting("BurstBlue", 3),
                    FloralNestBursting("BurstRed", 5),
                    new State("Fall", new NestPortal("The Epic Hive Portal"), new Transform(FloralCorpse))
                    )
            )
            .Init(FloralBomber,
                new State(
                    new State("Watched",
                        new EntityNotExistsTransition(FloralSummoner, 30, "Gone"),
                        new State("Idle"),
                        new State("Scatter",
                            FloralNestBomb(SanctuaryBlast.Where.Scatter, 1, ConditionEffectIndex.Unstable, 0xFF0000, 3000, 0, 3, 10),
                            FloralNestBomb(SanctuaryBlast.Where.Scatter, 1, ConditionEffectIndex.Quiet, FloralBlueBomb, 3000, 1000, 3, 10),
                            FloralNestBomb(SanctuaryBlast.Where.Scatter, 1, ConditionEffectIndex.Dazed, 0xFFFFFF, 3000, 2000, 3, 10)
                            ),
                        new State("Rings",
                            new EntityNotExistsTransition(FloralNest, 5, "Idle"),
                            new WhileExists(FloralRed, FloralReach,
                                FloralNestBomb(SanctuaryBlast.Where.Ring, 8, ConditionEffectIndex.Unstable, 0xFF0000, 4000, 1000, 0, 6)),
                            new WhileExists(FloralBlue, FloralReach,
                                FloralNestBomb(SanctuaryBlast.Where.Ring, 8, ConditionEffectIndex.Quiet, FloralBlueBomb, 4000, 2300, 0, 6)),
                            new WhileExists(FloralYellow, FloralReach,
                                FloralNestBomb(SanctuaryBlast.Where.Ring, 8, ConditionEffectIndex.Dazed, 0xFFFFFF, 4000, 3600, 0, 6))
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(FloralCorpse,
                new State(
                    new State("Watched",
                        new EntitiesNotExistsTransition(FloralReach, "Empty", FloralYellow, FloralRed, FloralBlue),
                        new State("Rings",
                            new WhileExists(FloralRed, FloralReach, new ShootTurning(12, 12, 30, 0, turn: 15, coolDown: 2000)),
                            new WhileExists(FloralBlue, FloralReach, new ShootTurning(12, 12, 30, 1, turn: 15, coolDown: 2000)),
                            new WhileExists(FloralYellow, FloralReach, new ShootTurning(12, 12, 30, 2, turn: 15, coolDown: 2000))
                            ),
                        new State("BeeSpiral", new ShootTurning(16, 2, 180, 3, turn: 15, coolDown: 300)),
                        new State("BlueBarrage", new ShootTurning(10, 3, projectileIndex: 1, scatter: true, coolDown: 200)),
                        new State("Spiral",
                            new WhileExists(FloralRed, FloralReach, new ShootTurning(16, 4, 90, 4, turn: 12, coolDown: 250)),
                            new WhileExists(FloralBlue, FloralReach, new ShootTurning(16, 4, 90, 5, turn: 12, coolDown: 250)),
                            new WhileExists(FloralYellow, FloralReach, new ShootTurning(16, 4, 90, 3, turn: 12, coolDown: 250))
                            )
                        ),
                    new State("Empty", new TimedTransition(3000, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(FloralYellow,
                FloralBee(FloralRed, FloralBlue, "EH Ev Fat Bees", "EH Ev Chase Fat Bees", "BurstYellow", false,
                    () => new IStateChildren[]
                    {
                        new ShootVolleys(12, new[] { V(1, 3, 12), V(0, 3, 12), V(3, 3, 12) }, 800),
                        new Shoot(12, 10, 36, 2, coolDown: 1600, coolDownOffset: 400)
                    },
                    FloralCircleCorpse("BeeSpiral",
                        new Shoot(14, 2, 10, 2, coolDown: 1000),
                        new ShootVolleys(14, new[] { V(0, 2, 40, 180), V(0, 2, 20, 180) }, 1200, 600),
                        new Shoot(14, 12, 30, 1, coolDown: 2000, coolDownOffset: 300)),
                    FloralLunge(
                        new Shoot(12, 10, 36, 3, coolDown: 1500),
                        new Shoot(12, 5, 12, 1, coolDown: 800, coolDownOffset: 400)),
                    FloralLastChase(
                        new ShootTurning(10, 3, projectileIndex: 4, scatter: true, coolDown: 200)))
            )
            .Init(FloralRed,
                FloralBee(FloralYellow, FloralBlue, "EH Ev Red Fat Bees", "EH Ev Chase Red Fat Bees", "BurstRed", true,
                    () => new IStateChildren[]
                    {
                        new Shoot(12, 5, 10, 1, coolDown: 600),
                        new Shoot(12, 10, 36, 2, coolDown: 1600, coolDownOffset: 400),
                        new ShootVolleys(12, new[] { V(0, 2, 20), V(3, 2, 20) }, 1000, 200)
                    },
                    FloralLastChase(
                        new ShootTurning(14, 2, projectileIndex: 3, scatter: true, coolDown: 300, aimCone: 25),
                        new ShootVolleys(14, new[] { V(0, 3, 15), V(1, 3, 15), V(2, 3, 15) }, 1500, 500),
                        new SanctuaryBlast(SanctuaryBlast.Where.Players, 0, 2, 150, 1500, 3000, maxRange: 12,
                            effect: ConditionEffectIndex.Unstable, effectMs: 3000, coolDownOffset: 1000, color: 0xFF0000)),
                    FloralCircleCorpse("Rings",
                        new Shoot(14, 3, 12, 1, coolDown: 400),
                        new Shoot(14, 5, 15, 0, coolDown: 1500, coolDownOffset: 700)),
                    FloralAll(new IStateChildren[]
                        {
                            new ShootVolleys(14, new[] { V(3, 3, 10, 0), V(3, 3, 10, 90), V(3, 3, 10, 180), V(3, 3, 10, 270) }, 1200),
                            new ShootTurning(14, 2, 180, 0, turn: 12, coolDown: 250)
                        },
                        new Protect(1.0, FloralCorpse, FloralReach, 0.5, 0.5),
                        new Order(FloralReach, FloralCorpse, "Rings")))
            )
            .Init(FloralBlue,
                FloralBee(FloralYellow, FloralRed, "EH Ev Blue Fat Bees", "EH Ev Chase Blue Fat Bees", "BurstBlue", false,
                    () => new IStateChildren[]
                    {
                        new ShootTurning(14, 2, 180, 3, startAngle: 0, turn: 15, coolDown: 200),
                        new ShootTurning(14, 2, 180, 2, startAngle: 90, turn: 15, coolDown: 400)
                    },
                    FloralLastChase(
                        new Shoot(14, 9, 15, 0, coolDown: 1500),
                        new Shoot(14, 3, 12, 3, coolDown: 1000, coolDownOffset: 300),
                        new Shoot(14, 10, 36, 2, coolDown: 2000, coolDownOffset: 800),
                        new SanctuaryBlast(SanctuaryBlast.Where.Ring, 4, 3, 120, 1500, 4000, maxRange: 3,
                            effect: ConditionEffectIndex.Weak, effectMs: 2000, coolDownOffset: 2000, color: FloralBlueBomb)),
                    FloralCircleCorpse("BlueBarrage",
                        new ShootVolleys(14, new[] { V(1, 2, 30), V(1, 2, 15), V(0, 2, 30, 180), V(0, 2, 15, 180) }, 1000),
                        new Shoot(14, 10, 36, 2, coolDown: 2000, coolDownOffset: 500)),
                    FloralLunge(
                        new ShootTurning(12, 3, projectileIndex: 4, scatter: true, coolDown: 250),
                        new Shoot(14, 5, 12, 0, coolDown: 1200)))
            )
            .Init("EH Ev Fat Bees", FloralGuardian(FloralYellow))
            .Init("EH Ev Red Fat Bees", FloralGuardian(FloralRed))
            .Init("EH Ev Blue Fat Bees", FloralGuardian(FloralBlue))
            .Init("EH Ev Chase Fat Bees", FloralGuardian(null))
            .Init("EH Ev Chase Red Fat Bees", FloralGuardian(null))
            .Init("EH Ev Chase Blue Fat Bees", FloralGuardian(null))
            ;

        private static ShootVolleys FloralNestBurst(int id)
        {
            return new ShootVolleys(16, new[] { V(id, 5, 8, 0), V(id, 5, 8, 90), V(id, 5, 8, 180), V(id, 5, 8, 270) }, 1000);
        }

        private static State FloralNestBursting(string name, int id)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new Order(20, FloralColony, "Shrink"),
                new Shoot(20, 24, 15, id, fixedAngle: 0, coolDown: 999999),
                new TimedTransition(300, "Fall")
                );
        }

        private static State FloralGuardian(string beehemoth)
        {
            IStateChildren move = beehemoth == null
                ? (IStateChildren) new Prioritize(new Follow(0.82, 12, 1), new Wander(0.68))
                : new Prioritize(new Orbit(0.68, 2.5, 15, beehemoth), new Orbit(0.68, 2.5, 15, FloralColony), new Wander(0.68));
            return new State(
                new State("Watched",
                    new EntityNotExistsTransition(FloralSummoner, FloralReach, "Gone"),
                    beehemoth == null
                        ? new State("Guard", move, new Shoot(10, 1, projectileIndex: 0, coolDown: 1000))
                        : new State("Guard", move, new Shoot(10, 1, projectileIndex: 0, coolDown: 1000), new HealKind(4, FloralColony, 750, 3000)),
                    new State("Defend",
                        new Prioritize(new Orbit(0.8, 2, 20, FloralNest), new Wander(0.68)),
                        new Shoot(10, 1, projectileIndex: 0, coolDown: 1000)
                        )
                    ),
                new State("Gone", new Suicide())
                );
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
