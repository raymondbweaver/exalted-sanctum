using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm.worlds;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int HttColourMs = 3000;

        private _ HighTechTerrorLab = () => Behav()
            .Init("F.E.R.A.L.",
                new State(
                    new State("Dormant", HttModes("Dormant")),
                    new State("Pet", HttModes("Pet")),
                    HttPlace("Centre", HttCentreBlue, HttCentreGreen, HttCentrePurple, 1),
                    HttPlace("Corner", HttCornerBlue, HttCornerGreen, HttCornerPurple, 1),
                    HttPlace("Cardinal", HttCardinalBlue, HttCardinalGreen, HttCardinalPurple, 1),
                    new State("Laser", HttModes("Laser").Concat(new IStateChildren[]
                    {
                        new Shoot(30, count: 2, shootAngle: 4, projectileIndex: 12, coolDown: 4000),
                        new Shoot(30, count: 1, projectileIndex: 55, coolDown: 4000, coolDownOffset: 1000),
                        new Shoot(30, count: 1, projectileIndex: 55, coolDown: 4000, coolDownOffset: 1200),
                        new Shoot(30, count: 1, projectileIndex: 55, coolDown: 4000, coolDownOffset: 1400),
                        new Shoot(30, count: 1, projectileIndex: 55, coolDown: 4000, coolDownOffset: 1600)
                    }).ToArray()),
                    HttPlace("Final", HttCentreBlue, HttCentreGreen, HttCentrePurple, 2),
                    new State("Wander", HttModes("Wander").Concat(new IStateChildren[]
                    {
                        new Wander(0.3),
                        new Shoot(30, count: 24, shootAngle: 15, projectileIndex: 11, fixedAngle: 0, coolDown: 5000)
                    }).ToArray()),
                    new State("Done", HttModes("Done"))
                ),
                new Threshold(0.0001,
                    new ItemLoot("Potion of Mana", 1),
                    new ItemLoot("Potion of Life", 0.5),
                    new ItemLoot("Greater Potion of Wisdom", 1),
                    new ItemLoot("Tincture of Defense", 0.5),
                    new ItemLoot("Effusion of Defense", 0.05),
                    new ItemLoot("Transformation Potion", 0.05),
                    new TierLoot(11, ItemType.Weapon, 0.1),
                    new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(11, ItemType.Armor, 0.1),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.1),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(5, ItemType.Ring, 0.1),
                    new TierLoot(6, ItemType.Ring, 0.05),
                    new ItemLoot("Shield Rune", 0.02),
                    new ItemLoot("S.T.A.F.F.", 0.01),
                    new ItemLoot("B.O.W.", 0.01),
                    new ItemLoot("Q.U.I.V.E.R.", 0.01),
                    new ItemLoot("S.H.E.A.T.H.", 0.01),
                    new ItemLoot("E.Y.E.", 0.01),
                    new ItemLoot("SummonerST0", 0.01),
                    new ItemLoot("SummonerST1", 0.01)
                )
            )
            .Init("HTT Vat Switch NW", new State())
            .Init("HTT Vat Switch N", new State())
            .Init("HTT Vat Switch NE", new State())
            .Init("HTT Vat Switch W", new State())
            .Init("HTT Vat Switch M", new State())
            .Init("HTT Vat Switch E", new State())
            .Init("HTT Vat Switch SW", new State())
            .Init("HTT Vat Switch S", new State())
            .Init("HTT Vat Switch SE", new State())
            .Init("HTT Tentacle NW", HttTentacle())
            .Init("HTT Tentacle N", HttTentacle())
            .Init("HTT Tentacle NE", HttTentacle())
            .Init("HTT Tentacle W", HttTentacle())
            .Init("HTT Tentacle E", HttTentacle())
            .Init("HTT Tentacle SW", HttTentacle())
            .Init("HTT Tentacle S", HttTentacle())
            .Init("HTT Tentacle SE", HttTentacle())
            .Init("HTT Tentacle NW Defend", new State())
            .Init("HTT Tentacle N Defend", new State())
            .Init("HTT Tentacle NE Defend", new State())
            .Init("HTT Tentacle W Defend", new State())
            .Init("HTT Tentacle E Defend", new State())
            .Init("HTT Tentacle SW Defend", new State())
            .Init("HTT Tentacle S Defend", new State())
            .Init("HTT Tentacle SE Defend", new State())
            .Init("A.E.G.I.S. 1", HttAegis(), HttAegisLoot())
            .Init("A.E.G.I.S. 2", HttAegis(), HttAegisLoot())
            .Init("HTT Turret TL", HttTurret(0, 225))
            .Init("HTT Turret TR", HttTurret(1, 315))
            .Init("HTT Turret BL", HttTurret(2, 135))
            .Init("HTT Turret BR", HttTurret(3, 45))
            .Init("M.E.R.V.",
                new State(
                    new If(new HttFlag((w, h) => w.MervBolts && !w.MervEmpowered), new Shoot(8, count: 3, shootAngle: 15, projectileIndex: 0, coolDown: 600)),
                    new If(new HttFlag((w, h) => w.MervBolts && w.MervEmpowered), new Shoot(8, count: 5, shootAngle: 12, projectileIndex: 4, coolDown: 600)),
                    new If(new HttFlag((w, h) => w.MervShock && w.MervVertical), new Shoot(12, count: 2, shootAngle: 180, projectileIndex: 6, fixedAngle: 0, coolDown: 500)),
                    new If(new HttFlag((w, h) => w.MervShock && !w.MervVertical), new Shoot(12, count: 2, shootAngle: 180, projectileIndex: 6, fixedAngle: 90, coolDown: 500)),
                    new If(new HttFlag((w, h) => w.MervShock && w.MervEmpowered), new Shoot(12, count: 2, shootAngle: 180, projectileIndex: 7, fixedAngle: 45, coolDown: 1000)),
                    new If(new HttFlag((w, h) => w.MervTrail), new Shoot(15, count: 1, projectileIndex: 3, coolDown: 400)),
                    new If(new HttFlag((w, h) => w.MervTrail && w.MervEmpowered), new Shoot(15, count: 1, projectileIndex: 5, fixedAngle: 0, coolDown: 400, coolDownOffset: 200))
                )
            );

        private static IStateChildren[] HttModes(string me)
        {
            return new[] { "Dormant", "Pet", "Centre", "Corner", "Cardinal", "Laser", "Final", "Wander", "Done" }
                .Where(m => m != me)
                .Select(m => (IStateChildren)new HttTransition((w, h) => w.BossMode == m, m))
                .ToArray();
        }

        private static State HttPlace(string place, System.Func<int, IStateChildren[]> blue, System.Func<int, IStateChildren[]> green,
            System.Func<int, IStateChildren[]> purple, int pace)
        {
            string b = place + " Blue", g = place + " Green", p = place + " Purple";
            int ms = HttColourMs / pace;
            return new State(place, HttModes(place).Concat(new IStateChildren[]
            {
                new State(b, blue(pace).Concat(new IStateChildren[] { new RandomTransition(ms, g, p) }).ToArray()),
                new State(g, green(pace).Concat(new IStateChildren[] { new RandomTransition(ms, b, p) }).ToArray()),
                new State(p, purple(pace).Concat(new IStateChildren[] { new RandomTransition(ms, b, g) }).ToArray())
            }).ToArray());
        }

        private static IStateChildren Strong(params Behavior[] shots)
        {
            return new If(new HttFlag((w, h) => w.Empowered), shots);
        }

        private static IStateChildren[] HttCentreBlue(int pace)
        {
            return new IStateChildren[]
            {
                new Shoot(25, count: 8, shootAngle: 6, projectileIndex: 0, coolDown: 1000 / pace),
                Strong(new Shoot(25, count: 8, shootAngle: 6, projectileIndex: 13, coolDown: 1000 / pace, coolDownOffset: 500 / pace))
            };
        }

        private static IStateChildren[] HttCentreGreen(int pace)
        {
            var list = new List<IStateChildren>();
            for (int id = 3; id <= 6; id++)
                list.Add(new Shoot(25, count: 8, shootAngle: 45, projectileIndex: id, fixedAngle: 0, coolDown: 2000 / pace));
            for (int id = 7; id <= 10; id++)
                list.Add(new Shoot(25, count: 8, shootAngle: 45, projectileIndex: id, fixedAngle: 22.5, coolDown: 2000 / pace, coolDownOffset: 1000 / pace));
            list.Add(Strong(Enumerable.Range(38, 7).Select(id => (Behavior)new ShootTurning(25, 3, 120, id, startAngle: (id - 38) * 12, turn: 12,
                coolDown: 1400 / pace, coolDownOffset: (id - 38) * 100 / pace, unseen: true)).ToArray()));
            return list.ToArray();
        }

        private static IStateChildren[] HttCentrePurple(int pace)
        {
            return new IStateChildren[]
            {
                new Shoot(25, count: 2, shootAngle: 40, projectileIndex: 2, coolDown: 300 / pace),
                new Shoot(25, count: 1, projectileIndex: 1, coolDown: 800 / pace, coolDownOffset: 1500 / pace),
                Strong(new Shoot(25, count: 2, shootAngle: 20, projectileIndex: 1, coolDown: 800 / pace, coolDownOffset: 1100 / pace))
            };
        }

        private static IStateChildren[] HttCornerBlue(int pace)
        {
            return new IStateChildren[]
            {
                new Shoot(30, count: 3, shootAngle: 10, projectileIndex: 0, coolDown: 400),
                new Shoot(30, count: 5, shootAngle: 72, projectileIndex: 36, fixedAngle: 0, coolDown: 1500),
                Strong(new ShootTurning(30, 3, 10, 0, turn: 8, coolDown: 400, coolDownOffset: 200, aimed: true))
            };
        }

        private static IStateChildren[] HttCornerGreen(int pace)
        {
            var list = new List<IStateChildren>();
            for (int id = 21; id <= 24; id++)
                list.Add(new Shoot(30, count: 16, shootAngle: 22.5, projectileIndex: id, fixedAngle: 0, coolDown: 2500));
            list.Add(Strong(Enumerable.Range(25, 4).Concat(Enumerable.Range(49, 5)).Select(id =>
                (Behavior)new Shoot(30, count: 20, shootAngle: 18, projectileIndex: id, fixedAngle: 9, coolDown: 2500, coolDownOffset: 1200)).ToArray()));
            return list.ToArray();
        }

        private static IStateChildren[] HttCornerPurple(int pace)
        {
            return new IStateChildren[]
            {
                new Shoot(30, count: 8, shootAngle: 45, projectileIndex: 14, fixedAngle: 0, coolDown: 2000),
                new Shoot(30, count: 8, shootAngle: 45, projectileIndex: 15, fixedAngle: 0, coolDown: 2000, coolDownOffset: 300),
                new Shoot(30, count: 8, shootAngle: 45, projectileIndex: 16, fixedAngle: 0, coolDown: 2000, coolDownOffset: 600),
                Strong(
                    new Shoot(30, count: 8, shootAngle: 45, projectileIndex: 17, fixedAngle: 22.5, coolDown: 2000, coolDownOffset: 1000),
                    new Shoot(30, count: 8, shootAngle: 45, projectileIndex: 18, fixedAngle: 22.5, coolDown: 2000, coolDownOffset: 1300),
                    new Shoot(30, count: 8, shootAngle: 45, projectileIndex: 19, fixedAngle: 22.5, coolDown: 2000, coolDownOffset: 1600))
            };
        }

        private static IStateChildren[] HttCardinalBlue(int pace)
        {
            return new IStateChildren[]
            {
                new Shoot(30, count: 12, shootAngle: 30, projectileIndex: 20, fixedAngle: 0, coolDown: 1500),
                Strong(new Shoot(30, count: 12, shootAngle: 30, projectileIndex: 20, fixedAngle: 15, coolDown: 1500, coolDownOffset: 750))
            };
        }

        private static IStateChildren[] HttCardinalGreen(int pace)
        {
            return new IStateChildren[]
            {
                new Shoot(30, count: 1, projectileIndex: 54, coolDown: 3000),
                new Shoot(30, count: 9, shootAngle: 10, projectileIndex: 45, coolDown: 3000, coolDownOffset: 1000),
                Strong(new Shoot(30, count: 9, shootAngle: 10, projectileIndex: 45, coolDown: 1000, coolDownOffset: 1500))
            };
        }

        private static IStateChildren[] HttCardinalPurple(int pace)
        {
            var list = new List<IStateChildren>();
            for (int id = 29; id <= 35; id++)
                list.Add(new Shoot(30, count: 1, projectileIndex: id, coolDown: 1400, coolDownOffset: (id - 29) * 200));
            list.Add(Strong(new Shoot(30, count: 2, shootAngle: 40, projectileIndex: 32, coolDown: 700)));
            return list.ToArray();
        }

        private static State HttTentacle()
        {
            return new State(
                new State("Below",
                    new HttTransition((w, h) => w.GreenVat(h) && w.Phase != HighTechTerror.Stage.Final, "Attack"),
                    new HttTransition((w, h) => w.GreenVat(h) && w.Phase == HighTechTerror.Stage.Final, "Web")
                ),
                new State("Attack",
                    new HttTransition((w, h) => !w.GreenVat(h) || w.Phase == HighTechTerror.Stage.Done, "Below"),
                    new HttTransition((w, h) => w.Phase == HighTechTerror.Stage.Final, "Web"),
                    new Shoot(10, count: 3, shootAngle: 15, projectileIndex: 4, coolDown: 1600),
                    new Shoot(10, count: 2, shootAngle: 30, projectileIndex: 5, coolDown: 1600, coolDownOffset: 400),
                    new Shoot(10, count: 2, shootAngle: 45, projectileIndex: 6, coolDown: 1600, coolDownOffset: 800)
                ),
                new State("Web",
                    new HttTransition((w, h) => !w.GreenVat(h) || w.Phase == HighTechTerror.Stage.Done, "Below"),
                    new Shoot(20, count: 4, shootAngle: 90, projectileIndex: 1, fixedAngle: 0, coolDown: 300),
                    new Shoot(20, count: 4, shootAngle: 90, projectileIndex: 2, fixedAngle: 45, coolDown: 300, coolDownOffset: 150)
                )
            );
        }

        private static Threshold HttAegisLoot()
        {
            return new Threshold(0.0001, new ItemLoot("SummonerST2", 0.01), new ItemLoot("SummonerST3", 0.01));
        }

        private static State HttAegis()
        {
            return new State(
                new State("Guard", new HttTransition((w, h) => w.AegisHunt, "Hunt")),
                new State("Hunt",
                    new HttTransition((w, h) => !w.AegisHunt, "Guard"),
                    new Prioritize(new Follow(0.8, 20, 0), new Wander(0.6)),
                    new Grenade(1, 80, 0, fixedAngle: 0, coolDown: 800, flightMs: 100, armorPiercing: true)
                )
            );
        }

        private static State HttTurret(int index, double corner)
        {
            return new State(
                new If(new HttFlag((w, h) => w.TurretsOn && w.ActiveTurret == index),
                    new Shoot(30, count: 12, shootAngle: 30, projectileIndex: 1, fixedAngle: 0, coolDown: HighTechTerror.TurretMs),
                    new Shoot(30, count: 7, shootAngle: 15, projectileIndex: 0, fixedAngle: corner, coolDown: 500, coolDownOffset: 1500)),
                new If(new HttFlag((w, h) => w.TurretsOn && w.TurretWalls && w.ActiveTurret == index),
                    new Shoot(30, count: 2, shootAngle: 90, projectileIndex: 2, fixedAngle: corner - 45, coolDown: 300, coolDownOffset: 1500))
            );
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
