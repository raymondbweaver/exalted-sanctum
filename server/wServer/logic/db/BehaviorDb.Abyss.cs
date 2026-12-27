using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.logic.loot;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int MalphasShot = 0, MalphasBash = 2, MalphasSpear = 3, MalphasBashFast = 4, MalphasSpearFast = 5, MalphasBashSlow = 6, MalphasSpiral = 7, MalphasBashMid = 8, MalphasShotHeavy = 9;
        private const int IdolWave = 0, IdolDiagonal = 2, IdolTriple = 3, IdolAimed = 4, IdolSpin = 5;

        private static ShootVolleys.Volley V(int projectile, int count = 1, double gap = 0, double angleOffset = 0)
        {
            return new ShootVolleys.Volley(projectile, count, gap, angleOffset);
        }

        private static IStateChildren[] Shielded(string name, int ms)
        {
            return new IStateChildren[]
            {
                new State(name + " shield",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(ms, name + " open")
                    ),
                new State(name + " open"),
            };
        }

        private static ILootDef[] AbyssMinionLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.1),
                new ItemLoot("Magic Potion", 0.1),
                new Threshold(0.01,
                    new TierLoot(7, ItemType.Weapon, 0.02),
                    new TierLoot(7, ItemType.Armor, 0.02),
                    new TierLoot(3, ItemType.Ability, 0.02),
                    new TierLoot(3, ItemType.Ring, 0.02),
                    new ItemLoot("2MysticST2", 0.005),
                    new ItemLoot("2MysticST3", 0.005)
                    )
            };
        }

        private _ Abyss = () => Behav()
            .Init("Archdemon Malphas",
                new State(
                    new ChangeGroundOnDeath(new[] { "Abyss Lava Clean", "Abyss Lava Path" }, new[] { "Abyss Volcanic Tile" }, 46, fromSpawn: true),
                    new ChangeGroundOnDeath(new[] { "Abyss Fort Tile Glyph O", "Abyss Fort Tile Glyph Z", "Abyss Fort Tile Glyph S",
                        "Abyss Fort Tile Glyph N", "Abyss Fort Tile Glyph D", "Abyss Fort Tile Glyph X" }, new[] { "Abyss Fort Tile Clean" }, 46, fromSpawn: true),
                    new SpawnOnDeath("Realm Portal", 1.0),
                    new State("idle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(6, "wake")
                        ),
                    new State("fight",
                        new State("wake",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0xffffffff, 0.2, 5),
                            new TimedTransition(1600, "phase 1")
                            ),
                        new State("phase 1",
                            new Spawn("Malphas Protector", maxChildren: 3, initialSpawn: 1, coolDown: 1000000),
                            new HpLessTransition(0.66, "rise 2"),
                            new State("pick 1", new RandomTransition(0, "1A", "1B")),
                            new State("1A",
                                With(Shielded("1A", 600),
                                    new Prioritize(
                                        new Follow(0.14, acquireRange: 20, range: 1),
                                        new Wander(0.1)
                                        ),
                                    new ShootVolleys(20, new[] { V(MalphasShot, 3, 15) }, 1400, 200),
                                    new Spawn("Malphas Missile", maxChildren: 3, initialSpawn: 0.34, coolDown: 3000),
                                    new TimedTransition(7600, "rest 1"))
                                ),
                            new State("1B",
                                With(Shielded("1B", 600),
                                    new ReturnToSpawn(speed: 0.5),
                                    new ShootVolleys(20, new[] { V(MalphasSpear) }, 800, 200),
                                    new ShootVolleys(20, new[] { V(MalphasSpearFast) }, 1400, 200),
                                    new ShootTurning(20, 3, 120, MalphasBashFast, startAngle: -80, turn: 40, coolDownOffset: 200, coolDown: 800),
                                    new TimedTransition(7600, "rest 1"))
                                ),
                            new State("rest 1",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(600, "pick 1")
                                )
                            ),
                        new State("rise 2",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ChangeSize(11, 140),
                            new Order(40, "Malphas Protector", "spread"),
                            new TimedTransition(1400, "phase 2")
                            ),
                        new State("phase 2",
                            new HpLessTransition(0.33, "rise 3"),
                            new ChangeSize(11, 140),
                            new Swirl(0.68, 6.5, targeted: false, reverse: true),
                            new State("pick 2", new RandomTransition(0, "2A", "2B")),
                            new State("2A",
                                With(Shielded("2A", 1000),
                                    new ShootTurning(20, 3, 120, MalphasSpear, startAngle: -100, turn: 20, coolDown: 400),
                                    new TimedTransition(7600, "pick 2"))
                                ),
                            new State("2B",
                                With(Shielded("2B", 1000),
                                    new ShootVolleys(20, new[] { V(MalphasBashFast, 3, 20), V(MalphasBashSlow, 3, 20), V(MalphasBashMid, 3, 20) }, 2000, 200),
                                    new TimedTransition(7600, "pick 2"))
                                )
                            ),
                        new State("rise 3",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new ChangeSize(11, 180),
                            new Order(40, "Malphas Protector", "single"),
                            new Spawn("Malphas Hound", maxChildren: 3, initialSpawn: 1, coolDown: 1000000),
                            new TimedTransition(1000, "phase 3")
                            ),
                        new State("phase 3",
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new ChangeSize(11, 180),
                            new SpawnPack("Malphas Hound", 3, 40, 1500),
                            new State("pick 3", new RandomTransition(0, "3A", "3B")),
                            new State("3A",
                                new ShootVolleys(20, new[] { V(MalphasShotHeavy, 3, 20), V(MalphasShotHeavy, 3, 20, 90), V(MalphasShotHeavy, 3, 20, 180), V(MalphasShotHeavy, 3, 20, 270) }, 1000, 600),
                                new State("3A home",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new ReturnToSpawn(speed: 0.41),
                                    new TimedTransition(1400, "3A walk")
                                    ),
                                new State("3A walk",
                                    new ReturnToSpawn(speed: 0.41),
                                    new TimedTransition(1000, "3A hunt")
                                    ),
                                new State("3A hunt",
                                    new Prioritize(
                                        new Follow(0.14, acquireRange: 20, range: 1),
                                        new Wander(0.1)
                                        )
                                    ),
                                new TimedTransition(7800, "pick 3")
                                ),
                            new State("3B",
                                With(Shielded("3B", 1400),
                                    new ReturnToSpawn(speed: 0.77),
                                    new FlashRepeat(0xffffffff, 0.2, 5, 4000),
                                    new ShootVolleys(20, new[] { V(MalphasSpear, 5, 15), V(MalphasSpear, 5, 15, 180) }, 1400, 600),
                                    new Shoot(20, 16, 22.5, MalphasSpiral, fixedAngle: 348.75, coolDown: 4000, coolDownOffset: 1000),
                                    new TimedTransition(7800, "pick 3"))
                                )
                            )
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Vitality", 1),
                    new ItemLoot("Potion of Vitality", 0.15),
                    new ItemLoot("Potion of Defense", 0.4),
                    new TierLoot(7, ItemType.Weapon, 0.3),
                    new TierLoot(8, ItemType.Weapon, 0.2),
                    new TierLoot(9, ItemType.Weapon, 0.15),
                    new TierLoot(10, ItemType.Weapon, 0.05),
                    new TierLoot(3, ItemType.Ability, 0.2),
                    new TierLoot(4, ItemType.Ability, 0.15),
                    new TierLoot(6, ItemType.Armor, 0.3),
                    new TierLoot(8, ItemType.Armor, 0.2),
                    new TierLoot(9, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.2),
                    new TierLoot(4, ItemType.Ring, 0.15),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Tarot Card Pack", 0.02),
                    new ItemLoot("Blueprint_285", 0.005),
                    new ItemLoot("Horned Wyrm Pet Stone", 0.002),
                    new ItemLoot("Demon Frog Pet Stone", 0.002),
                    new ItemLoot("2MysticST0", 0.005),
                    new ItemLoot("2MysticST1", 0.005),
                    new ItemLoot("Demon Blade", 0.01),
                    new ItemLoot("Volcanic Sheath", 0.01),
                    new ItemLoot("Berserker's Breastplate", 0.01)
                    )
            )
            .Init("Malphas Protector",
                new State(
                    new EntityNotExistsTransition("Archdemon Malphas", 60, "gone"),
                    new Shoot(30, projectileIndex: 1, fixedAngle: 90, coolDown: 200),
                    new State("single",
                        new OrbitSlots(1.22, 12, 3, "Archdemon Malphas", reverse: true),
                        new ShootToward("Archdemon Malphas", 40, 0, 1, 0, bothWays: true, coolDown: 800)
                        ),
                    new State("spread",
                        new OrbitSlots(0.59, 10, 3, "Archdemon Malphas", reverse: true),
                        new ShootToward("Archdemon Malphas", 40, 0, 3, 15, bothWays: true, coolDown: 1000)
                        ),
                    new State("gone", new Suicide())
                    )
            )
            .Init("Malphas Missile",
                new State(
                    new EntityNotExistsTransition("Archdemon Malphas", 60, "explode"),
                    new State("chase",
                        new Follow(1.27, acquireRange: 20, range: 0),
                        new TimedTransition(1600, "flash")
                        ),
                    new State("flash",
                        new Flash(0xffffffff, 0.15, 3),
                        new TimedTransition(600, "explode")
                        ),
                    new State("explode",
                        new Shoot(10, 8, 45, 0, fixedAngle: 157.5, coolDown: 10000),
                        new Decay(200)
                        )
                    )
            )
            .Init("Malphas Hound",
                new State(
                    new State("alive",
                        new EntityNotExistsTransition("Archdemon Malphas", 60, "self-destruct"),
                        new HpLessTransition(0.2, "self-destruct"),
                        new State("born",
                            new Prioritize(
                                new Follow(0.95, acquireRange: 20, range: 1),
                                new Wander(0.4)
                                ),
                            new PlayerWithinTransition(4, "wake")
                            ),
                        new State("wake",
                            new Flash(0xffffaa00, 0.2, 4),
                            new ChangeSize(20, 140),
                            new TimedTransition(800, "hunt")
                            ),
                        new State("hunt",
                            new ChangeSize(20, 140),
                            new Prioritize(
                                new Follow(0.95, acquireRange: 20, range: 1),
                                new Wander(0.4)
                                ),
                            new ShootVolleys(10, new[] { V(0) }, 400, 0)
                            )
                        ),
                    new State("self-destruct",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Flash(0xffff0000, 0.75, 1),
                        new TimedTransition(400, "burst")
                        ),
                    new State("burst",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Shoot(10, 12, 30, fixedAngle: 165, coolDown: 999999),
                        new TimedTransition(200, "burnt out")
                        ),
                    new State("burnt out", new Suicide())
                    )
            )
            .Init("White Demon of the Abyss",
                new State(
                    new Prioritize(
                        new Follow(0.76, acquireRange: 10, range: 7),
                        new Wander(0.23)
                        ),
                    new Shoot(10, 3, 30, coolDown: 600, leadMs: 800)
                    ),
                new ItemLoot("Health Potion", 0.1),
                new ItemLoot("Magic Potion", 0.1),
                new Threshold(0.01,
                    new TierLoot(7, ItemType.Weapon, 0.05),
                    new TierLoot(7, ItemType.Armor, 0.05),
                    new TierLoot(3, ItemType.Ability, 0.05),
                    new TierLoot(3, ItemType.Ring, 0.05),
                    new ItemLoot("Potion of Attack", 0.1),
                    new ItemLoot("2MysticST2", 0.005),
                    new ItemLoot("2MysticST3", 0.005)
                    )
            )
            .Init("Imp of the Abyss",
                new State(
                    new Wander(0.23),
                    new Shoot(10, 5, 20, coolDown: 1400)
                    ),
                AbyssMinionLoot()
            )
            .Init("Demon of the Abyss",
                new State(
                    new Prioritize(
                        new Follow(1.03, acquireRange: 10, range: 5),
                        new Wander(0.23)
                        ),
                    new Shoot(10, 3, 9, coolDown: 1000)
                    ),
                AbyssMinionLoot()
            )
            .Init("Demon Warrior of the Abyss",
                new State(
                    new Prioritize(
                        new Follow(0.85, acquireRange: 10, range: 5),
                        new Wander(0.23)
                        ),
                    new Shoot(10, 3, 9, coolDown: 1000)
                    ),
                AbyssMinionLoot()
            )
            .Init("Demon Mage of the Abyss",
                new State(
                    new Wander(-0.043),
                    new Shoot(10, 2, 5, coolDown: 600)
                    ),
                AbyssMinionLoot()
            )
            .Init("Brute of the Abyss",
                new State(
                    new Prioritize(
                        new Follow(1.16, acquireRange: 10, range: 2),
                        new Wander(0.23)
                        ),
                    new Shoot(10, 3, 15, coolDown: 1000)
                    ),
                AbyssMinionLoot()
            )
            .Init("Brute Warrior of the Abyss",
                new State(
                    new Prioritize(
                        new Follow(1.12, acquireRange: 10, range: 4),
                        new Wander(0.23)
                        ),
                    new Shoot(10, coolDown: 1400)
                    ),
                AbyssMinionLoot()
            )
            .Init("Blacksmith of the Abyss",
                new State(
                    new Prioritize(
                        new Follow(0.94, acquireRange: 10, range: 4),
                        new Wander(0.047)
                        ),
                    new Shoot(10, 4, 90, fixedAngle: 45, coolDown: 1800)
                    ),
                AbyssMinionLoot()
            )
            .Init("Abyss Idol",
                new State(
                    new AbyssTreasureOpen(),
                    new ClearLavaBombs(onDeath: true),
                    new State("idle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(5, "wake")
                        ),
                    new State("wake",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new AbyssTreasureSeal(),
                        new TimedTransition(1000, "first")
                        ),
                    new State("first",
                        new HpLessTransition(0.5, "turn"),
                        new Shoot(20, 6, 60, IdolWave, fixedAngle: 330, coolDown: 400),
                        new Shoot(20, 4, 90, IdolDiagonal, fixedAngle: 180, coolDown: 1600, coolDownOffset: 600),
                        new ShootVolleys(20, new[] { V(IdolTriple, 3, 20) }, 1400, 800),
                        new ShootVolleys(20, new[] { V(IdolAimed) }, 1400, 1400),
                        new LavaBomb(3000)
                        ),
                    new State("turn",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ClearLavaBombs(),
                        new TimedTransition(4800, "second")
                        ),
                    new State("second",
                        new ShootTurning(20, 3, 120, IdolSpin, startAngle: -108, turn: 12, coolDown: 400),
                        new Shoot(20, 6, 60, IdolWave, fixedAngle: 330, coolDown: 400),
                        new Shoot(20, 4, 90, IdolDiagonal, fixedAngle: 180, coolDown: 1600, coolDownOffset: 600),
                        new LavaBomb(2000, round: true)
                        )
                    ),
                new Threshold(0.01,
                    new ItemLoot("Potion of Vitality", 1),
                    new ItemLoot("Potion of Defense", 1),
                    new TierLoot(7, ItemType.Weapon, 0.3),
                    new TierLoot(9, ItemType.Weapon, 0.1),
                    new TierLoot(3, ItemType.Ability, 0.2),
                    new TierLoot(4, ItemType.Ability, 0.1),
                    new TierLoot(6, ItemType.Armor, 0.3),
                    new TierLoot(8, ItemType.Armor, 0.1),
                    new TierLoot(3, ItemType.Ring, 0.2),
                    new TierLoot(4, ItemType.Ring, 0.1),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("2MysticST2", 0.01),
                    new ItemLoot("2MysticST3", 0.01),
                    new ItemLoot("Demon Blade", 0.01)
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
