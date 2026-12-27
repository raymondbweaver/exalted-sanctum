using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int SthenoDagger = 0, SthenoEyes = 1;
        private const int GuardSpit = 0, GuardSpinner = 1, GuardBall = 2, GuardSpinnerFast = 3;

        private static ILootDef[] PythonLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.05),
                new ItemLoot("Magic Potion", 0.05),
                new ItemLoot("Snake Oil", 0.1)
            };
        }

        private static ILootDef[] GreaterSnakeLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Snake Oil", 0.2),
                new Threshold(0.01,
                    new TierLoot(2, ItemType.Ring, 0.2),
                    new TierLoot(3, ItemType.Ring, 0.1)
                    )
            };
        }

        private _ SnakePit = () => Behav()
            .Init("Stheno the Snake Queen",
                new State(
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("idle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable, true),
                        new PlayerWithinTransition(13, "wake")
                        ),
                    new State("fight",
                        new KeepChildren("Stheno Pet", 3, 20, 1600),
                        new Prioritize(
                            new StayCloseToSpawn(0.35, 1),
                            new Wander(0.35)
                            ),
                        new State("wake",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(3050, "phase 1")
                            ),
                        new State("phase 1",
                            new ShootVolleys(15, new[] { V(SthenoDagger, 2, 80), V(SthenoDagger, 4, 90) }, 615, 0),
                            new Lob(2.7, 100, 1600, 15, 1010),
                            new TimedTransition(10000, "rest 1")
                            ),
                        new State("rest 1",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TossObject("Stheno Swarm", 3, randomToss: true, coolDown: 700),
                            new TimedTransition(2100, "phase 2")
                            ),
                        new State("phase 2",
                            new State("diamond",
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 4, angle: 0),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 4, angle: 90),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 4, angle: 180),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 4, angle: 270),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 8, angle: 45),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 8, angle: 135),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 8, angle: 225),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 8, angle: 315),
                                new TimedTransition(1400, "square")
                                ),
                            new State("square",
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 5.7, angle: 45),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 5.7, angle: 135),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 5.7, angle: 225),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 5.7, angle: 315),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 8, angle: 0),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 8, angle: 90),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 8, angle: 180),
                                new Lob(2.7, 100, 1600, 15, 100000, aimed: false, spread: 8, angle: 270),
                                new TimedTransition(1400, "diamond")
                                ),
                            new TimedTransition(9800, "rest 2")
                            ),
                        new State("rest 2",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TossObject("Stheno Swarm", 3, randomToss: true, coolDown: 700),
                            new TimedTransition(2100, "phase 3")
                            ),
                        new State("phase 3",
                            new ShootTurning(15, 6, 60, SthenoEyes, startAngle: 0, turn: 12, coolDown: 200),
                            new Lob(2.7, 100, 1600, 15, 1500),
                            new TimedTransition(10000, "rest 3")
                            ),
                        new State("rest 3",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TossObject("Stheno Swarm", 3, randomToss: true, coolDown: 700),
                            new TimedTransition(2100, "phase 1")
                            )
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Speed", 1),
                    new TierLoot(2, ItemType.Ability, 0.3),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new ItemLoot("Blazing Blades", 0.2 / 6),
                    new ItemLoot("Gilded Longbow", 0.2 / 6),
                    new ItemLoot("Spellblade of Nightmares", 0.2 / 6),
                    new ItemLoot("Morning Star of Silent Mourning", 0.2 / 6),
                    new ItemLoot("Champion's Flail", 0.2 / 6),
                    new ItemLoot("Devilbane Tachi", 0.2 / 6),
                    new TierLoot(9, ItemType.Weapon, 0.2),
                    new TierLoot(10, ItemType.Weapon, 0.05),
                    new TierLoot(8, ItemType.Armor, 0.25),
                    new TierLoot(9, ItemType.Armor, 0.15),
                    new TierLoot(10, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.15),
                    new ItemLoot("Snake Skin Shield", 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Mini Stheno Skin", 0.005),
                    new ItemLoot("Mini Pet Stheno Pet Stone", 0.005),
                    new ItemLoot("Tarot Card Pack", 0.02),
                    new ItemLoot("Wand of the Bulwark", 0.005),
                    new ItemLoot("Snake Charmer Pungi", 0.005),
                    new ItemLoot("Snake Skin Armor", 0.005),
                    new ItemLoot("Snake Eye Ring", 0.005)
                    )
            )
            .Init("Stheno Pet",
                new State(
                    new EntityNotExistsTransition("Stheno the Snake Queen", 30, "gone"),
                    new State("circle",
                        new Orbit(1.85, 7.9, acquireRange: 30, target: "Stheno the Snake Queen", speedVariance: 0, radiusVariance: 0.3, reverse: true),
                        new ShootRandomDirection(36, 0, 203)
                        ),
                    new State("gone",
                        new Suicide()
                        )
                    )
            )
            .Init("Stheno Swarm",
                new State(
                    new EntityNotExistsTransition("Stheno the Snake Queen", 30, "gone"),
                    new State("rush",
                        new Charge(1.2, 20, 100000),
                        new Shoot(5, coolDown: 400),
                        new TimedTransition(2000, "roam")
                        ),
                    new State("roam",
                        new Wander(0.4),
                        new Shoot(4.8, coolDown: 600)
                        ),
                    new State("gone",
                        new Suicide()
                        )
                    )
            )
            .Init("Pit Snake",
                new State(
                    new ChangeSize(30, 80),
                    new Prioritize(
                        new StayCloseToSpawn(0.59, 6),
                        new Wander(0.59)
                        ),
                    new Shoot(12, coolDown: 1019)
                    )
            )
            .Init("Pit Viper",
                new State(
                    new ChangeSize(30, 80),
                    new Prioritize(
                        new StayCloseToSpawn(0.27, 6),
                        new Wander(0.27)
                        ),
                    new Shoot(10, count: 2, shootAngle: 20, coolDown: 1217)
                    )
            )
            .Init("Yellow Python",
                new State(
                    new Prioritize(
                        new Follow(0.32, 10, 4),
                        new Wander(0.32)
                        ),
                    new ShootVolleys(12, new[] { V(0, 1, 0, -35) }, 606, 0),
                    new ShootVolleys(12, new[] { V(0) }, 606, 202),
                    new ShootVolleys(12, new[] { V(0, 1, 0, 35) }, 606, 404)
                    ),
                PythonLoot()
            )
            .Init("Brown Python",
                new State(
                    new Prioritize(
                        new Follow(0.77, 10, 2),
                        new Wander(0.77)
                        ),
                    new Shoot(6.3, coolDown: 202)
                    ),
                PythonLoot()
            )
            .Init("Fire Python",
                new State(
                    new Prioritize(
                        new Charge(2.3, 8, 2500),
                        new Wander(0.37)
                        ),
                    new Shoot(5, count: 4, shootAngle: 9, coolDown: 1000)
                    ),
                PythonLoot()
            )
            .Init("Greater Pit Snake",
                new State(
                    new Prioritize(
                        new StayCloseToSpawn(0.3, 3),
                        new Wander(0.05)
                        ),
                    new ShootRandomDirection(8, 0, 1017),
                    new PulseAoe(2, 65, 410),
                    new Lob(3, 65, 2000, 8, 3000)
                    ),
                GreaterSnakeLoot()
            )
            .Init("Greater Pit Viper",
                new State(
                    new Prioritize(
                        new StayCloseToSpawn(0.3, 3),
                        new Wander(0.05)
                        ),
                    new PulseAoe(2, 55, 410),
                    new Lob(3, 55, 1600, 20, 1010, aimed: false, spread: 4.5),
                    new ShootVolleys(10, new[] { V(0), V(1, 1, 0, -12), V(2, 1, 0, 12) }, 1200, 0)
                    ),
                GreaterSnakeLoot()
            )
            .Init("Snakepit Button",
                new State(
                    new State("idle",
                        new PlayerWithinTransition(0.8, "pressed")
                        ),
                    new State("pressed",
                        new SetStyle("SetAlt1"),
                        new PlaySound(0),
                        new Order(20, "Snakepit Dart Thrower", "fire"),
                        new Order(20, "Snakepit Dart Thrower 2", "fire"),
                        new TimedTransition(400, "guard")
                        ),
                    new State("guard",
                        new SpawnAt("Snakepit Guard", 0, 10)
                        )
                    )
            )
            .Init("Snakepit Dart Thrower",
                new State(
                    new State("idle"),
                    new State("fire",
                        new Shoot(0, fixedAngle: 0, coolDown: 2645, coolDownOffset: 1),
                        new TimedTransition(2000, "watch")
                        ),
                    new State("watch",
                        new Shoot(0, fixedAngle: 0, coolDown: 2645, coolDownOffset: 645),
                        new EntityNotExistsTransition("Snakepit Guard", 30, "idle")
                        )
                    )
            )
            .Init("Snakepit Dart Thrower 2",
                new State(
                    new State("idle",
                        new SetStyle("SetAlt1")
                        ),
                    new State("fire",
                        new SetStyle(""),
                        new Shoot(0, fixedAngle: 180, coolDown: 4182, coolDownOffset: 1),
                        new TimedTransition(2000, "watch")
                        ),
                    new State("watch",
                        new Shoot(0, fixedAngle: 180, coolDown: 4182, coolDownOffset: 2182),
                        new EntityNotExistsTransition("Snakepit Guard", 30, "done")
                        ),
                    new State("done")
                    )
            )
            .Init("Snakepit Guard",
                new State(
                    new ChangeSize(50, 100),
                    new State("phase 1",
                        new Prioritize(
                            new StayCloseToSpawn(0.32, 4),
                            new Follow(0.32, 12, 2)
                            ),
                        new ShootVolleys(12, new[] { V(GuardSpit, 3, 33) }, 1220, 850),
                        new ShootVolleys(12, new[] { V(GuardSpinner, 6, 60) }, 3660, 850),
                        new ShootVolleys(12, new[] { V(GuardBall, 3, 120) }, 3660, 2070),
                        new Lob(2, 70, 1600, 12, 1620, spread: 3, coolDownOffset: 850, angle: 0),
                        new Lob(2, 70, 1600, 12, 1620, spread: 3, coolDownOffset: 850, angle: 180),
                        new HpLessTransition(0.5, "turn")
                        ),
                    new State("turn",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(0xff0000ff, 0.4, 3),
                        new ReturnToSpawn(speed: 0.77),
                        new TimedTransition(1200, "phase 2")
                        ),
                    new State("phase 2",
                        new ShootVolleys(12, new[] { V(GuardBall, 4, 90, 45) }, 2000, 0),
                        new State("up",
                            new MoveTo(0, -7, 0.77),
                            new Shoot(0, fixedAngle: 0, coolDown: 200, coolDownOffset: 200),
                            new Shoot(0, fixedAngle: 180, coolDown: 200, coolDownOffset: 200),
                            new Shoot(0, count: 3, shootAngle: 8, projectileIndex: GuardSpinnerFast, fixedAngle: 270, coolDown: 200, coolDownOffset: 600),
                            new Lob(2, 70, 1000, 30, 600, aimed: false, spread: 1, coolDownOffset: 400, angle: 270),
                            new TimedTransition(1400, "down")
                            ),
                        new State("down",
                            new MoveTo(0, 7, 0.77),
                            new Shoot(0, fixedAngle: 0, coolDown: 200, coolDownOffset: 200),
                            new Shoot(0, fixedAngle: 180, coolDown: 200, coolDownOffset: 200),
                            new Shoot(0, count: 3, shootAngle: 8, projectileIndex: GuardSpinnerFast, fixedAngle: 90, coolDown: 200, coolDownOffset: 600),
                            new Lob(2, 70, 1000, 30, 600, aimed: false, spread: 1, coolDownOffset: 400, angle: 90),
                            new TimedTransition(1400, "up")
                            )
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Speed", 1),
                    new TierLoot(7, ItemType.Weapon, 0.25),
                    new TierLoot(9, ItemType.Weapon, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.25),
                    new TierLoot(8, ItemType.Armor, 0.15),
                    new ItemLoot("Snake Skin Shield", 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Wand of the Bulwark", 0.005),
                    new ItemLoot("Snake Charmer Pungi", 0.005),
                    new ItemLoot("Snake Skin Armor", 0.005),
                    new ItemLoot("Snake Eye Ring", 0.005)
                    )
            )
            .Init("SP Snake Grate",
                new State(
                    new SnakeGrate(new[] { "Pit Snake", "Pit Viper" }, 6100, 12, 4, 6)
                    )
            );
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
