using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static Prioritize GuardMove(double speed)
        {
            return new Prioritize(new StayCloseToSpawn(speed, 8, true), new Follow(speed, 12, 3), new Wander(speed * 0.5));
        }

        private static HpLessTransition OneHp(int maxHp) { return new HpLessTransition(2.0 / maxHp, "Dying"); }

        private static State Dying(string line = null, int fadeMs = 3100, uint? flash = null)
        {
            var parts = new List<IStateChildren>();
            if (line != null) parts.Add(new Taunt(line));
            if (flash != null) parts.Add(new Flash(flash.Value, 0.5, 6));
            parts.Add(new ConditionalEffect(ConditionEffectIndex.Invincible));
            parts.Add(new State("Fading", new TimedTransition(fadeMs, "Dead")));
            parts.Add(new State("Dead", new Suicide()));
            return new State("Dying", parts.ToArray());
        }

        private _ RealmBeacons = () => Behav()
            .Init("Beacon Guardian Desert",
                new State(
                    GuardMove(0.32),
                    new Shoot(12, 4, 20, 0, coolDown: 1800, coolDownOffset: 800),
                    new Shoot(12, 2, 30, 1, coolDown: 2000, coolDownOffset: 1000)
                    )
            )
            .Init("Beacon Guardian Forest",
                new State(
                    GuardMove(0.32),
                    new Shoot(12, 5, 20, 0, coolDown: 1400, coolDownOffset: 800),
                    new Shoot(12, 1, projectileIndex: 1, coolDown: 2000, coolDownOffset: 1200)
                    )
            )
            .Init("Beacon Guardian Undead Forest",
                new State(
                    GuardMove(0.18),
                    new Shoot(12, 4, 20, 0, coolDown: 1600, coolDownOffset: 800)
                    )
            )
            .Init("Beacon Guardian Plains",
                new State(
                    GuardMove(0.59),
                    new Shoot(12, 4, 10, 0, coolDown: 1000, coolDownOffset: 800)
                    )
            )

            .Init("Beacon Guardian Abandoned City",
                new State(
                    GuardMove(0.23),
                    new Shoot(14, 8, 45, 3, fixedAngle: -90, coolDown: 3000),
                    new State("Pikes",
                        new ShootTurning(14, 2, projectileIndex: 0, scatter: true, aimCone: 30, coolDown: 200),
                        new ShootTurning(14, 2, projectileIndex: 1, scatter: true, aimCone: 30, coolDown: 200),
                        new ShootTurning(14, 2, projectileIndex: 2, scatter: true, aimCone: 30, coolDown: 200),
                        new TimedTransition(1100, "Rest")
                        ),
                    new State("Rest",
                        new TimedTransition(1700, "Pikes")
                        )
                    )
            )
            .Init("Beacon Guardian Dead Church",
                new State(
                    GuardMove(0.23),
                    new Spawn("Beacon Guardian Dead Church Minion", 4, 0.5, coolDown: 4000),
                    new State("Shockwaves",
                        new Shoot(14, 1, projectileIndex: 0, coolDown: 1200, coolDownOffset: 1200),
                        new TimedTransition(3600, "Stream")
                        ),
                    new State("Stream",
                        new Shoot(14, 2, 5, 1, coolDown: 200),
                        new TimedTransition(3000, "Shockwaves")
                        )
                    )
            )
            .Init("Beacon Guardian Dead Church Minion",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.32, 10, true), new Follow(0.32, 12, 1), new Wander(0.2)),
                    new Shoot(10, 1, coolDown: 600)
                    )
            )
            .Init("Beacon Guardian Haunted Hallows",
                new State(
                    GuardMove(0.5),
                    new State("Fans",
                        new Shoot(14, 4, 8, 0, coolDown: 600, coolDownOffset: 1200),
                        new Grenade(3, 60, 14, coolDown: 999999, flightMs: 1600, count: 4, spread: 3, effect: ConditionEffectIndex.Slowed,
                            effectMs: 3000, coolDownOffset: 3200),
                        new TimedTransition(4800, "Volley")
                        ),
                    new State("Volley",
                        new Shoot(14, 3, 6, 0, coolDown: 200),
                        new Shoot(14, 2, 30, 1, coolDown: 3000),
                        new Shoot(14, 2, 60, 1, coolDown: 3000),
                        new TimedTransition(3000, "Fans")
                        )
                    )
            )
            .Init("Beacon Guardian Risen Hell",
                new State(
                    GuardMove(0.5),
                    new State("Stakes",
                        new Shoot(14, 5, 8, 0, coolDown: 800, coolDownOffset: 1200),
                        new TimedTransition(2400, "Waves")
                        ),
                    new State("Waves",
                        new Shoot(14, 5, 30, 1, coolDown: 400),
                        new TimedTransition(3200, "Stakes")
                        )
                    )
            )
            .Init("Beacon Guardian Shipwreck Cove",
                new State(
                    GuardMove(0.32),
                    new State("Flintlock",
                        new Shoot(14, 1, projectileIndex: 0, coolDown: 200, coolDownOffset: 1200),
                        new TimedTransition(3200, "Cutlass")
                        ),
                    new State("Cutlass",
                        new Shoot(14, 1, projectileIndex: 1, coolDown: 200),
                        new Shoot(14, 4, 90, 1, angleOffset: 45, coolDown: 1000),
                        new TimedTransition(2400, "Flintlock")
                        )
                    )
            )
            .Init("Beacon Guardian Sprite Forest",
                new State(
                    GuardMove(0.23),
                    new Shoot(14, 3, 40, 0, coolDown: 2400, coolDownOffset: 1200),
                    new Shoot(14, 3, 40, 1, coolDown: 2400, coolDownOffset: 1200),
                    new Shoot(14, 3, 40, 2, coolDown: 2400, coolDownOffset: 1200),
                    new Shoot(14, 10, 36, 3, coolDown: 4000, coolDownOffset: 2000)
                    )
            )

            .Init(Colonel,
                new State(
                    new State("Alive",
                        new HpLessTransition(0.02, "Failed"),
                        new State("Muster", Concat(ColonelFile(), new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new TimedTransition(200, "March"))),
                        new State("March",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new WalkLoop(ColonelAnchor, new[] { new[] { -10.0, -10.0 }, new[] { 0.0, -10.0 }, new[] { 0.0, 0.0 }, new[] { -10.0, 0.0 } }, 0.768),
                            new MarchFile(ColonelSoldier, 1.2),
                            new Taunt(new Cooldown(18760, 0), "Hup-two-three-four!", "Come on soldiers, stay in line!"),
                            new PlayerWithinTransition(7, "Halt")
                            ),
                        new State("Engaged",
                            new MarchFile(ColonelSoldier, 1.2),
                            new State("Halt",
                                new Taunt("Halt, intruder! This beacon is hereby claimed by Chief Beisa!"),
                                new Flash(0xFFFFFF, 1.0, 3),
                                new WalkLoop(ColonelAnchor, new[] { new[] { 0.0, 1.0 } }, 0.948, false),
                                new TimedTransition(3050, "Patrol"),
                                new State("Halting", new TimedTransition(200, "Walking")),
                                new State("Walking", new ConditionalEffect(ConditionEffectIndex.Invulnerable))
                                ),
                            new State("Patrolling",
                                new CirclePoints(ColonelPoint, 0.587, 2.5, 8300),
                                new State("Patrol", Concat(ColonelFirstPhaseShots(),
                                    new Order(20, ColonelSoldier, "Fight"),
                                    new TimedTransition(173350, "Rally"))
                                    ),
                                new State("Rally",
                                    new Flash(0xFF0000, 0.6, 5),
                                    new SetStyle("Exalt"),
                                    new Order(20, ColonelSoldier, "Recall"),
                                    new State("Rallying", new TimedTransition(200, "Rallied")),
                                    new State("Rallied", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(400, "Troops")),
                                    new State("Troops",
                                        new Taunt("Troops, aggressive formation!"),
                                        new Order(20, ColonelAnchor, "Muster"),
                                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                        new TimedTransition(200, "Stand"))
                                    )),
                            new State("Stand",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2450, "Brace")
                                )
                            ),
                        new State("Charge",
                            new Shoot(10, 1, projectileIndex: 3, coolDownOffset: 400, coolDown: 200),
                            new ShootTurning(20, 5, 72, 4, randomEach: true, coolDownOffset: 400, coolDown: 400),
                            new State("Brace", new TimedTransition(600, "Chase")),
                            new State("Chase",
                                new Prioritize(new Follow(0.75, 20, 1), new Wander(0.1)),
                                new EntityNotExistsTransition(ColonelAnchor, 15, "Leash")
                                ),
                            new State("Leash",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new State("Stand2", new TimedTransition(800, "Home")),
                                new State("Home", new Protect(0.768, ColonelAnchor, 40, 2, 2), new EntityExistsTransition(ColonelAnchor, 3.4, "Mill")),
                                new State("Mill",
                                    new Prioritize(new Protect(0.768, ColonelAnchor, 40, 3, 1), new Wander(0.15)),
                                    new TimedTransition(2700, "Await")
                                    ),
                                new State("Await",
                                    new Prioritize(new Protect(0.768, ColonelAnchor, 40, 3, 1), new Wander(0.15)),
                                    new PlayerNearTargetTransition(ColonelAnchor, 11, "Chase")
                                    )
                                )
                            )
                        ),
                    new State("Failed",
                        new Taunt("Chief, I have failed..."),
                        new Flash(0x000000, 3.0, 3),
                        new Order(20, ColonelSoldier, "Doomed"),
                        new State("Falling", new TimedTransition(200, "Fallen")),
                        new State("Fallen", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(3080, "Dead")),
                        new State("Dead", new Suicide())
                        )
                    )
            )
            .Init(ColonelSoldier,
                new State(
                    new State("Up",
                        new EntityNotExistsTransition(Colonel, 40, "Gone"),
                        new State("Born",
                            new EntityExistsTransition(ColonelAnchor, 1, "Guard"),
                            new EntityNotExistsTransition(ColonelAnchor, 1, "Marching")
                            ),
                        new State("Marching", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                        new State("Fight",
                            new SoldierBolts(ColonelSoldier, 25, 3, 4, 1610),
                            new State("Opening", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(350, "Far")),
                            new State("Open",
                                new HpLessTransition(2.0 / 20000, "Spent"),
                                new State("Far",
                                    new Shoot(9.5, 2, 8, 0, coolDownOffset: 1600, coolDown: new Cooldown(3800, 2200)),
                                    new PlayerWithinTransition(5, "Close")
                                    ),
                                new State("Close", new NoPlayerWithinTransition(5, "Far"))
                                ),
                            new State("Spent", new ConditionalEffect(ConditionEffectIndex.Invincible), new SetStyle("Dead"))
                            ),
                        new State("Recall",
                            new State("Called", new TimedTransition(200, "Healing")),
                            new State("Healing",
                                new Flash(0xFFFFFF, 1.0, 1),
                                new EffectOnEntry(EffectType.Trail, 0, 0, 0xFFFFFF, atSelf: true),
                                new EffectOnEntry(EffectType.Potion, 0, 0, 0xFFFFFF),
                                new SetHpShare(1),
                                new TimedTransition(200, "Healed")
                                ),
                            new State("Healed",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new SetStyle(""),
                                new TimedTransition(810, "Thrown")
                                ),
                            new State("Thrown", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ThrowSelfTo(ColonelAnchor, 1600),
                                new TimedTransition(410, "Away"))
                            ),
                        new State("Guard", Concat(ColonelGuardShots(1440),
                            new Orbit(0.497, 3.5, 20, ColonelAnchor),
                            new State("Landing", new TimedTransition(200, "Shield")),
                            new State("Shield",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(3500, "Guarding"),
                                new State("Dim", new TimedTransition(1240, "Lit")),
                                new State("Lit", new Flash(0xFF0000, 1.0, 1))
                                ),
                            new State("Guarding"))
                            ),
                        new State("Doomed",
                            new State("Hearing", new TimedTransition(400, "Braced")),
                            new State("Braced", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(2650, "Cross")),
                            new State("Cross", new ConditionalEffect(ConditionEffectIndex.Invincible),
                                new Shoot(25, 4, 90, 0, fixedAngle: 135, coolDown: 99999))
                            )
                        ),
                    new State("Away", new Suicide()),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(Commissioner,
                new State(
                    new State("Alive",
                        OneHp(65000),
                        new State("Waiting",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new PlayerWithinTransition(9.5, "Estate")
                            ),
                        new State("Estate",
                            new Taunt("This beautiful floral escape shall be the perfect place to establish a grand estate!"),
                            new Flash(0x0000FF, 0.5, 12),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new TimedTransition(3000, "Shoo")
                            ),
                        new State("Shoo",
                            new Taunt("But with squatters like you around, my property value will decrease! Shoo!"),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new Order(20, CommissionerPoint, "Sign"),
                            new TimedTransition(3250, "Begin")
                            ),
                        new State("Hops",
                            new HpLessTransition(0.5, "Evict"),
                            new State("Begin", Concat(CommissionerGone(), new Order(20, CommissionerAnchor, "Slow"),
                                new TimedTransition(200, "Hop1"))),
                            new State("Out1", Concat(CommissionerGone(), new TimedTransition(200, "Hop1"))),
                            new State("Hop1", Concat(CommissionerGone(), new HopToPoint(CommissionerPoint), new TimedTransition(600, "Walls1"))),
                            new State("Walls1", Concat(CommissionerWalls(false), new TimedTransition(4070, "Out1")))
                            ),
                        new State("Evict",
                            new Taunt("All I need to do is evict you penniless beggars and tigers and this land will be PERFECT!"),
                            new SetHpShare(0.5),
                            new SetStyle(""),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Order(20, CommissionerAnchor, "Fast"),
                            new State("Hold", new TimedTransition(3040, "Decoy")),
                            new State("Decoy", new SpawnAt(CommissionerDecoy, 0, 0), new TimedTransition(410, "Out2"))
                            ),
                        new State("Hops2",
                            new State("Out2", Concat(CommissionerGone(), new TimedTransition(200, "Hop2"))),
                            new State("Hop2", Concat(CommissionerGone(), new HopToPoint(CommissionerPoint), new TimedTransition(600, "Walls2"))),
                            new State("Walls2", Concat(CommissionerWalls(true), new TimedTransition(3260, "Out2")))
                            )
                        ),
                    new State("Dying",
                        new Taunt("Nyeeeeehhhh!"),
                        new SetStyle(""),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Order(40, CommissionerDecoy, "Doomed"),
                        new State("Fading", new TimedTransition(2020, "Dead")),
                        new State("Dead", new Suicide())
                        )
                    )
            )
            .Init(CommissionerDecoy,
                new State(
                    new State("Alive",
                        OneHp(65000),
                        new SetHpShare(0.5),
                        new EntityNotExistsTransition(Commissioner, 40, "Leave"),
                        new Prioritize(new StayBack(0.41, 2.5), new Follow(0.41, 14, 3)),
                        new Shoot(14, 3, 20, 0, coolDownOffset: 620, coolDown: 610)
                        ),
                    new State("Dying",
                        new Taunt("Nice try fools, but this was my DECOY BODY!"),
                        new Flash(0xFF0000, 0.5, 6),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new State("Wait", new TimedTransition(2870, "Ring")),
                        new State("Ring", new Shoot(20, 36, 10, 0, fixedAngle: 175, coolDown: 99999), new TimedTransition(200, "Dead")),
                        new State("Dead", new Suicide())
                        ),
                    new State("Doomed",
                        new Flash(0x777777, 0.5, 6),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new EntityNotExistsTransition(Commissioner, 40, "Leave")
                        ),
                    new State("Leave", new TimedTransition(200, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(Missionary,
                new State(
                    new State("Alive",
                        OneHp(50000),
                        new State("Waiting",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new Prioritize(new StayCloseToSpawn(0.13, 1), new Wander(0.13)),
                            new PlayerWithinTransition(9, "Soul")
                            ),
                        new State("Soul",
                            new Taunt("A wandering soul, even in this wretched place?"),
                            new Flash(0x0000FF, 0.5, 6),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new TimedTransition(3080, "Rites")
                            ),
                        MissionaryOrbs("Rites", "These rites were not made for you, but you shall be saved nonetheless.", false, "Waking"),
                        MissionaryBurst("Waking", "A waking soul who resists the rites?! Surely this shall come to pass.", false, "Holy"),
                        new State("Light",
                            new HpLessTransition(0.5, "Misjudged"),
                            MissionaryChase(false)
                            ),
                        MissionaryOrbs("Misjudged", "I misjudged you. Just as the wasteland surrounding us, you too require purification.", true, "Perish"),
                        MissionaryBurst("Perish", "And if I am to perish in this act, then pray Oryx bring your souls to light!", true, "Chaos"),
                        new State("Dark", MissionaryChase(true))
                        ),
                    Dying("Alas... salvation.", 2220)
                    )
            )
            .Init("Beacon Guardian Sanguine Forest Light Orb", MissionaryOrb(1))
            .Init("Beacon Guardian Sanguine Forest Dark Orb", MissionaryOrb(2))
            .Init(Principal,
                new State(
                    new State("Alive",
                        OneHp(100000),
                        new State("Waiting",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new Prioritize(new StayCloseToSpawn(0.13, 1), new Wander(0.13)),
                            new PlayerWithinTransition(12, "Rebels")
                            ),
                        new State("Rebels",
                            new Taunt("The rebels dare show their faces to this jurisdiction?"),
                            new Flash(0x0000FF, 0.5, 6),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new Order(40, PrincipalAnchor, "Spin"),
                            new TimedTransition(3000, "Chase")
                            ),
                        new State("Fireballs",
                            new HpLessTransition(0.5, "Delegated"),
                            new State("Chase",
                                new Prioritize(new Follow(0.407, 14, 4), new Wander(0.407)),
                                new Shoot(9, 3, 10, 0, coolDown: 400),
                                new EntityNotExistsTransition(PrincipalAnchor, 8, "Return")
                                ),
                            new State("Return",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new Protect(0.41, PrincipalAnchor, 40, 1, 1),
                                new EntityExistsTransition(PrincipalAnchor, 1.5, "Chase")
                                )
                            ),
                        new State("Delegated",
                            new Taunt("It was I who was delegated to these untamed lands! Only I will control them!"),
                            new Flash(0xFF0000, 0.5, 6),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Order(40, PrincipalAnchor, "Close"),
                            new Prioritize(new Protect(0.95, PrincipalAnchor, 40, 3, 3), new Wander(0.95)),
                            new TimedTransition(3000, "FirstFlash")
                            ),
                        new State("Judgement",
                            new InvulnerableWhileAreaEmpty(PrincipalAnchor, 7.5),
                            new State("FirstFlash", Concat(PrincipalFlash(false), new TimedTransition(1600, "FirstSummon"))),
                            new State("FirstSummon", Concat(PrincipalSummon(false), new TimedTransition(2400, "Ready"))),
                            new State("Ready", new Wander(0.19), new TimedTransition(3450, "Circle")),
                            new State("Circle", new Orbit(0.32, 4, 20, PrincipalAnchor, reverse: true), new TimedTransition(3800, "Judge")),
                            new State("Judge", Concat(PrincipalCross(), new Taunt("You cannot flee from your judgement!"))),
                            new State("Flash", Concat(PrincipalFlash(true), new TimedTransition(1600, "Summon"))),
                            new State("Summon", Concat(PrincipalSummon(true), new TimedTransition(2400, "Cross"))),
                            new State("Cross", PrincipalCross())
                            )
                        ),
                    new State("Dying",
                        new Taunt("These crimes will not go unpunished!"),
                        new Flash(0x777777, 0.5, 6),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new State("Fading", new TimedTransition(1410, "Sealed")),
                        new State("Sealed", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1790, "Dead")),
                        new State("Dead", new Suicide())
                        )
                    )
            )

            .Init("Captured Beacon Plains",
                new State(new Shoot(12, 1, coolDown: 2000))
            )
            .Init("Captured Beacon Abandoned City",
                new State(
                    new State("Down",
                        new ShootTurning(30, 2, 180, startAngle: 90, abreast: 3, coolDown: 200),
                        new ShootTurning(30, 2, 180, startAngle: 0, abreast: 3, coolDown: 999999),
                        new TimedTransition(5000, "Across")
                        ),
                    new State("Across",
                        new ShootTurning(30, 2, 180, startAngle: 0, abreast: 3, coolDown: 200),
                        new ShootTurning(30, 2, 180, startAngle: 90, abreast: 3, coolDown: 999999),
                        new TimedTransition(5000, "Down")
                        )
                    )
            )
            .Init("Captured Beacon Dead Church",
                new State(new ShootTurning(14, 5, 72, turn: 12, coolDown: 1000))
            )
            .Init("Captured Beacon Haunted Hallows",
                new State(new ShootTurning(14, 5, scatter: true, coolDown: 1200))
            )
            .Init("Captured Beacon Risen Hell",
                new State(
                    new ShootTurning(14, 16, 22.5, 1, startAngle: 180, coolDown: 4800),
                    new ShootTurning(14, 16, 22.5, 0, startAngle: 180, coolDownOffset: 2400, coolDown: 4800)
                    )
            )
            .Init("Captured Beacon Shipwreck Cove",
                new State(new ShootTurning(14, 4, 90, turn: 103, coolDown: 800))
            )
            .Init("Captured Beacon Sprite Forest",
                new State(
                    new ShootTurning(14, 5, 9, startAngle: 0, turn: 180, coolDown: 2600),
                    new ShootTurning(14, 5, 9, startAngle: 72, turn: 180, coolDown: 2600),
                    new ShootTurning(14, 5, 9, startAngle: 144, turn: 180, coolDown: 2600),
                    new ShootTurning(14, 5, 9, startAngle: 216, turn: 180, coolDown: 2600),
                    new ShootTurning(14, 5, 9, startAngle: 288, turn: 180, coolDown: 2600)
                    )
            )

            .Init(ColonelPoint,
                new State(
                    new State("Up", new EntityNotExistsTransition(Colonel, 40, "Leave")),
                    new State("Leave", new TimedTransition(200, "Gone")),
                    new State("Gone", new Decay(0))
                    )
            )
            .Init(ColonelAnchor,
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition(Colonel, 40, "Ending"),
                        new State("Idle"),
                        new State("Muster", new TimedTransition(2240, "Mustered")),
                        new State("Mustered", Concat(ColonelLanding(), new TimedTransition(200, "Idle")))
                        ),
                    new State("Ending", new TimedTransition(420, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(CommissionerPoint,
                new State(
                    new State("Up",
                        new EntityNotExistsTransition(Commissioner, 40, "Leave"),
                        new State("Idle"),
                        new State("Sign", new Shoot(20, 1, fixedAngle: 270, coolDownOffset: 1, coolDown: 820), new TimedTransition(4500, "Idle"))
                        ),
                    new State("Leave", new TimedTransition(200, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(CommissionerAnchor,
                new State(
                    new State("Idle", new EntityNotExistsTransition(Commissioner, 40, "Gone")),
                    new State("Slow", Concat(CommissionerDiscs(6400),
                        new State("SlowOn", new EntityNotExistsTransition(Commissioner, 40, "SlowEnd")),
                        new State("SlowEnd", new TimedTransition(3250, "Gone")))),
                    new State("Fast", Concat(CommissionerDiscs(3230),
                        new State("FastOn", new EntityNotExistsTransition(Commissioner, 40, "FastEnd")),
                        new State("FastEnd", new TimedTransition(3250, "Gone")))),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(MissionaryAnchor,
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition(Missionary, 40, "Ending"),
                        new State("Idle"),
                        new State("Holy",
                            new State("HolyWait", new TimedTransition(200, "HolyPlus")),
                            new State("HolyPlus", Concat(MissionaryBeams(MissionaryLight, 0), new TimedTransition(4450, "HolyCross"))),
                            new State("HolyCross", Concat(MissionaryBeams(MissionaryLight, 45), new TimedTransition(4450, "HolyPlus")))
                            ),
                        new State("Chaos",
                            new State("ChaosWait", new TimedTransition(200, "ChaosPlus")),
                            new State("ChaosPlus", Concat(MissionaryBeams(MissionaryDark, 0), new TimedTransition(3440, "ChaosCross"))),
                            new State("ChaosCross", Concat(MissionaryBeams(MissionaryDark, 45), new TimedTransition(3440, "ChaosPlus")))
                            )
                        ),
                    new State("Ending", new TimedTransition(400, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(MissionaryLight, MissionaryBeam(120, false))
            .Init(MissionaryDark, MissionaryBeam(160, true))
            .Init(PrincipalAnchor,
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition(Principal, 40, "Ending"),
                        new State("Idle"),
                        new State("Spin",
                            new State("Wake", new TimedTransition(4630, "Pick")),
                            new State("Pick", new RandomTransition(0, "ThrowX", "ThrowPlus")),
                            PrincipalSpin("X", true),
                            PrincipalSpin("Plus", false)
                            ),
                        new State("Close",
                            new State("Clear", new Order(20, PrincipalPortal, "Fade"), new TimedTransition(3220, "Ring")),
                            new State("Ring", new RandomTransition(0, "RingX", "RingPlus")),
                            new State("RingX", new ThrowAt(PrincipalPortal, ThrowAt.Ring(10, true)), new TimedTransition(18820, "Ring")),
                            new State("RingPlus", new ThrowAt(PrincipalPortal, ThrowAt.Ring(10, false)), new TimedTransition(18820, "Ring"))
                            )
                        ),
                    new State("Ending", new TimedTransition(3250, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(PrincipalPortal,
                new State(
                    new State("Life",
                        new ChangeSize(8, 100),
                        new EntityNotExistsTransition(PrincipalAnchor, 20, "Fade"),
                        new TimedTransition(16330, "Fade"),
                        new State("Born",
                            new EntityExistsTransition(PrincipalAnchor, 5, "Hold"),
                            new EntityNotExistsTransition(PrincipalAnchor, 5, "Grow")
                            ),
                        new State("Near",
                            new ShootToward(PrincipalAnchor, 20, count: 2, gap: 90, away: true, coolDown: 400),
                            new State("Hold"),
                            new State("Cw", new Revolve(PrincipalAnchor, 28.125)),
                            new State("Ccw", new Revolve(PrincipalAnchor, -28.125))
                            ),
                        new State("Far",
                            new State("Grow", new ConditionalEffect(ConditionEffectIndex.Stunned), new TimedTransition(810, "Fire")),
                            new State("Fire", new ShootToward(PrincipalAnchor, 20, count: 2, gap: 90, coolDown: 800))
                            )
                        ),
                    new State("Fade",
                        new Flash(0x777777, 0.25, 8),
                        new ConditionalEffect(ConditionEffectIndex.Stunned),
                        new ChangeSize(-8, 10),
                        new TimedTransition(2200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init(PrincipalBigPortal,
                new State(
                    new State("Rings",
                        new ChangeSize(11, 200),
                        new ShootTurning(20, 6, 60, 0, turn: 35, coolDown: 400),
                        new TimedTransition(20000, "Swell"),
                        new State("Drift", new Charge(0.002, 25, coolDown: 8000), new TimedTransition(8000, "Hold")),
                        new State("Hold")
                        ),
                    new State("Swell", new Flash(0xFF0000, 0.5, 4), new TimedTransition(2000, "Burst")),
                    new State("Burst", new Shoot(25, 24, 15, 1, fixedAngle: 172.5, coolDown: 99999), new TimedTransition(200, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            ;

        private const string Commissioner = "Beacon Guardian Floral Escape";
        private const string CommissionerAnchor = "Beacon Guardian Floral Escape Attack Anchor";
        private const string CommissionerPoint = "Beacon Guardian Floral Escape Teleport Point";
        private const string CommissionerDecoy = "Beacon Guardian Floral Escape Decoy";

        private static IStateChildren[] CommissionerGone()
        {
            return new IStateChildren[]
            {
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new SetStyle("Invisible")
            };
        }

        private static IStateChildren[] CommissionerWalls(bool second)
        {
            int[] ids = second ? new[] { 0, 1, 2, 3, 4, 5, 6 } : new[] { 0, 2, 4, 6 };
            int[] at = second ? new[] { 0, 200, 400, 800, 1000, 1200, 1400 } : new[] { 600, 1000, 1400, 1800 };
            var parts = new List<IStateChildren> { new SetStyle("Visible") };
            for (int i = 0; i < ids.Length; i++)
            {
                bool seven = i % 2 == 0;
                int offset = Math.Max(1, at[i]);
                parts.Add(new Shoot(16, seven ? 7 : 6, 20, ids[i], coolDownOffset: offset, coolDown: 99999));
                parts.Add(new Shoot(16, seven ? 3 : 2, 20, ids[i], angleOffset: 180, coolDownOffset: offset, coolDown: 99999));
            }
            return parts.ToArray();
        }

        private static IStateChildren[] CommissionerDiscs(int coolDown)
        {
            var parts = new List<IStateChildren>();
            for (int q = 0; q < 4; q++)
                parts.Add(new Shoot(20, 4, 15, 0, angleOffset: q * 90, coolDownOffset: 1, coolDown: coolDown));
            return parts.ToArray();
        }

        private const string Missionary = "Beacon Guardian Sanguine Forest";
        private const string MissionaryAnchor = "Beacon Guardian Sanguine Forest Attack Anchor";
        private const string MissionaryLight = "Beacon Guardian Sanguine Forest Light Beam";
        private const string MissionaryDark = "Beacon Guardian Sanguine Forest Dark Beam";

        private static State MissionaryOrbs(string name, string line, bool dark, string next)
        {
            string orb = dark ? "Beacon Guardian Sanguine Forest Dark Orb" : "Beacon Guardian Sanguine Forest Light Orb";
            int a = dark ? 5 : 0, b = dark ? 6 : 1;
            var walk = new List<IStateChildren>
            {
                new PatrolCorners(MissionaryAnchor, 5, 0.227, 6100),
                new EntityNotExistsTransition(orb, 30, next)
            };
            for (int side = 0; side < 4; side++)
            {
                walk.Add(new Shoot(20, 5, 10, a, fixedAngle: side * 90, coolDownOffset: 1, coolDown: 3240));
                walk.Add(new Shoot(20, 5, 10, b, fixedAngle: side * 90, coolDownOffset: 1620, coolDown: 3240));
            }
            var parts = new List<IStateChildren>
            {
                new Taunt(line),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new ThrowAt(orb, new[] { new[] { 2.75, 0.0 }, new[] { -2.75, 0.0 } }, 1000, 0xFFC600)
            };
            if (dark)
            {
                parts.Add(new State(name + "Throw", new Order(40, MissionaryAnchor, "Idle"), new TimedTransition(1400, name + "Half")));
                parts.Add(new State(name + "Half", new SetHpShare(0.5), new TimedTransition(220, name + "Walk")));
            }
            else parts.Add(new State(name + "Throw", new TimedTransition(1620, name + "Walk")));
            parts.Add(new State(name + "Walk", walk.ToArray()));
            return new State(name, parts.ToArray());
        }

        private static State MissionaryBurst(string name, string line, bool dark, string beams)
        {
            int volleys = dark ? 4 : 3, a = dark ? 5 : 0, b = dark ? 6 : 1;
            var stars = new IStateChildren[]
            {
                new Flash(0x00FF00, 0.25, 4),
                new State(name + "Open", new TimedTransition(200, name + "Shut")),
                new State(name + "Shut",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Shoot(20, 10, 36, a, coolDownOffset: 200, coolDown: 400),
                    new Shoot(20, 10, 36, b, angleOffset: dark ? 15 : 18, coolDownOffset: 200, coolDown: 400),
                    new TimedTransition(volleys * 400 + 20, dark ? "DarkChase" : "LightChase"))
            };
            return line == null
                ? new State(name, stars)
                : new State(name, Concat(stars, new Taunt(line), new Order(40, MissionaryAnchor, beams)));
        }

        private static State MissionaryChase(bool dark)
        {
            string k = dark ? "Dark" : "Light";
            int w = dark ? 7 : 2;
            var shots = new List<IStateChildren>();
            foreach (double side in dark ? new[] { 0.0, 90, -90 } : new[] { 0.0 })
            {
                shots.Add(new Shoot(14, 3, 15, w, angleOffset: side, coolDownOffset: 180, coolDown: 1010));
                shots.Add(new Shoot(14, 2, 15, w + 1, angleOffset: side, coolDownOffset: 180, coolDown: 1010));
                shots.Add(new Shoot(14, 1, projectileIndex: w + 2, angleOffset: side, coolDownOffset: 180, coolDown: 1010));
            }
            double slow = dark ? 0.317 : 0.272, fast = dark ? 0.407 : 0.362;
            var chase = new List<IStateChildren>
            {
                new TimedTransition(dark ? 7880 : 10880, k + "Stars"),
                new EntityNotExistsTransition(MissionaryAnchor, 12, k + "Grey"),
                new State(k + "Chase", new RandomTransition(0, k + "Slow", k + "Fast")),
                new State(k + "Slow", Concat(shots.ToArray(), new Prioritize(new Follow(slow, 14, 3), new Wander(0.1)))),
                new State(k + "Fast", Concat(shots.ToArray(), new Prioritize(new Follow(fast, 14, 3), new Wander(0.1))))
            };
            double back = dark ? 1.308 : 0.587;
            return new State(k + "Fight",
                new State(k + "Chasing", chase.ToArray()),
                MissionaryBurst(k + "Stars", null, dark, null),
                new State(k + "Grey",
                    new Flash(0x777777, 0.5, dark ? 4 : 8),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Protect(back, MissionaryAnchor, 40, 2, 2),
                    new State(k + "Back", new TimedTransition(2000, k + "Near")),
                    new State(k + "Near", new EntityExistsTransition(MissionaryAnchor, 2.5, k + "Stars"), new TimedTransition(2850, k + "Stars"))
                    ));
        }

        private static State MissionaryOrb(int count)
        {
            return new State(
                new State("Alive",
                    new MissionaryOrbit(Missionary, 6.95, 2.75, 1000, 0, count, 30, 200),
                    new EntityNotExistsTransition(Missionary, 30, "Gone"),
                    new State("Landed", new TimedTransition(200, "Shielded")),
                    new State("Shielded", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(3040, "Open")),
                    new State("Open")
                    ),
                new State("Gone", new Suicide())
                );
        }

        private static IStateChildren[] MissionaryBeams(string beam, double startDeg)
        {
            var beams = new List<IStateChildren> { new SpawnAt(beam, 0, 0) };
            for (int arm = 0; arm < 4; arm++)
            {
                double a = (startDeg + arm * 90) * Math.PI / 180;
                int sx = Math.Sign(Math.Round(Math.Cos(a), 6)), sy = Math.Sign(Math.Round(Math.Sin(a), 6));
                for (int r = 2; r <= 14; r += 2)
                    beams.Add(new SpawnAt(beam, r * sx, r * sy));
            }
            return beams.ToArray();
        }

        private static State MissionaryBeam(int damage, bool chaos)
        {
            var strike = chaos ? new EffectOnEntry(EffectType.ChaosRay, 1.0, 1.0, 0xFFFFFF) : new EffectOnEntry(EffectType.HolyBeam, 1.0);
            return new State(
                new BirthEffect(EffectType.CircleTelegraph, 1.4, 0.5),
                new State("Mark", new TimedTransition(1410, "Strike")),
                new State("Strike", strike, new HolyRay(1.0, damage, 0, 0xFAF691, true), new TimedTransition(1220, "Gone")),
                new State("Gone", new Suicide()));
        }

        private const string Colonel = "Beacon Guardian Carboniferous";
        private const string ColonelAnchor = "Beacon Guardian Carboniferous Attack Anchor";
        private const string ColonelSoldier = "Beacon Guardian Carboniferous Minion";
        private const string ColonelPoint = "Beacon Guardian Carboniferous Patrol Point";

        private static IStateChildren[] ColonelFile()
        {
            var file = new List<IStateChildren>();
            for (int k = 1; k <= 5; k++) file.Add(new SpawnAt(ColonelSoldier, 0, 1.2 * k));
            return file.ToArray();
        }

        private static IStateChildren[] ColonelFirstPhaseShots()
        {
            return new IStateChildren[]
            {
                new Shoot(10, 1, projectileIndex: 0, coolDownOffset: 1, coolDown: 200),
                new ShootAlongHeading(30, 4, 15, 1, 7.5, 600, coolDownOffset: 1),
                new ShootTurning(20, 10, 36, 2, turn: 18, coolDownOffset: 1, coolDown: 4000)
            };
        }

        private static IStateChildren[] ColonelLanding()
        {
            var file = new List<IStateChildren>();
            for (int k = 0; k < 5; k++) file.Add(new SpawnAt(ColonelSoldier, 0, 0));
            return file.ToArray();
        }

        private static IStateChildren[] ColonelGuardShots(int offset)
        {
            return new IStateChildren[]
            {
                new ShootToward(ColonelAnchor, 20, 1, 3, 9, away: true, coolDownOffset: offset, coolDown: 2040),
                new ShootToward(ColonelAnchor, 20, 1, 2, 9, away: true, coolDownOffset: offset + 1020, coolDown: 2040),
                new Shoot(9.5, 2, 8, 2, coolDownOffset: offset, coolDown: 1200)
            };
        }

        private const string Principal = "Beacon Guardian Runic Tundra";
        private const string PrincipalAnchor = "Beacon Guardian Runic Tundra Attack Anchor";
        private const string PrincipalPortal = "Beacon Guardian Runic Tundra Portal";
        private const string PrincipalBigPortal = "Beacon Guardian Runic Tundra Big Portal";

        private static State PrincipalSpin(string name, bool diagonal)
        {
            double cross = diagonal ? 45 : 0;
            return new State("Throw" + name,
                new ThrowAt(PrincipalPortal, ThrowAt.Ring(3, diagonal)),
                new State("Fly" + name, new TimedTransition(1420, "Still" + name)),
                new State("Still" + name,
                    new ShootTurning(20, 4, 90, startAngle: cross, coolDown: 400),
                    new TimedTransition(3200, "Turn" + name)),
                new State("Turn" + name, new RandomTransition(0, "Cw" + name, "Ccw" + name)),
                new State("Cw" + name,
                    new Order(10, PrincipalPortal, "Cw"),
                    new ShootTurning(20, 4, 90, startAngle: cross, coolDown: 99999),
                    new ShootTurning(20, 4, 90, startAngle: cross + 11.25, turn: 11.25, coolDown: 400),
                    new TimedTransition(12950, "Rest" + name)),
                new State("Ccw" + name,
                    new Order(10, PrincipalPortal, "Ccw"),
                    new ShootTurning(20, 4, 90, startAngle: cross, coolDown: 99999),
                    new ShootTurning(20, 4, 90, startAngle: cross - 11.25, turn: -11.25, coolDown: 400),
                    new TimedTransition(12950, "Rest" + name)),
                new State("Rest" + name, new TimedTransition(1390, "Pick")));
        }

        private static IStateChildren[] PrincipalFlash(bool later)
        {
            var parts = new List<IStateChildren> { new Flash(0xFFFFFF, 0.4, 4), new ConditionalEffect(ConditionEffectIndex.Armored) };
            if (later)
            {
                parts.Add(new Shoot(9, 4, 90, 1, angleOffset: 45, coolDown: 99999));
                parts.Add(new Wander(0.19));
            }
            return parts.ToArray();
        }

        private static IStateChildren[] PrincipalSummon(bool later)
        {
            var parts = new List<IStateChildren> { new ConditionalEffect(ConditionEffectIndex.Armored), new SpawnAt(PrincipalBigPortal, 0, 0) };
            if (later) parts.Add(new Wander(0.19));
            return parts.ToArray();
        }

        private static IStateChildren[] PrincipalCross()
        {
            return new IStateChildren[]
            {
                new Orbit(0.32, 4, 20, PrincipalAnchor, reverse: true),
                new Shoot(9, 4, 90, 1, angleOffset: 45, coolDown: 600),
                new EntityNotExistsTransition(PrincipalBigPortal, 40, "Flash")
            };
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
