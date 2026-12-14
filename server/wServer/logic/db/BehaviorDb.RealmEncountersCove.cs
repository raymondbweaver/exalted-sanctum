using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State CoveEyeDying()
        {
            return new State("Dying",
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Fading",
                    new Shoot(20, 16, 22.5, 1, fixedAngle: 0, coolDown: 999999, coolDownOffset: 400),
                    new TimedTransition(800, "Dead")
                    ),
                new State("Dead", new Suicide())
                );
        }

        private static State CoveEyeParticles()
        {
            return new State(
                new State("Swirl",
                    new Protect(0.5, "Eye of the Storm", 10, 1, 0.5),
                    new EntityNotExistsTransition("Eye of the Storm", 10, "Gone")
                    ),
                new State("Gone", new Suicide())
                );
        }

        private static State CoveSlurp(string anchor)
        {
            return new State(
                new State("Alive",
                    new EntityNotExistsTransition("New Beer God", 30, "Gone"),
                    new State("Out",
                        new Protect(0.5, anchor, 20, 1.5, 0.8),
                        new Shoot(20, 1, projectileIndex: 0, fixedAngle: 0, coolDown: 300),
                        new TimedTransition(2500, "Pour")
                        ),
                    new State("Pour",
                        new Shoot(10, 3, 15, 1, coolDown: 1000),
                        new TimedTransition(5500, "Gone")
                        )
                    ),
                new State("Gone", new Suicide())
                );
        }

        private static State CoveBeerAnchor()
        {
            return new State(
                new State("Here", new EntityNotExistsTransition("New Beer God", 30, "Gone")),
                new State("Gone", new Suicide())
                );
        }

        private _ RealmEncountersCove = () => Behav()
            .Init("Crab Sovereign",
                new State(
                    new State("Alive",
                        OneHp(75000),
                        new State("Shielded",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new State("Arrive",
                                new Spawn("Royal Crab", 4, 1, coolDown: 999999),
                                new TimedTransition(1000, "Guarded")
                                ),
                            new State("Guarded",
                                new EntityNotExistsTransition("Royal Crab", 20, "Fight")
                                )
                            ),
                        new State("Fight",
                            new Prioritize(new StayCloseToSpawn(0.2, 3, true), new Wander(0.15)),
                            new Spawn("Royal Crab", 6, 0, coolDown: 8000),
                            new Shoot(14, 3, 12, 10, coolDown: 1000),
                            new State("Pincers",
                                new Shoot(16, 2, 40, 1, coolDown: 1500),
                                new ShootVolleys(16, new[] { V(2), V(3), V(4), V(5), V(6), V(7) }, 2500, 750),
                                new ShootTurning(16, 8, 45, 0, turn: 22.5, coolDown: 2000, coolDownOffset: 1000),
                                new TimedTransition(6000, "Tide")
                                ),
                            new State("Tide",
                                new Shoot(14, 5, 18, 8, coolDown: 1600),
                                new Shoot(14, 4, 90, 9, fixedAngle: 45, coolDown: 1600, coolDownOffset: 800),
                                new ShootVolleys(16, new[] { V(11), V(12), V(13), V(14) }, 2000, 400),
                                new ShootTurning(16, 6, 60, 15, coolDown: 1800, coolDownOffset: 900),
                                new TimedTransition(6000, "Pincers")
                                )
                            )
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("Royal Crab",
                new State(
                    new State("Circle",
                        new Orbit(0.45, 4, 20, "Crab Sovereign"),
                        new Shoot(10, 5, 20, 0, coolDown: 1500),
                        new EntityNotExistsTransition("Crab Sovereign", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("Eye of the Storm",
                new State(
                    new State("Alive",
                        OneHp(72000),
                        new SpawnAt("Eye of the Storm Particles 1", 0, 0),
                        new SpawnAt("Eye of the Storm Particles 2", 0, 0),
                        new SpawnAt("Eye of the Storm Particles 3", 0, 0),
                        new Prioritize(new StayCloseToSpawn(0.2, 3, true), new Wander(0.15)),
                        new State("Idle",
                            new PlayerWithinTransition(12, "Pick")
                            ),
                        new State("Fighting",
                            new HpLessOnceTransition(0.6, "Storm1"),
                            new HpLessOnceTransition(0.2, "Storm2"),
                            new State("Pick",
                                new RandomTransition(0, "Lightning", "Spirals", "Radials")
                                ),
                            new State("Lightning",
                                new Shoot(20, 4, 90, 5, fixedAngle: 135, coolDown: 300),
                                new Shoot(20, 3, 12, 4, fixedAngle: 45, coolDown: 1500),
                                new Shoot(20, 3, 12, 4, fixedAngle: 135, coolDown: 1500),
                                new Shoot(20, 3, 12, 4, fixedAngle: 225, coolDown: 1500),
                                new Shoot(20, 3, 12, 4, fixedAngle: 315, coolDown: 1500),
                                new Reproduce("Eye of the Storm Lightning", 20, 6, new Cooldown(900, 300), 6),
                                new Reproduce("Eye of the Storm Lightning", 20, 6, new Cooldown(900, 300), 12),
                                new Reproduce("Eye of the Storm Lightning", 20, 6, new Cooldown(900, 300), 20),
                                new TimedTransition(8000, "Pick")
                                ),
                            new State("Spirals",
                                new ShootTurning(20, 4, 90, 1, turn: 15, coolDown: 300),
                                new ShootTurning(20, 16, 22.5, 0, turn: 11.25, coolDown: 2000, coolDownOffset: 1000),
                                new TimedTransition(8000, "Pick")
                                ),
                            new State("Radials",
                                new ShootTurning(20, 12, 30, 3, coolDown: 1600),
                                new ShootTurning(20, 12, 30, 2, startAngle: 15, coolDown: 1600, coolDownOffset: 800),
                                new TimedTransition(8000, "Pick")
                                ),
                            new State("Storm1",
                                new Spawn("Eye of the Storm Tornado", 4, 1, coolDown: 999999),
                                new TimedTransition(400, "Pick")
                                ),
                            new State("Storm2",
                                new Spawn("Eye of the Storm Tornado", 4, 1, coolDown: 999999),
                                new TimedTransition(400, "Pick")
                                )
                            )
                        ),
                    CoveEyeDying()
                    )
            )
            .Init("Eye of the Storm Tornado",
                new State(
                    new State("Circle",
                        new Orbit(0.5, 9, 30, "Eye of the Storm"),
                        new ShootTurning(15, 3, projectileIndex: 0, scatter: true, coolDown: 1000),
                        new EntityNotExistsTransition("Eye of the Storm", 40, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Eye of the Storm Lightning",
                new State(
                    new State("Strike",
                        new SelfBlast(2, 125, 999999, 1100, ConditionEffectIndex.Slowed, 1000, color: 0xFFFF00),
                        new TimedTransition(2800, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Eye of the Storm Particles 1", CoveEyeParticles())
            .Init("Eye of the Storm Particles 2", CoveEyeParticles())
            .Init("Eye of the Storm Particles 3", CoveEyeParticles())

            .Init("Bilgewater's Galleon",
                new State(
                    new State("Alive",
                        OneHp(90000),
                        new SpawnAt("Beached Cannon", -11, 7),
                        new SpawnAt("Beached Cannon", -6, 7),
                        new SpawnAt("Beached Cannon", -1, 7),
                        new SpawnAt("Beached Cannon", 4, 7),
                        new SpawnAt("Beached Cannon", 9, 7),
                        new SpawnAt("Bilgewater's Galleon Water Disperse", 0, 0),
                        new State("Idle",
                            new CircleHome(1.5, 2),
                            new PlayerWithinTransition(14, "Fight")
                            ),
                        new State("Fight",
                            new SpawnAt(GalleonShots.HelperA, 0, 0),
                            new HpLessOnceTransition(0.5, "ParrotBarrier"),
                            new HpLessOnceTransition(0.08, "AbandonShip"),
                            new State("IslandBuster",
                                new Taunt("Island Buster"),
                                new GalleonGoHome(5),
                                new GalleonBuster(1000, 0),
                                new GalleonRing(0, 15, 24, -73, 5, 600, 200),
                                new TimedTransition(15000, "CarpetBomb")
                                ),
                            new State("CarpetBomb",
                                new Taunt("Carpet Bomb"),
                                new GalleonGoHome(5),
                                new GalleonCarpetBomb(1000),
                                new GalleonRing(2, 12, 18, -18, 0, 1600, 1200, jitterDeg: 6),
                                new TimedTransition(15000, "CannonBarrage")
                                ),
                            new State("CannonBarrage",
                                new Taunt("Cannon Barrage"),
                                new GalleonRing(1, 8, 45, -125, 55, 1000, 200),
                                new GalleonFans(1400, 200),
                                new TimedTransition(15000, "IslandBuster"),
                                new State("Weigh", new TimedTransition(400, "Sail")),
                                new State("Sail", new CircleHome(1.5, 2))
                                ),
                            new State("ParrotBarrier",
                                new Taunt("Parrot Barrier"),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new GalleonGoHome(5),
                                new TimedTransition(4000, "IslandBuster"),
                                new State("Gather", new TimedTransition(1000, "Flock")),
                                new State("Flock", new Spawn("Galleon Parrot", 17, 5.0 / 17 + 0.01, 233))
                                ),
                            new State("AbandonShip",
                                new Taunt("Abandon Ship!"),
                                new Flash(0xffffff, 0.5, 9999999),
                                new GalleonBuster(1000, 1600),
                                new GalleonFans(1400, 1800),
                                new GalleonRing(1, 8, 45, -172, 8, 600, 1800),
                                new GalleonRing(3, 4, 9, 32, 50, 3000, 1800, cone: false),
                                new State("Brace",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new TimedTransition(1200, "Drift")
                                    ),
                                new State("Drift",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new GalleonGoHome(1.25, 0, -1),
                                    new TimedTransition(400, "Swarm")
                                    ),
                                new State("Swarm",
                                    new GalleonGoHome(1.25, 0, -1),
                                    new Spawn("Galleon Parrot", 30, 2.0 / 30 + 0.01, 900),
                                    new State("Shielded",
                                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                        new TimedTransition(4600, "Open")
                                        ),
                                    new State("Open")
                                    )
                                )
                            )
                        ),
                    Dying(fadeMs: 0)
                    )
            )
            .Init(GalleonShots.HelperA,
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition("Bilgewater's Galleon", 80, "Gone"),
                        new State("Wait", new TimedTransition(200, "Scout")),
                        new State("Scout",
                            new SpawnAt(GalleonShots.HelperB, 0, 0),
                            new GalleonScout()
                            )
                        ),
                    new State("Gone", new TimedTransition(200, "Dead")),
                    new State("Dead", new Suicide())
                    )
            )
            .Init(GalleonShots.HelperB,
                new State(
                    new State("Alive",
                        new GalleonTrail(),
                        new EntityNotExistsTransition("Bilgewater's Galleon", 80, "Gone")
                        ),
                    new State("Gone", new TimedTransition(400, "Dead")),
                    new State("Dead", new Suicide())
                    )
            )
            .Init("Galleon Cannon Target",
                new State(
                    new State("Mark", new TimedTransition(800, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Bilgewater's Galleon Water Disperse",
                new State(
                    new State("Stand", new EntityNotExistsTransition("Bilgewater's Galleon", 20, "Last")),
                    new State("Last", new LayGround("Bilgewater's Galleon draining", 1000), new LayGround("Bilgewater's Galleon drained", 2190),
                        new TimedTransition(2200, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Galleon Parrot",
                new State(
                    new EntityNotExistsTransition("Bilgewater's Galleon", 30, "Gone"),
                    new State("Pick", new RandomTransition(0, "Clockwise", "Anticlockwise")),
                    new State("Clockwise", new Orbit(0.317, 3, 20, "Bilgewater's Galleon", 0.072, 0.5)),
                    new State("Anticlockwise", new Orbit(0.317, 3, 20, "Bilgewater's Galleon", 0.072, 0.5, reverse: true)),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Beached Cannon",
                new State(
                    new State("Alive",
                        new EntityNotExistsTransition("Bilgewater's Galleon", 40, "Linger"),
                        new State("Ready",
                            new HpLessTransition(2.0 / 1500, "Fire")
                            ),
                        new State("Fire",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new BeachedCannonFire(),
                            new TimedTransition(600, "Reload")
                            ),
                        new State("Reload",
                            new FullHp(),
                            new TimedTransition(200, "Ready")
                            )
                        ),
                    new State("Linger", new TimedTransition(10000, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Beached Cannon Ball",
                new State(
                    new State("Fly", new BeachedCannonFlight(3000))
                    )
            )
            .Init("Beached Cannon Explosion",
                new State(
                    new State("Boom", new PlaySound(0), new TimedTransition(600, "Gone")),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("New Beer God",
                new State(
                    new State("Waiting",
                        new PlayerWithinTransition(12, "Brawl")
                        ),
                    new State("Fight",
                        new SpawnAt("New Beer God Anchor N", 0, -8),
                        new SpawnAt("New Beer God Anchor E", 8, 0),
                        new SpawnAt("New Beer God Anchor S", 0, 8),
                        new SpawnAt("New Beer God Anchor W", -8, 0),
                        new Prioritize(new StayCloseToSpawn(0.2, 3, true), new Wander(0.15)),
                        new State("Brawl",
                            new Shoot(12, 3, 20, 0, coolDown: 1500),
                            new Shoot(12, 1, projectileIndex: 2, coolDown: 2000, coolDownOffset: 1000),
                            new Shoot(12, 12, 30, 1, coolDown: 3000, coolDownOffset: 1500),
                            new TimedTransition(8000, "Slurp")
                            ),
                        new State("Slurp",
                            new SpawnAt("New Beer God Slurp N", 0, 0),
                            new SpawnAt("New Beer God Slurp E", 0, 0),
                            new SpawnAt("New Beer God Slurp S", 0, 0),
                            new SpawnAt("New Beer God Slurp W", 0, 0),
                            new ShootTurning(16, 8, 45, 3, turn: 22.5, coolDown: 1500),
                            new Shoot(12, 1, projectileIndex: 0, coolDown: 2000, coolDownOffset: 750),
                            new TimedTransition(9000, "Brawl")
                            )
                        )
                    )
            )
            .Init("New Beer God Slurp N", CoveSlurp("New Beer God Anchor N"))
            .Init("New Beer God Slurp E", CoveSlurp("New Beer God Anchor E"))
            .Init("New Beer God Slurp S", CoveSlurp("New Beer God Anchor S"))
            .Init("New Beer God Slurp W", CoveSlurp("New Beer God Anchor W"))
            .Init("New Beer God Anchor N", CoveBeerAnchor())
            .Init("New Beer God Anchor E", CoveBeerAnchor())
            .Init("New Beer God Anchor S", CoveBeerAnchor())
            .Init("New Beer God Anchor W", CoveBeerAnchor())
            ;
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
