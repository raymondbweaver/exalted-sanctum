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
                        new TimedTransition(1400, "Resting")
                    ),
                    new State("Resting",
                        new EntityNotExistsTransition("shtrs Bridge Sentinel", 60, "Done"),
                        new TimedTransition(15000, "Laying")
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
                new State(new ShattersSentinelFight()),
                SentinelLoot()
            )
            .Init("shtrs Twilight Archmage",
                new State(new ShattersArchmageFight()),
                ArchmageLoot()
            )
            .Init("shtrs Inferno", new State())
            .Init("shtrs Blizzard", new State())
            .Init("shtrs Fire Portal 2", new State())
            .Init("shtrs Ice Portal 2", new State())
            .Init("shtrs Ice Shield 2", new State())
            .Init("Shatters Generator TL", new State())
            .Init("Shatters Generator TR", new State())
            .Init("Shatters Generator BL", new State())
            .Init("Shatters Generator BR", new State())
            .Init("shtrs The Forgotten King",
                new State(new ShattersKingFight()),
                KingLoot()
            )
            .Init("shtrs The Cursed Crown", new State())
            .Init("Shatters The Forgotten King Clone 1", new State())
            .Init("Shatters The Forgotten King Clone 2", new State())
            .Init("Shatters The Forgotten King Clone 3", new State())
            .Init("Shatters The Forgotten King Clone 4", new State())
            .Init("Shatters Shade Avatar", new State())
            .Init("Shatters King Fragment", new State())
            .Init("Shatters King Tendril", new State())
            .Init("Shatters King DM Tendril N", new State())
            .Init("Shatters King DM Tendril E", new State())
            .Init("Shatters King DM Tendril S", new State())
            .Init("Shatters King DM Tendril W", new State())
            .Init("Shatters Guitar Hero Zones", new State())
            .Init("Shatters King Bullet Split", new State())
            .Init("Shatters King Bullet Split Alt", new State())
            .Init("shtrs Lava Souls", new State())
            .Init("Shatters Green Crystal", new State())
            .Init("Shatters Green Crystal 3", new State())
            .Init("Shatters Yellow Crystal", new State())
            .Init("Shatters Yellow Crystal 2", new State())
            .Init("Shatters Red Crystal", new State())
            .Init("Shatters Red Crystal 3", new State())
            .Init("Shatters Blue Crystal", new State())
            .Init("Shatters Blue Crystal 2", new State())
            .Init("Shatters Blue Crystal 3", new State())
            .Init("Shatters Alt Crystal Tentacle 1", new State())
            .Init("Shatters Alt Crystal Maze 1", new State())
            .Init("Shatters Alt Crystal Roulette 1", new State())
            .Init("Shatters Alt Crystal Roulette 2", new State())
            .Init("Shatters Alt Crystal Roulette 3", new State())
            .Init("Shatters Alt Crystal Minefield 1", new State())
            .Init("Shatters Alt Crystal Minefield 2", new State());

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
                    new Spawn("Shatters Obelisk Blobomb Maker", 1, 1, coolDown: 100000),
                    new TimedTransition(200, "Spent")
                ),
                new State("Spent",
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true)
                ));
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
