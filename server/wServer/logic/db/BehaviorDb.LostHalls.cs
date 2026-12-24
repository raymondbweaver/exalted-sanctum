using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double Room = 14;

        private const int PhaseMs = 1000;

        private static TimedTransition Phase(string to)
        {
            return new TimedTransition(PhaseMs, to, true);
        }

        private _ LostHalls = () => Behav()
            .Init("LH Commander of the Crusade",
                new State(
                    new MinionHealthScale(true),
                    new State("phase", Phase("first")),
                    new State("first",
                        new Follow(0.364, 12, 1),
                        new Shoot(10, 4, 12, 0, coolDown: 1800),
                        new HpLessTransition(0.75, "faster")
                        ),
                    new State("faster",
                        new Follow(0.364, 12, 1),
                        new Shoot(10, 4, 12, 0, coolDownOffset: 600, coolDown: 600),
                        new State("faster shield",
                            new SetHpShare(0.75),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0xffff0000, 0.2, 5),
                            new TimedTransition(1000, "faster on")
                            ),
                        new State("faster on", new HpLessTransition(0.5, "armored"))
                        ),
                    new State("armored",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Follow(0.364, 12, 1),
                        new Shoot(10, 4, 12, 0, coolDownOffset: 600, coolDown: 400),
                        new State("armored shield",
                            new SetHpShare(0.5),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0xffff0000, 0.2, 5),
                            new TimedTransition(1000, "armored on")
                            ),
                        new State("armored on", new HpLessTransition(0.25, "wave"))
                        ),
                    new State("wave",
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new Follow(0.364, 12, 1),
                        new Shoot(10, 8, 12, 0, coolDownOffset: 600, coolDown: 600),
                        new State("wave shield",
                            new SetHpShare(0.25),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Flash(0xffff0000, 0.2, 5),
                            new HallsBring(new[] { "LH Crusade Soldier", "LH Crusade Shipwright", "LH Crusade Explorer" }, new[] { 6, 6, 3 }),
                            new TimedTransition(1000, "third")
                            ),
                        new State("third")
                        )
                    ),
                LeaderLoot()
            )
            .Init("LH Crusade Soldier",
                new State(
                    new MinionHealthScale(true),
                    new ArmoredAtHalf(),
                    new State("phase", Phase("guard")),
                    new State("guard",
                        new CrusadeFormation(0.641, 3.3),
                        new Shoot(9, 5, 25, 0, coolDown: 1000),
                        new EntityNotExistsTransition("LH Commander of the Crusade", 20, "alone")
                        ),
                    new State("alone",
                        new Follow(0.641, 12, 1),
                        new Shoot(9, 5, 25, 0, coolDown: 1000)
                        )
                    )
            )
            .Init("LH Crusade Shipwright",
                new State(
                    new MinionHealthScale(true),
                    new ArmoredAtHalf(),
                    new State("phase", Phase("guard")),
                    new State("guard",
                        new CrusadeFormation(0.551, 4.3),
                        new Shoot(10, 1, projectileIndex: 0, coolDown: 800),
                        new EntityNotExistsTransition("LH Commander of the Crusade", 20, "alone")
                        ),
                    new State("alone",
                        new Follow(0.551, 12, 1),
                        new Shoot(10, 1, projectileIndex: 0, coolDown: 800)
                        )
                    )
            )
            .Init("LH Crusade Explorer",
                new State(
                    new MinionHealthScale(true),
                    new ArmoredAtHalf(),
                    new State("phase", Phase("guard")),
                    new State("guard",
                        new CrusadeFormation(0.227, 4.3),
                        new Shoot(12, 1, projectileIndex: 0, coolDown: 1300),
                        new EntityNotExistsTransition("LH Commander of the Crusade", 20, "alone")
                        ),
                    new State("alone",
                        new Shoot(12, 1, projectileIndex: 0, coolDown: 1300)
                        )
                    )
            )

            .Init("LH Champion of Oryx",
                new State(
                    new MinionHealthScale(true),
                    new State("guarded",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new EntitiesNotExistsTransition(Room, "charge", "LH Oryx Swordsman", "LH Oryx Armorbearer", "LH Oryx Admiral"),
                        new State("phase", Phase("rings")),
                        new State("rings",
                            new Shoot(14, 16, 22.5, 0, fixedAngle: 270, coolDown: 1200),
                            new Shoot(14, 16, 22.5, 0, fixedAngle: 191.25, coolDown: 1200, coolDownOffset: 600),
                            new TimedTransition(2400, "rest")
                            ),
                        new State("rest",
                            new TimedTransition(4600, "rings")
                            )
                        ),
                    new State("charge",
                        new Follow(0.408, 15, 0),
                        new Shoot(10, 3, 15, 1, coolDown: 400)
                        )
                    ),
                LeaderLoot()
            )
            .Init("LH Oryx Swordsman",
                new State(
                    new MinionHealthScale(true),
                    new State("phase", Phase("circle")),
                    new State("circle",
                        new Orbit(0.497, 4.1, Room, "LH Champion of Oryx"),
                        new Shoot(12, 4, 90, 0, fixedAngle: 270, coolDown: 1200),
                        new Shoot(12, 4, 90, 0, fixedAngle: 225, coolDown: 1200, coolDownOffset: 600),
                        new HpLessTransition(0.3333, "chase"),
                        new EntityNotExistsTransition("LH Champion of Oryx", Room, "chase")
                        ),
                    new State("chase",
                        new Follow(1.13, 15, 0),
                        new Shoot(12, 4, 90, 0, fixedAngle: 270, coolDown: 1200),
                        new Shoot(12, 4, 90, 0, fixedAngle: 225, coolDown: 1200, coolDownOffset: 600)
                        )
                    )
            )
            .Init("LH Oryx Armorbearer",
                new State(
                    new MinionHealthScale(true),
                    new ConditionalEffect(ConditionEffectIndex.Armored, true),
                    new State("phase", Phase("circle")),
                    new State("circle",
                        new Orbit(0.364, 7, Room, "LH Champion of Oryx"),
                        new Shoot(10, 8, 45, 0, fixedAngle: 270, coolDown: 1600),
                        new HpLessTransition(0.75, "enraged"),
                        new EntityNotExistsTransition("LH Champion of Oryx", Room, "enraged")
                        ),
                    new State("enraged",
                        new Flash(0xffff0000, 0.3, 3),
                        new Follow(0.768, 15, 0),
                        new ArmorbearerBursts()
                        )
                    )
            )
            .Init("LH Oryx Admiral",
                new State(
                    new MinionHealthScale(true),
                    new State("phase", Phase("dash")),
                    new State("dash",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Follow(1.18, 15, 0),
                        new TimedTransition(1500, "fight")
                        ),
                    new State("fight",
                        new StayBack(0.52, 7),
                        new Shoot(10, 2, 27, 1, coolDown: 1600),
                        new Shoot(10, 3, 27, 1, coolDown: 1600, coolDownOffset: 800),
                        new Shoot(8, 6, 27, 0, coolDown: 2800),
                        new TimedTransition(4000, "dash")
                        )
                    )
            )

            .Init("LH Grotto Blob",
                new State(
                    new MinionHealthScale(true),
                    new State("phase", Phase("first")),
                    new State("first",
                        new ShootTurning(14, 3, 5, 0, startAngle: 0, turn: 5, coolDown: 200),
                        new ShootTurning(14, 3, 5, 0, startAngle: 120, turn: 5, coolDown: 200),
                        new ShootTurning(14, 3, 5, 0, startAngle: 240, turn: 5, coolDown: 200),
                        new HpLessTransition(0.6667, "face1")
                        ),
                    new State("face1",
                        new BlobBrood(),
                        new TimedTransition(1000, "second")
                        ),
                    new State("second",
                        new ShootTurning(14, 2, 5, 0, startAngle: 0, turn: 5, coolDown: 200),
                        new ShootTurning(14, 2, 5, 0, startAngle: 120, turn: 5, coolDown: 200),
                        new ShootTurning(14, 2, 5, 0, startAngle: 240, turn: 5, coolDown: 200),
                        new HpLessTransition(0.3333, "face2")
                        ),
                    new State("face2",
                        new BlobBrood(),
                        new TimedTransition(1000, "third")
                        ),
                    new State("third",
                        new Swirl(0.137, 2, 10, false),
                        new ShootTurning(14, 3, 5, 0, startAngle: 0, turn: 5, coolDown: 200),
                        new ShootTurning(14, 3, 5, 0, startAngle: 120, turn: 5, coolDown: 200),
                        new ShootTurning(14, 3, 5, 0, startAngle: 240, turn: 5, coolDown: 200)
                        )
                    ),
                LeaderLoot()
            )
            .Init("LH Grotto Slime",
                new State(
                    new MinionHealthScale(true),
                    new Prioritize(
                        new Follow(0.3, 10, 4),
                        new Wander(0.15)
                        ),
                    new State("phase", Phase("go")),
                    new State("go",
                        new Shoot(10, 1, projectileIndex: 0, coolDown: 200)
                        )
                    )
            )
            .Init("LH Grotto Bat",
                new State(
                    new MinionHealthScale(true),
                    new Prioritize(
                        new Follow(0.84, 12, 1),
                        new Wander(0.5)
                        ),
                    new State("phase", Phase("go")),
                    new State("go",
                        new Shoot(12, 1, projectileIndex: 0, fixedAngle: 0, coolDown: 1200)
                        )
                    )
            )
            .Init("LH Grotto Rat",
                new State(
                    new MinionHealthScale(true),
                    new Swirl(0.948, 2.5, 12, true),
                    new State("phase", Phase("go")),
                    new State("go",
                        new Shoot(12, 1, projectileIndex: 0, fixedAngle: 0, coolDown: 1200)
                        )
                    )
            )

            .Init("LH Tormented Golem",
                new State(
                    new MinionHealthScale(true),
                    new SelfArmorBreak(),
                    new State("phase", Phase("chase")),
                    new State("chase",
                        new Follow(0.66, 12, 1),
                        new Shoot(14, 18, 20, 0, fixedAngle: 270, coolDown: 1400),
                        new HpLessTransition(0.66, "middle")
                        ),
                    new State("middle",
                        new ReturnToSpawn(false, 0.66),
                        new State("middle shield",
                            new SetHpShare(0.66),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(800, "middle on")
                            ),
                        new State("middle on",
                            new Shoot(12, 3, 20, 0, coolDown: 600),
                            new HpLessTransition(0.33, "lunge")
                            )
                        ),
                    new State("lunge",
                        new State("lunge shield",
                            new SetHpShare(0.33),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(800, "lunge on")
                            ),
                        new State("lunge on",
                            new Flash(0xffff0000, 0.3, 3),
                            new Charge(1.5, 10, 2000),
                            new Shoot(14, 18, 20, 0, fixedAngle: 270, coolDownOffset: 1400, coolDown: 1400)
                            )
                        )
                    ),
                LeaderLoot()
            )
            .Init("LH Golem of Anger",
                new State(
                    new MinionHealthScale(true),
                    new State("phase", Phase("calm")),
                    new State("calm",
                        new Shoot(12, 10, 36, 1, fixedAngle: 270, coolDown: 1400),
                        new Shoot(8, 1, projectileIndex: 0, coolDown: 200),
                        new PlayerWithinTransition(4.5, "angry")
                        ),
                    new State("angry",
                        new Flash(0xffff0000, 0.3, 3),
                        new Charge(1.0, 8, 1500),
                        new Shoot(12, 10, 36, 1, fixedAngle: 270, coolDown: 1400),
                        new Shoot(8, 1, projectileIndex: 0, coolDown: 200)
                        )
                    )
            )
            .Init("LH Golem of Fear",
                new State(
                    new MinionHealthScale(true),
                    new State("phase", Phase("circle")),
                    new State("circle",
                        new Swirl(0.75, 2, 12, false),
                        new Shoot(12, 4, 90, 1, fixedAngle: 180, coolDown: 2600),
                        new Shoot(12, 4, 90, 0, fixedAngle: 225, coolDown: 2600, coolDownOffset: 600),
                        new HpLessTransition(0.5, "hunt")
                        ),
                    new State("hunt",
                        new Swirl(0.75, 3, 12, true),
                        new Shoot(12, 4, 90, 1, fixedAngle: 180, coolDown: 2600),
                        new Shoot(12, 4, 90, 0, fixedAngle: 225, coolDown: 2600, coolDownOffset: 600)
                        )
                    )
            )
            .Init("LH Golem of Sorrow",
                new State(
                    new MinionHealthScale(true),
                    new StayBack(0.137, 4.5),
                    new State("phase", Phase("go")),
                    new State("go",
                        new Shoot(10, 2, 0, 0, coolDown: 400),
                        new Shoot(6, 12, 25, 1, coolDown: 2000)
                        )
                    )
            )

            .Init("LH Pot 1", new State(new MinionHealthScale(true)), PotLoot())
            .Init("LH Pot 2", new State(new MinionHealthScale(true), new SpawnOnDeath("LH Evil Spirit 1", 0.55)), PotLoot())
            .Init("LH Pot 3", new State(new MinionHealthScale(true), new SpawnOnDeath("LH Evil Spirit 2", 1)))
            .Init("LH Pot 4", new State(new MinionHealthScale(true), new SpawnOnDeath("LH Evil Spirit 2", 1)))
            .Init("LH Pot 5", new State(new MinionHealthScale(true), new SpawnOnDeath("LH Evil Spirit 2", 1)))
            .Init("LH Pot 6", new State(new MinionHealthScale(true), new SpawnOnDeath("LH Evil Spirit 2", 1)))
            .Init("LH Pot 7", new State(new MinionHealthScale(true), new SpawnOnDeath("LH Evil Spirit 2", 1)))
            .Init("LH Evil Spirit 1",
                new State(
                    new MinionHealthScale(true),
                    new Follow(0.74, 12, 1),
                    new State("phase", Phase("go")),
                    new State("go",
                        new Shoot(6, 1, projectileIndex: 0, coolDown: 2000)
                        )
                    )
            )
            .Init("LH Evil Spirit 3", new State(new FlameCircle()))
            .Init("LH Spectral Sentry", new State(new SpectralSentry("LH Spectral Sentry2", 16660, false)))
            .Init("LH Spectral Sentry2", new State(new SpectralSentry("LH Spectral Sentry3", 16660, true)))
            .Init("LH Spectral Sentry3", new State(new SpectralSentry("LH Spectral Sentry Dying", 16660, true)))
            .Init("LH Spectral Sentry Dying", new State(new SpectralSentry(null, 0, true)))
            .Init("LH Agonized Titan",
                new State(
                    new HallsHealthScale(0.5),
                    new TitanFight(),
                    new HallsDeath((halls, host, time) => halls.TitanDied())
                    ),
                new Threshold(0.025,
                    new ItemLoot("Potion of Defense", 0.5),
                    new ItemLoot("Potion of Attack", 0.25),
                    new ItemLoot("Potion of Dexterity", 0.25),
                    new ItemLoot("Potion of Speed", 0.25),
                    new ItemLoot("Potion of Vitality", 0.25),
                    new ItemLoot("Potion of Wisdom", 0.25)
                    )
            )

            .Init("LH Spawn Pillar",
                new State(
                    new HallsHealthScale(0.5),
                    new SpawnPillarGuard(),
                    new HallsDeath((halls, host, time) => halls.OpenSpawnSide(halls.PillarSide(host.X, host.Y)))
                    )
            )
            .Init("LH Wall Trap E", new State(new State("phase", Phase("go")), new State("go", new Shoot(12, 1, projectileIndex: 0, fixedAngle: 0, coolDown: 1200))))
            .Init("LH Wall Trap S", new State(new State("phase", Phase("go")), new State("go", new Shoot(12, 1, projectileIndex: 0, fixedAngle: 90, coolDown: 1200))))
            .Init("LH Wall Trap W", new State(new State("phase", Phase("go")), new State("go", new Shoot(12, 1, projectileIndex: 0, fixedAngle: 180, coolDown: 1200))))
            .Init("LH Wall Trap N", new State(new State("phase", Phase("go")), new State("go", new Shoot(12, 1, projectileIndex: 0, fixedAngle: 270, coolDown: 1200))))
            .Init("LH Grenade Trap Homing", new State(new State("phase", Phase("go")), new State("go", new Grenade(3, 150, 8, coolDown: 2000))))
            .Init("LH Marble Colossus Eye", new State(new MarbleEyeAura(false)))
            .Init("LH Halls Eye", new State(new MarbleEyeAura(true)))
            .Init("LH Halls Colossus Pillar", new State(new HallsPillar()));

        private static ILootDef[] LeaderLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.025,
                    new ItemLoot("Health Potion", 0.5),
                    new ItemLoot("Magic Potion", 0.5),
                    new ItemLoot("Gravel", 0.02)
                    )
            };
        }

        private static ILootDef[] PotLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.025,
                    new ItemLoot("Health Potion", 0.3),
                    new ItemLoot("Magic Potion", 0.3),
                    new ItemLoot("Tincture of Defense", 0.05),
                    new ItemLoot("Tincture of Dexterity", 0.05),
                    new ItemLoot("Tincture of Life", 0.05),
                    new ItemLoot("Tincture of Mana", 0.05),
                    new ItemLoot("Effusion of Defense", 0.01),
                    new ItemLoot("Effusion of Dexterity", 0.01),
                    new ItemLoot("Effusion of Life", 0.01),
                    new ItemLoot("Effusion of Mana", 0.01),
                    new ItemLoot("Potion of Speed", 0.02),
                    new ItemLoot("Potion of Defense", 0.02)
                    )
            };
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
