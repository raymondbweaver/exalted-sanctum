#region
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;
#endregion

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ Shatters = () => Behav()
        #region restofmobs
            .Init("shtrs Stone Paladin",
                new State(
                    new State("Idle",
                        new Prioritize(
                            new Wander(0.8)
                            ),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Reproduce(densityMax: 4),
                        new PlayerWithinTransition(8, "Attacking")
                        ),
                    new State("Attacking",
                        new State("Bullet",
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 90, coolDownOffset: 0, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 100, coolDownOffset: 200, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 110, coolDownOffset: 400, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 120, coolDownOffset: 600, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 130, coolDownOffset: 800, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 140, coolDownOffset: 1000, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 150, coolDownOffset: 1200, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 160, coolDownOffset: 1400, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 170, coolDownOffset: 1600, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 180, coolDownOffset: 1800, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 180, coolDownOffset: 2000, shootAngle: 45),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 180, coolDownOffset: 0, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 170, coolDownOffset: 200, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 160, coolDownOffset: 400, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 150, coolDownOffset: 600, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 140, coolDownOffset: 800, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 130, coolDownOffset: 1000, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 120, coolDownOffset: 1200, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 110, coolDownOffset: 1400, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 100, coolDownOffset: 1600, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 90, coolDownOffset: 1800, shootAngle: 90),
                            new Shoot(1, 4, coolDown: 10000, fixedAngle: 90, coolDownOffset: 2000, shootAngle: 22.5),
                            new TimedTransition(2000, "Wait")
                            ),
                        new State("Wait",
                            new Follow(0.4, range: 2),
                            new Flash(0xff00ff00, 0.1, 20),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Bullet")
                            ),
                        new NoPlayerWithinTransition(13, "Idle")
                        )
                    ),
                ShattersMinionLoot(false, "2PaladinST2", "Royal Guard's Cuirass")
            )
            .Init("shtrs Stone Knight",
            new State(
                new State("Follow",
                        new Follow(0.63, 10, 5),
                        new PlayerWithinTransition(5, "Charge")
                    ),
                    new State("Charge",
                        new TimedTransition(2000, "Follow"),
                        new Charge(4, 5),
                        new Shoot(5, 2, 35, projectileIndex: 0, coolDown: 3000)
                        )
                    ),
                ShattersMinionLoot(false, "2PaladinST2", "Royal Guard's Cuirass")
            )
            .Init("shtrs Glassier Archmage",
            new State(
                    new StayBack(0.5, 5),
                new State("1st",
                    new Follow(0.8, range: 7),
                    new Shoot(20, projectileIndex: 2, count: 1, coolDown: 50),
                    new Shoot(20, projectileIndex: 1, count: 4, angleOffset: 10, coolDown: 2500),
                    new Shoot(35, projectileIndex: 0, count: 25, coolDown: 5000)
                    )
               ),
            ShattersMinionLoot(true, "WizardST2")
        )
            .Init("shtrs Ice Adept",
            new State(
                new State("Main",
                    new TimedTransition(5000, "Throw"),
                    new Follow(0.8, range: 1),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 100, predictive: 1),
                    new Shoot(10, 3, projectileIndex: 1, shootAngle: 10, coolDown: 4000, predictive: 1)
                ),
                new State("Throw",
                    new TossObject("shtrs Ice Portal", 5, coolDown: 8000, coolDownOffset: 7000, randomToss: false),
                    new TimedTransition(1000, "Main")
                )
                  ),
                ShattersMinionLoot(true, "WizardST2", "WizardST3", "Mantle of the Monarchy"))

            .Init("shtrs Fire Adept",
            new State(
                new State("Main",
                    new TimedTransition(5000, "Throw"),
                    new Follow(0.8, range: 1),
                    new Shoot(10, 1, projectileIndex: 0, coolDown: 100, predictive: 1),
                    new Shoot(10, 3, projectileIndex: 1, shootAngle: 10, coolDown: 4000, predictive: 1)
                ),
                new State("Throw",
                    new TossObject("shtrs Fire Portal", 5, coolDown: 8000, coolDownOffset: 7000, randomToss: true),
                    new TimedTransition(1000, "Main")
                )
                  ),
                ShattersMinionLoot(true, "WizardST1", "WizardST3", "Mantle of the Monarchy"))
        #endregion restofmobs
        #region generators
        #endregion generators
        #region portals
            .Init("shtrs Ice Portal",
                new State(
                    new State("Idle",
                        new TimedTransition(1000, "Spin")
                    ),
                    new State("Spin",
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 0, coolDown: 1200),
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 15, coolDown: 1200, coolDownOffset: 200),
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 30, coolDown: 1200, coolDownOffset: 400),
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 45, coolDown: 1200, coolDownOffset: 600),
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 60, coolDown: 1200, coolDownOffset: 800),
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 75, coolDown: 1200, coolDownOffset: 1000),
                            new TimedTransition(1200, "Pause")
                    ),
                    new State("Pause",
                       new TimedTransition(5000, "Idle")
                    )
                )
            )
            .Init("shtrs Fire Portal",
                new State(
                    new State("Idle",
                        new TimedTransition(1000, "Spin")
                    ),
                    new State("Spin",
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 0, coolDown: 1200),
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 15, coolDown: 1200, coolDownOffset: 200),
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 30, coolDown: 1200, coolDownOffset: 400),
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 45, coolDown: 1200, coolDownOffset: 600),
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 60, coolDown: 1200, coolDownOffset: 800),
                            new Shoot(0, projectileIndex: 0, count: 6, shootAngle: 60, fixedAngle: 75, coolDown: 1200, coolDownOffset: 1000),
                            new TimedTransition(1200, "Pause")
                    ),
                    new State("Pause",
                       new TimedTransition(5000, "Idle")
                    )
                )
            )
            .Init("shtrs Ice Shield",
                new State(
                    new HpLessTransition(.2, "Death"),
                    new State(
                        new Charge(0.6, 7, coolDown: 5000),
                        new Shoot(3, 6, 60, projectileIndex: 0, fixedAngle: 0, coolDown: 1200),
                        new Shoot(3, 6, 60, projectileIndex: 0, fixedAngle: 10, coolDown: 1200, coolDownOffset: 200),
                        new Shoot(3, 6, 60, projectileIndex: 0, fixedAngle: 20, coolDown: 1200, coolDownOffset: 400),
                        new Shoot(3, 6, 60, projectileIndex: 0, fixedAngle: 30, coolDown: 1200, coolDownOffset: 600),
                        new Shoot(3, 6, 60, projectileIndex: 0, fixedAngle: 40, coolDown: 1200, coolDownOffset: 800),
                        new Shoot(3, 6, 60, projectileIndex: 0, fixedAngle: 50, coolDown: 1200, coolDownOffset: 1000)
                    ),
                    new State("Death",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(13, 45, 8, projectileIndex: 1, fixedAngle: 1, coolDown: 10000),
                        new Timed(1000, new Suicide())
                    )
                )
            )
        #endregion portals
        #region 1stboss
        #endregion 1stboss
        #region blobomb
        #endregion blobomb
        #region 2ndboss
        #endregion 2ndboss
        #region birds

        #endregion birds
        #region 1stbosschest
            .Init("shtrs Loot Balloon Bridge",
                new State(
                    new State("Idle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(5000, "Bridge")
                    ),
                    new State("Bridge")
                ),
                SentinelLoot()
            )
        #endregion 1stbosschest
        #region 2ndbosschest
            .Init("shtrs Loot Balloon Mage",
                new State(
                    new State("Idle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(5000, "Mage")
                    ),
                    new State("Mage")
                ),
                ArchmageLoot()
            )
        #endregion 2ndbosschest
        #region BridgeStatues
            .Init("shtrs Bridge Obelisk E",
                new State(
                    new State("Idle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new EntityNotExistsTransition("Shtrs Bridge Closer4", 100, "TALK")
                        ),
                    new State("TALK",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("DO NOT WAKE THE BRIDGE GUARDIAN!"),
                        new TimedTransition(2000, "AFK")
                        ),
                    new State("AFK",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0x0000FF0C, 0.5, 4),
                            new TimedTransition(2500, "Shoot")
                        ),
                    new State("Shoot",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 1000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 1200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 1400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 1600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 1800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 2000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 2200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 2400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 2600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 2800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 3000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 3200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 3400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 3600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 3800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 4000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 4200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 4400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 4600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 4800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 5000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 5200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 5400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 5600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 5800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 6000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 6200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 6400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 6600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 6800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 7000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 7200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 7400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 7600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 7800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 8000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 8200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 8400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 8600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 8800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 9000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 9200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 9400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 9600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 9800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 10000),
                            new TimedTransition(10000, "Pause")
                        ),
                    new State("Pause",
                        new TimedTransition(7000, "Shoot")
                        )
                    )
            )
            .Init("shtrs Bridge Obelisk F",
                new State(
                    new State("Idle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new EntityNotExistsTransition("Shtrs Bridge Closer4", 100, "JustKillMe")
                        ),
                    new State("JustKillMe",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(2000, "AFK")
                        ),
                    new State("AFK",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new Flash(0x0000FF0C, 0.5, 4),
                            new TimedTransition(2500, "Shoot")
                        ),
                    new State("Shoot",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 1000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 1200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 1400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 1600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 1800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 2000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 2200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 2400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 2600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 2800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 3000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 3200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 3400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 3600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 3800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 4000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 4200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 4400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 4600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 4800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 5000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 5200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 5400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 5600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 5800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 6000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 6200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 6400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 6600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 6800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 7000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 7200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 7400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 7600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 7800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 8000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 8200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 8400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 8600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 8800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 9000),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 9200),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 9400),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 9600),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 9800),
                            new Shoot(0, projectileIndex: 0, count: 4, shootAngle: 90, fixedAngle: 45, coolDown: 10000, coolDownOffset: 10000),
                            new TimedTransition(10000, "Pause")
                        ),
                    new State("Pause",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new TimedTransition(7000, "Shoot")
                        )
                    )
            )
        #endregion BridgeStatues
        #region SomeMobs
            .Init("shtrs Titanum",
                new State(
                    new State("Wait",
                        new PlayerWithinTransition(5, "spawn")
                            ),
                    new State("spawn",
                        new ShattersByWorld(new Spawn("shtrs Stone Knight", maxChildren: 1, initialSpawn: 1, coolDown: 5000), new Spawn("shtrs Legacy Stone Knight", maxChildren: 1, initialSpawn: 1, coolDown: 5000)),
                        new Spawn("shtrs Stone Mage", maxChildren: 1, initialSpawn: 1, coolDown: 7500)
                        )
                    )
            )
            .Init("shtrs Paladin Obelisk",
                new State(
                    new State("Wait",
                        new PlayerWithinTransition(5, "spawn")
                            ),
                    new State("spawn",
                        new Spawn("shtrs Stone Paladin", maxChildren: 1, initialSpawn: 1, coolDown: 7500)
                        )
                    )
            )
            .Init("shtrs Ice Mage",
                new State(
                    new State("Wait",
                        new PlayerWithinTransition(5, "fire")
                            ),
                    new State("fire",
                        new Follow(0.5, range: 1),
                        new Shoot(10, 5, 10, projectileIndex: 0, coolDown: 1500),
                        new TimedTransition(15000, "Spawn")
                        ),
                    new State("Spawn",
                        new Spawn("shtrs Ice Shield", maxChildren: 1, initialSpawn: 1, coolDown: 750000000),
                        new TimedTransition(25, "fire")
                        )
                    ),
                ShattersMinionLoot(true, "WizardST2", "WizardST3")
            )
            .Init("shtrs Archmage of Flame",
            new State(
                new State("wait",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new PlayerWithinTransition(7, "Follow")
                    ),
                new State("Follow",
                    new Follow(1, range: 1),
                    new TimedTransition(5000, "Throw")
                    ),
                new State("Throw",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TossObject("shtrs Firebomb", 1, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 2, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 3, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 4, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 5, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 6, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 6, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 5, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 4, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 3, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 2, randomToss: true, coolDown: 5000),
                    new TossObject("shtrs Firebomb", 1, randomToss: true, coolDown: 5000),
                    new TimedTransition(4000, "Fire")
                    ),
                new State("Fire",
                    new Shoot(0, projectileIndex: 0, count: 1, shootAngle: 45, fixedAngle: 45, coolDown: 1, coolDownOffset: 0),
                    new Shoot(0, projectileIndex: 0, count: 1, shootAngle: 90, fixedAngle: 90, coolDown: 1, coolDownOffset: 0),
                    new Shoot(0, projectileIndex: 0, count: 1, shootAngle: 135, fixedAngle: 135, coolDown: 1, coolDownOffset: 0),
                    new Shoot(0, projectileIndex: 0, count: 1, shootAngle: 180, fixedAngle: 180, coolDown: 1, coolDownOffset: 0),
                    new Shoot(0, projectileIndex: 0, count: 1, shootAngle: 225, fixedAngle: 225, coolDown: 1, coolDownOffset: 0),
                    new Shoot(0, projectileIndex: 0, count: 1, shootAngle: 270, fixedAngle: 270, coolDown: 1, coolDownOffset: 0),
                    new Shoot(0, projectileIndex: 0, count: 1, shootAngle: 315, fixedAngle: 315, coolDown: 1, coolDownOffset: 0),
                    new Shoot(0, projectileIndex: 0, count: 1, shootAngle: 360, fixedAngle: 360, coolDown: 1, coolDownOffset: 0),
                    new TimedTransition(5000, "wait")
                    )
                ),
                ShattersMinionLoot(true, "WizardST1")
            )

            .Init("shtrs Firebomb",
                new State(
                    new State("Idle",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(2000, "Explode")
                        ),
                    new State("Explode",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Shoot(100, projectileIndex: 0, count: 8),
                        new Suicide()
                        )
                    )
            )

            .Init("shtrs Fire Mage",
                new State(
                    new State("Wait",
                        new PlayerWithinTransition(5, "fire")
                            ),
                    new State("fire",
                        new Follow(0.5, range: 1),
                        new Shoot(10, 5, 10, projectileIndex: 0, coolDown: 1500),
                        new TimedTransition(10000, "nothing")
                            ),
                    new State("nothing",
                        new TimedTransition(1000, "fire")
                        )
                    ),
                ShattersMinionLoot(true, "WizardST1", "WizardST3")
            )
            .Init("shtrs Stone Mage",
                new State(
                    new State("Wait",
                        new PlayerWithinTransition(5, "fire")
                            ),
                    new State("fire",
                        new Follow(0.5, range: 1),
                        new Shoot(10, 2, 10, projectileIndex: 1, coolDown: 200),
                        new TimedTransition(10000, "invulnerable")
                            ),
                    new State("invulnerable",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(10, 2, 10, projectileIndex: 0, coolDown: 200),
                        new TimedTransition(3000, "fire")
                        )
                    ),
                ShattersMinionLoot(false, "2PaladinST3", "Mantle of the Monarchy")
            )
        #endregion SomeMobs
        #region WOODENGATESSWITCHESBRIDGES
            .Init("shtrs Wooden Gate 3",
                new State(
                    new State("Despawn",
                        new Decay(0)
                        )
                    )
            )
            .Init("shtrs Wooden Gate",
                new State(
                    new State("Idle",
                        new EntityNotExistsTransition("shtrs Abandoned Switch 1", 10, "Despawn")
                        ),
                    new State("Despawn",
                        new Decay(0)
                        )
                    )
            )
            .Init("shtrs Wooden Gate 2",
                new State(
                    new State("Idle",
                        new EntityNotExistsTransition("shtrs Abandoned Switch 2", 120, "Despawn")
                        ),
                    new State("Despawn",
                        new Decay(0)
                        )
                    )
            )
        .Init("shtrs Bridge Closer",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true)
                    ),
                new State("Closer",
                    new ChangeGroundOnDeath(new[] { "shtrs Bridge" }, new[] { "shtrs Pure Evil" },
                        1),
                    new Suicide()
                    ),
                new State("TwilightClose",
                    new ChangeGroundOnDeath(new[] { "shtrs Shattered Floor", "shtrs Disaster Floor" }, new[] { "shtrs Pure Evil" },
                        1),
                    new Suicide()

                    )
                )
            )
        .Init("shtrs Bridge Closer2",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true)
                    ),
                new State("Closer",
                    new ChangeGroundOnDeath(new[] { "shtrs Bridge" }, new[] { "shtrs Pure Evil" },
                        1),
                    new Suicide()
                    ),
                new State("TwilightClose",
                    new ChangeGroundOnDeath(new[] { "shtrs Shattered Floor", "shtrs Disaster Floor" }, new[] { "shtrs Pure Evil" },
                        1),
                    new Suicide()

                    )
                )
            )
        .Init("shtrs Bridge Closer3",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true)
                    ),
                new State("Closer",
                    new ChangeGroundOnDeath(new[] { "shtrs Bridge" }, new[] { "shtrs Pure Evil" },
                        1),
                    new Suicide()
                    ),
                new State("TwilightClose",
                    new ChangeGroundOnDeath(new[] { "shtrs Shattered Floor", "shtrs Disaster Floor" }, new[] { "shtrs Pure Evil" },
                        1),
                    new Suicide()

                    )
                )
            )
        .Init("shtrs Bridge Closer4",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true)
                    ),
                new State("Closer",
                    new ChangeGroundOnDeath(new[] { "shtrs Bridge" }, new[] { "shtrs Pure Evil" },
                        1),
                    new Suicide()
                    ),
                new State("TwilightClose",
                    new ChangeGroundOnDeath(new[] { "shtrs Shattered Floor", "shtrs Disaster Floor" }, new[] { "shtrs Pure Evil" },
                        1),
                    new Suicide()

                    )
                )
            )
        .Init("shtrs Spawn Bridge",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new EntityNotExistsTransition("shtrs Legacy Bridge Sentinel", 10, "Open")
                    ),
                new State("Open",
                    new ChangeGroundOnDeath(new[] { "shtrs Pure Evil" }, new[] { "shtrs Bridge" },
                        1),
                    new Suicide()
                    )
                )
            )
        .Init("shtrs Spawn Bridge 2",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new EntityNotExistsTransition("shtrs Abandoned Switch 3", 500, "Open")
                    ),
                new State("Open",
                    new ChangeGroundOnDeath(new[] { "shtrs Pure Evil" }, new[] { "shtrs Shattered Floor" },
                        1),
                    new Suicide()
                    ),
                new State("CloseBridge2",
                    new ChangeGroundOnDeath(new[] { "shtrs Shattered Floor" }, new[] { "shtrs Pure Evil" },
                        1),
                    new Suicide()
                    )
                )
            )
        .Init("shtrs Spawn Bridge 3",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new EntitiesNotExistsTransition(500, "Open", "shtrs Twilight Archmage", "shtrs Legacy Twilight Archmage")
                    ),
                new State("Open",
                    new ChangeGroundOnDeath(new[] { "shtrs Pure Evil" }, new[] { "shtrs Shattered Floor" },
                        1),
                    new Suicide()
                    )
                )
            )
        .Init("shtrs Spawn Bridge 5",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new EntityNotExistsTransition("shtrs Royal Guardian L", 100, "Open")
                    ),
                new State("Open",
                    new ChangeGroundOnDeath(new[] { "Dark Cobblestone" }, new[] { "Hot Lava" },
                        1),
                    new Suicide()
                    )
                )
            )
        #endregion WOODENGATESSWITCHESBRIDGES
        #region 3rdboss
            .Init("shtrs Royal Guardian J",
                new State(
                    new State("shoot",
                        new Orbit(0.5, 3.5, 5, "shtrs Legacy The Forgotten King"),
                        new Shoot(15, 8, projectileIndex: 0)
                        )
                    )
            )
            .Init("shtrs Royal Guardian L",
                new State(
                    new State("1st",
                        new Follow(1, 8, 5),
                        new Shoot(15, 20, projectileIndex: 0),
                        new TimedTransition(1000, "2nd")
                        ),
                    new State("2nd",
                        new Follow(1, 8, 5),
                        new Shoot(10, projectileIndex: 1),
                        new TimedTransition(1000, "3rd")
                        ),
                    new State("3rd",
                        new Follow(1, 8, 5),
                        new Shoot(10, projectileIndex: 1),
                        new TimedTransition(1000, "1st")
                        )
                    )
            )
            .Init("shtrs Green Crystal",
                new State(
                    new State("orbit",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Orbit(1.0, 2, 5, "shtrs Legacy The Forgotten King"),
                        new TimedTransition(8000, "dafuq")
                        ),
                    new State("dafuq",
                        new Follow(0.8),
                        new Heal(1000, "idkanymore", coolDown: 2000)
                        )
                    )
            )
            .Init("shtrs Yellow Crystal",
                new State(
                    new State("orbit",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Orbit(1.0, 2, 5, "shtrs Legacy The Forgotten King"),
                        new TimedTransition(8000, "shoot")
                        ),
                    new State("shoot",
                        new Follow(0.8),
                        new Shoot(5, 4, 4, projectileIndex: 0)
                        )
                    )
            )
            .Init("shtrs Red Crystal",
                new State(
                    new State("orbit",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Orbit(1.0, 2, 5, "shtrs Legacy The Forgotten King"),
                        new TimedTransition(8000, "dafuq")
                        ),
                    new State("dafuq",
                        new Follow(0.8),
                        new TimedTransition(15000, "ThrowPortal")
                        ),
                    new State("ThrowPortal",
                        new TossObject("shtrs Fire Portal", 5, coolDown: 8000, coolDownOffset: 7000, randomToss: false),
                        new TimedTransition(25, "dafuq")
                        )
                    )
            )
            .Init("shtrs Blue Crystal",
                new State(
                    new State("orbit",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Orbit(1.0, 2, 5, "shtrs Legacy The Forgotten King"),
                        new TimedTransition(8000, "dafuq")
                        ),
                    new State("dafuq",
                        new Follow(0.8),
                        new TimedTransition(15000, "ThrowPortal")
                        ),
                    new State("ThrowPortal",
                        new TossObject("shtrs Ice Portal", 5, coolDown: 8000, coolDownOffset: 7000, randomToss: false),
                        new TimedTransition(25, "dafuq")
                        )
                    )
            )
        #endregion 3rdboss
        #region 3rdbosschest
            .Init("shtrs Loot Balloon King",
                new State(
                    new State("Idle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(5000, "Crown")
                    ),
                    new State("Crown")
                ),
                KingLoot()
            )
        #endregion 3rdbosschest
        #region NotInUse
        #endregion NotInUse
        #region MISC
        .Init("shtrs Chest Spawner 1",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new EntitiesNotExistsTransition(500, "Open", "shtrs Bridge Sentinel", "shtrs Legacy Bridge Sentinel")
                    ),
                new State("Open",
                    new TransformOnDeath("shtrs Loot Balloon Bridge"),
                    new Suicide()
                    )
                )
            )
        .Init("shtrs Chest Spawner 2",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new EntitiesNotExistsTransition(500, "Open", "shtrs Twilight Archmage", "shtrs Legacy Twilight Archmage")
                    ),
                new State("Open",
                    new TransformOnDeath("shtrs Loot Balloon Mage"),
                    new Suicide()
                    )
                )
            )
        .Init("shtrs Chest Spawner 3",
            new State(
                new State("Idle",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new EntitiesNotExistsTransition(30, "Open", "shtrs Legacy The Cursed Crown", "shtrs Legacy The Forgotten King")
                    ),
                new State("Open",
                    new TransformOnDeath("shtrs Loot Balloon King"),
                    new Suicide()
                    )
                )
            )
        #endregion MISC
            ;

        private static ILootDef[] KingLoot()
        {
            return new ILootDef[]
            {
                new MostDamagers(1,
                    new ItemLoot("Greater Potion of Life", 1)
                    ),
                new GuaranteedLoot(1, 0.1, 0.2, new OneTierLoot(6, ItemType.Ability)),
                new GuaranteedLoot(1, 0.1, 0.25, new OneTierLoot(14, ItemType.Weapon)),
                new GuaranteedLoot(1, 0.1, 0.25, new OneTierLoot(14, ItemType.Armor)),
                new GuaranteedLoot(1, 0.1, 0.2, new OneTierLoot(7, ItemType.Ring)),
                new Threshold(0.01,
                    new ItemLoot("Greater Potion of Vitality", 1),
                    new ItemLoot("Greater Potion of Life", 0.25),
                    new ItemLoot("Greater Potion of Vitality", 0.25),
                    new ItemLoot("Ancient Schematic x1", 0.02),
                    new ItemLoot("Sword Rune", 0.05),
                    new ItemLoot("Large Crown Cloth", 0.02),
                    new ItemLoot("Small Crown Cloth", 0.02),
                    new ItemLoot("Blueprint_151", 0.02),
                    new ItemLoot("Blueprint_150", 0.02),
                    new ItemLoot("Blueprint_157", 0.02),
                    new ItemLoot("Blueprint_159", 0.02),
                    new ItemLoot("Blueprint_99", 0.02),
                    new ItemLoot("Royal Void Cat Pet Stone", 0.002)
                    ),
                new Threshold(0.01,
                    new ItemLoot("The Forgotten Crown", 0.3),
                    new ItemLoot("Warmonger", 0.3),
                    new ItemLoot("Peacekeeper", 0.3),
                    new ItemLoot("Noble Mandolin", 0.3)
                    )
            };
        }

        private static ILootDef[] ArchmageLoot()
        {
            return new ILootDef[]
            {
                new GuaranteedLoot(5, 0.1, 0,
                    new ItemLoot("Greater Potion of Mana", 1),
                    new ItemLoot("Greater Potion of Wisdom", 1)
                    ),
                new Threshold(0.01,
                    new TierLoot(12, ItemType.Weapon, 1),
                    new TierLoot(6, ItemType.Ability, 1),
                    new TierLoot(6, ItemType.Ring, 1),
                    new TierLoot(13, ItemType.Weapon, 1),
                    new TierLoot(13, ItemType.Armor, 1),
                    new TierLoot(14, ItemType.Armor, 0.25),
                    new ItemLoot("Schematic x1", 0.02),
                    new ItemLoot("Sword Rune", 0.05),
                    new ItemLoot("Large Twilight Cloth", 0.02),
                    new ItemLoot("Small Twilight Cloth", 0.02),
                    new ItemLoot("Blueprint_152", 0.02),
                    new ItemLoot("Blueprint_149", 0.02),
                    new ItemLoot("Blueprint_154", 0.02),
                    new ItemLoot("Blueprint_156", 0.02),
                    new ItemLoot("Blueprint_85", 0.02),
                    new ItemLoot("Shadow Stormbird Pet Stone", 0.002)
                    ),
                new Threshold(0.01,
                    new ItemLoot("The Twilight Gemstone", 0.30),
                    new ItemLoot("Dusky Catalyst", 0.3),
                    new ItemLoot("Primal Arcana", 0.3),
                    new ItemLoot("Polarity Poison", 0.3)
                    )
            };
        }

        private static ILootDef[] SentinelLoot()
        {
            return new ILootDef[]
            {
                new GuaranteedLoot(5, 0.1, 0,
                    new ItemLoot("Greater Potion of Attack", 1),
                    new ItemLoot("Greater Potion of Defense", 1)
                    ),
                new Threshold(0.01,
                    new TierLoot(11, ItemType.Weapon, 1),
                    new TierLoot(12, ItemType.Weapon, 1),
                    new TierLoot(6, ItemType.Ability, 1),
                    new TierLoot(12, ItemType.Armor, 1),
                    new TierLoot(6, ItemType.Ring, 1),
                    new ItemLoot("Schematic x1", 0.02),
                    new ItemLoot("Sword Rune", 0.05),
                    new ItemLoot("Large Sentinel Cloth", 0.02),
                    new ItemLoot("Small Sentinel Cloth", 0.02),
                    new ItemLoot("Blueprint_153", 0.02),
                    new ItemLoot("Blueprint_148", 0.02),
                    new ItemLoot("Blueprint_155", 0.02),
                    new ItemLoot("Blueprint_158", 0.02),
                    new ItemLoot("Blueprint_79", 0.02),
                    new ItemLoot("Sentinel Watchdog Pet Stone", 0.002)
                    ),
                new Threshold(0.01,
                    new ItemLoot("Bracer of the Guardian", 0.3),
                    new ItemLoot("Valor", 0.3),
                    new ItemLoot("Vanguard's Visage", 0.3),
                    new ItemLoot("Sentinel's Sidearm", 0.3)
                    )
            };
        }

        private static ILootDef[] ShattersMinionLoot(bool mage, params string[] rare)
        {
            var first = mage
                ? new ILootDef[] { new ItemLoot("Greater Health Potion", 0.1), new ItemLoot("Greater Magic Potion", 0.1) }
                : new ILootDef[] { new ItemLoot("Herbal Tincture", 0.02) };
            var loot = new ILootDef[first.Length + rare.Length];
            first.CopyTo(loot, 0);
            for (var i = 0; i < rare.Length; i++)
                loot[first.Length + i] = new ItemLoot(rare[i], 0.005);
            return new ILootDef[] { new Threshold(0.01, loot) };
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
