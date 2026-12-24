using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static Shoot Zedshot(double middle)
        {
            return new Shoot(20, 11, 7, 1, fixedAngle: middle, coolDown: 999999);
        }

        private _ Events = () => Behav()
        #region Custom Events

        #endregion

        #region Skull Shrine

            .Init("New Skull Shrine",
                new State(
                    new Shoot(25, 9, 10, predictive: 1),
                    new Spawn("New Red Flaming Skull", 8, coolDown: 5000),
                    new Spawn("New Blue Flaming Skull", 10, coolDown: 1000),
                    new Reproduce("New Red Flaming Skull", 10, 8, 5000),
                    new Reproduce("New Blue Flaming Skull", 10, 10, 1000)
                    ),
                new TierLoot(3, ItemType.Ring, 0.2),
                new TierLoot(7, ItemType.Armor, 0.2),
                new TierLoot(8, ItemType.Weapon, 0.2),
                new TierLoot(4, ItemType.Ability, 0.1),
                new TierLoot(8, ItemType.Armor, 0.1),
                new TierLoot(4, ItemType.Ring, 0.05),
                new TierLoot(9, ItemType.Armor, 0.03),
                new TierLoot(5, ItemType.Ability, 0.03),
                new TierLoot(9, ItemType.Weapon, 0.03),
                new TierLoot(10, ItemType.Armor, 0.02),
                new TierLoot(10, ItemType.Weapon, 0.02),
                new TierLoot(11, ItemType.Armor, 0.01),
                new TierLoot(11, ItemType.Weapon, 0.01),
                new TierLoot(5, ItemType.Ring, 0.01),
                new Threshold(0.0001,
                    new ItemLoot("Orb of Conflict", 0.01),
                    new ItemLoot("Potion of Dexterity", 0.5),
                    new ItemLoot("Potion of Attack", 0.5)
                )
            )
            .Init("New Red Flaming Skull",
                new State(
                    new Prioritize(
                        new Wander(.6),
                        new Follow(.6, 20, 3)
                       ),
                    new Shoot(15, 2, 5, 0, predictive: 1, coolDown: 750),
                    new EntityNotExistsTransition("New Skull Shrine", 500, "Go away"),
                        new State("Go away",
                            new TimedTransition(2000, "I AM OUT")
                        ),
                        new State("I AM OUT",
                              new Suicide()
                        )
                    )
                 )
            .Init("New Blue Flaming Skull",
                new State(
                    new Prioritize(
                        new Orbit(1, 20, target: "New Skull Shrine", radiusVariance: 0.5),
                        new Wander(.6)
                        ),
                    new Shoot(15, 2, 5, 0, predictive: 1, coolDown: 750),
                    new EntityNotExistsTransition("New Skull Shrine", 500, "Go away"),
                        new State("Go away",
                            new TimedTransition(2000, "I AM OUT")
                        ),
                        new State("I AM OUT",
                              new Suicide()
                        )
                    )
                 )
        #endregion

        #region Hermit God

            .Init("Hermit God",
                new State(
                    new State("invis",
                        new SetAltTexture(3),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new InvisiToss("Hermit Minion", 9, 0, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 45, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 90, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 135, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 180, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 225, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 270, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 315, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 15, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 30, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 90, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 120, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 150, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 180, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 210, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 240, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 50, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 100, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 150, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 200, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 250, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit Minion", 9, 300, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit God Tentacle", 5, 45, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit God Tentacle", 5, 90, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit God Tentacle", 5, 135, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit God Tentacle", 5, 180, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit God Tentacle", 5, 225, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit God Tentacle", 5, 270, 90000001, coolDownOffset: 0),
                        new InvisiToss("Hermit God Tentacle", 5, 315, 90000001, coolDownOffset: 0),

                        new TimedTransition(1000, "check")
                        ),
                    new State("check",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new EntityNotExistsTransition("Hermit God Tentacle", 20, "active")
                        ),
                    new State("active",
                        new SetAltTexture(2),
                        new TimedTransition(500, "active2")
                        ),
                    new State("active2",
                        new SetAltTexture(0),
                        new Shoot(25, 3, 10, 0, coolDown: 200),
                        new Wander(.2),
                        new TossObject("Whirlpool", 6, 0, 90000001, 100),
                        new TossObject("Whirlpool", 6, 45, 90000001, 100),
                        new TossObject("Whirlpool", 6, 90, 90000001, 100),
                        new TossObject("Whirlpool", 6, 135, 90000001, 100),
                        new TossObject("Whirlpool", 6, 180, 90000001, 100),
                        new TossObject("Whirlpool", 6, 225, 90000001, 100),
                        new TossObject("Whirlpool", 6, 270, 90000001, 100),
                        new TossObject("Whirlpool", 6, 315, 90000001, 100),
                        new TimedTransition(20000, "rage")
                        ),
                    new State("rage",
                        new SetAltTexture(4),
                        new Order(20, "Whirlpool", "despawn"),
                        new Flash(0xfFF0000, .8, 9000001),
                        new Shoot(25, 8, projectileIndex: 1, coolDown: 2000),
                        new Shoot(25, 20, projectileIndex: 2, coolDown: 3000, coolDownOffset: 5000),
                        new TimedTransition(17000, "invis")
                        )
                     ),
                    new Threshold(0.0001,
                    new ItemLoot("Potion of Dexterity", 0.99),
                    new ItemLoot("Potion of Vitality", 0.99)
                )
                    )
            .Init("Whirlpool",
                new State(
                    new State("active",
                        new Shoot(25, 8, projectileIndex: 0, coolDown: 1000),
                        new Orbit(.5, 4, target: "Hermit God", radiusVariance: 0),
                        new EntityNotExistsTransition("Hermit God", 20, "despawn")
                        ),
                    new State("despawn",
                        new Suicide()
                        )
                    )
            )
            .Init("Hermit God Tentacle",
                new State(
                    new Prioritize(
                        new Orbit(.5, 5, target: "Hermit God", radiusVariance: 0.5),
                        new Follow(0.85, range: 1, duration: 2000, coolDown: 0)
                        ),
                    new Shoot(4, 8, projectileIndex: 0, coolDown: 1000)
                    )
            )
            .Init("Hermit Minion",
                new State(
                    new Prioritize(
                        new Wander(.5),
                        new Follow(0.85, 3, 1, 2000, 0)
                        ),
                    new Shoot(5, 1, 1, 1, coolDown: 2300),
                    new Shoot(5, 3, 1, 0, coolDown: 1000)
                    )
            )
            .Init("Hermit God Drop",
                new State(
                    new State(
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new EntityNotExistsTransition("Hermit God", 10, "despawn")
                        ),
                    new State("despawn",
                        new Suicide()
                        )
                    ),
                new Threshold(0.0001,
                    new ItemLoot("Potion of Dexterity", 0.99),
                    new ItemLoot("Helm of the Juggernaut", 0.01),
                    new ItemLoot("Potion of Vitality", 0.99)
                )
            )
        #endregion

        #region Pentaract

            .Init("New Pentaract",
                new State(
                    new PentaractHeart("New Pentaract Tower", "New Pentaract Tower Corpse")
                    )
            )
            .Init("New Pentaract Tower",
                new State(
                    new PassDamageOnDeath("New Pentaract", 30),
                    new State("Up",
                        new EntityNotExistsTransition("New Pentaract", 30, "Orphan"),
                        new Spawn("New Pentaract Eye", 5, 1.0, refill: 5000),
                        new Grenade(4, 130, 8, coolDown: 5000, flightMs: 1600, effect: ConditionEffectIndex.Slowed, effectMs: 3000),
                        new State("Whole",
                            new HpLessTransition(0.5, "Half")
                            ),
                        new State("Half",
                            new Flash(0x0000FF, 1.0, 3),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(3000, "Shields")
                            ),
                        new State("Shields",
                            new ShootTurning(15, 3, 120, 0, startAngle: 0, turn: 60, coolDown: 600),
                            new HpLessTransition(0.2, "Low")
                            ),
                        new State("Low",
                            new Flash(0xFF0000, 0.6, 5000),
                            new ShootTurning(15, 3, 120, 0, startAngle: 0, turn: 60, coolDown: 600)
                            )
                        ),
                    new State("Orphan",
                        new Suicide()
                        )
                    )
            )
            .Init("New Pentaract Eye",
                new State(
                    new Swirl(0.9, 3, 12),
                    new Shoot(12, 1, projectileIndex: 0, coolDown: 400)
                    )
            )
        #endregion

        #region Grand Sphinx

            .Init("New Grand Sphinx",
                    new State(
                        new Spawn("New Horrid Reaper", 4, 1, coolDown: 999999),
                        new Wander(0.0005),
                        new StayCloseToSpawn(0.5, 8),
                        new State("Waiting",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new PlayerWithinTransition(11, "Wake")
                        ),
                        new State("Wake",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0xff00ff00, 0.2, 10),
                            new TimedTransition(2000, "Fireballs")
                        ),
                        new State("Fireballs",
                            new Mega2AHpOnce(0.2, "Last"),
                            new Shoot(15, 3, 30, 0, coolDown: 600),
                            new Shoot(15, 3, 120, 0, coolDown: 600, coolDownOffset: 400),
                            new TimedTransition(7000, "ToZedshot")
                        ),
                        new State("ToZedshot",
                            new Taunt("You hide like cowards... but you can't hide from this!"),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0xff00ff00, 0.2, 15),
                            new TimedTransition(3000, "Zedshot")
                        ),
                        new State("Zedshot",
                            new State("Z1", Zedshot(40), Zedshot(220), new TimedTransition(1000, "Z2")),
                            new State("Z2", Zedshot(80), Zedshot(260), new TimedTransition(1000, "Z3")),
                            new State("Z3", Zedshot(120), Zedshot(320), new TimedTransition(1000, "Z4")),
                            new State("Z4", Zedshot(160), Zedshot(0), new TimedTransition(1000, "Z5")),
                            new State("Z5", Zedshot(200), Zedshot(40), new TimedTransition(1000, "Z6")),
                            new State("Z6", Zedshot(40), Zedshot(220), new TimedTransition(1000, "Z7")),
                            new State("Z7", Zedshot(80), Zedshot(260), new TimedTransition(1000, "Z8")),
                            new State("Z8", Zedshot(120), Zedshot(320), new TimedTransition(1000, "ToHellfire"))
                        ),
                        new State("ToHellfire",
                            Zedshot(160), Zedshot(0),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0xff00ff00, 0.2, 15),
                            new TimedTransition(3000, "Hellfire")
                        ),
                        new State("Hellfire",
                            new Mega2AHpOnce(0.2, "Last"),
                            new Shoot(15, 2, 6, 2, coolDown: 3000),
                            new Shoot(15, 2, 6, 2, coolDown: 3000, coolDownOffset: 600),
                            new Shoot(15, 2, 6, 2, coolDown: 3000, coolDownOffset: 1600),
                            new Shoot(15, 2, 6, 2, coolDown: 3000, coolDownOffset: 2000),
                            new Shoot(15, 9, 40, 2, fixedAngle: 20, coolDown: 3000, coolDownOffset: 1000),
                            new Shoot(15, 8, 6, 2, coolDown: 3000, coolDownOffset: 2600),
                            new TimedTransition(7700, "ToFireballs")
                        ),
                        new State("ToFireballs",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0xff00ff00, 0.2, 10),
                            new TimedTransition(2000, "Fireballs")
                        ),
                        new State("Last",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0xff00ff00, 0.2, 15),
                            new TimedTransition(3000, "Fireballs")
                        )
                    ),
                    new Threshold(0.0001,
                        new ItemLoot("Potion of Vitality", 1),
                        new ItemLoot("Potion of Wisdom", 1)
                    ),
                    new Threshold(0.0001,
                        new ItemLoot("Helm of the Juggernaut", 0.01)
                        )
                    )
                .Init("New Horrid Reaper",
                    new State(
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new StayCloseToSpawn(0.5, 15),
                        new Wander(0.5),
                        new State("Fight",
                            new EntityNotExistsTransition("New Grand Sphinx", 100, "Leaving"),
                            new State("Rings",
                                new Shoot(15, 6, 60, 0, fixedAngle: 60, coolDown: 600),
                                new TimedTransition(6900, "Fire")
                            ),
                            new State("Fire",
                                new Shoot(15, 1, projectileIndex: 1, coolDown: 600, coolDownOffset: 380),
                                new TimedTransition(4300, "Black")
                            ),
                            new State("Black",
                                new Shoot(15, 1, projectileIndex: 0, coolDown: 400, coolDownOffset: 540),
                                new TimedTransition(3100, "Quiet")
                            ),
                            new State("Quiet",
                                new TimedTransition(3700, "Rings")
                            )
                        ),
                        new State("Leaving",
                            new TimedTransition(1700, "Gone")
                        ),
                        new State("Gone",
                            new Suicide()
                        )
                    )
                 )
        #endregion

        #region Lord of the Lost Lands

            .Init("New Lord of the Lost Lands",
                new State(
                    new SpawnOnDeath("Ice Citadel Portal", 1),
                    new HpLessOnceTransition(0.02, "IMDONELIKESOOOODONE!"),
                    new HpLessOnceTransition(0.4, "AsIHaveFelt"),
                    new State("timetogeticey",
                        new PlayerWithinTransition(8, "startupandfireup")
                        ),
                    new State("startupandfireup",
                        new SetAltTexture(0),
                        new Wander(0.3),
                        new Shoot(10, count: 7, shootAngle: 7, coolDownOffset: 1100, angleOffset: 270, coolDown: 2250),
                        new Shoot(10, count: 7, shootAngle: 7, coolDownOffset: 1100, angleOffset: 90, coolDown: 2250),

                        new Shoot(10, count: 7, shootAngle: 7, coolDown: 2250),
                        new Shoot(10, count: 7, shootAngle: 7, angleOffset: 180, coolDown: 2250),

                        new TimedTransition(8500, "GatherUp")
                        ),
                    new State("GatherUp",
                        new SetAltTexture(3),
                        new Taunt("Gathering power!") { BubbleTime = 4 },
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(8.4, count: 6, shootAngle: 60, projectileIndex: 1, coolDown: 4550),
                        new Shoot(8.4, count: 6, shootAngle: 60, predictive: 2, projectileIndex: 1, coolDown: 2700),
                        new TimedTransition(5750, "protect")
                        ),
                    new State("protect",
                        new TossObject("New Guardian of the Lost Lands", 5, 0, coolDown: 9999999, randomToss: false),
                        new TossObject("New Guardian of the Lost Lands", 5, 90, coolDown: 9999999, randomToss: false),
                        new TossObject("New Guardian of the Lost Lands", 5, 180, coolDown: 9999999, randomToss: false),
                        new TossObject("New Guardian of the Lost Lands", 5, 270, coolDown: 9999999, randomToss: false),
                        new TimedTransition(1000, "crystals")
                        ),
                    new State("crystals",
                        new SetAltTexture(1),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TossObject("New Protection Crystal", 4, 0, coolDown: 9999999, randomToss: false),
                        new TossObject("New Protection Crystal", 4, 45, coolDown: 9999999, randomToss: false),
                        new TossObject("New Protection Crystal", 4, 90, coolDown: 9999999, randomToss: false),
                        new TossObject("New Protection Crystal", 4, 135, coolDown: 9999999, randomToss: false),
                        new TossObject("New Protection Crystal", 4, 180, coolDown: 9999999, randomToss: false),
                        new TossObject("New Protection Crystal", 4, 225, coolDown: 9999999, randomToss: false),
                        new TossObject("New Protection Crystal", 4, 270, coolDown: 9999999, randomToss: false),
                        new TossObject("New Protection Crystal", 4, 315, coolDown: 9999999, randomToss: false),
                        new TimedTransition(2100, "checkforcrystals")
                        ),
                    new State("checkforcrystals",
                        new SetAltTexture(1),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new EntityNotExistsTransition("New Protection Crystal", 9999, "startupandfireup")
                        ),
                    new State("AsIHaveFelt",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("You will feel as I have felt!") { BubbleTime = 3 },
                        new Taunt("You will know what it means to be truly lost!") { BubbleTime = 3 },
                        new ChangeSize(-2, 120),
                        new TimedTransition(6000, "startupandfireup")
                        ),
                    new State("IMDONELIKESOOOODONE!",
                        new Taunt("NOOOOO!") { BubbleTime = 4 },
                        new SetAltTexture(3),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                        new Flash(0xFF0000, 0.2, 3),
                        new TimedTransition(4000, "dead")
                        ),
                    new State("dead",
                        new Shoot(8.4, count: 6, shootAngle: 60, projectileIndex: 1),
                        new Suicide()
                        )
                    ),
                new Threshold(0.0001,
                    new ItemLoot("Shield of Ogmur", 0.01),
                    new TierLoot(10, ItemType.Weapon, 0.125),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.15),
                    new TierLoot(11, ItemType.Armor, 0.1),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.1),
                    new TierLoot(5, ItemType.Ring, 0.05)
                )
            )
            .Init("New Protection Crystal",
                new State(
                    new State("PROTECT!",
                        new Orbit(0.3, 3, 20, "New Lord of the Lost Lands"),
                        new Shoot(8.4, count: 3, projectileIndex: 0, shootAngle: 10, coolDown: 100),
                        new EntityNotExistsTransition("New Lord of the Lost Lands", 500, "Go away")
                        ),
                        new State("Go away",
                            new TimedTransition(5000, "I AM OUT")
                        ),
                        new State("I AM OUT",
                              new Suicide()
                        )
                    )
                 )
            .Init("New Guardian of the Lost Lands",
                new State(
                    new State("Tough",
                        new Follow(0.35, 8, 1),
                        new Spawn("New Knight of the Lost Lands", initialSpawn: 1, maxChildren: 1),
                        new Shoot(8.4, count: 6, shootAngle: 60, projectileIndex: 1, coolDown: 2000),
                        new Shoot(8.4, count: 6, projectileIndex: 0, coolDown: 1300),
                        new HpLessTransition(0.35, "Scrub")
                        ),
                    new State("Scrub",
                        new StayBack(0.75, 5),
                        new Shoot(8.4, count: 6, shootAngle: 60, projectileIndex: 1, coolDown: 2000),
                        new Shoot(8.4, count: 5, projectileIndex: 0, coolDown: 1300),
                        new EntityNotExistsTransition("New Lord of the Lost Lands", 500, "Go away")
                        ),
                        new State("Go away",
                            new TimedTransition(5000, "I AM OUT")
                        ),
                        new State("I AM OUT",
                              new Suicide()
                        )
                    ),
                new ItemLoot("Health Potion", 0.07),
                new ItemLoot("Magic Potion", 0.07)
            )
            .Init("New Knight of the Lost Lands",
                new State(
                    new State("Fighting",
                        new Follow(0.4, 8, 1),
                        new Shoot(8.4, count: 1, projectileIndex: 0, coolDown: 900),
                        new EntityNotExistsTransition("New Lord of the Lost Lands", 500, "Go away")
                        ),
                        new State("Go away",
                            new TimedTransition(5000, "I AM OUT")
                        ),
                        new State("I AM OUT",
                              new Suicide()
                        )
                    ),
                new ItemLoot("Health Potion", 0.04),
                new ItemLoot("Magic Potion", 0.04)
            )

        #endregion

        #region Ghost Ship
        .Init("New Vengeful Spirit",
                new State(
                    new State("Start",
                        new ChangeSize(50, 120),
                        new Prioritize(
                            new Follow(0.48, 8, 1),
                            new Wander(0.45)
                            ),
                        new Shoot(8.4, count: 3, projectileIndex: 0, shootAngle: 16, coolDown: 1000),
                        new TimedTransition(1000, "Vengeful")
                        ),
                    new State("Vengeful",
                        new Prioritize(
                            new Follow(1, 8, 1),
                            new Wander(0.45)
                            ),
                        new Shoot(8.4, count: 3, projectileIndex: 0, shootAngle: 16, coolDown: 1645),
                        new TimedTransition(3000, "Vengeful2")
                        ),
                        new State("Vengeful2",
                        new ReturnToSpawn(once: false, speed: 0.6),
                        new Shoot(8.4, count: 3, projectileIndex: 0, shootAngle: 16, coolDown: 1500),
                        new TimedTransition(1500, "Vengeful")
                        )))
                   .Init("New Water Mine",
                    new State(
                       new State("Seek",
                        new Prioritize(
                            new Follow(0.45, 8, 1),
                            new Wander(0.55)
                            ),
                        new TimedTransition(3750, "Boom")
                        ),
                        new State("Boom",
                        new Shoot(8.4, count: 10, projectileIndex: 0, coolDown: 1000),
                        new Suicide()
                 )))
                 .Init("New Beach Spectre",
                    new State(
                       new State("Fight",
                           new Wander(0.03),
                       new ChangeSize(10, 120),
                       new Shoot(8.4, count: 3, projectileIndex: 0, shootAngle: 14, coolDown: 1750)
                 )))

                 .Init("New Beach Spectre Spawner",
                    new State(
                       new ConditionalEffect(ConditionEffectIndex.Invincible),
                       new State("Spawn",
                       new Reproduce("New Beach Spectre", densityMax: 1, densityRadius: 3, spawnRadius: 1, coolDown: 1250)
                 )))
                  .Init("New Tempest Cloud",
                    new State(
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new State("Start1",
                       new ChangeSize(70, 130),
                       new TimedTransition(3000, "Start2")
                 ),
                    new State("Start2",
                       new SetAltTexture(1),
                       new TimedTransition(1, "Start3")
                 ),
                    new State("Start3",
                       new SetAltTexture(2),
                       new TimedTransition(1, "Start4")
                 ),
                     new State("Start4",
                       new SetAltTexture(3),
                       new TimedTransition(1, "Start5")
                 ),
                     new State("Start5",
                       new SetAltTexture(4),
                       new TimedTransition(1, "Start6")
                 ),
                     new State("Start6",
                       new SetAltTexture(5),
                       new TimedTransition(1, "Start7")
                 ),
                     new State("Start7",
                       new SetAltTexture(6),
                       new TimedTransition(1, "Start8")
                 ),
                     new State("Start8",
                       new SetAltTexture(7),
                       new TimedTransition(1, "Start9")
                 ),
                     new State("Start9",
                       new SetAltTexture(8),
                       new TimedTransition(1, "Final")
                 ),
                     new State("Final",
                       new SetAltTexture(9),
                       new TimedTransition(1, "CircleAndStorm")
                 ),
                     new State("CircleAndStorm",
                       new Orbit(0.25, 9, 20, "New Ghost Ship Anchor", speedVariance: 0.1),
                       new Shoot(8.4, count: 7, projectileIndex: 0, coolDown: 1000)
                 )))
                .Init("New Ghost Ship Anchor",
                    new State(
                       new State("idle",
                       new ConditionalEffect(ConditionEffectIndex.Invincible)
                 ),
                    new State("tempestcloud",
                        new InvisiToss("New Tempest Cloud", 9, 0, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 45, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 90, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 135, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 180, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 225, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 270, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 315, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 350, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 250, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 110, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 200, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 10, coolDown: 9999999),
                        new InvisiToss("New Tempest Cloud", 9, 290, coolDown: 9999999),

                        new InvisiToss("New Beach Spectre Spawner", 17, 0, coolDown: 9999999),
                        new InvisiToss("New Beach Spectre Spawner", 17, 45, coolDown: 9999999),
                        new InvisiToss("New Beach Spectre Spawner", 17, 90, coolDown: 9999999),
                        new InvisiToss("New Beach Spectre Spawner", 17, 135, coolDown: 9999999),
                        new InvisiToss("New Beach Spectre Spawner", 17, 180, coolDown: 9999999),
                        new InvisiToss("New Beach Spectre Spawner", 17, 225, coolDown: 9999999),
                        new InvisiToss("New Beach Spectre Spawner", 17, 270, coolDown: 9999999),
                        new InvisiToss("New Beach Spectre Spawner", 17, 315, coolDown: 9999999),
                        new InvisiToss("New Beach Spectre Spawner", 17, 250, coolDown: 9999999),
                        new InvisiToss("New Beach Spectre Spawner", 17, 110, coolDown: 9999999),
                        new InvisiToss("New Beach Spectre Spawner", 17, 200, coolDown: 9999999),
                       new ConditionalEffect(ConditionEffectIndex.Invincible)
                 )

                        ))
                    .Init("New Ghost Ship",
                new State(
                    new SpawnOnDeath("Davy Jones' Locker Portal", 1),
                    new LayGroundOnDeath("Ghost Ship sunk", 200, "New Ghost Ship Anchor"),
                    new OnDeath(
                        new RemoveEntity("New Tempest Cloud", 100, "New Tempest Cloud"),
                        new RemoveEntity("New Beach Spectre", 100, "New Beach Spectre"),
                        new RemoveEntity("New Beach Spectre Spawner", 100, "New Beach Spectre Spawner"),
                        new RemoveEntity("New Vengeful Spirit", 100, "New Vengeful Spirit"),
                        new RemoveEntity("New Ghost Ship Anchor", 100, "New Ghost Ship Anchor")
                        ),
                    new State("idle",
                        new SetAltTexture(1),
                        new Wander(0.1),
                        new HpLessTransition(2000, "pause")
                        ),
                    new State("pause",
                         new SetAltTexture(2),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(2000, "start")
                        ),
                      new State("start",
                           new SetAltTexture(0),
                      new Reproduce("New Vengeful Spirit", densityMax: 2, spawnRadius: 1, coolDown: 1000),
                      new TimedTransition(15000, "midfight"),
                       new State("2",
                        new SetAltTexture(0),
                        new Prioritize(
                             new Wander(0.45),
                             new StayBack(0.3, 5)
                            ),
                        new Shoot(8.4, count: 1, projectileIndex: 0, coolDown: 450),
                        new Shoot(8.4, count: 3, projectileIndex: 0, shootAngle: 20, coolDown: 1750),
                        new TimedTransition(3250, "1")
                        ),
                     new State("1",
                        new TossObject("New Water Mine", 5, angle: 0, coolDown: 1500),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ReturnToSpawn(once: false, speed: 0.4),
                        new Shoot(8.4, count: 1, projectileIndex: 0, coolDown: 450),
                        new Shoot(8.4, count: 3, projectileIndex: 0, shootAngle: 20, coolDown: 1750),
                        new TimedTransition(1500, "2")
                         )
                        ),

                       new State("midfight",
                     new Order(100, "New Ghost Ship Anchor", "tempestcloud"),
                      new Reproduce("New Vengeful Spirit", densityMax: 1, spawnRadius: 1, coolDown: 1000),
                      new TossObject("New Water Mine", 5, angle: 0, coolDown: 2250),
                      new TimedTransition(10000, "countdown"),
                       new State("mid2",
                        new SetAltTexture(0),
                        new ReturnToSpawn(once: false, speed: 0.4),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(10, count: 4, projectileIndex: 0, coolDownOffset: 1100, angleOffset: 270, coolDown: 1250),
                        new Shoot(10, count: 4, projectileIndex: 0, coolDownOffset: 1100, angleOffset: 90, coolDown: 1250),
                        new Shoot(8.4, count: 1, projectileIndex: 1, coolDown: 1250),
                        new TimedTransition(3000, "mid1")
                        ),
                     new State("mid1",
                        new Prioritize(
                             new Follow(0.45, 8, 1),
                             new Wander(0.3)
                            ),
                        new Taunt(1.00, "Fire at will!"),
                        new Shoot(8.4, count: 2, shootAngle: 25, projectileIndex: 1, coolDown: 3850),
                        new Shoot(8.4, count: 6, projectileIndex: 0, shootAngle: 10, coolDown: 2750),
                        new TimedTransition(4000, "mid2")
                         )
                        ),
                    new State("countdown",
                        new Wander(0.1),
                        new Timed(1000,
                            new Taunt(1.00, "Ready..")
                            ),
                         new Timed(2000,
                            new Taunt(1.00, "Aim..")
                            ),
                        new Shoot(8.4, count: 1, projectileIndex: 0, coolDown: 450),
                        new Shoot(8.4, count: 3, projectileIndex: 0, shootAngle: 20, coolDown: 750),
                        new TimedTransition(2000, "fire")
                        ),
                    new State("fire",
                       new Prioritize(
                             new Follow(0.36, 8, 1),
                             new Wander(0.12)
                            ),
                         new Shoot(10, count: 4, projectileIndex: 1, coolDownOffset: 1100, angleOffset: 270, coolDown: 1250),
                        new Shoot(10, count: 4, projectileIndex: 1, coolDownOffset: 1100, angleOffset: 90, coolDown: 1250),
                        new Shoot(8.4, count: 10, projectileIndex: 0, coolDown: 3400),
                        new TimedTransition(3400, "midfight")
                        )

               ),
                new ItemLoot("Ghost Pirate Rum", 1.0),
                new Threshold(0.0001,
                    new TierLoot(9, ItemType.Weapon, 0.1),
                    new TierLoot(4, ItemType.Ability, 0.1),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.1),
                    new TierLoot(3, ItemType.Ring, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.05),
                    new TierLoot(11, ItemType.Armor, 0.04),
                    new TierLoot(10, ItemType.Weapon, 0.05),
                    new TierLoot(11, ItemType.Weapon, 0.04),
                    new TierLoot(4, ItemType.Ring, 0.025),
                    new TierLoot(5, ItemType.Ring, 0.02)
                )
             )
        #endregion
            ;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
