using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const double ManiaPreStagger = 0.035, ManiaXStagger = 0.044;

        private static O3Atk[] maniaAttacks;

        static partial void OryxmaniaO3Forms()
        {
            maniaAttacks = ManiaAttackTable();
            ArenaForm(O3, ManiaO3());
            ArenaForm("O3 Protector 1", ManiaMessenger("Our Lord will bring you to your knees!", "Oryx will show no mercy for such insolence toward his grandeur!"));
            ArenaForm("O3 Protector 2", ManiaMessenger("The eminence of Oryx is eternal!", "You will not keep my barrier down for long!"));
            ArenaForm("O3 Protector 3", ManiaMessenger("Tremble in awe of the power you witness!", "Lord, my protective spell has been shattered!"));
            ArenaForm(Portal, new State(ManiaPortalStates()));
            ArenaForm("O3 Bomb Artifact 1", ManiaDanceArtifact(16, 8, 5));
            ArenaForm("O3 Bomb Artifact 2", ManiaDanceArtifact(8, 16, 4));
            ArenaForm("O3 Planet C", new State(new PlanetOrbit(5, 5)));
            ArenaForm("O3 Moon", new State(new PlanetOrbit(8, 5)));
            ArenaForm("O3 Planet A", new State(new PlanetOrbit(13, 5)));
            ArenaForm("O3 Planet B", new State(new PlanetOrbit(16, 5)));
        }

        private static State ManiaDanceArtifact(double first, double second, double swapSpeed)
        {
            return new State(new ConditionalEffect(ConditionEffectIndex.Invincible),
                Timed("Wait", 5000, "Turn", new RoomOrbit(SanctuaryRoom.Oryx, 0, first, 5)),
                Timed("Turn", 20000, "Swap", new RoomOrbit(SanctuaryRoom.Oryx, 36, first), new SelfBlast(2, 200, 600)),
                Timed("Swap", 3000, "Turn2", new RoomOrbit(SanctuaryRoom.Oryx, 0, second, swapSpeed), new SelfBlast(1, 200, 600)),
                Timed("Turn2", 20000, "SwapBack", new RoomOrbit(SanctuaryRoom.Oryx, 36, second), new SelfBlast(1, 200, 999999), new SelfBlast(2, 200, 600)),
                Timed("SwapBack", 3000, "TurnBack", new RoomOrbit(SanctuaryRoom.Oryx, 0, first, swapSpeed), new SelfBlast(1, 200, 600)),
                Timed("TurnBack", 20000, "Swap", new RoomOrbit(SanctuaryRoom.Oryx, 36, first), new SelfBlast(1, 200, 999999), new SelfBlast(2, 200, 600)));
        }

        private static O3Atk[] ManiaAttackTable()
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
                        m.Normal = () => A(
                            new ShootSequence(0, 4, 90, 330, new double[] { 15 }, 200, 1800),
                            new ShootSequence(1, 4, 90, 91, new double[] { -47, -16, 172, -82 }, 200, 1800));
                        m.Exalted = () => A(
                            new ShootSequence(30, 6, 60, 345, new double[] { 15 }, 200, 1800),
                            new ShootSequence(31, 6, 60, 106, new double[] { -47, -16, 172, -82 }, 200, 1800));
                        break;
                    case "Hide":
                        m.Normal = () => A(new RoomOrbit(SanctuaryRoom.Oryx, -40, 10),
                            new ShootSequence(0, 3, 120, 24, new double[] { 24 }, 200, 1800),
                            new ShootSequence(1, 3, 120, 145, new double[] { -47, -16, 172, -73 }, 200, 1800));
                        m.Exalted = () => A(new RoomOrbit(SanctuaryRoom.Oryx, -40, 10),
                            new ShootSequence(30, 4, 90, 339, new double[] { 24 }, 200, 1800),
                            new ShootSequence(31, 4, 90, 100, new double[] { -47, -16, 172, -73 }, 200, 1800));
                        break;
                    case "Strike":
                        m.Ms = m.XMs = 10400;
                        m.Normal = () => A(new RoomOrbit(SanctuaryRoom.Oryx, -30, 16),
                            new StrikeVolley(8, 400, 2600),
                            new RadialShoot(SanctuaryRoom.Oryx, 9, 5, 30, 0, 800, 0, 2600),
                            new RadialShoot(SanctuaryRoom.Oryx, 9, 5, 30, 180, 800, 0, 2600));
                        m.Exalted = () => A(new RoomOrbit(SanctuaryRoom.Oryx, -30, 16),
                            new StrikeVolley(38, 400, 2600, 3, 30),
                            new RadialShoot(SanctuaryRoom.Oryx, 39, 5, 30, 0, 800, 0, 2600),
                            new RadialShoot(SanctuaryRoom.Oryx, 39, 5, 30, 180, 800, 0, 2600));
                        break;
                    case "Fate":
                        m.Ms = 9800;
                        m.Normal = () => A(
                            new During(0, 5000, new Follow(Sp(4), 30, 3)),
                            new During(0, 4900, new Shoot(30, 3, 10, projectileIndex: 15, coolDown: 1200, coolDownOffset: 1800)),
                            new During(0, 4900, new Shoot(30, 6, 25, projectileIndex: 16, coolDown: 1400, coolDownOffset: 2200)),
                            new During(0, 4900, new Shoot(30, 4, 90, projectileIndex: 16, coolDown: 400, coolDownOffset: 2200)),
                            new During(0, 7900, new ShootSequence(14, 1, 0, 0, GazeTurns, 200, 5000)),
                            new During(0, 7500, new Shoot(30, 4, 10, projectileIndex: 15, coolDown: 1000, coolDownOffset: 5200)),
                            new During(7800, 0, new Follow(Sp(4), 30, 3)),
                            new During(7800, 0, new Shoot(30, 3, 10, projectileIndex: 15, coolDown: 1200)),
                            new During(7800, 0, new Shoot(30, 6, 25, projectileIndex: 16, coolDown: 1400, coolDownOffset: 400)),
                            new During(7800, 0, new Shoot(30, 4, 90, projectileIndex: 16, coolDown: 400, coolDownOffset: 400)));
                        break;
                    case "Control":
                        m.Exalted = () => A(new Follow(Sp(4), 30, 3),
                            new ShootSequence(49, 4, 9, 40.5, new double[] { 45, 45, 45, 45, -180 }, 400, 2000),
                            new ShootSequence(50, 4, 9, 85.5, new double[] { 45, 45, 45, 45, -180 }, 400, 2200),
                            new Shoot(30, 3, 10, projectileIndex: 51, coolDown: 600, coolDownOffset: 4400),
                            new Shoot(30, 6, 50, projectileIndex: 52, coolDown: 600, coolDownOffset: 4000));
                        break;
                    case "Melt":
                        m.Exalted = () => A(new MeltCharge(40, 3, 400, 10, 210, 6000, true, false));
                        break;
                    case "Panic":
                        m.Normal = () => A(new PanicCycle("O3 Bomb Artifact", false, 1800));
                        m.Exalted = () => A(new PanicCycle("O3 Bomb Artifact H", true, 1800));
                        break;
                    case "Splendor":
                        m.Normal = () => A(new SplendorBombs(1810, 1810, 1600, 3, 150, 3000));
                        m.Exalted = () => A(new SplendorBombs(1810, 1420, 1200, 3.5, 180, 6000));
                        break;
                    case "Cosmos":
                        m.Normal = () => A(new SelfBlast(2, 250, 600, 1800), new MeteorPattern("O3 Meteor"));
                        m.Exalted = () => A(new SelfBlast(2, 250, 600, 1800), new MeteorPattern("O3 HMeteor"));
                        break;
                }
                table.Add(m);
            }
            return table.ToArray();
        }

        private static State ManiaAttackState(O3Atk a, string p, bool exalted, bool portals, bool wardExalted, bool teleport, bool counter,
            double staggerAt)
        {
            var list = new List<IStateChildren> { new ChainMark(a.Name, counter) };
            var styles = exalted ? a.XStyles ?? new[] { "SetAlt1", "SetAlt1" } : a.Styles ?? new[] { "SetAlt72", "SetAlt72" };
            if (teleport) list.Add(new FadeTeleport(800));
            if (!counter) list.Add(new Taunt(true, exalted ? a.Insult + " " + a.Taunt : a.Taunt));
            if (!counter) list.Add(new TimedEffect(ConditionEffectIndex.Invulnerable, 2200));
            if (counter) list.Add(new ConditionalEffect(ConditionEffectIndex.Invulnerable));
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

        private static State ManiaGuard(string p, string name, bool guarded, bool exalted, bool wardExalted)
        {
            var raise = new List<IStateChildren> { new SetStyle(exalted ? "SetAlt9" : "SetAlt8"),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable), new FormOrder(40, Portal, "Gone") };
            raise.Insert(0, guarded ? (IStateChildren)new ChainGuarded() : new ChainStaggered());
            return new State(p + name, new HpDropAtTransition(0.01, 1600, p + "Counter"),
                Timed(p + name + "1", 600, p + name + "2", raise.ToArray()),
                Timed(p + name + "2", 1000, p + name + "3", new MessengerWard(wardExalted)),
                Timed(p + name + "3", 1200, p + "Next", new ConditionalEffect(ConditionEffectIndex.Invulnerable)));
        }

        private static State ManiaStage(string name, string p, double threshold, string thresholdState, bool exalted, bool portals,
            bool wardExalted, bool teleport, IStateChildren extra, double staggerAt, double staggerLimit)
        {
            bool celestial = p == "C" || p == "H";
            var children = new List<IStateChildren> { new HpLessHeldTransition(threshold, thresholdState, p + "Celestial", p + "CelNo") };
            if (extra != null) children.Add(extra);
            var names = new string[maniaAttacks.Length];
            for (int i = 0; i < names.Length; i++) names[i] = maniaAttacks[i].Name;
            children.Add(new State(p + "Next", new ChainTransition(p, p + "Reset", exalted ? 4 : 2, exalted ? 5 : 3, celestial ? p + "Celestial" : null,
                names, O3Followers(0), O3Followers(1))));
            children.Add(new State(p + "Reset", new ChainRestart(), new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(false, Sp(8.5)),
                new SetStyle(exalted ? "SetAlt1" : "SetAlt72"), new FormOrder(40, Portal, "Gone"),
                new NearSpawnTransition(1.1, p + "Next"), new TimedTransition(5000, p + "Next")));
            foreach (var a in maniaAttacks)
            {
                children.Add(ManiaAttackState(a, p, exalted, portals, wardExalted, teleport, false, staggerAt));
                children.Add(ManiaAttackState(a, p, exalted, portals, wardExalted, teleport, true, staggerAt));
            }
            children.Add(ManiaGuard(p, "Guard", true, exalted, wardExalted));
            children.Add(ManiaGuard(p, "SGuard", false, exalted, wardExalted));
            var counter = new List<IStateChildren>
            {
                new Taunt(true, "You are unfit to speak in my presence!"),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new RoomCondition(ConditionEffectIndex.Silenced, 31000),
                new RoomOverlay(0, 31000, 0x0000FF, 25)
            };
            var copies = new List<string>();
            foreach (var n in O3Names(p)) copies.Add("K" + n);
            counter.Add(new RandomTransition(400, copies.ToArray()));
            children.Add(new State(p + "Counter", counter.ToArray()));
            children.Add(new State(p + "No",
                new Taunt(true, "NO! This cannot be..."), new SetStyle(exalted ? "SetAlt7" : "SetAlt6"),
                new ConditionalEffect(ConditionEffectIndex.ArmorBroken), new FormOrder(40, Portal, "Gone"),
                new HpDropTransition(staggerLimit, p + "SGuard"), new TimedTransition(5000, p + "SGuard")));
            if (celestial) children.AddRange(ManiaCelestial(p, p + "Next", threshold, thresholdState));
            return new State(name, children.ToArray());
        }

        private static State[] ManiaCelestial(string p, string next, double threshold = 0, string thresholdState = null)
        {
            string taint = thresholdState != null ? p + "CelEnd" : p + "Taint";
            return new[]
            {
                new State(p + "Celestial",
                    new Taunt(true, "FALL BEFORE MY CELESTIAL STRENGTH!"),
                    new SetStyle("SetAlt75"),
                    new FormOrder(30, "O3 Protector 1", "Celestial"), new FormOrder(30, "O3 Protector 2", "Celestial"), new FormOrder(30, "O3 Protector 3", "Celestial"),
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
                Timed(p + "CelNo", 5000, taint, new Taunt(true, "NO! This cannot be..."), new SetStyle("SetAlt74"), new HpDropTransition(PostLimit, taint),
                    new ConditionalEffect(ConditionEffectIndex.ArmorBroken), new FormOrder(40, Portal, "Gone"), new ChainRestart(), new HolyBeamRain(3000)),
                new State(p + "CelEnd", new HpLessTransition(thresholdState != null ? threshold : 0, thresholdState ?? p + "Taint"),
                    new TimedTransition(0, p + "Taint")),
                Timed(p + "Taint", 4400, next, new Taunt(true, "You taint the flawless glory of my powers! As I exalt, you shall wither!"),
                    new SetStyle("SetAlt1"), new ConditionalEffect(ConditionEffectIndex.Invulnerable), new HolyBeamRain())
            };
        }

        private static IStateChildren[] ManiaPortalStates()
        {
            System.Func<string, double, int, int, System.Func<int, IStateChildren[]>, State[]> both = (n, deg, life, xlife, shots) => new[]
            {
                new State(n, Concat(shots(0), new RoomOrbit(SanctuaryRoom.Oryx, deg), new TimedTransition(life, "Gone"))),
                new State("X" + n, Concat(shots(10), new RoomOrbit(SanctuaryRoom.Oryx, deg), new TimedTransition(xlife, "Gone")))
            };
            const int F = 1200;
            var all = new List<IStateChildren>();
            all.AddRange(both("Triple16", -26, 6200, 6600, b => { int id = b == 0 ? 0 : 11; return A(new RadialShoot(SanctuaryRoom.Oryx, id, 1, 0, 180, 999999, 0, F),
                new RadialShoot(SanctuaryRoom.Oryx, id, 2, 10, 180, 999999, 0, F + 2000), new RadialShoot(SanctuaryRoom.Oryx, id, 3, 10, 180, 999999, 0, F + 4000)); }));
            all.AddRange(both("TripleOut4", -57.4, 4200, 4200, b => A(new RadialShoot(SanctuaryRoom.Oryx, b + 0, 1, 0, 0, 999999, 0, F),
                new RadialShoot(SanctuaryRoom.Oryx, b + 0, 2, 10, 0, 999999, 0, F + 2000))));
            all.AddRange(both("TripleBoth10", -34.4, 6800, 7600, b => A(new RadialShoot(SanctuaryRoom.Oryx, b + 1, 1, 0, 180, 999999, 0, F),
                new RadialShoot(SanctuaryRoom.Oryx, b + 1, 1, 0, 0, 999999, 0, F), new RadialShoot(SanctuaryRoom.Oryx, b + 1, 2, 10, 180, 999999, 0, F + 2400),
                new RadialShoot(SanctuaryRoom.Oryx, b + 1, 2, 10, 0, 999999, 0, F + 2400), new RadialShoot(SanctuaryRoom.Oryx, b + 1, 3, 10, 180, 999999, 0, F + 4800),
                new RadialShoot(SanctuaryRoom.Oryx, b + 1, 3, 10, 0, 999999, 0, F + 4800))));
            all.AddRange(both("Stream10", -25, 4200, 7600, b => A(new RadialShoot(SanctuaryRoom.Oryx, b + 3, 1, 0, 0, 400, 0, F), new RadialShoot(SanctuaryRoom.Oryx, b + 3, 1, 0, 180, 400, 0, F))));
            all.AddRange(both("Spiral4", -55, 6800, 5000, b => A(new RadialShoot(SanctuaryRoom.Oryx, b + 4, 1, 0, 70, 400, -20, F))));
            all.AddRange(both("Sweep16", -26, 5200, 10500, b => A(new RadialShoot(SanctuaryRoom.Oryx, b + 4, 1, 0, -110, 400, -20, F))));
            all.AddRange(both("Angled10", -34.5, 5200, 5200, b => A(new RadialShoot(SanctuaryRoom.Oryx, b + 5, 1, 0, 70, 400, -20, F),
                new RadialShoot(SanctuaryRoom.Oryx, b + 5, 1, 0, -110, 400, -20, F))));
            all.AddRange(both("WavyIn16", -25, 6000, 7800, b => A(new RadialShoot(SanctuaryRoom.Oryx, b + 6, 2, 0, 180, 1000, 0, F))));
            all.AddRange(both("WavyOut4", -57.4, 8400, 8400, b => A(new RadialShoot(SanctuaryRoom.Oryx, b + 6, 2, 0, 0, 1000, 0, F))));
            all.AddRange(both("WavyBoth10", -34, 11300, 11300, b => A(new RadialShoot(SanctuaryRoom.Oryx, b + 7, 2, 0, 0, 1400, 0, F), new RadialShoot(SanctuaryRoom.Oryx, b + 7, 2, 0, 180, 1400, 0, F))));
            all.AddRange(both("Out4", -28.7, 8000, 8000, b => A(new RadialShoot(SanctuaryRoom.Oryx, b + 2, 1, 0, 0, 400, 0, F))));
            all.Add(new State("Celestial", new RoomOrbit(SanctuaryRoom.Oryx, -34.5, 16.5), new RadialShoot(SanctuaryRoom.Oryx, 12, 1, 0, 180, 200, 0, 3000, 13, 2),
                new RadialShoot(SanctuaryRoom.Oryx, 12, 3, 30, 0, 200, 0, 3000, 13, 2), new MadeTransition(23000, "Gone")));
            all.Add(new State("Gone", new Suicide()));
            return all.ToArray();
        }

        private static State ManiaO3()
        {
            return new State(
                new ManiaHealthScale(85, 50, 1, true),
                new OriginalLoot(),
                new OnDeath(new FormOrder(40, Portal, "Gone")),
                new State("Ready",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new PlayerWithinTransition(14, "Intro")),
                new State("Intro",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    Timed("Intro1", 2400, "Intro2", new SetStyle("SetAlt96"),
                        new FormOrder(30, "O3 Protector 1", "Speak"), new FormOrder(30, "O3 Protector 2", "Speak"), new FormOrder(30, "O3 Protector 3", "Speak")),
                    Timed("Intro2", 3200, "Intro3", new Taunt(true, "So they have fallen... No matter. They will return. YOU will not.")),
                    Timed("Intro3", 1600, "Intro4", new Taunt(true, "Your pointless efforts have taken you horde of blights far, just to die by my sword."), new SetStyle("SetAlt100")),
                    Timed("Intro4", 4200, "Intro5",
                        new Taunt(true, "You have trampled my minions for the last time! A personal demonstration of my own might is long overdue!"),
                        new SetStyle("SetAlt72"),
                        new SanctuaryBlast(SanctuaryBlast.Where.Nearest, 1, 3, 1, 800, 999999, maxRange: 16,
                            effect: ConditionEffectIndex.Drunk, effectMs: 20000)),
                    Timed("Intro5", 0, "Next",
                        new FormOrder(30, "O3 Protector 1", "Active"), new FormOrder(30, "O3 Protector 2", "Active"), new FormOrder(30, "O3 Protector 3", "Active"))
                    ),
                ManiaStage("Stage1", "", 0.85, "Dominance", false, false, false, false, null, ManiaPreStagger, PreLimit),
                Timed("Dominance", 2400, "PNext", new Taunt(true, "My dominance extends throughout the universe!"), new ChainRestart(),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(false, Sp(8)), new SetStyle("SetAlt72"),
                    new MessengerRearm("Active2", "Down2")),
                ManiaStage("Stage2", "P", 0.70, "Dance", false, true, false, false, null, ManiaPreStagger, PreLimit),
                Timed("Dance", 8400, "DNext", new Taunt(true, "Dance, you helpless creatures! DANCE!"), new ChainRestart(),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(false, Sp(8)), new SetStyle("SetAlt72"),
                    new FormOrder(40, Portal, "Gone"),
                    new RoomPlace(SanctuaryRoom.Oryx, "O3 Bomb Artifact 1", 16, null, true, 2600, 22.5, 45, 67.5, 112.5, 135, 157.5, 202.5, 225, 247.5, 292.5, 315, 337.5),
                    new RoomPlace(SanctuaryRoom.Oryx, "O3 Bomb Artifact 2", 16, null, true, 2600, 0, 90, 180, 270)),
                ManiaStage("Stage3", "D", 0.55, "Crushing", false, true, false, false, null, ManiaPreStagger, PreLimit),
                Timed("Crushing", 2000, "Exalted",
                    new Taunt(true, "Before crushing the life out of you, I will show you why my power is utterly beyond question!"), new ChainRestart(),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(false, Sp(10)), new SetStyle("SetAlt72"),
                    new FormOrder(40, Portal, "Gone")),
                Timed("Exalted", 2600, "XNext",
                    new Taunt(true, "Behold, the glory of a god above all others! I am absolute! I am... EXALTED!"),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ConditionalEffect(ConditionEffectIndex.Armored),
                    new SetStyle("SetAlt1"), new ManiaEvent("Exalt"), new ManiaEvent("DanceEnd")),
                ManiaStage("Stage4", "X", 0.40, "Kneel", true, true, false, false, null, ManiaXStagger, 0.05),
                Timed("Kneel", 2000, "FirstCelestial", new Taunt(true, "Kneel to your ruler! My strength is without equal!"), new ChainRestart(),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable), new ReturnToSpawn(false, Sp(10)), new SetStyle("SetAlt73"),
                    new FormOrder(40, Portal, "Gone")),
                new State("First", ManiaCelestial("First", "CNext")),
                ManiaStage("Stage5", "C", 0.15, "Heavens", true, true, true, true, new HolyBeamRain(), PostStagger, PostLimit),
                new State("HeavenBeams", new HolyBeamRain(2000, true, "HCelestial", "HCelNo", "HCelEnd", "HTaint"),
                    Timed("Heavens", 2400, "HNext", new Taunt(true, "The heavens are mine to command!"), new ChainRestart(),
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable), new SetStyle("SetAlt1"), new FormOrder(40, Portal, "Gone")),
                    ManiaStage("Stage6", "H", 0.03, "Despicable", true, true, true, true, null, PostStagger, PostLimit)),
                new State("Despicable",
                    new FadeTeleport(200, true),
                    new FormOrder(40, "O3 Protector 1", "Gone"), new FormOrder(40, "O3 Protector 2", "Gone"), new FormOrder(40, "O3 Protector 3", "Gone"),
                    Timed("DespicableFade", 1200, "DespicableBack", new SetStyle("SetAlt1")),
                    Timed("DespicableBack", 200, "Despicable2", new SetStyle("SetAlt10"), new ConditionalEffect(ConditionEffectIndex.Invincible))),
                Timed("Despicable2", 15700, "Never",
                    new Taunt(true, "Despicable mortals! A single realm freed is meaningless! Millions more remain in my grasp!"),
                    new ConditionalEffect(ConditionEffectIndex.Invincible), new SetStyle("SetAlt1"),
                    new FormOrder(40, Portal, "Gone"), new ManiaEvent("Void")),
                new State("Never",
                    new Taunt(true, "You will never... be through with me..."), new SetStyle("SetAlt6"),
                    new HpLessTransition(2.0 / 478125, "Vanquished")),
                new State("Vanquished", new Suicide()));
        }

        private static State ManiaMessenger(string wake, string down)
        {
            return new State(
                new ManiaHealthScale(85, 33, 8, false),
                new State("Idle", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                new State("Speak", new ConditionalEffect(ConditionEffectIndex.Invincible), new Taunt(true, wake)),
                new State("Active", new FullHp(), new HpDropTransition(0.03, "Down")),
                new State("Down",
                    new ConditionalEffect(ConditionEffectIndex.Invincible), new FullHp(),
                    new Taunt(0.1, true, down),
                    new TimedTransition(60000, "Back")),
                new State("Back", new Flash(0xFF0000, 0.4, 3), new FullHp(), new HpDropTransition(0.03, "Down")),
                new State("Stage2",
                    new State("Active2", new Flash(0xFF0000, 0.4, 3), new FullHp(), new ShootTurning(30, 8, 45, projectileIndex: 0, coolDown: 2000, randomEach: true), new HpDropTransition(0.03, "Down2")),
                    new State("Down2", new ConditionalEffect(ConditionEffectIndex.Invincible), new FullHp(), new Taunt(0.1, true, down), new TimedTransition(60000, "Active2"))),
                new State("Celestial", new ConditionalEffect(ConditionEffectIndex.Invincible), new TimedTransition(43000, "Active3")),
                new State("Stage3",
                    new State("Active3", new Flash(0xFF0000, 0.4, 3), new FullHp(), new ShootTurning(30, 12, 30, projectileIndex: 0, coolDown: 2000, randomEach: true), new HpDropTransition(0.03, "Down3")),
                    new State("Down3", new ConditionalEffect(ConditionEffectIndex.Invincible), new FullHp(), new Taunt(0.1, true, down), new TimedTransition(60000, "Active3"))),
                new State("Gone", new ConditionalEffect(ConditionEffectIndex.Invincible), new Suicide()));
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
