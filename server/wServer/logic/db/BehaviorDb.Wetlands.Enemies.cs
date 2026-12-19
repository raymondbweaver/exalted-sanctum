using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ WetlandsEnemies = () => Behav()
            .Init("SulfW Rose Red",
                new State(
                    new WetScript(10,
                        WAt(1815, (h, t, c) => WetFire.Shot(h, 0, c.Aim, t, 3, 30)),
                        WAt(200, (h, t, c) => WetFire.Shot(h, 1, c.Aim, t, 3, 30)),
                        WAt(200, (h, t, c) => WetFire.Shot(h, 2, c.Aim, t, 3, 30)))),
                WetMinorLoot())
            .Init("SulfW Rose Blue",
                new State(
                    new WetScript(7,
                        WAt(1600, (h, t, c) => WetFire.Shot(h, 0, c.Aim, t, 2, 45)),
                        WAt(200, (h, t, c) => WetFire.Shot(h, 1, c.Aim, t, 2, 55)),
                        WAt(200, (h, t, c) => WetFire.Shot(h, 2, c.Aim, t, 2, 65))),
                    new WetScript(8,
                        WAt(1410, (h, t, c) => WetFire.Throw(h, c.Target.X, c.Target.Y, 1.5f, 30, 0x96C7E3, 1200, ConditionEffectIndex.Silenced, 800, true)))),
                WetMinorLoot())
            .Init("SulfW Rose Green",
                new State(
                    new WetScript(21,
                        WAt(800, (h, t, c) => WetFire.FromFirst(h, 0, 45 * (c.K % 2), t, 4, 90)))),
                WetMinorLoot())
            .Init("SulfW CatTail",
                new State(
                    new State("cattail",
                        new WetScript(11, WAt(800, (h, t, c) => WetFire.Shot(h, 0, c.Aim, t, CatTailCount(), 37.5))),
                        new WetAtOneTransition("cattail dies")),
                    new State("cattail dies",
                        WetScript.Once(
                            WAt(0, (h, t, c) => WetFire.Shield(h, ConditionEffectIndex.Invincible, true)),
                            WAt(800, (h, t, c) => WetFire.FromFirst(h, 0, 0, t, 10, 36)),
                            WAt(100, (h, t, c) => WetFire.Die(h, t))))),
                WetMinorLoot())
            .Init("SulfW Sludge",
                new State(
                    new State("sludge",
                        new WetScript(30,
                            WAt(1600, (h, t, c) => WetFire.Shot(h, 2, WetScript.Dice.NextDouble() * 360, t)),
                            WAt(400, (h, t, c) => WetFire.Shot(h, 2, WetScript.Dice.NextDouble() * 360, t)),
                            WAt(400, (h, t, c) => WetFire.Shot(h, 2, WetScript.Dice.NextDouble() * 360, t))),
                        new WetScript(30, WAt(10000, (h, t, c) => WetFoes.SludgeRing(h))),
                        new WetAtOneTransition("sludge dies")),
                    new State("sludge dies",
                        WetScript.Once(
                            WAt(0, (h, t, c) => { WetFire.Shield(h, ConditionEffectIndex.Invulnerable, true); WetFire.Flash(h, 0xFF0000, 0.2f, 6); WetFire.Grow(h, 10); }),
                            WAt(200, (h, t, c) => WetFire.Grow(h, 10)),
                            WAt(200, (h, t, c) => { WetFire.Grow(h, 10); h.SetPresentationStyle("SetAlt1", t); }),
                            WAt(200, (h, t, c) => WetFire.Grow(h, 10)),
                            WAt(200, (h, t, c) => { WetFire.Grow(h, 10); h.SetPresentationStyle("SetAlt2", t); }),
                            WAt(200, (h, t, c) => WetFire.Grow(h, 10)),
                            WAt(200, (h, t, c) => WetFire.FromFirst(h, 1, 0, t, 12, 30)),
                            WAt(100, (h, t, c) => WetFire.Die(h, t))))),
                WetBigLoot(false, true, true))
            .Init("SulfW Sludget",
                new State(
                    new State("sludget",
                        new Wander(WetTps(0.6)),
                        new WetScript(10, WAt(600, (h, t, c) => WetFire.Shot(h, 2, c.Aim, t))),
                        new WetLifeTransition(10000, "SulfW Sludge", 20, "sludget withers"),
                        new WetAtOneTransition("sludget dies")),
                    new State("sludget withers",
                        WetScript.Once(
                            WAt(0, (h, t, c) => { WetFire.Shield(h, ConditionEffectIndex.Invincible, true); WetFire.Grow(h, -16); }),
                            WAt(200, (h, t, c) => WetFire.Grow(h, -16)),
                            WAt(200, (h, t, c) => WetFire.Grow(h, -16)),
                            WAt(200, (h, t, c) => WetFire.Grow(h, -16)),
                            WAt(200, (h, t, c) => WetFire.Grow(h, -16)),
                            WAt(200, (h, t, c) => WetFire.Leave(h)))),
                    new State("sludget dies",
                        WetScript.Once(
                            WAt(0, (h, t, c) => { WetFire.Shield(h, ConditionEffectIndex.Invulnerable, true); WetFire.Grow(h, 10); }),
                            WAt(200, (h, t, c) => WetFire.Grow(h, 10)),
                            WAt(200, (h, t, c) => WetFire.Grow(h, 10)),
                            WAt(200, (h, t, c) => WetFire.Grow(h, 10)),
                            WAt(200, (h, t, c) => WetFire.Grow(h, 10)),
                            WAt(200, (h, t, c) =>
                            {
                                WetFire.Shield(h, ConditionEffectIndex.Invincible, true);
                                for (int i = 0; i < 5; i++) WetFire.Shot(h, 1, WetScript.Dice.NextDouble() * 360, t);
                            }),
                            WAt(200, (h, t, c) => WetFire.Die(h, t))))),
                new ItemLoot("Health Potion", 0.04),
                new ItemLoot("Magic Potion", 0.05))
            .Init("SulfW Spitter",
                new State(
                    new WetScript(12,
                        WAt(1400, (h, t, c) => { if (!WetFoes.SpitterBurst(h, c)) WetFire.Shot(h, 0, c.Aim, t); }),
                        WAt(200, (h, t, c) => { if (c.Mode != c.K) WetFire.Shot(h, 0, c.Aim, t, 2, 65); }))),
                WetMinorLoot())
            .Init("SulfW Thornbush",
                new State(
                    new WetScript(6, WAt(1200, (h, t, c) => WetFoes.ThornBurst(h, t)))),
                WetMinorLoot())
            .Init("SulfW Jaws",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                    new WetScript(2.4, WAt(3400, (h, t, c) => WetFoes.JawsBite(h)))),
                WetMinorLoot())
            .Init("SulfW Root",
                new State(
                    new WetScript(10, WAt(1000, (h, t, c) =>
                    {
                        double a = c.Aim + 30 * c.K;
                        WetFire.Shot(h, 1, a, t, 3, 120);
                        WetFire.Shot(h, 2, a + 60, t, 3, 120);
                    }))),
                WetMinorLoot())
            .Init("SulfW Entling",
                new State(
                    new WetScript(10,
                        WAt(1200, (h, t, c) => WetFire.FromFirst(h, 1, -48, t, 2, 180)),
                        WAt(800, (h, t, c) => WetFire.FromFirst(h, 1, -6, t, 2, 180)))),
                WetMinorLoot())
            .Init("SulfW Centipede",
                new State(
                    new State("centipede thorns",
                        new Wander(WetTps(0.8)),
                        new WetScript(20,
                            WAt(810, (h, t, c) => WetFire.FromFirst(h, 3, -90, t, 6, 60)),
                            WAt(400, (h, t, c) => WetFire.FromFirst(h, 4, -90, t, 6, 60))),
                        new PlayerWithinTransition(8, "centipede hunts")),
                    new State("centipede hunts",
                        new Follow(WetTps(5), 15, 3),
                        new WetScript(15,
                            WAt(440, (h, t, c) =>
                            {
                                c.Mode = c.Mode < 0 ? WetScript.Dice.Next(2) : c.Mode ^ 1;
                                WetFire.Flash(h, c.Mode == 0 ? 0x29F228u : 0xFF0000u, 0.2f, 2);
                            }),
                            WAt(400, CentipedeVolley), WAt(600, CentipedeVolley), WAt(600, CentipedeVolley), WAt(600, CentipedeVolley),
                            WAt(600, CentipedeVolley), WAt(600, CentipedeVolley), WAt(600, CentipedeVolley)),
                        new NoPlayerWithinTransition(15, "centipede thorns"))),
                WetBigLoot(true, true, true, new ItemLoot("SulfW Potion 2", 0.05), new ItemLoot("Sulfuric Stone", 0.004)))
            .Init("SulfW Stalker",
                new State(
                    new State("stalker sleeps",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        WetScript.Once(WAt(0, (h, t, c) => h.SetPresentationStyle("Peek", t))),
                        new PlayerWithinTransition(5, "stalker wakes")),
                    new State("stalker wakes",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        WetScript.Once(WAt(0, (h, t, c) => h.SetPresentationStyle("Awaken", t))),
                        new TimedTransition(1100, "stalker hunts")),
                    new State("stalker hunts",
                        WetScript.Once(WAt(0, (h, t, c) => h.SetPresentationStyle("", t))),
                        new Follow(WetTps(5), 15, 2),
                        new WetScript(12,
                            WAt(200, (h, t, c) => WetFire.Shot(h, 0, c.Aim, t, 3, 40)),
                            WAt(200, (h, t, c) => WetFire.Shot(h, 0, c.Aim, t, 3, 40)),
                            WAt(200, (h, t, c) => WetFire.Shot(h, 0, c.Aim, t, 3, 40)),
                            WAt(400, (h, t, c) => WetFire.Shot(h, 1, c.Aim, t, 3, 40)),
                            WAt(200, (h, t, c) => WetFire.Shot(h, 1, c.Aim, t, 3, 40)),
                            WAt(200, (h, t, c) => WetFire.Shot(h, 1, c.Aim, t, 3, 40))))),
                WetBigLoot(true, true, true, new ItemLoot("SulfW Potion 2", 0.05), new ItemLoot("Sulfuric Stone", 0.004), new ItemLoot("Warped Mantle", 0.004)))
            .Init("SulfW Slasher",
                new State(
                    new State("ravager idle",
                        new WetScript(20,
                            WAt(3400, (h, t, c) => WetFire.FromFirst(h, 9, -90, t, 6, 60)),
                            WAt(200, (h, t, c) => WetFire.FromFirst(h, 9, -165, t, 6, 60)),
                            WAt(200, (h, t, c) => WetFire.FromFirst(h, 9, -150, t, 6, 60))),
                        new PlayerWithinTransition(8.5, "ravager hunts")),
                    new State("ravager hunts",
                        new Follow(WetTps(2.5), 15, 5),
                        new WetScript(15, WAt(1600, RavagerLeft), WAt(400, RavagerRight)),
                        new HpLessTransition(0.49, "ravager shields"),
                        new NoPlayerWithinTransition(15, "ravager idle")),
                    new State("ravager shields",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        WetScript.Once(WAt(0, (h, t, c) => WetFire.Shield(h, ConditionEffectIndex.Armored, true))),
                        new TimedTransition(1400, "ravager rages")),
                    new State("ravager rages",
                        new Follow(WetTps(2.5), 15, 5),
                        new WetScript(15,
                            WAt(1000, (h, t, c) => WetFire.FromFirst(h, 10, -90, t, 6, 60)),
                            WAt(600, (h, t, c) => WetFire.FromFirst(h, 10, -90, t, 6, 60)),
                            WAt(600, (h, t, c) => WetFoes.SpikeWall(h, c.Aim, t)),
                            WAt(800, RavagerLeft),
                            WAt(400, RavagerRight)))),
                WetBigLoot(true, false, false, new ItemLoot("SulfW Potion 2", 0.05), new ItemLoot("Sulfuric Stone", 0.004)))
            .Init("SulfW Native God",
                new State(
                    new State("spirit drifts",
                        new Wander(WetTps(0.2)),
                        new PlayerWithinTransition(6.6, "spirit hunts")),
                    new State("spirit hunts",
                        new Follow(WetTps(4.5), 15, 1),
                        new WetScript(15,
                            WAt(1200, (h, t, c) => { WetFire.Shot(h, 1, c.Aim, t, 4, 15); WetFire.Shot(h, 0, c.Aim + 45, t, 3, 20); }),
                            WAt(200, (h, t, c) => WetFire.Shot(h, 0, c.Aim - 45, t, 3, 20))),
                        new NoPlayerWithinTransition(15, "spirit drifts", true))),
                WetBigLoot(true, false, true, new ItemLoot("SulfW Potion 2", 0.05), new ItemLoot("Potion of Wisdom", 0.02), new ItemLoot("Sulfuric Stone", 0.004)))
            .Init("SulfW Thorned Drake",
                new State(
                    new State("drake dormant",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(7, "drake wakes")),
                    new State("drake wakes",
                        new Orbit(WetTps(5), 4.5, 15, radiusVariance: 1.5),
                        new WetScript(15,
                            WAt(3600, DrakeRingA), WAt(800, DrakeRingB), WAt(800, DrakeRingA), WAt(800, DrakeRingB), WAt(800, DrakeRingA),
                            WAt(800, (h, t, c) => WetFoes.DrakeSpecial(h, c))))),
                WetBigLoot(true, false, true, new ItemLoot("SulfW Potion 2", 0.05), new ItemLoot("Sulfuric Stone", 0.004)))
            .Init("SulfW Drake Baby",
                new State(
                    new Follow(WetTps(4.7), 12, 2),
                    new WetScript(12, WAt(800, (h, t, c) =>
                    {
                        WetFire.Shot(h, c.Mode < 0 ? 1 : 0, c.Aim, t);
                        c.Mode = 1;
                    }))),
                WetMinorLoot(new ItemLoot("SulfW Potion 2", 0.03), new ItemLoot("Sulfuric Stone", 0.002)))
            .Init("SulfW Guardian",
                new State(
                    new SpawnOnDeath("SulfW Bog Guardian Helper", 1),
                    new State("guardian sleeps",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(12, "guardian fights")),
                    new State("guardian fights",
                        new WetScript(20,
                            WAt(1000, GuardianA), WAt(1000, GuardianB), WAt(200, GuardianA), WAt(1000, GuardianB), WAt(600, GuardianA),
                            WAt(400, GuardianA), WAt(400, GuardianA), WAt(400, GuardianA), WAt(1000, GuardianB)))),
                WetBigLoot(true, true, true, new ItemLoot("SulfW Potion 1", 0.05), new ItemLoot("Warped Mantle", 0.004), new ItemLoot("Thistleleaf Necklace", 0.004)))
            .Init("SulfW Bog Guardian Helper",
                new State(
                    new State("helper", new TimedTransition(200, "helper child")),
                    new State("helper child",
                        WetScript.Once(WAt(0, (h, t, c) => WetFire.Place(h, "SulfW Sapling", h.X, h.Y))),
                        new TimedTransition(400, "helper watches")),
                    new State("helper watches", new EntityNotExistsTransition("SulfW Sapling", 20, "helper maybe")),
                    new State("helper maybe", new RandomTransition(0, "helper second child", "helper done")),
                    new State("helper second child",
                        WetScript.Once(WAt(0, (h, t, c) => WetFire.Place(h, "SulfW Sapling", h.X, h.Y))),
                        new TimedTransition(400, "helper done")),
                    new State("helper done", WetScript.Once(WAt(4400, (h, t, c) => WetFire.Leave(h))))))
            .Init("SulfW Sapling",
                new State(
                    new State("child flashes",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        WetScript.Once(WAt(0, (h, t, c) => WetFire.Flash(h, 0xFF0000, 0.2f, 5))),
                        new TimedTransition(1600, "child hunts")),
                    new State("child hunts",
                        new Wander(WetTps(1.4)),
                        new WetScript(10,
                            WAt(400, (h, t, c) => WetFire.Shot(h, 2, c.Aim, t)),
                            WAt(200, (h, t, c) => WetFire.Shot(h, 2, c.Aim, t)),
                            WAt(200, (h, t, c) => WetFire.Shot(h, 2, c.Aim, t)),
                            WAt(200, (h, t, c) => WetFire.Shot(h, 1, c.Aim, t)),
                            WAt(400, (h, t, c) => WetFire.Shot(h, 1, c.Aim, t))),
                        new TimedTransition(6000, "child flashes"))),
                new ItemLoot("Health Potion", 0.04),
                new ItemLoot("Magic Potion", 0.05))
            .Init("SulfW Chomper",
                new State(
                    new WetScript(8,
                        WAt(1600, (h, t, c) => { for (int id = 1; id <= 3; id++) WetFire.Shot(h, id, c.Aim, t, 3, 30); }),
                        WAt(400, (h, t, c) => { for (int id = 4; id <= 6; id++) WetFire.Shot(h, id, c.Aim, t, 3, 30); }))),
                WetBigLoot(true, true, true, new ItemLoot("SulfW Potion 1", 0.05), new ItemLoot("Sulfuric Stone", 0.004)))
            .Init("SulfWFruit", WetFruit("SulfW Red Fruit Helper", ConditionEffectIndex.Healing, 0xFFFFFF), WetFruitLoot())
            .Init("SulfWOrangeFruit", WetFruit("SulfW Orange Fruit Helper", ConditionEffectIndex.Armored, 0x753B00), WetFruitLoot())
            .Init("SulfWBlueFruit", WetFruit("SulfW Blue Fruit Helper", ConditionEffectIndex.Energized, 0xFFFFFF), WetFruitLoot())
            .Init("SulfWGreenFruit", WetFruit("SulfW Green Fruit Helper", ConditionEffectIndex.Speedy, 0xFFFFFF), WetFruitLoot())
            .Init("SulfW Red Fruit Helper", WetFruitHelper())
            .Init("SulfW Orange Fruit Helper", WetFruitHelper())
            .Init("SulfW Blue Fruit Helper", WetFruitHelper())
            .Init("SulfW Green Fruit Helper", WetFruitHelper())
            .Init("SulfW Chest", new State(), WetChestLoot())
            .Init("SulfW Chest Special", new State(), WetChestLoot())
            .Init("SulfW Outhouse", new State(), new Threshold(0.01, new ItemLoot("Greater Potion of Mana", 0.5)))
            .Init("SulfW Fly", new State(new Wander(WetTps(6)), new StayCloseToSpawn(WetTps(6), 4)))
            .Init("SulfW Special Fly 1", new State(new Wander(WetTps(6)), new StayCloseToSpawn(WetTps(6), 4)))
            .Init("SulfW Dragonfly", new State(new Wander(WetTps(8)), new StayCloseToSpawn(WetTps(8), 5)));

        private static double WetTps(double tps) { return Math.Max(0, (tps - 0.74) / 5.55); }

        private static WetAt WAt(int ms, WetStep step) { return new WetAt(ms, step); }

        private static int CatTailCount()
        {
            int r = WetScript.Dice.Next(118);
            return r < 42 ? 2 : r < 100 ? 3 : r < 117 ? 4 : 5;
        }

        private static void CentipedeVolley(Entity h, RealmTime t, WetCtx c) { WetFire.Shot(h, c.Mode == 0 ? 0 : 1, c.Aim, t, 3, 15); }

        private static void RavagerLeft(Entity h, RealmTime t, WetCtx c) { for (int i = 0; i < 4; i++) WetFire.Shot(h, 3 - i, c.Aim - 40 + 10 * i, t); }

        private static void RavagerRight(Entity h, RealmTime t, WetCtx c) { for (int i = 0; i < 4; i++) WetFire.Shot(h, 4 + i, c.Aim + 10 + 10 * i, t); }

        private static void DrakeRingA(Entity h, RealmTime t, WetCtx c) { WetFire.Shot(h, 0, c.Aim, t, 5, 37.5); WetFire.Shot(h, 1, c.Aim, t, 4, 37.5); }

        private static void DrakeRingB(Entity h, RealmTime t, WetCtx c) { WetFire.Shot(h, 1, c.Aim, t, 5, 37.5); WetFire.Shot(h, 0, c.Aim, t, 4, 37.5); }

        private static void GuardianA(Entity h, RealmTime t, WetCtx c) { WetFoes.GuardianVolley(h, 0); }

        private static void GuardianB(Entity h, RealmTime t, WetCtx c) { WetFoes.GuardianVolley(h, 1); }

        private static State WetFruit(string helper, ConditionEffectIndex boon, uint boonColor)
        {
            return new State(
                new State("fruit", new WetAtOneTransition("fruit bursts")),
                new State("fruit bursts",
                    WetScript.Once(
                        WAt(0, (h, t, c) => WetFoes.FruitBurst(h, helper, boon, boonColor)),
                        WAt(200, (h, t, c) => h.SetPresentationStyle("SetAlt1", t)),
                        WAt(200, (h, t, c) => h.SetPresentationStyle("SetAlt2", t)),
                        WAt(200, (h, t, c) => h.SetPresentationStyle("SetAlt3", t)),
                        WAt(200, (h, t, c) => h.SetPresentationStyle("SetAlt4", t)),
                        WAt(200, (h, t, c) => WetFire.Die(h, t)))));
        }

        private static State WetFruitHelper()
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible, true),
                WetScript.Once(WAt(200, (h, t, c) => WetFire.Leave(h))));
        }

        private static ILootDef[] WetMinorLoot(params ILootDef[] extra)
        {
            var l = new List<ILootDef> { new ItemLoot("Health Potion", 0.07), new ItemLoot("Magic Potion", 0.1) };
            if (extra.Length == 0) l.Add(new ItemLoot("SulfW Potion 1", 0.025));
            l.AddRange(extra);
            return l.ToArray();
        }

        private static ILootDef[] WetBigLoot(bool potions, bool ability, bool ring, params ILootDef[] extra)
        {
            var l = new List<ILootDef>();
            if (potions) { l.Add(new ItemLoot("Health Potion", 0.1)); l.Add(new ItemLoot("Magic Potion", 0.12)); }
            var tiered = new List<ILootDef>
            {
                new TierLoot(8, ItemType.Weapon, 0.08), new TierLoot(9, ItemType.Weapon, 0.04),
                new TierLoot(8, ItemType.Armor, 0.08), new TierLoot(9, ItemType.Armor, 0.04)
            };
            if (ability) tiered.Add(new TierLoot(4, ItemType.Ability, 0.05));
            if (ring) tiered.Add(new TierLoot(4, ItemType.Ring, 0.05));
            tiered.AddRange(extra);
            l.Add(new Threshold(0.01, tiered.ToArray()));
            return l.ToArray();
        }

        private static ILootDef[] WetFruitLoot()
        {
            return new ILootDef[] { new ItemLoot("Health Potion", 0.05), new ItemLoot("Magic Potion", 0.07), new ItemLoot("SulfW Potion 2", 0.03) };
        }

        private static ILootDef[] WetChestLoot()
        {
            return new ILootDef[]
            {
                new ItemLoot("Health Potion", 0.6), new ItemLoot("Magic Potion", 0.6),
                new Threshold(0.01,
                    new ItemLoot("SulfW Potion 1", 0.6), new ItemLoot("SulfW Potion 2", 0.5),
                    new TierLoot(8, ItemType.Weapon, 0.15), new TierLoot(9, ItemType.Weapon, 0.07),
                    new TierLoot(3, ItemType.Ability, 0.1), new TierLoot(4, ItemType.Ability, 0.05),
                    new TierLoot(8, ItemType.Armor, 0.15), new TierLoot(9, ItemType.Armor, 0.07),
                    new TierLoot(3, ItemType.Ring, 0.15), new TierLoot(4, ItemType.Ring, 0.1),
                    StatPotion(0.02),
                    new ItemLoot("Sulfuric Stone", 0.004), new ItemLoot("Thistleleaf Necklace", 0.004))
            };
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
