using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ ShattersVillage = () => Behav()
            .Init("Shatters Village Switch",
                new State(new ShattersMonument())
            )
            .Init("Shatters Switch Revealer",
                new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true))
            )
            .Init("Shatters Hollow Huntsman",
                Villager(0.49, new Shoot(12, projectileIndex: 0, coolDown: 1000))
            )
            .Init("Shatters Hollow Tracker",
                Villager(0.49, new Shoot(12, projectileIndex: 0, coolDown: 1000), new Shoot(12, projectileIndex: 1, coolDown: 1000, coolDownOffset: 500))
            )
            .Init("Shatters Hollow Peasant",
                Villager(0.49, new Shoot(10, 4, 20, projectileIndex: 4, coolDown: 2420))
            )
            .Init("Shatters Hollow Serf",
                Villager(0.49,
                    new Shoot(10, projectileIndex: 1, coolDown: 1000),
                    new Shoot(10, projectileIndex: 2, coolDown: 1000, coolDownOffset: 200),
                    new Shoot(10, projectileIndex: 3, coolDown: 1000, coolDownOffset: 400),
                    new Shoot(10, 7, 32, projectileIndex: 4, coolDown: 1000, coolDownOffset: 600))
            )
            .Init("Shatters Hollow Trader",
                Villager(0.49,
                    new Shoot(10, 5, 15, projectileIndex: 2, coolDown: 2400),
                    new Shoot(10, 5, 15, projectileIndex: 0, coolDown: 2400, coolDownOffset: 800),
                    new Shoot(10, 5, 15, projectileIndex: 1, coolDown: 2400, coolDownOffset: 1600))
            )
            .Init("Shatters Hollow Importer",
                Villager(0.49, new Shoot(10, 5, 5, projectileIndex: 0, coolDown: 1600), new Shoot(10, 5, 5, projectileIndex: 1, coolDown: 1600, coolDownOffset: 800))
            )
            .Init("Shatters Hollow Smith",
                Villager(0.49, new Shoot(10, projectileIndex: 0, coolDown: 200), new Shoot(10, 2, 0, projectileIndex: 1, coolDown: 1000))
            )
            .Init("Shatters Hollow Oracle",
                Villager(0.49,
                    new Shoot(10, 3, 10, projectileIndex: 0, coolDown: 600),
                    new Shoot(10, projectileIndex: 1, coolDown: 3400),
                    new Spawn("Shatters Oracle Point Spell", 3, 1, coolDown: 3400))
            )
            .Init("Shatters Oracle Point Spell",
                new State(
                    new ShootTurning(0, 2, 180, projectileIndex: 2, turn: 20, coolDown: 400),
                    new Timed(11000, new Suicide()))
            )
            .Init("Shatters Hollow Mason", Villager(0.49))
            .Init("Shatters Hollow Brigand", Villager(0.49))
            .Init("Shatters Hollow Gypsy", Villager(0.49))
            .Init("Shatters Stone Warrior", Villager(0.49))
            .Init("Shatters Stone Gargoyle",
                Villager(1.26, new Shoot(10, projectileIndex: 0, coolDown: 200))
            )
            .Init("Shatters Stone Ranger",
                Villager(0.49, new Shoot(10, 2, 18, projectileIndex: 0, coolDown: 200), new Shoot(10, projectileIndex: 1, coolDown: 200))
            )
            .Init("Shatters Obelisk Claymore Summoner",
                Claymore(2780, 175)
            )
            .Init("Shatters Sentinel Claymore Summoner",
                Claymore(1420, 200)
            )
            .Init("Shatters Sentinel Claymore Summoner Long",
                Claymore(4600, 200)
            )
            .Init("Shatters Bridge Center Anchor",
                new State(new ConditionalEffect(ConditionEffectIndex.Invincible, true))
            )
            .Init("Shatters Obelisk Blobomb Maker",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new State("Waiting",
                        new TimedTransition(2700, "Laying")
                    ),
                    new State("Laying",
                        new Spawn("shtrs Blobomb", 7, 1 / 7.0, coolDown: 200),
                        new TimedTransition(1400, "Done")
                    ),
                    new State("Done",
                        new Suicide()
                    )
                )
            )
            .Init("shtrs Bridge Obelisk A", Obelisk())
            .Init("shtrs Bridge Obelisk B", Obelisk())
            .Init("shtrs Bridge Obelisk C", Obelisk())
            .Init("shtrs Bridge Obelisk D", Obelisk())
            .Init("shtrs Bridge Sentinel",
                new State(
                    new ShattersSentinelDown(),
                    new CopyDamageOnDeath("shtrs Loot Balloon Bridge"),
                    new State("Idle",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ShattersAllPlayersNear(50, "Wake")
                    ),
                    new State("Wake",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(800, "Greet")
                    ),
                    new State("Greet",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "Who goes there...? Turn back at once."),
                        new TimedTransition(2000, "Greet2")
                    ),
                    new State("Greet2",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "Beyond this bridge is nothing but shadows. Abandon your arms and leave this place, for you will not find what you seek."),
                        new TimedTransition(6900, "Bursts")
                    ),
                    new State("Bursts",
                        new TimedTransition(19800, "Obelisks"),
                        new Shoot(0, 24, 15, projectileIndex: 9, fixedAngle: 270, coolDown: 2700),
                        new ShootTurning(0, 18, null, projectileIndex: 10, scatter: true, coolDown: 2700, coolDownOffset: 200),
                        new ShootTurning(0, 8, 45, projectileIndex: 11, turn: 22.5, coolDown: 2700, coolDownOffset: 1350),
                        new State("Shielded",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new Order(30, "shtrs Bridge Obelisk A", "Summon"),
                            new Order(30, "shtrs Bridge Obelisk B", "Summon"),
                            new Order(30, "shtrs Bridge Obelisk C", "Summon"),
                            new Order(30, "shtrs Bridge Obelisk D", "Summon"),
                            new TimedTransition(300, "Shielded2")
                        ),
                        new State("Shielded2",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2200, "Rest")
                        ),
                        new State("Volley",
                            new Order(30, "shtrs Bridge Obelisk A", "Summon"),
                            new Order(30, "shtrs Bridge Obelisk B", "Summon"),
                            new Order(30, "shtrs Bridge Obelisk C", "Summon"),
                            new Order(30, "shtrs Bridge Obelisk D", "Summon"),
                            new TimedTransition(300, "Rest")
                        ),
                        new State("Rest",
                            new TimedTransition(2400, "Volley")
                        )
                    ),
                    new State("Obelisks",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "You have already seen what came of this place... Is this the fate you seek?"),
                        new ShattersObelisksSpent(30, "Bursts"),
                        new State("Opening",
                            new Order(30, "shtrs Bridge Obelisk A", "Open"),
                            new Order(30, "shtrs Bridge Obelisk B", "Open"),
                            new Order(30, "shtrs Bridge Obelisk C", "Open"),
                            new Order(30, "shtrs Bridge Obelisk D", "Open"),
                            new TimedTransition(300, "Watching")
                        ),
                        new State("Watching")
                    ),
                    new State("Anchor",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new MoveTo(255.5f, 285.5f, 1.67, once: true, isMapPosition: true),
                        new Spawn("Shatters Sentinel Claymore Summoner", 4, 1, coolDown: 1500),
                        new TimedTransition(4400, "Bursts"),
                        new State("Shutting",
                            new Order(30, "shtrs Bridge Obelisk A", "Shut"),
                            new Order(30, "shtrs Bridge Obelisk B", "Shut"),
                            new Order(30, "shtrs Bridge Obelisk C", "Shut"),
                            new Order(30, "shtrs Bridge Obelisk D", "Shut"),
                            new TimedTransition(300, "Anchored")
                        ),
                        new State("Anchored")
                    )
                )
            );

        private static State Villager(double speed, params IStateChildren[] shots)
        {
            var fight = new IStateChildren[shots.Length + 2];
            fight[0] = new Follow(speed, 10, 3);
            fight[1] = new NoPlayerWithinTransition(16, "Still");
            shots.CopyTo(fight, 2);
            return new State(
                new State("Still", new PlayerWithinTransition(10, "Fight")),
                new State("Fight", fight));
        }

        private static State Claymore(int bladeMs, int damage)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                new Shoot(20, projectileIndex: 0, coolDown: 100000),
                new Timed(bladeMs, new Shoot(20, projectileIndex: 1, coolDown: 100000)),
                new Timed(bladeMs + 200, new Suicide()));
        }

        private static State Obelisk()
        {
            return new State(
                new State("Shut",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new HpLessTransition(0.05, "Spent")
                ),
                new State("Summon",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new HpLessTransition(0.05, "Spent"),
                    new Spawn("Shatters Obelisk Claymore Summoner", 1, 1, coolDown: 100000),
                    new TimedTransition(500, "Shut")
                ),
                new State("Open",
                    new State("Checking",
                        new HpLessTransition(0.05, "Spent"),
                        new TimedTransition(100, "Vulnerable")
                    ),
                    new State("Vulnerable",
                        new HpLessTransition(0.05, "Down")
                    )
                ),
                new State("Down",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new Order(30, "shtrs Bridge Sentinel", "Anchor"),
                    new Spawn("Shatters Obelisk Blobomb Maker", 1, 1, coolDown: 100000),
                    new TimedTransition(200, "Spent")
                ),
                new State("Spent",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true)
                ));
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
