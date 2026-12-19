using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static EncoreVolleys ReefRings(int firstMs, bool fast)
        {
            return fast
                ? new EncoreVolleys(new[] { new EncoreVolley(0, 1, 8, 45, 270) }, firstMs: firstMs, loopMs: 1000)
                : new EncoreVolleys(new[] { new EncoreVolley(0, 1, 8, 45, 270), new EncoreVolley(1600, 1, 8, 45, 270) },
                    firstMs: firstMs, loopMs: 1400);
        }

        private static EncoreVolleys ReefAimed(int id, int count, double gap, int everyMs, int firstMs = 0)
        {
            return new EncoreVolleys(new[] { new EncoreVolley(0, id, count, gap, null) }, firstMs: firstMs, loopMs: everyMs);
        }

        private static State ReefMinion(System.Func<Behavior> nearShot, System.Func<Behavior> centreShot, bool pink)
        {
            return new State(
                new StyleCycle(400, "", "SetAlt1", "SetAlt2", "SetAlt3"),
                new State("out", Kids(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefOrbit(2.7, 10),
                    pink ? new ReefBurst() : null,
                    nearShot())
                    ),
                new State("settle",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefOrbit(2.7, 10)
                    ),
                new State("inAfirst", Kids(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefOrbit(2.7, 7.2),
                    pink ? new ReefBurst(once: true) : null,
                    centreShot(),
                    new TimedTransition(2000, "inA"))
                    ),
                new State("inA",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefOrbit(2.7, 7.2),
                    centreShot()
                    ),
                new State("inBfirst", Kids(
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefOrbit(2.7, 2.2),
                    pink ? new ReefBurst(once: true) : null,
                    new TimedTransition(2000, "inB"))
                    ),
                new State("inB",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefOrbit(2.7, 2.2)
                    ),
                new State("free", Kids(
                    new ReefOrbit(2.7, 2.2),
                    pink ? new ReefBurst(once: true) : null)
                    ),
                new State("dying",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefOrbit(2.7, 2.2)
                    )
                );
        }

        private static IStateChildren[] Kids(params IStateChildren[] kids)
        {
            return System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(kids, k => k != null));
        }

        private static State ReefGold()
        {
            return new State(
                new StyleCycle(400, "", "SetAlt1", "SetAlt2", "SetAlt3"),
                new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                new State("wait",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefOrbit(2.6, 9.5),
                    new TimedTransition(3200, "run")
                    ),
                new State("run",
                    new ReefOrbit(2.6, 9.5, 4.0)
                    ),
                new State("wait5",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefOrbit(2.6, 9.5),
                    new TimedTransition(3200, "run5")
                    ),
                new State("run5",
                    new ReefOrbit(2.6, 9.5, 4.0),
                    new Shoot(4, 6, 60, 1, coolDown: 1000)
                    )
                );
        }

        private static State ReefBossState()
        {
            const uint GoldFlash = 0xFFC156;
            return new State(
                new StyleCycle(400, "", "SetAlt1", "SetAlt2", "SetAlt3"),
                new ReefDeath(),
                new State("dormant",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new PlayerWithinTransition(40, "idle", inGrace: true)
                    ),
                new State("idle",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new State("i0", new TimedTransition(3400, "i1")),
                    new State("i1", new Flash(0xFFD6AD, 1, 3), new TimedTransition(4000, "i2")),
                    new State("i2", new Flash(0xFF7C71, 1, 3), new TimedTransition(4000, "i3")),
                    new State("i3", new Flash(0xFF4671, 1, 3), new TimedTransition(4000, "i4")),
                    new State("i4", new Flash(0xFF0071, 1, 3), new TimedTransition(4100, "p1"))
                    ),
                new State("p1",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(GoldFlash, 2, 1000000),
                    new ReefOrder("out"),
                    new ReefWave(15, 1),
                    ReefRings(1210, false),
                    new ReefLightning(firstMs: 1410),
                    new ReefGoldsGoneTransition("p1end")
                    ),
                new State("p1end",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefFlashOff(),
                    new ReefOrder("settle"),
                    new RandomTransition(2200, "p2A", "p2Bfirst")
                    ),
                new State("p2",
                    new HpLessTransition(0.56, "p2end"),
                    new ReefLightning(),
                    new State("p2A",
                        new Flash(0xB200FF, 1.5, 10),
                        new ReefOrder("inAfirst"),
                        new State("p2Ainv", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "p2Aon")),
                        new State("p2Aon"),
                        ReefAimed(2, 6, 60, 2000),
                        ReefAimed(4, 3, 30, 3000),
                        new ReefPinkRing(2000),
                        new TimedTransition(7650, "p2B")
                        ),
                    new State("p2Bfirst",
                        new Flash(0xB2FFFF, 1.5, 10),
                        new ReefOrder("inBfirst"),
                        new State("p2Binv", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "p2Bon")),
                        new State("p2Bon"),
                        ReefAimed(2, 3, 10, 1000),
                        new ReefPeachBomb(2.0, 2000),
                        new TimedTransition(7650, "p2A2")
                        ),
                    new State("p2B",
                        new Flash(0xB2FFFF, 1.5, 10),
                        new ReefOrder("inB"),
                        ReefAimed(2, 3, 10, 1000),
                        new ReefPeachBomb(2.0, 2000),
                        new TimedTransition(7650, "p2A2")
                        ),
                    new State("p2A2",
                        new Flash(0xB200FF, 1.5, 10),
                        new ReefOrder("inA"),
                        ReefAimed(2, 6, 60, 2000),
                        ReefAimed(4, 3, 30, 3000),
                        new ReefPinkRing(2000),
                        new TimedTransition(7650, "p2B")
                        )
                    ),
                new State("p2end",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(GoldFlash, 2, 1000000),
                    new ReefOrder("settle"),
                    new TimedTransition(2000, "p3")
                    ),
                new State("p3",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(GoldFlash, 2, 1000000),
                    new ReefOrder("out"),
                    new ReefWave(5, 3),
                    ReefRings(200, false),
                    ReefAimed(4, 5, 20, 3000, 200),
                    new ReefLightning(),
                    new ReefGoldsGoneTransition("p3end")
                    ),
                new State("p3end",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReefFlashOff(),
                    new Flash(0xFF0071, 1, 5),
                    new ReefOrder("settle"),
                    new TimedTransition(5000, "p4")
                    ),
                new State("p4",
                    new ReefLasers(true),
                    new ReefOrder("inA"),
                    new State("p4inv", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(400, "p4on")),
                    new State("p4on"),
                    ReefRings(200, true),
                    new ReefPinkRing(2000, 200),
                    new HpLessTransition(0.21, "p4end")
                    ),
                new State("p4end",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(GoldFlash, 2, 1000000),
                    new ReefOrder("settle"),
                    new TimedTransition(2000, "p5")
                    ),
                new State("p5",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(GoldFlash, 2, 1000000),
                    new ReefOrder("out"),
                    new ReefWave(5, 5, "wait5"),
                    ReefRings(200, true),
                    new ReefGoldsGoneTransition("p5end")
                    ),
                new State("p5end",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(0xFF4E59, 0.5, 8),
                    new ReefOrder("settle"),
                    new State("p5endA", new TimedTransition(400, "p5endB")),
                    new State("p5endB", new ReefLasers(false)),
                    new TimedTransition(4000, "p6")
                    ),
                new State("p6",
                    new Flash(0xB2FFFF, 0.5, 10),
                    new Flash(0xFF4800, 1, int.MinValue),
                    new ReefOrder("free"),
                    new ReefReinforce(5000),
                    new State("p6inv", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(200, "p6on")),
                    new State("p6on"),
                    new Follow(EncoreSpeed(2.5), 30, 0),
                    ReefAimed(2, 4, 15, 1000),
                    new ReefLightning(once: true, chance: 1.0 / 3),
                    new ReefPeachBomb(3.0, 1600),
                    new HpLessTransition(0.07, "dying")
                    ),
                new State("dying",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Flash(0x72524B, 2, 10000),
                    new ReefOrder("dying"),
                    new State("d0", new TimedTransition(2000, "d1")),
                    new State("d1", new ReefClearMinions(), new TimedTransition(4000, "d2")),
                    new State("d2", new Suicide())
                    )
                );
        }

        private _ CnidarianReef = () => Behav()
            .Init("CR Royal Cnidarian", ReefBossState(),
                new Threshold(0.0001,
                    new ItemLoot("Greater Potion of Attack", 1),
                    new ItemLoot("Greater Potion of Defense", 1),
                    new ItemLoot("Potion of Mana", 1),
                    new ItemLoot("Tincture of Speed", 1),
                    new ItemLoot("Effusion of Speed", 0.05),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Shield Rune", 0.02),
                    new ItemLoot("Jellyhead Trickster Skin", 0.005),
                    new ItemLoot("Bottled Medusozoan", 0.01),
                    new ItemLoot("Cnidaria Rod", 0.01)
                )
            )
            .Init("CR Blue Cnidarian", ReefMinion(() => new Shoot(2, 1, projectileIndex: 1, coolDown: 1000), () => new ReefShootCentre(1, 1, 0, 600), false),
                ReefMinionLoot())
            .Init("CR Green Cnidarian", ReefMinion(() => new Shoot(2, 1, projectileIndex: 1, coolDown: 1600), () => new ReefShootCentre(1, 1, 0, 800), false),
                ReefMinionLoot())
            .Init("CR Pink Cnidarian", ReefMinion(() => new Shoot(3, 2, 10, 1, coolDown: 1000), () => new ReefShootCentre(1, 2, 10, 1000), true),
                ReefMinionLoot())
            .Init("CR Gold Cnidarian", ReefGold(), ReefMinionLoot())
            .Init("CR Lasers",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new EncoreVolleys(new[]
                    {
                        new EncoreVolley(0, 1, 5, 72, 216), new EncoreVolley(400, 1, 5, 72, 216), new EncoreVolley(400, 1, 5, 72, 216)
                    }, loopMs: 200, loopTurn: 6)
                ));

        private static ILootDef[] ReefMinionLoot()
        {
            return new ILootDef[]
            {
                new Threshold(0.01,
                    new ItemLoot("Health Potion", 0.3),
                    new ItemLoot("Magic Potion", 0.3),
                    new ItemLoot("Potion of Defense", 0.02))
            };
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
