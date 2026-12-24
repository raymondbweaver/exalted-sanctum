using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static State LegionSpikes(string name, string next)
        {
            return new State(name,
                new ShootVolleys(16, new[] { V(4, 1, 0, 80), V(4, 1, 0, -100) }, 800),
                new ShootVolleys(16, new[] { V(5, 2, 40, -80), V(5, 2, 40, 100) }, 800, 200),
                new ShootVolleys(16, new[] { V(6, 1, 0, 100), V(6, 1, 0, -80) }, 800, 400),
                new ShootVolleys(16, new[] { V(7, 2, 40, -100), V(7, 2, 40, 80) }, 800, 600),
                new TimedTransition(2000, next)
                );
        }

        private static State LegionRings(string name, string next)
        {
            return new State(name,
                new Shoot(14, 8, 45, 8, coolDown: 1000, coolDownOffset: 200),
                new TimedTransition(2800, next)
                );
        }

        private static State LegionSword(string name, double angle, string next, bool drawing = false)
        {
            var parts = new System.Collections.Generic.List<IStateChildren>
            {
                new ShootVolleys(14, new[] { V(17, 4, 35, 0), V(17, 4, 35, 180) }, 600),
                new Shoot(20, 5, 20, 16, fixedAngle: angle - 10, coolDown: 1200),
                new Shoot(20, 5, 20, 16, fixedAngle: angle + 170, coolDown: 1200),
                new Shoot(20, 5, 20, 16, fixedAngle: angle + 10, coolDown: 1200, coolDownOffset: 600),
                new Shoot(20, 5, 20, 16, fixedAngle: angle + 190, coolDown: 1200, coolDownOffset: 600),
                new TimedTransition(3000, next)
            };
            if (drawing)
            {
                parts.Add(new Taunt("My refined sword skills are beyond your comprehension!"));
                parts.Add(new State(name + " guarded", new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(1000, name + " open")));
                parts.Add(new State(name + " open"));
            }
            return new State(name, parts.ToArray());
        }

        private static IStateChildren[] LegionMajorSweep()
        {
            var o = new IStateChildren[12];
            for (int k = 0; k < 12; k++)
                o[k] = new Shoot(18, 2, 40, 2, angleOffset: k < 7 ? 24 - 8 * k : -72 + 8 * k, coolDown: 4800, coolDownOffset: k * 400);
            return o;
        }

        private static State LegionGeneralDying()
        {
            return new State("Dying",
                new Taunt("I have never met such a fearsome band of deviants until today...",
                    "Death on the battlefield is welcome to a soldier..."),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new State("Fading",
                    new Shoot(20, 8, 45, 0, fixedAngle: 0, coolDown: 999999, coolDownOffset: 2000),
                    new TimedTransition(2200, "Dead")
                    ),
                new State("Dead", new Suicide())
                );
        }

        private static State LegionMinotaurDying()
        {
            return new State("Dying",
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Fading",
                    new Shoot(20, 16, 22.5, 0, fixedAngle: 0, coolDown: 999999, coolDownOffset: 400),
                    new TimedTransition(800, "Dead")
                    ),
                new State("Dead", new Suicide())
                );
        }

        private static State MinotaurFans(string name, double angle, string next)
        {
            var parts = new System.Collections.Generic.List<IStateChildren>();
            for (int k = 0; k < 4; k++)
                parts.Add(new Shoot(20, 6, 13, 2, fixedAngle: angle + 90 * k, coolDown: 1000));
            parts.Add(new TimedTransition(2000, next));
            return new State(name, parts.ToArray());
        }

        private static IStateChildren[] MinotaurCircle(IStateChildren extra)
        {
            return new IStateChildren[]
            {
                new ConditionalEffect(ConditionEffectIndex.Armored),
                new Orbit(0.6, 6, 20, "Maze Minotaur Anchor"),
                new ShootVolleys(14, new[] { V(3), V(4), V(5) }, 400),
                new Shoot(14, 3, 25, 6, angleOffset: 180, coolDown: 800, coolDownOffset: 200),
                new Shoot(20, 1, projectileIndex: 7, fixedAngle: 90, coolDown: 200),
                extra
            };
        }

        private static State LegionAnchor(string boss)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Settling", new TimedTransition(1000, "Watching")),
                new State("Watching", new EntityNotExistsTransition(boss, 40, "Cleared")),
                new State("Cleared", new Suicide())
                );
        }

        private _ RealmEncountersLegion = () => Behav()
            .Init("Legion General",
                new State(
                    new State("Alive",
                        OneHp(90000),
                        new State("Waiting",
                            new PlayerWithinTransition(14, "Opening")
                            ),
                        new State("Opening",
                            new TossObject("Legion Major", 8, 90, coolDown: 999999),
                            new TossObject("Legion Major", 8, 210, coolDown: 999999),
                            new TossObject("Legion Major", 8, 330, coolDown: 999999),
                            new TossObject("Legion Spear", 10, coolDown: 2000, coolDownOffset: 1000),
                            new HpLessTransition(0.55, "Above half"),
                            LegionSpikes("Opening spikes", "Opening rings"),
                            LegionRings("Opening rings", "Opening spikes")
                            ),
                        new State("Above half",
                            new HpLessTransition(0.5, "No army"),
                            LegionSpikes("Spikes", "Rings"),
                            LegionRings("Rings", "Spikes")
                            ),
                        new State("No army",
                            new Taunt("Guh, I need no army to defeat the likes of you!"),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Order(30, "Legion Major", "Advance"),
                            new TimedTransition(5000, "Sword draw")
                            ),
                        new State("Sword",
                            new Prioritize(new StayCloseToSpawn(0.23, 1, true), new Wander(0.23)),
                            LegionSword("Sword draw", 80, "Sword 320", true),
                            LegionSword("Sword 320", 320, "Sword 80"),
                            LegionSword("Sword 80", 80, "Sword 20"),
                            LegionSword("Sword 20", 20, "Sword 80 again"),
                            LegionSword("Sword 80 again", 80, "Sword 320")
                            )
                        ),
                    LegionGeneralDying()
                    )
            )
            .Init("Legion Major",
                new State(
                    new State("Hold",
                        With(LegionMajorSweep(),
                            new Spawn("Legion Footsoldier", 2, 1, coolDown: 999999),
                            new State("Hold guarded",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new PlayerWithinTransition(7, "Hold open")
                                ),
                            new State("Hold open")
                            )
                        ),
                    new State("Advance",
                        new Prioritize(new Follow(0.14, 14, 6), new Wander(0.07)),
                        new Shoot(12, 1, projectileIndex: 1, coolDown: 800),
                        new State("Advance guarded",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new PlayerWithinTransition(7, "Advance open")
                            ),
                        new State("Advance open")
                        )
                    )
            )
            .Init("Legion Footsoldier",
                new State(
                    new Prioritize(new StayCloseToSpawn(0.32, 8, true), new Follow(0.32, 10, 2), new Wander(0.16)),
                    new Shoot(10, 2, 20, 0, coolDown: 1400),
                    new Shoot(4.5, 1, projectileIndex: 1, coolDown: 2000, coolDownOffset: 1000),
                    new Shoot(9, 3, 12, 2, coolDown: 1800, coolDownOffset: 600),
                    new Shoot(12, 1, projectileIndex: 3, coolDown: 2400, coolDownOffset: 1200)
                    )
            )
            .Init("Legion Spear",
                new State(
                    new State("Stuck",
                        new ShootTurning(10, 4, 90, 0, turn: 45, coolDown: 1000),
                        new TimedTransition(8000, "Spent")
                        ),
                    new State("Spent", new Suicide())
                    )
            )
            .Init("Legion Spear Telegraph",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new State("Marked", new TimedTransition(1500, "Cleared")),
                    new State("Cleared", new Suicide())
                    )
            )
            .Init("Legion Centre Anchor", LegionAnchor("Legion General"))

            .Init("Maze Minotaur",
                new State(
                    new SpawnOnDeath("Puppet Encore Portal", 1),
                    new State("Alive",
                        OneHp(90000),
                        new State("Waiting",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new PlayerWithinTransition(11, "Wake")
                            ),
                        new State("Wake",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new Spawn("Maze Minotaur Anchor", 1, 1, coolDown: 999999),
                            new TimedTransition(2000, "Phase 1")
                            ),
                        new State("Phase 1",
                            new SetAltTexture(0),
                            new TimedTransition(13000, "Pause"),
                            new HpLessTransition(0.192, "Rage start"),
                            new State("Pick",
                                new ConditionalEffect(ConditionEffectIndex.Armored),
                                new RandomTransition(0, "Stand", "Circle")
                                ),
                            new State("Stand",
                                new ConditionalEffect(ConditionEffectIndex.Armored),
                                new ShootVolleys(14, new[] { V(3, 2, 40), V(4, 2, 40), V(5, 2, 40) }, 1500),
                                MinotaurFans("Stand 321", 321, "Stand 351"),
                                MinotaurFans("Stand 351", 351, "Stand 21"),
                                MinotaurFans("Stand 21", 21, "Stand 321")
                                ),
                            new State("Circle",
                                new State("Circle orbit", MinotaurCircle(new TimedTransition(5800, "Circle run"))),
                                new State("Circle run",
                                    new SetAltTexture(1),
                                    new ConditionalEffect(ConditionEffectIndex.Speedy),
                                    new Charge(1.0, 20, coolDown: 2400),
                                    new Shoot(20, 12, 30, 0, coolDown: 1200, coolDownOffset: 600),
                                    new TimedTransition(2400, "Circle again")
                                    ),
                                new State("Circle again", MinotaurCircle(new SetAltTexture(0)))
                                )
                            ),
                        new State("Pause",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TimedTransition(2000, "Check")
                            ),
                        new State("Check",
                            new HpLessTransition(0.5, "Phase 2"),
                            new TimedTransition(0, "Phase 1")
                            ),
                        new State("Phase 2",
                            new SetAltTexture(1),
                            new ConditionalEffect(ConditionEffectIndex.Speedy),
                            new Charge(1.0, 20, coolDown: 1500),
                            new Shoot(20, 2, 180, 8, angleOffset: 90, coolDown: 200),
                            new Shoot(20, 12, 30, 0, coolDown: 2400, coolDownOffset: 1200),
                            new HpLessTransition(0.192, "Rage start")
                            ),
                        new State("Rage start",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Confused),
                            new ConditionalEffect(ConditionEffectIndex.Damaging),
                            new TimedTransition(5000, "Rage")
                            ),
                        new State("Rage",
                            new SetAltTexture(1),
                            new ConditionalEffect(ConditionEffectIndex.Speedy),
                            new ConditionalEffect(ConditionEffectIndex.Confused),
                            new ConditionalEffect(ConditionEffectIndex.Damaging),
                            new State("Rush",
                                new Prioritize(new StayCloseToSpawn(0.8, 9, true), new Wander(0.8)),
                                new ShootVolleys(14, new[] { V(3, 2, 30), V(4, 2, 30), V(5, 2, 30) }, 600),
                                new ShootVolleys(10, new[] { V(1, 2, 12, 90), V(1, 2, 12, -90) }, 800, 400),
                                new Shoot(16, 10, 36, 6, coolDown: 2000, coolDownOffset: 200),
                                new Shoot(16, 10, 36, 2, angleOffset: 18, coolDown: 2000, coolDownOffset: 1200),
                                new TimedTransition(4000, "Stars")
                                ),
                            new State("Stars",
                                new Shoot(20, 12, 30, 0, coolDown: 999999, coolDownOffset: 200),
                                new TimedTransition(1000, "Rush")
                                )
                            )
                        ),
                    LegionMinotaurDying()
                    )
            )
            .Init("Maze Minotaur Anchor", LegionAnchor("Maze Minotaur"))
            ;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
