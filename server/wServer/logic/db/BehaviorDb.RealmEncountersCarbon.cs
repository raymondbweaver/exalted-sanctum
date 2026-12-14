using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static IStateChildren[] CarbonAll(IEnumerable<IStateChildren> list, params IStateChildren[] more)
        {
            var o = new List<IStateChildren>(list);
            o.AddRange(more);
            return o.ToArray();
        }

        private static IStateChildren[] CarbonClaws()
        {
            return new IStateChildren[]
            {
                new ShootVolleys(14, new[] { V(2, 5, 15, 0), V(2, 5, 15, 180) }, 400),
                new ShootVolleys(12, new[] { V(1, 2, 10, 45), V(1, 2, 10, -45), V(1, 2, 10, 135), V(1, 2, 10, -135) }, 800, 200)
            };
        }

        private static IStateChildren[] CarbonStomp(int coolDown)
        {
            return new IStateChildren[]
            {
                new Shoot(14, 16, 22.5, 0, fixedAngle: 0, coolDown: coolDown),
                new Shoot(14, 16, 22.5, 0, fixedAngle: 11.25, coolDown: coolDown, coolDownOffset: 200)
            };
        }

        private static IEnumerable<IStateChildren> CarbonMeteorLayer(double range, double startDeg)
        {
            for (int i = 0; i < 4; i++)
                yield return new TossObject("Ancient Kaiju Explosion", range, startDeg + 90 * i, coolDown: 999999);
        }

        private static IEnumerable<IStateChildren> CarbonPetals()
        {
            yield return new ShootTurning(15, 2, 180, 6, startAngle: 0, turn: 60, coolDown: 1200);
            yield return new ShootTurning(15, 2, 180, 5, startAngle: 8, turn: 60, coolDown: 1200);
            yield return new ShootTurning(15, 2, 180, 5, startAngle: -8, turn: 60, coolDown: 1200);
            yield return new ShootTurning(15, 2, 180, 4, startAngle: 16, turn: 60, coolDown: 1200);
            yield return new ShootTurning(15, 2, 180, 4, startAngle: -16, turn: 60, coolDown: 1200);
        }

        private const string BehemothEgg = "Flying Behemoth Egg";
        private const string BehemothHelper = "Flying Behemoth Egg Helper";

        private static IStateChildren[] BehemothPause(string after, params string[] next)
        {
            return new IStateChildren[]
            {
                new State("After" + after,
                    new State("After" + after + "Still",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(1600, "After" + after + "Dash")
                        ),
                    new State("After" + after + "Dash",
                        new BehemothWalk(BehemothWalkKind.Dash, 10, anchor: BehemothEgg),
                        new TimedTransition(200, "After" + after + "Pick")
                        ),
                    new State("After" + after + "Pick", new RandomTransition(0, next))
                    )
            };
        }

        private static State BehemothPhase(string name, params IStateChildren[] parts)
        {
            return new State(name, CarbonAll(parts, new TimedTransition(15000, "After" + name)));
        }

        private static State BehemothDying(string style, int ringMs)
        {
            var parts = new List<IStateChildren>();
            if (style != null) parts.Add(new SetStyle(style));
            parts.Add(new ConditionalEffect(ConditionEffectIndex.Invincible));
            parts.Add(new State("Fading", new TimedTransition(ringMs, "LastRing")));
            parts.Add(new State("LastRing",
                new ShootTurning(20, 8, 45, 0, startAngle: 0, coolDown: 999999, unseen: true),
                new TimedTransition(200, "Dead")));
            parts.Add(new State("Dead", new Suicide()));
            return new State("Dying", parts.ToArray());
        }

        private static IEnumerable<IStateChildren> EggNest()
        {
            yield return new SpawnAt(BehemothHelper, 4, 0);
            for (int i = 0; i < 10; i++)
                yield return new SpawnAt("Flying Behemoth Tornado", 20 * Math.Cos(i * Math.PI / 5), 20 * Math.Sin(i * Math.PI / 5));
        }

        private static IEnumerable<IStateChildren> EggSlot(string name, int shootMs, IStateChildren[] shots, params string[] next)
        {
            yield return new State(name,
                new TimedTransition(12040, name + "Pick"),
                new State(name + "Shoot", CarbonAll(shots, new TimedTransition(shootMs, name + "Rest"))),
                new State(name + "Rest")
                );
            yield return new State(name + "Pick", new RandomTransition(0, next));
        }

        private static IStateChildren EggFan(int coolDownMs, double turn)
        {
            return new BehemothVolley(20, new[] { 1 }, 5, 72, BehemothAim.Toward, coolDownMs, BehemothHelper, new[] { 12.0, 24, 0 }, turn);
        }

        private static IStateChildren EggRing(int coolDownMs)
        {
            return new BehemothVolley(20, new[] { 0 }, 8, 45, BehemothAim.Toward, coolDownMs, BehemothHelper, new[] { 26.5 });
        }

        private static IEnumerable<IStateChildren> TornadoSlot(string name, IStateChildren[] shots, params string[] next)
        {
            yield return new State(name, CarbonAll(shots, new TimedTransition(10030, name + "Pick")));
            yield return new State(name + "Pick", new RandomTransition(0, next));
        }

        private static IStateChildren[] Flat(params IEnumerable<IStateChildren>[] parts)
        {
            var o = new List<IStateChildren>();
            foreach (var p in parts) o.AddRange(p);
            return o.ToArray();
        }

        private _ RealmEncountersCarbon = () => Behav()
            .Init("Ancient Kaiju",
                new State(
                    new State("Alive",
                        OneHp(125000),
                        new State("Fight",
                            new HpLessTransition(0.15, "Rage"),
                            new State("Asleep",
                                new PlayerWithinTransition(12, "Roar")
                                ),
                            new State("Roar",
                                new Taunt("GWROOOAR!!"),
                                new TimedTransition(1000, "Pick")
                                ),
                            new State("Pick",
                                new RandomTransition(0, "Claws", "Jump", "Flower", "Impact")
                                ),
                            new State("Claws",
                                CarbonAll(CarbonClaws(),
                                    new Prioritize(new StayCloseToSpawn(0.5, 20, true), new Follow(0.25, 15, 4), new Wander(0.1)),
                                    new TimedTransition(8000, "Pick"))
                                ),
                            new State("Jump",
                                CarbonAll(CarbonStomp(2000),
                                    new Prioritize(new StayCloseToSpawn(0.6, 20, true), new Charge(1.4, 12, coolDown: 1000)),
                                    new TossObject("Ancient Kaiju Explosion", 12, coolDown: 1600),
                                    new TossObject("Ancient Kaiju Explosion", 5, randomToss: true, coolDown: 1200),
                                    new TossObject("Ancient Kaiju Explosion", 10, randomToss: true, coolDown: 1200, coolDownOffset: 600),
                                    new TimedTransition(8000, "Pick"))
                                ),
                            new State("Flower",
                                CarbonAll(CarbonPetals(),
                                    new ShootTurning(15, 6, 60, 3, startAngle: 0, turn: 10, coolDown: 400),
                                    new ShootTurning(15, 6, 60, 3, startAngle: 30, turn: -10, coolDown: 400, coolDownOffset: 200),
                                    new TimedTransition(8000, "Pick"))
                                ),
                            new State("Impact",
                                new TimedTransition(8000, "Pick"),
                                new State("ImpactLeap",
                                    new Prioritize(new StayCloseToSpawn(0.6, 20, true), new Follow(1.6, 15, 1)),
                                    new TimedTransition(1000, "ImpactLines")
                                    ),
                                new State("ImpactLines",
                                    CarbonAll(CarbonMeteorLayer(6, 22.5),
                                        CarbonAll(CarbonMeteorLayer(6, 67.5),
                                            new Wander(0.1),
                                            new ShootTurning(15, 8, 45, 3, startAngle: 0, coolDown: 250),
                                            new TimedTransition(2800, "ImpactLeap")))
                                    )
                                )
                            ),
                        new State("Rage",
                            new Taunt("BRAOORRH" + (char)0x2026 + "!!"),
                            new Flash(0xff0000, 0.5, 1200),
                            new State("RageClaws",
                                CarbonAll(CarbonClaws(),
                                    new Prioritize(new StayCloseToSpawn(0.5, 20, true), new Follow(0.3, 15, 0), new Wander(0.1)),
                                    new TimedTransition(5000, "RageStomp"))
                                ),
                            new State("RageStomp",
                                CarbonAll(CarbonStomp(999999),
                                    CarbonAll(CarbonMeteorLayer(4, 0),
                                        CarbonAll(CarbonMeteorLayer(8, 0),
                                            new Prioritize(new StayCloseToSpawn(0.6, 20, true), new Follow(1.6, 15, 0)),
                                            new TimedTransition(1000, "RageClaws2"))))
                                ),
                            new State("RageClaws2",
                                CarbonAll(CarbonClaws(),
                                    new Prioritize(new StayCloseToSpawn(0.5, 20, true), new Follow(0.3, 15, 0), new Wander(0.1)),
                                    new TimedTransition(5000, "RageStomp2"))
                                ),
                            new State("RageStomp2",
                                CarbonAll(CarbonStomp(999999),
                                    CarbonAll(CarbonMeteorLayer(4, 45),
                                        CarbonAll(CarbonMeteorLayer(8, 45),
                                            new Prioritize(new StayCloseToSpawn(0.6, 20, true), new Follow(1.6, 15, 0)),
                                            new TimedTransition(1000, "RageClaws"))))
                                )
                            )
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("Ancient Kaiju Explosion",
                new State(
                    new State("Marked",
                        new BirthEffect(EffectType.CircleTelegraph, 1.4, 1),
                        new TimedTransition(1400, "Burst")
                        ),
                    new State("Burst",
                        new ShootTurning(20, 8, 45, 0, startAngle: 0, coolDown: 999999, unseen: true),
                        new TimedTransition(400, "Spent")
                        ),
                    new State("Spent", new Suicide())
                    )
            )

            .Init("Flying Behemoth",
                new State(
                    new State("Alive",
                        OneHp(120000),
                        new State("Fight", Flat(
                            new IStateChildren[]
                            {
                                new HpLessTransition(0.15, "Rage"),
                                new State("Nest",
                                    new SpawnAt(BehemothEgg, 0, 0),
                                    new TimedTransition(200, "AfterNest")
                                    )
                            },
                            BehemothPause("Nest", "Orbit", "Thorns", "Scythes", "Claws", "Pairs"),
                            BehemothPause("Orbit", "Thorns", "Scythes", "Claws", "Pairs"),
                            BehemothPause("Thorns", "Orbit", "Scythes", "Claws", "Pairs"),
                            BehemothPause("Scythes", "Orbit", "Thorns", "Claws", "Pairs"),
                            BehemothPause("Claws", "Orbit", "Thorns", "Scythes", "Pairs"),
                            BehemothPause("Pairs", "Orbit", "Thorns", "Scythes", "Claws"),
                            new IStateChildren[]
                            {
                                BehemothPhase("Orbit",
                                    new BehemothWalk(BehemothWalkKind.Circle, 3.5, 7, BehemothEgg),
                                    new BehemothVolley(20, new[] { 0 }, 4, 22, BehemothAim.Toward, 400, BehemothEgg, new[] { 153.0 }, bothWays: true),
                                    new BehemothVolley(20, new[] { 1 }, 4, 90, BehemothAim.Random, 600)
                                    ),
                                BehemothPhase("Thorns",
                                    new ConditionalEffect(ConditionEffectIndex.SlowedImmune),
                                    new BehemothWalk(BehemothWalkKind.Hop, 7, 11.5, BehemothEgg),
                                    new BehemothThorns(20, 10, new[] { 2, 3, 4, 5 }, new[] { 6, 7, 8, 9 }, 15, 600, 1200),
                                    new BehemothVolley(20, new[] { 1 }, 4, 90, BehemothAim.Random, 600)
                                    ),
                                BehemothPhase("Scythes",
                                    new BehemothWalk(BehemothWalkKind.Circle, 2, 2, BehemothEgg, clockwise: false),
                                    new BehemothVolley(20, new[] { 11 }, 12, 30, BehemothAim.Spin, 800, turn: 18, unseen: true)
                                    ),
                                BehemothPhase("Claws",
                                    new BehemothWalk(BehemothWalkKind.Roam, 2, 0.6, aroundEntry: true),
                                    new BehemothVolley(20, new[] { 13 }, 12, 30, BehemothAim.Random, 1200),
                                    new BehemothVolley(20, new[] { 14, 15, 16, 17, 18 }, 4, 90, BehemothAim.Random, 2400, coolDownOffset: 800)
                                    ),
                                BehemothPhase("Pairs",
                                    new ConditionalEffect(ConditionEffectIndex.SlowedImmune),
                                    new BehemothWalk(BehemothWalkKind.Roam, 4, 11, BehemothEgg, restMs: 1000),
                                    new BehemothVolley(20, new[] { 12 }, 4, 12, BehemothAim.Player, 800, bothWays: true),
                                    new BehemothVolley(20, new[] { 13 }, 12, 30, BehemothAim.Random, 1600)
                                    )
                            })),
                        new State("Rage",
                            new ConditionalEffect(ConditionEffectIndex.SlowedImmune),
                            new State("RageStill",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(1600, "RageWind")
                                ),
                            new State("RageMoving",
                                new BehemothWalk(BehemothWalkKind.Circle, 2.5, 5, BehemothEgg),
                                new State("RageWind",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new TimedTransition(800, "RageGlow")
                                    ),
                                new State("RageGlow",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new Flash(0xFF7900, 0.5, 9999999),
                                    new TimedTransition(2000, "RageFight")
                                    ),
                                new State("RageFight",
                                    new BehemothVolley(20, new[] { 0 }, 3, 19, BehemothAim.Spin, 200, turn: 8.73, bothWays: true),
                                    new BehemothVolley(20, new[] { 1 }, 4, 90, BehemothAim.Random, 600, coolDownOffset: 200),
                                    new BehemothVolley(20, new[] { 13 }, 12, 30, BehemothAim.Random, 1400, coolDownOffset: 800),
                                    new BehemothThorns(20, 10, new[] { 2, 3, 4, 5 }, new[] { 6, 7, 8, 9 }, 15, 0, 3400, 2000),
                                    new State("RageArmed",
                                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                        new TimedTransition(4200, "RageOpen")
                                        ),
                                    new State("RageOpen")
                                    )
                                )
                            )
                        ),
                    BehemothDying(null, 200)
                    )
            )
            .Init("Flying Behemoth Egg",
                new State(
                    new SpawnOnDeath("Shatters Portal", 1),
                    new State("Alive",
                        OneHp(120000),
                        new State("Fight", Flat(
                            new IStateChildren[]
                            {
                                new HpLessTransition(0.15, "Rage"),
                                new State("Nest", CarbonAll(EggNest(), new TimedTransition(200, "Fan")))
                            },
                            EggSlot("Fan", 10000, new[] { EggFan(600, 3.9) }, "Ring", "Spray"),
                            EggSlot("Ring", 10200, new[] { EggRing(400) }, "Fan", "Spray"),
                            EggSlot("Spray", 10000, new IStateChildren[] { new BehemothVolley(20, new[] { 2, 3, 4 }, 5, 72, BehemothAim.Random, 600) },
                                "Fan", "Ring")
                            )),
                        new State("Rage",
                            new SetStyle("Crack"),
                            new State("RageWake",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(1810, "RageFight")
                                ),
                            new State("RageFight",
                                new Flash(0xFF0800, 1.5, 9999999),
                                EggRing(600),
                                EggFan(1000, 5),
                                new EggBombs(new[] { 3.0, 6, 9, 12 }, 3, 60, ConditionEffectIndex.Weak, 4000, 0xFF4D01, 2000, 2800, 4, 580),
                                new State("RageCrack",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new TimedTransition(200, "RageSpew")
                                    ),
                                new State("RageSpew",
                                    new SetStyle("Spew"),
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new TimedTransition(5990, "RageOpen")
                                    ),
                                new State("RageOpen")
                                )
                            )
                        ),
                    BehemothDying("Inactive", 800)
                    )
            )
            .Init("Flying Behemoth Tornado",
                new State(
                    new State("Watched",
                        new EntitiesNotExistsTransition(40, "Gone", BehemothEgg),
                        new BehemothWalk(BehemothWalkKind.Roam, 1.25, 0.8),
                        new State("Active", Flat(
                            new IStateChildren[]
                            {
                                new SetStyle("TornadoActive"),
                                new FullHp(),
                                new HpLessTransition(2.0 / 10000, "Disabled"),
                                new State("TornadoPick", new RandomTransition(0, "Spears", "Spinners", "Shockwaves"))
                            },
                            TornadoSlot("Spears", new IStateChildren[]
                            {
                                new BehemothVolley(20, new[] { 2 }, 1, 0, BehemothAim.Toward, 1600, BehemothEgg, variance: 800)
                            }, "Spinners", "Shockwaves"),
                            TornadoSlot("Spinners", new IStateChildren[]
                            {
                                new BehemothVolley(20, new[] { 0 }, 1, 0, BehemothAim.Player, 1400)
                            }, "Spears", "Shockwaves"),
                            TornadoSlot("Shockwaves", new IStateChildren[]
                            {
                                new BehemothVolley(20, new[] { 1 }, 6, 22.5, BehemothAim.Toward, 2000, BehemothEgg, new[] { -56.25 }),
                                new BehemothVolley(20, new[] { 1 }, 4, 30, BehemothAim.Toward, 2000, BehemothEgg, new[] { 135.0 })
                            }, "Spears", "Spinners")
                            )),
                        new State("Disabled",
                            new SetStyle("TornadoInactive"),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new State("Down", new TimedTransition(57000, "Stirring")),
                            new State("Stirring",
                                new Flash(0xFF8C00, 1, 3),
                                new TimedTransition(3000, "Active")
                                )
                            )
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Flying Behemoth Egg Helper",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new State("Circling",
                        new EntitiesNotExistsTransition(40, "Cleared", BehemothEgg),
                        new State("HelperPick", new RandomTransition(0, "Steady", "Back", "Drift")),
                        new State("Steady",
                            new BehemothWalk(BehemothWalkKind.Circle, 2.69, 4, BehemothEgg),
                            new TimedTransition(10300, "HelperPick")
                            ),
                        new State("Back",
                            new BehemothWalk(BehemothWalkKind.Circle, 4.43, 4, BehemothEgg, clockwise: false),
                            new TimedTransition(10300, "HelperPick")
                            ),
                        new State("Drift",
                            new BehemothWalk(BehemothWalkKind.Circle, 1.40, 4, BehemothEgg),
                            new TimedTransition(10300, "HelperPick")
                            )
                        ),
                    new State("Cleared", new Suicide())
                    )
            )
            ;
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
