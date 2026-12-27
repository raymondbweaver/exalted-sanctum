using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ OceanTrenchReworked = () => Behav()
            .Init("OT Thessal the Mermaid Goddess",
                new State(new ThessalFight(), new HeroicHealthScale(BossShare)),
                new GuaranteedLoot(3, 0.0001, 0,
                    new ItemLoot("Potion of Mana", 1)
                ),
                new Threshold(0.0001,
                    new ItemLoot("Coral Juice", 1),
                    new ItemLoot("Coral Juice", 1),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.05),
                    new TierLoot(10, ItemType.Armor, 0.1),
                    new TierLoot(11, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Sea Slurp Skin Unlocker", 0.005),
                    new ItemLoot("Sharktooth Blueprint", 0.005),
                    new ItemLoot("2WizardST0", 0.01),
                    new ItemLoot("2WizardST1", 0.01),
                    new ItemLoot("Coral Bow", 0.01),
                    new ItemLoot("Coral Venom Trap", 0.01),
                    new ItemLoot("Coral Silk Armor", 0.01),
                    new ItemLoot("Coral Ring", 0.01),
                    new ItemLoot("Sharktooth Sigil", 0.01)
                )
            )
            .Init("OT Coral Gift",
                new State(),
                new Threshold(0.0001,
                    new ItemLoot("Potion of Mana", 1),
                    new ItemLoot("Coral Juice", 1),
                    new ItemLoot("Coral Juice", 1)
                )
            )
            .Init("OT Thessal Big Coral Bomb", new State(new CoralBombFuse()))
            .Init("OT Thessal Fish Target", new State(new FishTargetHunt()))
            .Init("OT Thessal Bubble Helper", new State(new BubbleHelperOrbit()))
            .Init("OT Deep Sea Beast", new State(new DeepSeaBeast()), TrenchBigLoot())

            .Init("OT Fishman",
                new State(
                    new Prioritize(new Follow(TrenchTps(6), 10, 2), new Wander(TrenchTps(3))),
                    new TrenchEvery(14, 1010, (h, t) => Trench.Aimed(h, t, 1, 1, 0, 14, 0, Trench.LeadS)),
                    new TrenchCycle(6, 808,
                        new TrenchCycle.Step(0, (h, t, n) => Trench.Aimed(h, t, 0, 1, 0, 6, 1.2, Trench.LeadS)),
                        new TrenchCycle.Step(404, (h, t, n) => Trench.Aimed(h, t, 0, 3, 12, 6, 1.2, Trench.LeadS)))
                ),
                TrenchPotions()
            )
            .Init("OT Fishman Warrior",
                new State(
                    new Prioritize(new Orbit(TrenchTps(5), 3, 4), new Follow(TrenchTps(2.5), 16, 3), new Wander(TrenchTps(1))),
                    new TrenchEvery(12, 1004, (h, t) => Trench.Aimed(h, t, 1, 1, 0, 12, 0, Trench.LeadS)),
                    new TrenchEvery(6, 1008, (h, t) => Trench.Aimed(h, t, 0, 3, 8, 6, 0, Trench.LeadS)),
                    new TrenchEvery(4, 3030, (h, t) => Trench.Aimed(h, t, 2, 6, 60, 4, 0, Trench.LeadS))
                ),
                TrenchBigLoot()
            )
            .Init("OT Fishman Berserker",
                new State(
                    new Prioritize(new Follow(TrenchTps(1.1), 16, 1), new Wander(TrenchTps(0.5))),
                    new TrenchCycle(0, 6900,
                        new TrenchCycle.Step(0, (h, t, n) => { BigAxe(h, t); AxeRing(h, t); }),
                        new TrenchCycle.Step(1000, (h, t, n) => AxeRing(h, t)),
                        new TrenchCycle.Step(2000, (h, t, n) => { BigAxe(h, t); AxeRing(h, t); }),
                        new TrenchCycle.Step(3000, (h, t, n) => { AxeRing(h, t); Trench.Flash(h, 0.4f, 3f, 0xFF0000); }),
                        new TrenchCycle.Step(4200, (h, t, n) => Trench.Aimed(h, t, 2, 1, 0, 11)),
                        new TrenchCycle.Step(4400, (h, t, n) =>
                        {
                            WaveRing(h, t);
                            h.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Berserk, DurationMS = 1000 });
                        }),
                        new TrenchCycle.Step(5000, (h, t, n) => { WaveRing(h, t); Trench.Aimed(h, t, 2, 1, 0, 11); })
                    )
                ),
                TrenchBigLoot()
            )
            .Init("OT Fishmancer",
                new State(
                    new Prioritize(new Follow(TrenchTps(2.5), 14, 1), new Wander(TrenchTps(1))),
                    new Shoot(31, 4, 90, projectileIndex: 1, fixedAngle: 135, coolDown: 2021),
                    new TrenchCycle(0, 7 * 404 + 1212, FishmancerBurst())
                ),
                TrenchBigLoot()
            )
            .Init("OT Native Hermit Minion",
                new State(
                    new Prioritize(new Follow(TrenchTps(3.3), 14, 1), new Wander(TrenchTps(1))),
                    new TrenchEvery(7, 606, (h, t) => Trench.Aimed(h, t, 0, 3, 12, 7, 0, Trench.LeadS)),
                    new TrenchEvery(7, 3000, (h, t) => Trench.Aimed(h, t, 1, 2, 60, 7, 0, Trench.LeadS)),
                    new LastGasp((h, t) => Trench.Fan(h, t, 2, 0, 1, 0), 200, (h, t) => Trench.Fan(h, t, 0, 0, 5, 72))
                ),
                TrenchPotions()
            )

            .Init("OT Sea Horse",
                new State(
                    new Prioritize(
                        new TrenchDart(new[] { 4.0, 5.0, 5.5 }, new[] { 286, 169, 27 },
                            new[] { 3, 25, 61, 54, 44, 23, 16, 5 }, new[] { 16, 165, 280, 501, 839, 832, 841, 472 },
                            new[] { 97, 83, 17, 15, 5, 3, 3, 3, 1 }, new[] { 162, 86, 80, 46, 27, 21, 11, 11, 7, 10, 9, 13 }, 8.2),
                        new StayCloseToSpawn(TrenchTps(1.75), 3), new Wander(TrenchTps(1.75))),
                    new Shoot(12, 1, projectileIndex: 0, coolDown: 1832),
                    new Shoot(12, 2, 5, projectileIndex: 0, coolDown: 1019),
                    new Shoot(12, 3, 10, projectileIndex: 0, coolDown: 6055)
                )
            )
            .Init("OT Sea Mare",
                new State(
                    new Prioritize(
                        new TrenchDart(new[] { 7.0 }, new[] { 1 },
                            new[] { 3, 1, 9, 4, 2, 10 }, new[] { 8, 23, 43, 56, 35, 84 },
                            new[] { 8, 8, 4, 2, 5, 1 }, new[] { 20, 12, 7, 7, 4, 4, 9, 3, 6, 1, 2, 2 }, 8.9),
                        new StayCloseToSpawn(TrenchTps(3), 8), new StayBack(TrenchTps(2), 8), new Wander(TrenchTps(1))),
                    new TrenchCycle(0, 8300,
                        new TrenchCycle.Step(0, (h, t, n) => Trench.Fan(h, t, 1, 240, 3, 120)),
                        new TrenchCycle.Step(400, (h, t, n) => Trench.Fan(h, t, 1, 300, 3, 120)),
                        new TrenchCycle.Step(800, (h, t, n) => Trench.Fan(h, t, 1, 0, 3, 120)),
                        new TrenchCycle.Step(2000, (h, t, n) => Trench.Fan(h, t, 0, 240, 3, 120)),
                        new TrenchCycle.Step(2400, (h, t, n) => Trench.Fan(h, t, 0, 300, 3, 120)),
                        new TrenchCycle.Step(2800, (h, t, n) => Trench.Fan(h, t, 0, 0, 3, 120)),
                        new TrenchCycle.Step(4800, (h, t, n) => Trench.Fan(h, t, 0, 240, 3, 120)),
                        new TrenchCycle.Step(5200, (h, t, n) => Trench.Fan(h, t, 0, 300, 3, 120)),
                        new TrenchCycle.Step(5600, (h, t, n) => Trench.Fan(h, t, 0, 0, 3, 120))
                    )
                ),
                TrenchBigLoot()
            )
            .Init("OT Marlin",
                new State(
                    new Prioritize(new Follow(TrenchTps(5.5), 10, 3), new Wander(TrenchTps(1))),
                    new TrenchCycle(10, 1012,
                        new TrenchCycle.Step(0, (h, t, n) =>
                        {
                            foreach (int id in new[] { 0, 1, 2, 2 }) Trench.Aimed(h, t, id, 1, 0, 10, 1.1, Trench.LeadS);
                        })
                    )
                ),
                TrenchBigLoot()
            )
            .Init("OT Giant Squid",
                new State(
                    new Prioritize(new Follow(TrenchTps(5.5), 10, 3), new Wander(TrenchTps(1))),
                    new InkThrow(),
                    new TrenchCycle(10, 6000, SquidSteps())
                ),
                TrenchBigLoot()
            )
            .Init("OT Ink Bubble",
                new State(
                    new TrenchCycle(0, 60000,
                        new TrenchCycle.Step(1000, (h, t, n) => Trench.Fan(h, t, 0, 330, 3, 130)),
                        new TrenchCycle.Step(2000, (h, t, n) => Trench.Fan(h, t, 0, 340, 3, 130)),
                        new TrenchCycle.Step(3000, (h, t, n) => Trench.Fan(h, t, 0, 350, 3, 130)),
                        new TrenchCycle.Step(4000, (h, t, n) => Trench.Fan(h, t, 0, 0, 3, 130)),
                        new TrenchCycle.Step(5200, (h, t, n) => { Trench.Fan(h, t, 0, 0, 6, 60); if (h.Owner != null) h.Owner.LeaveWorld(h); })
                    ),
                    new LastGasp((h, t) => Trench.Fan(h, t, 0, 0, 6, 60), 0, null)
                )
            )
            .Init("OT Lost Pink Cnidarian", Cnidarian(), TrenchPotions())
            .Init("OT Lost Blue Cnidarian", Cnidarian(), TrenchPotions())
            .Init("OT Lost Green Cnidarian", Cnidarian(), TrenchPotions())

            .Init("OT Pink Coral Turret",
                new State(new TrenchCycle(0, 1400, new TrenchCycle.Step(0, (h, t, n) =>
                {
                    Trench.Fan(h, t, 0, 16 + 10 * n, 5, 72);
                    Trench.Fan(h, t, 0, 28 + 10 * n, 5, 72);
                }))),
                TrenchBigLoot()
            )
            .Init("OT Blue Coral Turret",
                new State(new TrenchCycle(0, 1210, new TrenchCycle.Step(0, (h, t, n) =>
                {
                    double off = n % 2 == 0 ? 0 : 45;
                    for (int o = 0; o < 4; o++)
                    {
                        double a = (off + 90 * o) * Math.PI / 180;
                        for (int d = 0; d < 4; d++) LibraryShots.Fire(h, 0, h.X + Math.Cos(a), h.Y + Math.Sin(a), off + 90 * d, t);
                    }
                }))),
                TrenchBigLoot()
            )
            .Init("OT Yellow Coral Turret",
                new State(new TrenchCycle(0, 1600, new TrenchCycle.Step(0, (h, t, n) =>
                {
                    Trench.Fan(h, t, 0, 15 * n, 5, 72);
                    Trench.Fan(h, t, 1, 15 * n + 10, 5, 72);
                }))),
                TrenchBigLoot()
            )
            .Init("OT Green Coral Turret",
                new State(new TrenchCycle(0, 1200, new TrenchCycle.Step(0, (h, t, n) =>
                {
                    for (int q = 0; q < 4; q++)
                    {
                        Trench.Fan(h, t, 0, 45 * n + 90 * q - 15, 3, 15);
                        Trench.Fan(h, t, 1, 45 * n + 90 * q - 15, 3, 15);
                    }
                }))),
                TrenchBigLoot()
            )

            .Init("OT Tanky Slurp Home", new State(new SlurpHome("OT Grey Sea Slurp", "OT White Sea Slurp", "OT Blue Coral Turret", 0x0000FF)), TrenchPotions())
            .Init("OT Quick Slurp Home", new State(new SlurpHome("OT Orange Sea Slurp", "OT Yellow Sea Slurp", "OT Yellow Coral Turret", 0xFFFF00)), TrenchPotions())
            .Init("OT Magic Slurp Home", new State(new SlurpHome("OT Cyan Sea Slurp", "OT Lime Sea Slurp", "OT Green Coral Turret", 0x00FF00)), TrenchPotions())
            .Init("OT Offensive Slurp Home", new State(new SlurpHome("OT Pink Sea Slurp", "OT Purple Sea Slurp", "OT Pink Coral Turret", 0xFFC0CB)), TrenchPotions())
            .Init("OT Grey Sea Slurp", Slurp(5, new TrenchEvery(10, 403, (h, t) => Trench.Aimed(h, t, 0, 1, 0, 10, 1.0))))
            .Init("OT White Sea Slurp", Slurp(4, new Shoot(31, 3, 120, projectileIndex: 0, fixedAngle: 90, coolDown: 1412)))
            .Init("OT Orange Sea Slurp", Slurp(7, new Shoot(7, 1, projectileIndex: 0, coolDown: 405)))
            .Init("OT Yellow Sea Slurp", Slurp(10,
                new TrenchCycle(11, LogicTicker.ExaltTickMs, new TrenchCycle.Step(0, (h, t, n) => Trench.Aimed(h, t, 0, 1, 0, 11, 2.0))),
                new TrenchCycle(23, 607, new TrenchCycle.Step(0, (h, t, n) => Trench.Fan(h, t, 1, 315 + 45 * n, 4, 90)))))
            .Init("OT Cyan Sea Slurp", Slurp(4, new Shoot(10, 1, projectileIndex: 0, coolDown: 606)))
            .Init("OT Lime Sea Slurp", Slurp(2))
            .Init("OT Pink Sea Slurp", Slurp(7, new PinkSlurpBlast()))
            .Init("OT Purple Sea Slurp", Slurp(4,
                new TrenchCycle(10, 1008,
                    new TrenchCycle.Step(0, (h, t, n) => Trench.Aimed(h, t, 1, 1, 0, 10, 0.8)),
                    new TrenchCycle.Step(200, (h, t, n) => Trench.Aimed(h, t, 0, 2, 25, 10, 0.8)))))

            .Init("OT Gigantic Clam", new State(new ClamWatch()))
            .Init("OT Tropical Fish Critters", new State(new Prioritize(new StayCloseToSpawn(TrenchTps(2.3), 5), new Wander(TrenchTps(2.3)))))
            .Init("OT Crustation Critters", new State(new Prioritize(new StayCloseToSpawn(TrenchTps(1.2), 3), new Wander(TrenchTps(1.2)))));

        private static double TrenchTps(double tilesPerSecond)
        {
            return Math.Max(0, (tilesPerSecond - 0.74) / 5.55);
        }

        private static Random TrenchRandom => wServer.logic.Behavior.Random;

        private static void BigAxe(Entity h, RealmTime t)
        {
            var vent = (h.Owner as realm.worlds.OceanTrench)?.NearestVent(h.X, h.Y);
            if (vent == null || h.GetNearestEntity(31, null) == null) return;
            LibraryShots.Fire(h, 0, h.X, h.Y, Math.Atan2(vent.Y - h.Y, vent.X - h.X) * 180 / Math.PI, t);
        }

        private static void AxeRing(Entity h, RealmTime t)
        {
            Trench.Fan(h, t, 2, 300, 3, 60);
            Trench.Fan(h, t, 2, 120, 3, 60);
        }

        private static void WaveRing(Entity h, RealmTime t)
        {
            Trench.Fan(h, t, 1, 300, 3, 60);
            Trench.Fan(h, t, 1, 120, 3, 60);
        }

        private static TrenchCycle.Step[] FishmancerBurst()
        {
            var steps = new TrenchCycle.Step[8];
            for (int v = 0; v < steps.Length; v++)
                steps[v] = new TrenchCycle.Step(v * 404, (h, t, n) => Trench.Aimed(h, t, 0, 2, 5, 12, 0.5));
            return steps;
        }

        private static TrenchCycle.Step[] SquidSteps()
        {
            var steps = new List<TrenchCycle.Step>();
            for (int burst = 0; burst < 2; burst++)
                for (int v = 0; v < 6; v++)
                    steps.Add(new TrenchCycle.Step(burst * 1815 + v * 203, (h, t, n) => Trench.Aimed(h, t, 1, 4, 9, 10, 0, Trench.LeadS)));
            for (int k = 0; k < 10; k++)
                steps.Add(new TrenchCycle.Step(3600 + k * LogicTicker.ExaltTickMs, (h, t, n) =>
                {
                    var p = h.GetNearestEntity(10, null);
                    if (p == null) return;
                    double away = Math.Atan2(h.Y - p.Y, h.X - p.X);
                    LibraryShots.Fire(h, 0, h.X + 1.26 * Math.Cos(away), h.Y + 1.26 * Math.Sin(away), away * 180 / Math.PI, t);
                }));
            return steps.ToArray();
        }

        private static State Cnidarian()
        {
            return new State(
                new Prioritize(new Follow(TrenchTps(2), 8, 2), new Wander(TrenchTps(2))),
                new Shoot(10, 1, projectileIndex: 0, coolDown: 1010)
            );
        }

        private static State Slurp(double tps, params IStateChildren[] attacks)
        {
            var children = new List<IStateChildren>
            {
                new NewSlurp(),
                new Prioritize(new Follow(TrenchTps(tps), 10, 1), new Wander(TrenchTps(2.4)))
            };
            children.AddRange(attacks);
            return new State(children.ToArray());
        }

        private static ILootDef[] TrenchPotions()
        {
            return new ILootDef[] { new ItemLoot("Health Potion", 0.15), new ItemLoot("Magic Potion", 0.15) };
        }

        private static ILootDef[] TrenchBigLoot()
        {
            return OceanMinionLoot(false);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
