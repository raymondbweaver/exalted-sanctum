using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static IStateChildren ReefsCoral(double radius, double deg)
        {
            double a = deg * Math.PI / 180;
            return new SpawnAt("World's Oyster Coral Spawner", radius * Math.Cos(a), radius * Math.Sin(a));
        }

        private static IEnumerable<IStateChildren> ReefsCoralRing(double radius, int count, double startDeg)
        {
            for (int i = 0; i < count; i++)
                yield return ReefsCoral(radius, startDeg + 360.0 * i / count);
        }

        private static State ReefsCoralBed(string name, string next)
        {
            var children = new List<IStateChildren>();
            children.AddRange(ReefsCoralRing(4.5, 6, 30));
            children.AddRange(ReefsCoralRing(9, 12, 0));
            children.Add(new TimedTransition(200, next));
            return new State(name, children.ToArray());
        }

        private static State ReefsBarnacleHunt(string name, double below = 0, string next = null)
        {
            var parts = new List<IStateChildren>
            {
                new Prioritize(new StayCloseToSpawn(0.3, 10, true), new Follow(0.3, 12, 3), new Wander(0.15)),
                new Shoot(12, 3, 15, 1, coolDown: 1600),
                new Shoot(12, 5, 12, 2, coolDown: 2400, coolDownOffset: 400),
                new Shoot(12, 5, 12, 3, coolDown: 2400, coolDownOffset: 400),
                new Shoot(12, 5, 12, 4, coolDown: 2400, coolDownOffset: 400),
                new Shoot(12, 2, 20, 14, coolDown: 2000, coolDownOffset: 1000),
                new Shoot(12, 4, 90, 15, coolDown: 3000, coolDownOffset: 1400),
                new Shoot(12, 1, projectileIndex: 17, coolDown: 1000, coolDownOffset: 200)
            };
            if (next != null) parts.Add(new HpLessTransition(below, next));
            return new State(name, parts.ToArray());
        }

        private static State ReefsBarnacleCling(string name, string next)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new Shoot(14, 8, 45, 0, coolDown: 4000),
                new Shoot(14, 6, 60, 5, coolDown: 3000, coolDownOffset: 1500),
                new Shoot(14, 3, 30, 6, coolDown: 2000, coolDownOffset: 600),
                new Shoot(14, 3, 30, 7, coolDown: 2000, coolDownOffset: 600),
                new Shoot(14, 3, 30, 8, coolDown: 2000, coolDownOffset: 600),
                new Shoot(14, 3, 30, 9, coolDown: 2000, coolDownOffset: 600),
                new Shoot(14, 1, projectileIndex: 13, coolDown: 2500, coolDownOffset: 1200),
                new Shoot(14, 10, 36, 16, coolDown: 5000, coolDownOffset: 2500),
                new Grenade(2.5, 100, 10, coolDown: 3000),
                new State(name + " toss",
                    new TossObject("Barnacle Rock", 5, 45, coolDown: 999999),
                    new TossObject("Barnacle Rock", 5, 135, coolDown: 999999),
                    new TossObject("Barnacle Rock", 5, 225, coolDown: 999999),
                    new TossObject("Barnacle Rock", 5, 315, coolDown: 999999),
                    new TimedTransition(2000, name + " held")
                    ),
                new State(name + " held",
                    new EntityNotExistsTransition("Barnacle Rock", 20, next),
                    new TimedTransition(20000, next)
                    )
                );
        }

        private _ RealmEncountersReefs = () => Behav()
            .Init("Big Barnacle",
                new State(
                    new State("Alive",
                        OneHp(90000),
                        ReefsBarnacleHunt("Hunt1", 0.75, "Cling1"),
                        ReefsBarnacleCling("Cling1", "Hunt2"),
                        ReefsBarnacleHunt("Hunt2", 0.5, "Cling2"),
                        ReefsBarnacleCling("Cling2", "Hunt3"),
                        ReefsBarnacleHunt("Hunt3", 0.25, "Cling3"),
                        ReefsBarnacleCling("Cling3", "Hunt4"),
                        ReefsBarnacleHunt("Hunt4")
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("Barnacle Rock",
                new State(
                    new State("Burrowed",
                        new Shoot(12, 3, 20, 0, coolDown: 1500),
                        new EntityNotExistsTransition("Big Barnacle", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("World's Oyster",
                new State(
                    new State("Alive",
                        OneHp(65000),
                        ReefsCoralBed("Coral", "Waiting"),
                        new State("Waiting",
                            new PlayerWithinTransition(12, "Pearls")
                            ),
                        new State("Pearls",
                            new Spawn("World's Pearl", 2, 1, coolDown: 999999),
                            new TimedTransition(200, "Shell")
                            ),
                        new State("Shell",
                            new Shoot(12, 12, 30, 0, coolDown: 2400),
                            new ShootTurning(14, 3, 120, 3, turn: 20, coolDown: 600),
                            new Shoot(14, 5, 12, 8, coolDown: 1600, coolDownOffset: 800),
                            new Shoot(14, 2, 30, 1, coolDown: 3000, coolDownOffset: 1200),
                            new TimedTransition(8000, "Deep")
                            ),
                        new State("Deep",
                            new Shoot(14, 1, projectileIndex: 2, coolDown: 1000),
                            new Shoot(14, 8, 45, 4, coolDown: 2000, coolDownOffset: 400),
                            new Shoot(14, 3, 25, 5, coolDown: 1500, coolDownOffset: 800),
                            new Shoot(15, 6, 60, 6, coolDown: 2500, coolDownOffset: 1200),
                            new Shoot(15, 2, 20, 7, coolDown: 1200, coolDownOffset: 600),
                            new TimedTransition(8000, "Shell")
                            )
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("World's Pearl",
                new State(
                    new State("Alive",
                        OneHp(15000),
                        new Orbit(0.3, 3, 10, "World's Oyster"),
                        new Shoot(12, 3, 20, 0, coolDown: 2000),
                        new EntityNotExistsTransition("World's Oyster", 30, "Gone")
                        ),
                    Dying(fadeMs: 800),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("World's Oyster Coral Spawner",
                new State(
                    new State("Coral",
                        new EntityNotExistsTransition("World's Oyster", 30, "Gone"),
                        new State("Small",
                            new RemoveEntity("World's Oyster Coral Large", 1, "World's Oyster Coral Large"),
                            new SpawnAt("World's Oyster Coral Small", 0, 0),
                            new HpLessTransition(2.0 / 6000, "Large")
                            ),
                        new State("Large",
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new RemoveEntity("World's Oyster Coral Small", 1, "World's Oyster Coral Small"),
                            new SpawnAt("World's Oyster Coral Large", 0, 0),
                            new TimedTransition(10000, "Regrow")
                            ),
                        new State("Regrow",
                            new Transform("World's Oyster Coral Spawner")
                            )
                        ),
                    new State("Gone",
                        new RemoveEntity("World's Oyster Coral Small", 1, "World's Oyster Coral Small"),
                        new RemoveEntity("World's Oyster Coral Large", 1, "World's Oyster Coral Large"),
                        new Suicide()
                        )
                    )
            )

            .Init("Astral Rift",
                new State(
                    new State("Alive",
                        OneHp(50000),
                        new ShootTurning(12, 4, 90, 0, turn: 15, coolDown: 400),
                        new State("Untouched",
                            new DamageTakenTransition(0.00001, "Guarded")
                            ),
                        new State("Guarded",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new State("Summon guards",
                                new Spawn("Astral Rift Guard", 3, 1, coolDown: 999999),
                                new TimedTransition(1000, "Held by guards")
                                ),
                            new State("Held by guards",
                                new EntityNotExistsTransition("Astral Rift Guard", 30, "Open")
                                )
                            ),
                        new State("Open",
                            new HpLessTransition(0.5, "Beast")
                            ),
                        new State("Beast",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new State("Summon beast",
                                new Spawn("Astral Rift Beast", 1, 1, coolDown: 999999),
                                new TimedTransition(1000, "Held by beast")
                                ),
                            new State("Held by beast",
                                new EntityNotExistsTransition("Astral Rift Beast", 30, "Twirling")
                                )
                            ),
                        new State("Twirling",
                            new ShootTurning(12, 2, 180, 1, turn: -20, coolDown: 400, coolDownOffset: 200)
                            )
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("Astral Rift Guard",
                new State(
                    new State("Guard",
                        new Prioritize(new StayCloseToSpawn(0.5, 10, true), new Follow(0.4, 4, 1),
                            new Orbit(0.5, 4, 10, "Astral Rift")),
                        new Shoot(6, 2, 20, 0, coolDown: 800),
                        new EntityNotExistsTransition("Astral Rift", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Astral Rift Beast",
                new State(
                    new State("Hunt",
                        new Prioritize(new StayCloseToSpawn(0.5, 12, true), new Follow(0.5, 12, 1), new Wander(0.25)),
                        new Shoot(6, 3, 20, 0, coolDown: 1000),
                        new EntityNotExistsTransition("Astral Rift", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )

            .Init("Goblin Patriarch",
                new State(
                    new GoblinVillage("Goblin Village Bush", 10.5, 14.5),
                    new Spawn("Goblin Patriarch Villager", 5, 0.2, refill: 7000),
                    new State("Hiding",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(4.5, "Light")
                        ),
                    new State("Light",
                        new GoblinWalk(GoblinWalkKind.Circle, 3.5, 2, 400),
                        new TavernVolleys(new[]
                        {
                            new TavernVolley(0, 0, 6, 10, TavernAim.Fixed, 285, 45),
                            new TavernVolley(0, 9, 1, 0, TavernAim.Fixed, 210, 45),
                            new TavernVolley(0, 6, 1, 0, TavernAim.Fixed, 230, 45),
                            new TavernVolley(0, 7, 1, 0, TavernAim.Fixed, 250, 45),
                            new TavernVolley(0, 3, 6, 10, TavernAim.Fixed, 105, 45),
                            new TavernVolley(0, 7, 1, 0, TavernAim.Fixed, 60, 45),
                            new TavernVolley(0, 8, 1, 0, TavernAim.Fixed, 40, 45),
                            new TavernVolley(0, 9, 1, 0, TavernAim.Fixed, 20, 45),
                            new TavernVolley(200, 1, 4, 10, TavernAim.Fixed, 295, 45),
                            new TavernVolley(0, 4, 4, 10, TavernAim.Fixed, 115, 45),
                            new TavernVolley(200, 2, 2, 10, TavernAim.Fixed, 305, 45),
                            new TavernVolley(0, 5, 2, 10, TavernAim.Fixed, 125, 45)
                        }, firstMs: 1000, loopMs: 800),
                        new HpLessTransition(0.5, "Fire"),
                        new State("Come",
                            new Taunt("Come into light little ones."),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2200, "Fight")
                            ),
                        new State("Fight")
                        ),
                    new State("Fire",
                        new GoblinWalk(GoblinWalkKind.Home, 10),
                        new GoblinRingVolley(11, 8, 1, -18, 7, 50, -93, 2000),
                        new GoblinToss("Goblin Patriarch Fire", 3, 11.5, 30, 23, 1200, 2000, 1000),
                        new HpLessTransition(0.3, "Bombs"),
                        new State("NoHiding",
                            new Taunt("Light fire, no more hiding!"),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Burn")
                            ),
                        new State("Burn")
                        ),
                    new State("Bombs",
                        new GoblinWalk(GoblinWalkKind.Jitter, 3.25),
                        new Shoot(14, 4, 11, 10, coolDownOffset: 1200, coolDown: new Cooldown(500, 100)),
                        new GoblinToss("Goblin Patriarch Bomb", 1, 6, 30, 71, 800, 1000, 800),
                        new HpLessTransition(0.05, "Hurt"),
                        new State("Magik",
                            new Taunt("Kekeke! Eat my magik bombs!"),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2000, "Throw")
                            ),
                        new State("Throw")
                        ),
                    new State("Hurt",
                        new Taunt("Oof, it hurt..."),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TavernVolleys(new[] { new TavernVolley(0, 10, 9, 40, TavernAim.Fixed, 0) }, firstMs: 1000, loop: false),
                        new TimedTransition(1200, "Dead")
                        ),
                    new State("Dead", new Suicide())
                    )
            )
            .Init("Goblin Patriarch Villager",
                new State(
                    new TimedEffect(ConditionEffectIndex.Invincible, 3000),
                    new Prioritize(new Follow(0.276, 4.5, 0), new Wander(0.276)),
                    new State("Idle",
                        new PlayerWithinTransition(15, "Far")
                        ),
                    new State("Far",
                        new Shoot(15, 3, 120, 0, fixedAngle: 90, coolDown: 800),
                        new PlayerWithinTransition(4.5, "Near"),
                        new NoPlayerWithinTransition(15, "Idle")
                        ),
                    new State("Near",
                        new Shoot(4.5, 3, 16, 0, coolDown: 1000),
                        new NoPlayerWithinTransition(4.5, "Far")
                        )
                    )
            )
            .Init("Goblin Patriarch Fire",
                new State(
                    new State("Burning",
                        new GoblinWalk(GoblinWalkKind.Jitter, 1.25),
                        new Shoot(1.5, 1, projectileIndex: 0, fixedAngle: 90, coolDown: 200),
                        new GoblinBurn("Goblin Village Bush", 1.0, 1200),
                        new TimedTransition(5000, "Out")
                        ),
                    new State("Out",
                        new Shoot(10, 6, 60, 1, fixedAngle: 150, coolDown: 999999),
                        new TimedTransition(200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Goblin Patriarch Bomb",
                new State(
                    new State("Fuse",
                        new Flash(0xFF5349, 0.25, 6),
                        new TimedTransition(1400, "Burst")
                        ),
                    new State("Burst",
                        new Shoot(15, 12, 30, 0, fixedAngle: 165, coolDown: 999999),
                        new TimedTransition(200, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("New Beach Bum",
                new State(
                    new SpawnOnDeath("Beachzone Portal", 1),
                    new State("Lazy",
                        new StayCloseToSpawn(0.2, 4),
                        new Wander(0.2),
                        new HpLessTransition(0.25, "Flee")
                        ),
                    new State("Flee",
                        new Prioritize(
                            new StayBack(0.6, 10),
                            new Wander(0.2)
                            )
                        )
                    )
            )
            ;
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
