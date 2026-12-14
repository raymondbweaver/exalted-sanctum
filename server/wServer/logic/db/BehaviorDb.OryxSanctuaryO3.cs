using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string O3 = "Oryx the Mad God 3";
        private const string Portal = "O3 Oryx Portal";

        private const double PreStagger = 0.04, PreLimit = 0.051, PostStagger = 0.04, PostLimit = 0.051;

        private enum Guard { Guard, Stagger }

        private class O3Atk
        {
            public string Name, Taunt, Insult;
            public string[] Portals;
            public int Ms, XMs;
            public Guard Kind;
            public string[] Styles, XStyles;
            public System.Func<IStateChildren[]> Normal, Exalted;
        }

        private static readonly Dictionary<string, string[][]> O3Chain = new Dictionary<string, string[][]>
        {
            { "StandBack", new[] { new[] { "Shield", "Strike" }, new[] { "Slashes", "Splendor" } } },
            { "Hide", new[] { new[] { "Strike", "Slashes" }, new[] { "Shield", "Melt" } } },
            { "Strike", new[] { new[] { "Melt", "Shield" } } },
            { "Crumple", new[] { new[] { "Panic", "Splendor" }, new[] { "Control", "Fleeing" } } },
            { "Run", new[] { new[] { "Fate", "Gaze" }, new[] { "Shield", "Strike" } } },
            { "Fate", new[] { new[] { "Gaze", "Fleeing" } } },
            { "Fleeing", new[] { new[] { "Crumple", "Panic" }, new[] { "Fate", "Gaze" } } },
            { "Shield", new[] { new[] { "Slashes", "Splendor" } } },
            { "Control", new[] { new[] { "Fate", "Crumple" }, new[] { "Shield", "Strike" } } },
            { "Melt", new[] { new[] { "Splendor", "Cosmos" } } },
            { "Slashes", new[] { new[] { "Hide", "Cosmos" }, new[] { "Panic", "Crumple" } } },
            { "Gaze", new[] { new[] { "Control", "Fleeing" } } },
            { "Panic", new[] { new[] { "Run", "Control" } } },
            { "Splendor", new[] { new[] { "Melt", "StandBack" } } },
            { "Cosmos", new[] { new[] { "Hide", "StandBack" }, new[] { "Cosmos", "Splendor" } } },
        };

        private static Dictionary<string, string[]> O3Followers(int which)
        {
            var d = new Dictionary<string, string[]>();
            foreach (var kv in O3Chain)
                if (kv.Value.Length > which) d[kv.Key] = kv.Value[which];
            return d;
        }

        private static IStateChildren[] A(params IStateChildren[] c) { return c; }

        private static readonly double[] GazeTurns = { 180, 90, -180, 135, -180, 90, 180, 45 };

        private static readonly O3Atk[] O3Attacks =
        {
            new O3Atk { Name = "StandBack", Taunt = "Stand back in cowardice, but you will find no safety!", Insult = "Disgusting creatures!",
                Ms = 6800, XMs = 6800, Kind = Guard.Guard, Portals = new[] { "Triple16" }, Styles = new[] { "SetAlt13", "SetAnimUnholyTornadoSpin" },
                XStyles = new[] { "SetAlt1", "SetAnimHolyTornadoSpin" },
                Normal = () => A(new ReturnToSpawn(false, Sp(8)),
                    new ShootSequence(0, 4, 90, 330, new double[] { 15 }, 200, 1800),
                    new ShootSequence(1, 4, 90, 91, new double[] { -47, -16, 172, -82 }, 200, 1800)),
                Exalted = () => A(new ReturnToSpawn(false, Sp(8)),
                    new ShootSequence(30, 6, 60, 345, new double[] { 15 }, 200, 1800),
                    new ShootSequence(31, 6, 60, 106, new double[] { -47, -16, 172, -82 }, 200, 1800)) },
            new O3Atk { Name = "Hide", Taunt = "There is nowhere to hide!", Insult = "Worthless scullions!",
                Ms = 10200, XMs = 13100, Kind = Guard.Guard, Portals = new[] { "Triple16" }, Styles = new[] { "SetAlt33", "SetAnimUnholyTornadoOrbit" },
                XStyles = new[] { "SetAlt37", "SetAnimHolyTornadoOrbit" },
                Normal = () => A(new RoomOrbit(SanctuaryRoom.Oryx, -40, 10),
                    new ShootSequence(0, 3, 120, 24, new double[] { 24 }, 200, 1800),
                    new ShootSequence(1, 3, 120, 145, new double[] { -47, -16, 172, -73 }, 200, 1800)),
                Exalted = () => A(new RoomOrbit(SanctuaryRoom.Oryx, -40, 10),
                    new ShootSequence(30, 4, 90, 339, new double[] { 24 }, 200, 1800),
                    new ShootSequence(31, 4, 90, 100, new double[] { -47, -16, 172, -73 }, 200, 1800)) },
            new O3Atk { Name = "Strike", Taunt = "I will strike you down!", Insult = "Abominable knaves!",
                Ms = 9000, XMs = 9000, Kind = Guard.Stagger, Portals = new[] { "Sweep16" }, Styles = new[] { "SetAlt41", "SetAnimUnholyBeamOrbit" },
                XStyles = new[] { "SetAlt1", "SetAnimHolyBeamOrbit" },
                Normal = () => A(new RoomOrbit(SanctuaryRoom.Oryx, -30, 16),
                    new StrikeVolley(8, 400, 2600),
                    new RadialShoot(SanctuaryRoom.Oryx, 9, 5, 30, 0, 800, 0, 2600),
                    new RadialShoot(SanctuaryRoom.Oryx, 9, 5, 30, 180, 800, 0, 2600)),
                Exalted = () => A(new RoomOrbit(SanctuaryRoom.Oryx, -30, 16),
                    new StrikeVolley(38, 400, 2600, 3, 30),
                    new RadialShoot(SanctuaryRoom.Oryx, 39, 5, 30, 0, 800, 0, 2600),
                    new RadialShoot(SanctuaryRoom.Oryx, 39, 5, 30, 180, 800, 0, 2600)) },
            new O3Atk { Name = "Crumple", Taunt = "Your armor will crumple beneath me!", Insult = "Foul insects!",
                Ms = 8000, XMs = 8000, Kind = Guard.Guard, Portals = new[] { "WavyIn16", "Out4" }, Styles = new[] { "SetAlt88", "SetAlt89" },
                XStyles = new[] { "SetAlt90", "SetAlt91" },
                Normal = () => A(
                    new Shoot(25, 2, 30, projectileIndex: 13, coolDown: 1200, coolDownOffset: 2400),
                    new Shoot(25, 3, 20, projectileIndex: 13, coolDown: 1200, coolDownOffset: 3000),
                    new CrumpleBlasts(180, 2600, 1400, 6)),
                Exalted = () => A(
                    new Shoot(25, 3, 30, projectileIndex: 43, coolDown: 800, coolDownOffset: 2200),
                    new Shoot(25, 5, 20, projectileIndex: 43, coolDown: 800, coolDownOffset: 2600),
                    new CrumpleBlasts(210, 2600, 1400, 6, 9)) },
            new O3Atk { Name = "Run", Taunt = "There is nowhere to run!", Insult = "Belligerent creatures!",
                Ms = 8000, XMs = 10500, Kind = Guard.Guard, Portals = new[] { "WavyOut4" }, Styles = new[] { "SetAlt53", "SetAlt54" },
                XStyles = new[] { "SetAlt55", "SetAlt56" },
                Normal = () => A(new HeldAimVolleys(25, 3600, 1800,
                    new RamShot(12, 10, 36, 0, 1200, 1800), new RamShot(11, 5, 30, 0, 800, 1800), new RamShot(11, 4, 25, 0, 800, 2200))),
                Exalted = () => A(new HeldAimVolleys(25, 3600, 1800,
                    new RamShot(42, 16, 22.5, 0, 1000, 1800), new RamShot(41, 6, 30, 0, 800, 1800), new RamShot(41, 5, 25, 0, 800, 2200))) },
            new O3Atk { Name = "Fate", Taunt = "Accept your fate!", Insult = "Defiant scoundrels!",
                Ms = 8000, XMs = 8000, Kind = Guard.Stagger, Portals = new[] { "WavyOut4" }, Styles = new[] { "SetAlt80", "SetAlt81" },
                Normal = () => A(
                    new Shoot(30, 3, 10, projectileIndex: 15, coolDown: 1200, coolDownOffset: 1900),
                    new Shoot(30, 6, 25, projectileIndex: 16, coolDown: 1400, coolDownOffset: 2300),
                    new Shoot(30, 4, 90, projectileIndex: 16, coolDown: 400, coolDownOffset: 2300)),
                Exalted = () => A(new Follow(Sp(4), 30, 3),
                    new During(0, 4300, new Shoot(30, 5, 10, projectileIndex: 45, coolDown: 1200, coolDownOffset: 1800)),
                    new During(0, 3700, new Shoot(30, 8, 20, projectileIndex: 46, coolDown: 1400, coolDownOffset: 2200)),
                    new During(0, 4700, new Shoot(30, 6, 60, projectileIndex: 46, coolDown: 400, coolDownOffset: 2200)),
                    new ShootSequence(44, 2, 90, 315, GazeTurns, 200, 5000),
                    new Shoot(30, 5, 10, projectileIndex: 45, coolDown: 1200, coolDownOffset: 5200),
                    new Shoot(30, 5, 10, projectileIndex: 45, angleOffset: 180, coolDown: 1200, coolDownOffset: 5200)) },
            new O3Atk { Name = "Fleeing", Taunt = "Fleeing is futile!", Insult = "Lowly pigs!",
                Ms = 8800, XMs = 8800, Kind = Guard.Guard, Portals = new[] { "WavyBoth10", "Out4" }, Styles = new[] { "SetAlt72", "SetAnimUnholyGalacticOrbit" },
                XStyles = new[] { "SetAlt62", "SetAnimHolyGalacticOrbit" },
                Normal = () => A(new During(1600, 0, new Follow(Sp(11.8), 30, 1)),
                    new Shoot(30, 5, 72, projectileIndex: 17, coolDown: 400, coolDownOffset: 1800),
                    new Shoot(30, 5, 72, projectileIndex: 18, coolDown: 400, coolDownOffset: 1800)),
                Exalted = () => A(new Follow(Sp(11.8), 30, 1),
                    new Shoot(30, 8, 45, projectileIndex: 47, coolDown: 400, coolDownOffset: 1800),
                    new Shoot(30, 8, 45, projectileIndex: 48, coolDown: 400, coolDownOffset: 1800)) },
            new O3Atk { Name = "Shield", Taunt = "My shield is enough to smash you to pieces!", Insult = "Miserable mutts!",
                Ms = 8200, XMs = 8200, Kind = Guard.Stagger, Portals = new[] { "Spiral4" }, Styles = new[] { "SetAlt24", "SetAlt25" }, XStyles = new[] { "SetAlt26", "SetAlt27" },
                Normal = () => A(new ShieldRam(10, 1800, 1600,
                    new RamShot(2, 1, 0, 0, 200, 1800), new RamShot(3, 2, 180, 0, 200, 1800), new RamShot(7, 5, 20, 0, 1600, 3200))),
                Exalted = () => A(new ShieldRam(10, 1800, 1600,
                    new RamShot(32, 1, 0, 0, 200, 1800), new RamShot(33, 2, 180, 0, 200, 1800), new RamShot(33, 2, 70, 180, 200, 1800),
                    new RamShot(37, 5, 20, 0, 1600, 3200))) },
            new O3Atk { Name = "Control", Taunt = "You cannot escape from my control!", Insult = "Meaningless whelps!",
                Ms = 7800, XMs = 9200, Kind = Guard.Guard, Portals = new[] { "Angled10", "TripleOut4" }, XStyles = new[] { "SetAlt94", "SetAlt95" },
                Normal = () => A(new During(3800, 0, new Follow(Sp(6), 30, 3)),
                    new During(0, 3900, new ShootSequence(19, 4, 9, 40.5, new double[] { 45 }, 600, 2000)),
                    new During(0, 3500, new ShootSequence(20, 4, 9, 85.5, new double[] { 45 }, 600, 2200)),
                    new Shoot(30, 2, 10, projectileIndex: 21, coolDown: 600, coolDownOffset: 3800),
                    new Shoot(30, 4, 50, projectileIndex: 22, coolDown: 600, coolDownOffset: 4000)),
                Exalted = () => A(new Follow(Sp(4), 30, 3),
                    new ShootSequence(49, 4, 9, 40.5, new double[] { 45, 45, 45, 45, -180 }, 400, 2000),
                    new ShootSequence(50, 4, 9, 85.5, new double[] { 45, 45, 45, 45, -180 }, 400, 2200),
                    new Shoot(30, 3, 10, projectileIndex: 51, coolDown: 600, coolDownOffset: 3800),
                    new Shoot(30, 6, 50, projectileIndex: 52, coolDown: 900, coolDownOffset: 4000)) },
            new O3Atk { Name = "Melt", Taunt = "Melt before my fury!", Insult = "Mindless brutes!",
                Ms = 9900, XMs = 9900, Kind = Guard.Stagger, Portals = new[] { "Spiral4", "TripleBoth10" }, Styles = new[] { "SetAlt49", "SetAlt50" },
                Normal = () => A(new MeltCharge(10)),
                Exalted = () => A(new MeltCharge(40, 3, 12)) },
            new O3Atk { Name = "Slashes", Taunt = "Every slash shall slice through your pathetic defenses!", Insult = "Wretched slime!",
                Ms = 12100, XMs = 12100, Kind = Guard.Guard, Portals = new[] { "Sweep16", "WavyBoth10" }, XStyles = new[] { "SetAlt5", "SetAlt3" },
                Normal = () => A(new SelfBlast(2, 250, 600, 1800), new SlashLines(4, 5, 6, 1800, true)),
                Exalted = () => A(new SelfBlast(2, 250, 600, 1800), new SlashLines(34, 35, 36, 1800)) },
            new O3Atk { Name = "Gaze", Taunt = "Gaze at my power, for it shall be your last sight!", Insult = "Rebellious wretches!",
                Ms = 8600, XMs = 8600, Kind = Guard.Stagger, Portals = new[] { "TripleBoth10", "WavyIn16" }, XStyles = new[] { "SetAlt86", "SetAlt87" },
                Normal = () => A(new ShootSequence(14, 1, 0, 0, GazeTurns, 200, 2000), new GazeFans(15, 1800, false)),
                Exalted = () => A(new ShootSequence(44, 2, 90, 315, GazeTurns, 200, 2000),
                    new GazeFans(45, 1800)) },
            new O3Atk { Name = "Panic", Taunt = "Panic and scream, moments before you are blasted into oblivion!", Insult = "Incompetent fools!",
                Ms = 5400, XMs = 6600, Kind = Guard.Stagger, Portals = new[] { "Stream10", "Spiral4" }, Styles = new[] { "SetAlt67", "SetAlt68" },
                XStyles = new[] { "SetAlt69", "SetAlt70" },
                Normal = () => A(new PanicCycle("O3 Bomb Artifact", false, 1800)),
                Exalted = () => A(new PanicCycle("O3 Bomb Artifact H", true, 1800)) },
            new O3Atk { Name = "Splendor", Taunt = "The ground quakes from my splendor!", Insult = "Deplorable slugs!",
                Ms = 9500, XMs = 11500, Kind = Guard.Stagger, Portals = new[] { "Sweep16", "TripleBoth10" }, Styles = new[] { "SetAlt30", "SetAlt31" },
                XStyles = new[] { "SetAlt32", "SetAlt71" },
                Normal = () => A(new SplendorBombs(1810, 1810, 1600, 3, 150, 3000)),
                Exalted = () => A(new SplendorBombs(1810, 1420, 1200, 3.5, 180, 6000)) },
            new O3Atk { Name = "Cosmos", Taunt = "The cosmos shall rain my wrath down upon you!", Insult = "Loathsome worms!",
                Ms = 7800, XMs = 7800, Kind = Guard.Guard, Portals = new[] { "Stream10" }, Styles = new[] { "SetAlt28", "SetAlt28" }, XStyles = new[] { "SetAlt29", "SetAlt29" },
                Normal = () => A(new SelfBlast(2, 250, 600, 1800), new MeteorPattern("O3 Meteor")),
                Exalted = () => A(new SelfBlast(2, 250, 600, 1800), new MeteorPattern("O3 HMeteor")) },
        };

        private static readonly O3Atk[] SanctuaryO3 = SanctuaryO3Table();

        private static O3Atk[] SanctuaryO3Table()
        {
            var table = new List<O3Atk>();
            foreach (var a in O3Attacks)
            {
                var m = new O3Atk
                {
                    Name = a.Name, Taunt = a.Taunt, Insult = a.Insult, Portals = a.Portals, Ms = a.Ms, XMs = a.XMs, Kind = a.Kind,
                    Styles = a.Styles, XStyles = a.XStyles, Normal = a.Normal, Exalted = a.Exalted
                };
                switch (a.Name)
                {
                    case "StandBack":
                        m.Portals = new[] { "In16", "Angled10" };
                        m.Normal = () => A(new During(1600, 0, new TurnCircle(0.6, 130)),
                            new ShootSequence(0, 4, 90, 330, new double[] { 15 }, 200, 1800),
                            new ShootSequence(1, 4, 90, 91, new double[] { -47, -16, 172, -82 }, 200, 1800));
                        m.Exalted = () => A(new During(1600, 0, new TurnCircle(0.6, 130)),
                            new ShootSequence(30, 6, 60, 345, new double[] { 15 }, 200, 1800),
                            new ShootSequence(31, 6, 60, 106, new double[] { -47, -16, 172, -82 }, 200, 1800));
                        break;
                    case "Strike":
                        m.Ms = 10440;
                        m.XMs = 10400;
                        m.Portals = new[] { "Spiral4" };
                        m.Normal = () => A(new During(1600, 0, new RoomOrbit(SanctuaryRoom.Oryx, -30, 16, 9)),
                            new During(0, 4500, new StrikeVolley(8, 400, 2600)),
                            new During(5400, 0, new StrikeVolley(8, 400, 0)),
                            new RadialShoot(SanctuaryRoom.Oryx, 9, 5, 30, 0, 800, 0, 2600),
                            new RadialShoot(SanctuaryRoom.Oryx, 9, 5, 30, 180, 800, 0, 2600));
                        break;
                    case "Crumple":
                        m.Ms = 8830;
                        m.Normal = () => A(new During(1600, 0, new Follow(Sp(7.5), 30, 1)),
                            new Shoot(25, 2, 30, projectileIndex: 13, coolDown: 1200, coolDownOffset: 2400),
                            new Shoot(25, 3, 20, projectileIndex: 13, coolDown: 1200, coolDownOffset: 3000),
                            new CrumpleBlasts(180, 1800, 1400, 800, new double[] { 6 }));
                        break;
                    case "Fate":
                        m.Ms = 9800;
                        m.Normal = () => A(
                            new During(2000, 5000, new Follow(Sp(7.5), 30, 1)),
                            new During(8200, 0, new Follow(Sp(7.5), 30, 1)),
                            new During(0, 4600, new Shoot(30, 3, 10, projectileIndex: 15, coolDown: 1200, coolDownOffset: 1800)),
                            new During(0, 4000, new Shoot(30, 6, 25, projectileIndex: 16, coolDown: 1400, coolDownOffset: 2200)),
                            new During(0, 4800, new Shoot(30, 4, 90, projectileIndex: 16, coolDown: 400, coolDownOffset: 2200)),
                            new During(0, 7900, new ShootSequence(14, 1, 0, 0, GazeTurns, 200, 5000)),
                            new During(0, 7500, new Shoot(30, 4, 10, projectileIndex: 15, coolDown: 1000, coolDownOffset: 5200)),
                            new During(7800, 0, new Shoot(30, 3, 10, projectileIndex: 15, coolDown: 1200)),
                            new During(8200, 0, new Shoot(30, 6, 25, projectileIndex: 16, coolDown: 1400)),
                            new During(8200, 0, new Shoot(30, 4, 90, projectileIndex: 16, coolDown: 400)));
                        break;
                    case "Fleeing":
                        m.Styles = new[] { "SetAlt57", "SetAnimUnholyGalacticOrbit" };
                        m.Normal = () => A(new During(1600, 0, new Follow(Sp(13.4), 30, 1)),
                            new Shoot(30, 5, 72, projectileIndex: 17, coolDown: 400, coolDownOffset: 1800),
                            new Shoot(30, 5, 72, projectileIndex: 18, coolDown: 400, coolDownOffset: 1800));
                        break;
                    case "Control":
                        m.Styles = new[] { "SetAlt92", "SetAlt93" };
                        break;
                    case "Melt":
                        m.XStyles = new[] { "SetAlt51", "SetAlt52" };
                        m.Normal = () => A(new MeltCharge(10, 2, 600, 0, 150, 3000, false, true));
                        m.Exalted = () => A(new MeltCharge(40, 3, 400, 10, 210, 6000, true, true));
                        break;
                }
                table.Add(m);
            }
            return table.ToArray();
        }

        private static string[] O3Names(string p)
        {
            var n = new string[O3Attacks.Length];
            for (int i = 0; i < n.Length; i++) n[i] = p + O3Attacks[i].Name;
            return n;
        }

        private static State O3AttackState(O3Atk a, string p, bool exalted, bool portals, bool wardExalted, bool teleport, bool counter,
            double staggerAt)
        {
            var list = new List<IStateChildren> { new ChainMark(a.Name, counter) };
            var styles = exalted ? a.XStyles ?? new[] { "SetAlt1", "SetAlt1" } : a.Styles ?? new[] { "SetAlt72", "SetAlt72" };
            if (teleport) list.Add(new FadeTeleport(800));
            if (!counter) list.Add(new Taunt(true, exalted ? a.Insult + " " + a.Taunt : a.Taunt));
            if (!counter) list.Add(new TimedEffect(ConditionEffectIndex.Invulnerable, 2200));
            if (counter) list.AddRange(new IStateChildren[] { new ConditionalEffect(ConditionEffectIndex.Invulnerable), new O3BluePulse(O3Pulses.CounterEvery) });
            else list.Add(new MessengerWard(wardExalted));
            if (counter) list.Add(new HeadStart(1400));
            int lag = teleport ? 600 : 0;
            string name = (counter ? "K" : "") + p + a.Name;
            var attack = new List<IStateChildren>();
            if (portals)
                attack.Add(new PortalPick(Portal, 1200, exalted ? "X" : "", a.Portals, PortalRadius));
            attack.AddRange(exalted ? a.Exalted() : a.Normal());
            attack.Add(Timed(name + "_1", 1200, name + "_2", new SetStyle(styles[0])));
            attack.Add(new State(name + "_2", new SetStyle(styles[1])));
            if (lag == 0) list.AddRange(attack);
            else
            {
                list.Add(Timed(name + "_0", lag, name + "_A", new SetStyle(styles[0])));
                list.Add(new State(name + "_A", attack.ToArray()));
            }
            if (!counter)
                list.Add(a.Kind == Guard.Stagger ? (IStateChildren)new HpDropTransition(staggerAt, p + "No") : new HpDropTransition(0.025, p + "Guard"));
            list.Add(new TimedTransition((exalted ? a.XMs : a.Ms) + lag, p + "Next"));
            return new State(name, list.ToArray());
        }

        private static State O3Guard(string p, string name, bool guarded, bool exalted, bool wardExalted)
        {
            var raise = new List<IStateChildren> { new SetStyle(exalted ? "SetAlt9" : "SetAlt8"),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable), new Order(40, Portal, "Gone") };
            if (guarded) raise.Insert(0, new ChainGuarded());
            return new State(p + name, new HpDropAtTransition(0.01, 1600, p + "Counter"),
                Timed(p + name + "1", 600, p + name + "2", raise.ToArray()),
                Timed(p + name + "2", 1000, p + name + "3", new MessengerWard(wardExalted)),
                Timed(p + name + "3", 1200, p + "Next", new ConditionalEffect(ConditionEffectIndex.Invulnerable)));
        }

        private static double PortalRadius(string pattern)
        {
            return pattern.EndsWith("16") ? 16 : pattern.EndsWith("10") ? 10 : 4;
        }

        private static State O3Stage(string name, string p, double threshold, string thresholdState, bool exalted, bool portals,
            bool wardExalted, bool teleport, IStateChildren extra, double staggerAt, double staggerLimit)
        {
            bool celestial = p == "C" || p == "H";
            var children = new List<IStateChildren> { new HpLessHeldTransition(threshold, thresholdState, p + "Celestial", p + "CelNo") };
            if (extra != null) children.Add(extra);
            var names = new string[SanctuaryO3.Length];
            for (int i = 0; i < names.Length; i++) names[i] = SanctuaryO3[i].Name;
            children.Add(new State(p + "Next", new ChainTransition(p, p + "Reset", exalted ? 4 : 2, exalted ? 5 : 4, celestial ? p + "Celestial" : null,
                names, O3Followers(0), O3Followers(1))));
            children.Add(new State(p + "Reset", new ChainRestart(), new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(false, Sp(9)),
                new SetStyle(exalted ? "SetAlt1" : "SetAlt72"), new Order(40, Portal, "Gone"),
                new TimedTransition(2200, p + "Next")));
            foreach (var a in SanctuaryO3)
            {
                children.Add(O3AttackState(a, p, exalted, portals, wardExalted, teleport, false, staggerAt));
                children.Add(O3AttackState(a, p, exalted, portals, wardExalted, teleport, true, staggerAt));
            }
            children.Add(O3Guard(p, "Guard", true, exalted, wardExalted));
            children.Add(O3Guard(p, "SGuard", false, exalted, wardExalted));
            var counter = new List<IStateChildren>
            {
                new Taunt(true, "You are unfit to speak in my presence!"),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new RoomCondition(ConditionEffectIndex.Silenced, 31000),
                new RoomOverlay(0, 31000, 0x0000FF, 25),
                new O3BluePulse(O3Pulses.CounterEvery)
            };
            var copies = new List<string>();
            foreach (var n in O3Names(p)) copies.Add("K" + n);
            counter.Add(new RandomTransition(400, copies.ToArray()));
            children.Add(new State(p + "Counter", counter.ToArray()));
            children.Add(new State(p + "No",
                new Taunt(true, "NO! This cannot be..."), new SetStyle(exalted ? "SetAlt7" : "SetAlt6"),
                new ConditionalEffect(ConditionEffectIndex.ArmorBroken), new Order(40, Portal, "Gone"),
                new HpDropTransition(staggerLimit, p + "SGuard"), new TimedTransition(5000, p + "SGuard")));
            if (celestial) children.AddRange(O3Celestial(p, p + "Next", threshold, thresholdState));
            return new State(name, children.ToArray());
        }

        private static State[] O3Celestial(string p, string next, double threshold = 0, string thresholdState = null)
        {
            string taint = thresholdState != null ? p + "CelEnd" : p + "Taint";
            return new[]
            {
                new State(p + "Celestial",
                    new Taunt(true, "FALL BEFORE MY CELESTIAL STRENGTH!"),
                    new SetStyle("SetAlt75"),
                    new Order(30, "O3 Protector 1", "Celestial"), new Order(30, "O3 Protector 2", "Celestial"), new Order(30, "O3 Protector 3", "Celestial"),
                    new RoomCondition(ConditionEffectIndex.Silenced, 28000),
                    new RoomOverlay(1000, 31000, 0x000000, 33),
                    new RoomPlace(SanctuaryRoom.Oryx, Portal, 16.5, "Celestial", true, 1200, 180, 0, -90, 90),
                    new HolyBeamRain(4000),
                    Timed(p + "Cel1", 1200, p + "CelWait", new ReturnToSpawn(false, Sp(10))),
                    Timed(p + "CelWait", 3000, p + "Cel2", new ReturnToSpawn(false, Sp(10)), new SetStyle("SetAnimDesperationMove")),
                    Timed(p + "Cel2", 20100, p + "Cel3", new RoomOrbit(SanctuaryRoom.Oryx, -82, 7),
                        new ShootTurning(30, 8, 45, projectileIndex: 53, turn: -33, coolDown: 400, coolDownOffset: 2800, unseen: true),
                        new ShootTurning(30, 8, 45, projectileIndex: 54, turn: -33, coolDown: 400, coolDownOffset: 2800, unseen: true),
                        new ShootTurning(30, 8, 45, projectileIndex: 55, turn: -33, coolDown: 400, coolDownOffset: 2800, unseen: true)),
                    Timed(p + "Cel3", 3880, p + "CelNo", new RoomOrbit(SanctuaryRoom.Oryx, -82, 1.5),
                        new ShootTurning(30, 8, 45, projectileIndex: 53, turn: 72.7, coolDown: 400, coolDownOffset: 1800, unseen: true),
                        new ShootTurning(30, 8, 45, projectileIndex: 54, turn: 72.7, coolDown: 400, coolDownOffset: 1800, unseen: true),
                        new ShootTurning(30, 8, 45, projectileIndex: 55, turn: 72.7, coolDown: 400, coolDownOffset: 1800, unseen: true))),
                Timed(p + "CelNo", 4200, taint, new Taunt(true, "NO! This cannot be..."), new SetStyle("SetAlt74"), new HpDropTransition(PostLimit, taint),
                    new ConditionalEffect(ConditionEffectIndex.ArmorBroken), new Order(40, Portal, "Gone"), new ChainRestart(), new HolyBeamRain(3000)),
                new State(p + "CelEnd", new HpLessTransition(thresholdState != null ? threshold : 0, thresholdState ?? p + "Taint"),
                    new TimedTransition(0, p + "Taint")),
                Timed(p + "Taint", 4400, next, new Taunt(true, "You taint the flawless glory of my powers! As I exalt, you shall wither!"),
                    new SetStyle("SetAlt1"), new ConditionalEffect(ConditionEffectIndex.Invulnerable), new HolyBeamRain())
            };
        }

        private static IStateChildren[] PortalStates()
        {
            System.Func<string, double, int, int, System.Func<int, IStateChildren[]>, State[]> both = (n, deg, life, xlife, shots) => new[]
            {
                new State(n, Concat(shots(0), new RoomOrbit(SanctuaryRoom.Oryx, deg), new TimedTransition(life, "Gone"))),
                new State("X" + n, Concat(shots(10), new RoomOrbit(SanctuaryRoom.Oryx, deg), new TimedTransition(xlife, "Gone")))
            };
            const int F = 1200;
            var o = SanctuaryRoom.Oryx;
            var all = new List<IStateChildren>();
            all.AddRange(both("Triple16", -26, 6200, 6600, b => { int id = b == 0 ? 0 : 11; return A(new RadialShoot(o, id, 1, 0, 180, 999999, 0, F),
                new RadialShoot(o, id, 2, 10, 180, 999999, 0, F + 2000), new RadialShoot(o, id, 3, 10, 180, 999999, 0, F + 4000)); }));
            all.AddRange(both("TripleOut4", -57.4, 4200, 4200, b => A(new RadialShoot(o, b + 0, 1, 0, 0, 999999, 0, F),
                new RadialShoot(o, b + 0, 2, 10, 0, 999999, 0, F + 2000))));
            all.AddRange(both("TripleBoth10", -34.4, 6800, 7600, b => A(new RadialShoot(o, b + 1, 1, 0, 180, 999999, 0, F),
                new RadialShoot(o, b + 1, 1, 0, 0, 999999, 0, F), new RadialShoot(o, b + 1, 2, 10, 180, 999999, 0, F + 2400),
                new RadialShoot(o, b + 1, 2, 10, 0, 999999, 0, F + 2400), new RadialShoot(o, b + 1, 3, 10, 180, 999999, 0, F + 4800),
                new RadialShoot(o, b + 1, 3, 10, 0, 999999, 0, F + 4800))));
            all.AddRange(both("Stream10", -25, 4200, 7600, b => A(new RadialShoot(o, b + 3, 1, 0, 0, 400, 0, F), new RadialShoot(o, b + 3, 1, 0, 180, 400, 0, F))));
            all.AddRange(both("Spiral4", -55, 6800, 5000, b => A(new RadialShoot(o, b + 4, 1, 0, 70, 400, -20, F))));
            all.AddRange(both("Sweep16", -26, 5200, 10500, b => A(new RadialShoot(o, b + 4, 1, 0, -110, 400, -20, F))));
            all.AddRange(both("Angled10", -34.5, 5200, 5200, b => A(new RadialShoot(o, b + 5, 1, 0, 70, 400, -20, F),
                new RadialShoot(o, b + 5, 1, 0, -110, 400, -20, F))));
            all.AddRange(both("WavyIn16", -25, 6000, 7800, b => A(new RadialShoot(o, b + 6, 2, 0, 180, 1000, 0, F))));
            all.AddRange(both("WavyOut4", -57.4, 8400, 8400, b => A(new RadialShoot(o, b + 6, 2, 0, 0, 1000, 0, F))));
            all.AddRange(both("WavyBoth10", -34, 11300, 11300, b => A(new RadialShoot(o, b + 7, 2, 0, 0, 1400, 0, F), new RadialShoot(o, b + 7, 2, 0, 180, 1400, 0, F))));
            all.AddRange(both("Out4", -28.7, 8000, 8000, b => A(new RadialShoot(o, b + 2, 1, 0, 0, 400, 0, F))));
            all.AddRange(both("In16", -25, 5800, 5800, b => A(new RadialShoot(o, b + 2, 1, 0, 180, 400, 0, F))));
            all.Add(new State("Celestial", new RoomOrbit(o, -34.5, 16.5), new RadialShoot(o, 12, 1, 0, 180, 200, 0, 3000, 13, 2),
                new RadialShoot(o, 12, 3, 30, 0, 200, 0, 3000, 13, 2), new MadeTransition(23000, "Gone")));
            all.Add(new State("Gone", new Suicide()));
            return all.ToArray();
        }

        private _ OryxSanctuaryO3 = () => Behav()
            .Init(O3,
                new State(
                    new HeroicHealthScale(BossShare),
                    new OnDeath(new Order(40, Portal, "Gone")),
                    new State("Waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new WingBossDeadTransition("Ready")),
                    new State("Ready",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(14, "Intro")),
                    new State("Intro",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        Timed("Intro1", 2400, "Intro2", new SetStyle("SetAlt96"),
                            new Order(30, "O3 Protector 1", "Speak"), new Order(30, "O3 Protector 2", "Speak"), new Order(30, "O3 Protector 3", "Speak")),
                        Timed("Intro2", 3200, "Intro3", new WingTaunt()),
                        Timed("Intro3", 1600, "Intro4", new Taunt(true, "Your pointless efforts have taken you horde of blights far, just to die by my sword."), new SetStyle("SetAlt100")),
                        Timed("Intro4", 4200, "Intro5",
                            new Taunt(true, "You have trampled my minions for the last time! A personal demonstration of my own might is long overdue!"),
                            new SetStyle("SetAlt72"),
                            new SanctuaryBlast(SanctuaryBlast.Where.Players, 1, 3, 1, 1000, 999999, maxRange: 16,
                                effect: ConditionEffectIndex.Drunk, effectMs: 20000, throwMs: 1000, picture: 0xB485),
                            new O3BluePulse(O3Pulses.Every, 1000),
                            new SanctuaryEvent("CloseGate")),
                        Timed("Intro5", 0, "Next",
                            new Order(30, "O3 Protector 1", "Active"), new Order(30, "O3 Protector 2", "Active"), new Order(30, "O3 Protector 3", "Active"))
                        ),
                    O3Stage("Stage1", "", 0.85, "Dominance", false, false, false, false, null, PreStagger, PreLimit),
                    Timed("Dominance", 2400, "PNext", new Taunt(true, "My dominance extends throughout the universe!"), new ChainRestart(),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(false, Sp(9)), new SetStyle("SetAlt72"),
                        new MessengerRearm("Active2", "Down2")),
                    O3Stage("Stage2", "P", 0.70, "Dance", false, true, false, false, null, PreStagger, PreLimit),
                    Timed("Dance", 8400, "DNext", new Taunt(true, "Dance, you helpless creatures! DANCE!"), new ChainRestart(),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(false, Sp(8)), new SetStyle("SetAlt72"),
                        new Order(40, Portal, "Gone"),
                        new RoomThrow(SanctuaryRoom.Oryx, 16, 2000, 600, 0xffffc600, 16),
                        new RoomPlace(SanctuaryRoom.Oryx, "O3 Bomb Artifact 1", 16, null, true, 2600, 22.5, 45, 67.5, 112.5, 135, 157.5, 202.5, 225, 247.5, 292.5, 315, 337.5),
                        new RoomPlace(SanctuaryRoom.Oryx, "O3 Bomb Artifact 2", 16, null, true, 2600, 0, 90, 180, 270)),
                    O3Stage("Stage3", "D", 0.55, "Crushing", false, true, false, false, null, PreStagger, PreLimit),
                    Timed("Crushing", 2000, "Exalted",
                        new Taunt(true, "Before crushing the life out of you, I will show you why my power is utterly beyond question!"), new ChainRestart(),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(false, Sp(9)), new SetStyle("SetAlt72"),
                        new Order(40, Portal, "Gone"), new SanctuaryEvent("DanceEnd")),
                    Timed("Exalted", 2600, "XNext",
                        new Taunt(true, "Behold, the glory of a god above all others! I am absolute! I am... EXALTED!"),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable), new MessengerWard(false),
                        Timed("ExaltedBare", 1000, "ExaltedLook", new SetStyle("")),
                        new State("ExaltedLook", new SetStyle("SetAlt1")),
                        new SanctuaryEvent("Exalt")),
                    O3Stage("Stage4", "X", 0.40, "Kneel", true, true, false, false, null, 0.05, 0.05),
                    Timed("Kneel", 2000, "FirstCelestial", new Taunt(true, "Kneel to your ruler! My strength is without equal!"), new ChainRestart(),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(false, Sp(10)), new SetStyle("SetAlt73"),
                        new Order(40, Portal, "Gone")),
                    new State("First", O3Celestial("First", "CNext")),
                    O3Stage("Stage5", "C", 0.15, "Heavens", true, true, true, true, new HolyBeamRain(), PostStagger, PostLimit),
                    new State("HeavenBeams", new HolyBeamRain(2000, true, "HCelestial", "HCelNo", "HCelEnd", "HTaint"),
                        Timed("Heavens", 2400, "HNext", new Taunt(true, "The heavens are mine to command!"), new ChainRestart(),
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable), new SetStyle("SetAlt1"), new Order(40, Portal, "Gone")),
                        O3Stage("Stage6", "H", 0.03, "Despicable", true, true, true, true, null, PostStagger, PostLimit)),
                    new State("Despicable",
                        new FadeTeleport(200, true),
                        new Order(40, "O3 Protector 1", "Gone"), new Order(40, "O3 Protector 2", "Gone"), new Order(40, "O3 Protector 3", "Gone"),
                        Timed("DespicableFade", 1200, "DespicableBack", new SetStyle("SetAlt1")),
                        Timed("DespicableBack", 200, "Despicable2", new SetStyle("SetAlt10"), new ConditionalEffect(ConditionEffectIndex.Invincible))),
                    Timed("Despicable2", 15700, "Never",
                        new Taunt(true, "Despicable mortals! A single realm freed is meaningless! Millions more remain in my grasp!"),
                        new ConditionalEffect(ConditionEffectIndex.Invincible), new SetStyle("SetAlt1"),
                        new Order(40, Portal, "Gone"), new SanctuaryEvent("Void")),
                    new State("Never",
                        new Taunt(true, "You will never... be through with me..."), new SetStyle("SetAlt6"),
                        new HpLessTransition(2.0 / 562500, "Vanquished")),
                    new State("Vanquished", new Suicide())
                    )
            )
            .Init("O3 Protector 1", O3Messenger("Our Lord will bring you to your knees!", "Oryx will show no mercy for such insolence toward his grandeur!"))
            .Init("O3 Protector 2", O3Messenger("The eminence of Oryx is eternal!", "You will not keep my barrier down for long!"))
            .Init("O3 Protector 3", O3Messenger("Tremble in awe of the power you witness!", "Lord, my protective spell has been shattered!"))
            .Init(Portal, new State(PortalStates()))
            .Init("O3 Bomb Artifact 1", DanceArtifact(16, 8, 5))
            .Init("O3 Bomb Artifact 2", DanceArtifact(8, 16, 4))
            .Init("O3 Bomb Artifact", new State(new ConditionalEffect(ConditionEffectIndex.Invincible),
                new EyeWalk(7.77, 12.5, 2400), new SelfBlast(1.75, 150, 600)))
            .Init("O3 Bomb Artifact H", new State(new ConditionalEffect(ConditionEffectIndex.Invincible),
                new EyeWalk(7.77, 12.5, 2400), new SelfBlast(1.75, 210, 600)))
            .Init("O3 Meteor", new State(
                Timed("Fall", 1400, "Drop"),
                Timed("Drop", 600, "Burst", new MeteorFall()),
                Timed("Burst", 200, "Gone", new Shoot(40, 6, 60, projectileIndex: 0, fixedAngle: 0, coolDown: 999999)),
                new State("Gone", new Suicide())))
            .Init("O3 Planet C", new State(new PlanetOrbit(5, 5)))
            .Init("O3 Moon", new State(new PlanetOrbit(8, 5)))
            .Init("O3 Planet A", new State(new PlanetOrbit(13, 5)))
            .Init("O3 Planet B", new State(new PlanetOrbit(16, 5)))
            .Init("O3 HMeteor", new State(
                Timed("Fall", 1400, "Drop"),
                Timed("Drop", 600, "Burst", new MeteorFall()),
                Timed("Burst", 200, "Gone", new Shoot(40, 8, 45, projectileIndex: 0, fixedAngle: 0, coolDown: 999999)),
                new State("Gone", new Suicide())));

        private static State DanceArtifact(double first, double second, double swapSpeed)
        {
            return new State(new ConditionalEffect(ConditionEffectIndex.Invincible),
                Timed("Wait", 5000, "Turn", new RoomOrbit(SanctuaryRoom.Oryx, 0, first, 5)),
                Timed("Turn", 20000, "Swap", new RoomOrbit(SanctuaryRoom.Oryx, 36, first), new SelfBlast(2, 200, 600)),
                Timed("Swap", 3000, "Turn2", new RoomOrbit(SanctuaryRoom.Oryx, 0, second, swapSpeed), new SelfBlast(1, 200, 600)),
                Timed("Turn2", 20000, "SwapBack", new RoomOrbit(SanctuaryRoom.Oryx, 36, second), new SelfBlast(2, 200, 600)),
                Timed("SwapBack", 3000, "Turn", new RoomOrbit(SanctuaryRoom.Oryx, 0, first, swapSpeed), new SelfBlast(1, 200, 600)));
        }

        private static State O3Messenger(string wake, string down)
        {
            return new State(
                new HeroicHealthScale(MinionShare),
                new State("Idle", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                new State("Speak", new ConditionalEffect(ConditionEffectIndex.Invincible), new Taunt(true, wake)),
                new State("Active", new FullHp(), new HpDropTransition(0.03, "Down")),
                new State("Down",
                    new ConditionalEffect(ConditionEffectIndex.Invincible), new FullHp(),
                    new Taunt(0.1, true, down),
                    new TimedTransition(60000, "Back")),
                new State("Back", new Flash(0xFF0000, 0.4, 3), new FullHp(), new HpDropTransition(0.03, "Down")),
                new State("Stage2",
                    new State("Active2", new Flash(0xFF0000, 0.4, 3), new FullHp(), new Shoot(30, 8, 45, projectileIndex: 0, fixedAngle: 0, coolDown: 2000, coolDownOffset: 1200), new HpDropTransition(0.03, "Down2")),
                    new State("Down2", new ConditionalEffect(ConditionEffectIndex.Invincible), new FullHp(), new Taunt(0.1, true, down), new TimedTransition(60000, "Active2"))),
                new State("Celestial", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(43000, "Active3")),
                new State("Stage3",
                    new State("Active3", new Flash(0xFF0000, 0.4, 3), new FullHp(), new Shoot(30, 12, 30, projectileIndex: 0, fixedAngle: 0, coolDown: 1600, coolDownOffset: 1200), new HpDropTransition(0.03, "Down3")),
                    new State("Down3", new ConditionalEffect(ConditionEffectIndex.Invincible), new FullHp(), new Taunt(0.1, true, down), new TimedTransition(60000, "Active3"))),
                new State("Gone", new ConditionalEffect(ConditionEffectIndex.Invincible), new Suicide()));
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
