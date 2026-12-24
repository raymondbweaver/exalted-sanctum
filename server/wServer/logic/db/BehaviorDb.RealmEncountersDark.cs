using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static IStateChildren DarkCure(string cure, double radius, double deg)
        {
            double a = deg * Math.PI / 180;
            return new SpawnAt(cure, radius * Math.Cos(a), radius * Math.Sin(a));
        }

        private static IEnumerable<IStateChildren> DarkRing(string cure, double radius, int count, double startDeg)
        {
            for (int i = 0; i < count; i++)
                yield return DarkCure(cure, radius, startDeg + 360.0 * i / count);
        }

        private static State DarkBeat(string name, double below = 0, string next = null)
        {
            var waves = new Shoot(16, 8, 45, 0, coolDown: 3000);
            var bolts = new Shoot(16, 3, 15, 1, coolDown: 1500, coolDownOffset: 750);
            return next == null ? new State(name, waves, bolts) : new State(name, waves, bolts, new HpLessTransition(below, next));
        }

        private _ RealmEncountersDark = () => Behav()
            .Init("Bloodroot Heart",
                new State(
                    new State("Alive",
                        OneHp(130000),
                        new Spawn("Bloodroot Heart Red Blood Cell", 4, 1, coolDown: 999999),
                        DarkBeat("Beat1", 0.75, "Clot1"),
                        new State("Clot1",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Spawn("Bloodroot Heart White Blood Cell", 2, 1, coolDown: 999999),
                            new TimedTransition(2000, "Beat2")
                            ),
                        DarkBeat("Beat2", 0.5, "Clot2"),
                        new State("Clot2",
                            new Taunt("Ba-dum.. Ba-dum.. Ba-dum.."),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Spawn("Bloodroot Heart White Blood Cell", 2, 1, coolDown: 999999),
                            new TimedTransition(2000, "Beat3")
                            ),
                        DarkBeat("Beat3", 1.0 / 3, "Swell"),
                        new State("Swollen",
                            new MwGrow(200, 2, 200, 250),
                            new State("Swell",
                                new Taunt("Ba-dum-ba-dum-ba-dum"),
                                new Flash(0xF28500, 0.75, 100000000),
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new Spawn("Bloodroot Heart White Blood Cell", 2, 1, coolDown: 999999),
                                new TimedTransition(3000, "Beat4")
                                ),
                            DarkBeat("Beat4")
                            )
                        ),
                    Dying(fadeMs: 800)
                    )
            )
            .Init("Bloodroot Heart Red Blood Cell",
                new State(
                    new State("Circle",
                        new Orbit(0.5, 5, 20, "Bloodroot Heart"),
                        new Shoot(6, 1, coolDown: 1600),
                        new EntityNotExistsTransition("Bloodroot Heart", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            .Init("Bloodroot Heart White Blood Cell",
                new State(
                    new State("Hunt",
                        new Prioritize(new StayCloseToSpawn(0.4, 12, true), new Follow(0.4, 12, 2), new Wander(0.2)),
                        new Shoot(8, 3, 15, 0, coolDown: 1500),
                        new Shoot(10, 1, projectileIndex: 1, coolDown: 2500, coolDownOffset: 750),
                        new EntityNotExistsTransition("Bloodroot Heart", 30, "Gone")
                        ),
                    new State("Gone", new Suicide())
                    )
            )
            ;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
