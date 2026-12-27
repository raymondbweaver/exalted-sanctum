using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static readonly PatternShot[] JailerV =
        {
            new PatternShot(1, 0, 1, 0), new PatternShot(1, 0, 0.5, 0.5), new PatternShot(1, 0, 0.5, -0.5),
            new PatternShot(1, 0, 0, 1), new PatternShot(1, 0, 0, -1)
        };

        private static State JailerSpawner()
        {
            return new State(
                new State("Hidden", new PlayerWithinTransition(25, "Rise")),
                new State("Rise", new Transform("SpecPen Spectral Jailer")));
        }

        private _ RealmJailers = () => Behav()
            .Init("SpecPen Jailer Spawner Deep Sea", JailerSpawner())
            .Init("SpecPen Jailer Spawner Carboniferous", JailerSpawner())
            .Init("SpecPen Jailer Spawner Sanguine", JailerSpawner())
            .Init("SpecPen Jailer Spawner Floral", JailerSpawner())
            .Init("SpecPen Jailer Spawner Tundra", JailerSpawner())
            .Init("SpecPen Spectral Jailer",
                new State(
                    new State("Fight",
                    new HpLessTransition(600.0 / 30000, "Dying"),
                    new State("Asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Wander(0.05),
                        new PlayerWithinTransition(10, "Waking")
                        ),
                    new State("Waking",
                        new Taunt("...?"),
                        new Flash(0xFF0000, 1.0, 5),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(5000, "Phase1")
                        ),
                    new State("Idle",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Wander(0.05),
                        new HpLessTransition(0.5, "IdleHurt"),
                        new PlayerWithinTransition(10, "Phase1")
                        ),
                    new State("IdleHurt",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Wander(0.05),
                        new PlayerWithinTransition(10, "Phase2")
                        ),
                    new State("Phase1",
                        new ShootTurning(15, 4, 90, 0, startAngle: 0, turn: 45, coolDown: 3010),
                        new NoPlayerWithinTransition(15, "Idle"),
                        new HpLessTransition(0.5, "Phase2"),
                        new State("Slashes1",
                            new Flash(0xFFFFFF, 0.6, 1),
                            new PatternShoot(1010, new[] { JailerV }, new[] { 0 }, firstMs: 600, range: 15, leadMs: CaptureAim.LeadMs),
                            new TimedTransition(7030, "Arrows"),
                            new State("Shield1",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(3050, "Open1")
                                ),
                            new State("Open1")
                            ),
                        new State("Arrows",
                            new Flash(0xFFFFFF, 0.6, 1),
                            new Shoot(15, 5, 25, 4, coolDownOffset: 1010, coolDown: 1000),
                            new TimedTransition(7030, "Slashes")
                            ),
                        new State("Slashes",
                            new Flash(0xFFFFFF, 0.6, 1),
                            new PatternShoot(1010, new[] { JailerV }, new[] { 0 }, firstMs: 600, range: 15, leadMs: CaptureAim.LeadMs),
                            new TimedTransition(7030, "Arrows")
                            )
                        ),
                    new State("Phase2",
                        new Taunt("...!"),
                        new Flash(0xFF0000, 0.2, 5),
                        new ShootTurning(15, 5, 72, 2, startAngle: 0, turn: 36, coolDown: 6030),
                        new ShootTurning(15, 10, 73, 3, startAngle: 0, turn: 3, coolDownOffset: 1010, coolDown: 200),
                        new JailerBombs(6, new[] { 3.0, 7.0 }, 1610, 2030, 2.5, 100, 1200, ConditionEffectIndex.Silenced, 2000),
                        new NoPlayerWithinTransition(15, "IdleHurt"),
                        new State("Shield2",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(3040, "Open2")
                            ),
                        new State("Open2")
                        )
                    ),
                    new State("Dying",
                        new Taunt("..."),
                        new Flash(0x000000, 1.0, 3),
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(3000, "Dead")
                        ),
                    new State("Dead", new NestPortal("SpecPen Portal"), new Suicide())
                    ),
                new Threshold(0.01,
                    new ItemLoot("Greater Health Potion", 0.5),
                    new ItemLoot("Greater Magic Potion", 0.5),
                    new ItemLoot("Potion of Mana", 0.3),
                    new TierLoot(9, ItemType.Weapon, 0.2),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(9, ItemType.Armor, 0.2),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.05),
                    new TierLoot(12, ItemType.Armor, 0.03),
                    new TierLoot(4, ItemType.Ability, 0.2),
                    new TierLoot(5, ItemType.Ability, 0.1),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.1)
                    )
            );
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
