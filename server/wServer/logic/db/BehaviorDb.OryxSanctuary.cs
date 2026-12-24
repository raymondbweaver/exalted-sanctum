using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string Beisa = "O3B Boss";

        private static double Sp(double tilesPerSec) { return (tilesPerSec - 0.74) / 5.55; }

        private static IStateChildren[] Concat(IStateChildren[] a, params IStateChildren[] b)
        {
            var all = new List<IStateChildren>(a);
            all.AddRange(b);
            return all.ToArray();
        }

        private static State BeisaPhase(string name, int ms, string next, params IStateChildren[] children)
        {
            return Timed(name, ms, next, children);
        }

        private static State Group(string name, params State[][] parts)
        {
            var all = new List<IStateChildren>();
            foreach (var part in parts) all.AddRange(part);
            return new State(name, all.ToArray());
        }

        private static State Timed(string name, int ms, string next, params IStateChildren[] children)
        {
            return new State(name, Concat(children, new TimedTransition(ms, next)));
        }

        private static IStateChildren[] Troops(string brutes, string falconers, string assassins)
        {
            var list = new List<IStateChildren>();
            if (brutes != null) list.Add(new Order(40, "O3B Knight", brutes));
            if (falconers != null) list.Add(new Order(40, "O3B Birdman", falconers));
            if (assassins != null) list.Add(new Order(40, "O3B Ninja", assassins));
            return list.ToArray();
        }

        private static bool IsMove(IStateChildren c)
        {
            return c is Follow || c is RoomPath || c is RoomOrbit || c is Charge || c is StayCloseToSpawn;
        }

        private static State BeisaFixed(string name, int invulFrom, int invulMs, params IStateChildren[] children)
        {
            var list = new List<IStateChildren>(children) { new BeisaLineShots() };
            list.Add(invulFrom > 0
                ? Timed(name + "Pre", invulFrom, name + "Shield")
                : Timed(name + "Shield", invulMs, name + "Open", new ConditionalEffect(ConditionEffectIndex.Invulnerable)));
            if (invulFrom > 0) list.Add(Timed(name + "Shield", invulMs, name + "Open", new ConditionalEffect(ConditionEffectIndex.Invulnerable)));
            list.Add(new State(name + "Open"));
            return new State(name, list.ToArray());
        }

        private static State[] BeisaRandom(string name, string stage, double floor, params IStateChildren[] children)
        {
            return new[]
            {
                BeisaAttack(name, 200, Concat(children, new InvulnerableBelow(floor), new HpDropTransition(0.075, stage + "Stagger"), new TimedTransition(15100, stage + "Choose"))),
                BeisaAttack("Rally" + name, 0, Concat(children, new InvulnerableBelow(floor), new TimedTransition(15100, stage + "Choose")))
            };
        }

        private static State BeisaAttack(string name, int preMs, IStateChildren[] children)
        {
            var list = new List<IStateChildren> { new Flash(0x0000ff, 1.0, 2) };
            if (preMs > 0) list.Add(Timed(name + "Pre", preMs, name + "Turn"));
            list.Add(Timed(name + "Turn", 2000, name + "Go", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TurnCircle()));
            list.Add(new State(name + "Go", children.Where(IsMove).ToArray()));
            list.AddRange(children.Where(c => !IsMove(c)));
            return new State(name, list.ToArray());
        }

        private static State BeisaChoose(string stage, double threshold, string thresholdState, params string[] attacks)
        {
            return new State(stage + "Choose",
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new HpLessTransition(threshold, thresholdState),
                new RandomTransition(0, attacks));
        }

        private static State[] BeisaStagger(string stage, params string[] attacks)
        {
            return new[]
            {
                Timed(stage + "Stagger", 4000, stage + "Posture", Concat(Troops("Dazed", "Dazed", "Dazed"),
                    Timed(stage + "StaggerDown", 3400, stage + "StaggerUp"),
                    new State(stage + "StaggerUp", new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                    new Taunt(true, "ERRG! Troops, stay together! Do not lose focus!"),
                    new ConditionalEffect(ConditionEffectIndex.ArmorBroken))),
                new State(stage + "Posture",
                    new Taunt(true, "You will not break my posture so easily!"),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new SetStyle(""),
                    new RandomTransition(2000, attacks.Select(a => "Rally" + a).ToArray()))
            };
        }

        private static State BeisaCall(string name, string taunt, string next)
        {
            return Timed(name, 1800, next,
                new Taunt(true, taunt),
                new Flash(0x0000ff, 1.0, 2),
                Timed(name + "Open", 1400, name + "Shield"),
                new State(name + "Shield", new ConditionalEffect(ConditionEffectIndex.Invulnerable)));
        }

        private _ OryxSanctuary = () => Behav()
            .Init(Beisa,
                new State(
                    new HeroicHealthScale(BossShare),
                    new BeisaTrack(),
                    new BeisaBannerFlash(),
                    new OnDeath(
                        new Taunt(true, "Dishonored... DISGRACED! Oryx will be most displeased..."),
                        new Order(40, "O3B Knight", "Die"), new Order(40, "O3B Birdman", "Die"), new Order(40, "O3B Ninja", "Die"),
                        new Order(40, "O3B Bird Chase", "Burst"), new Order(40, "O3B Bird Bomb", "Burst")),
                    new State("Asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(12, "Rise")),
                    Timed("Rise", 5020, "Arms",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "Enough spectating! Your assault ends here and now!")),
                    Timed("Arms", 2010, "Positions",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "Knights, to arms!")),
                    BeisaFixed("Positions", 0, 3200, Concat(Troops("Follow", "Fight", "Fight"),
                        new Taunt(true, "To your positions!"),
                        new BeisaTroops("O3B Knight", 4, afterMoveFirst: 2),
                        new RoomOrbit(SanctuaryRoom.Beisa, -65, 3.5, 4),
                        new HpLessTransition(0.95, "MoveIn"))),
                    BeisaFixed("MoveIn", 200, 3000, Concat(Troops("Follow", "Fight", "Fight"),
                        new Taunt(true, "Move in!"),
                        new Follow(Sp(7.9), 30, 2),
                        new HpLessTransition(0.90, "P2Choose"))),
                    BeisaChoose("P2", 0.70, "Falconers", "Infinite", "Runts"),
                    Group("P2Attacks",
                        BeisaRandom("Infinite", "P2", 0.70, Concat(Troops("PatrolH", "Fight", "Fight"),
                            new Taunt(true, "My forces are infinite!"),
                            new RoomPath(SanctuaryRoom.Beisa, 5.5, -12, -3, -6, 3, 0, -3, 6, 3, 12, -3, 6, 3, 0, -3, -6, 3),
                            new BeisaShoot(2, 3, 20, BeisaAim.Nearest, 3000, 2000),
                            new BeisaShoot(3, 4, 90, BeisaAim.Heading, 400, 2000),
                            new BeisaShoot(5, 2, 180, BeisaAim.Heading, 2000, 2800, rows: 5, rowGap: 0.5),
                            new BeisaShoot(4, 10, 36, BeisaAim.Heading, 999999, 3400, once: true))),
                        BeisaRandom("Runts", "P2", 0.70, Concat(Troops("Square", "Fight", "Fight"),
                            new Taunt(true, "Spineless runts! Stand your ground and fight!"),
                            new Follow(Sp(5.5), 30, 2),
                            new BeisaShoot(11, 6, 60, BeisaAim.Turning, 2000, 2000, turn: 15),
                            new BeisaShoot(12, 4, 15, BeisaAim.Centre, 1000, 2400),
                            new BeisaShoot(12, 4, 15, BeisaAim.Centre, 1000, 2400, angleOffset: 180),
                            new BeisaShoot(9, 5, 12.5, BeisaAim.Heading, 2000, 2600),
                            new BeisaFanWall(9, 2000, 3600, false))),
                        BeisaStagger("P2", "Infinite", "Runts")),
                    BeisaCall("Falconers", "Falconers, strike from above!", "Together"),
                    BeisaFixed("Together", 0, 400, Concat(Troops("Follow", "TrailMid", "Fight"),
                        new Taunt(true, "Everyone together!"),
                        new FlashAfter(200, 0xff0000, 2.0, 1),
                        new BeisaTroops("O3B Birdman", 4),
                        new RoomOrbit(SanctuaryRoom.Beisa, -55, 5.2, 5),
                        new HpLessTransition(0.65, "Surround"))),
                    BeisaFixed("Surround", 200, 3000, Concat(Troops("Follow", "Fight", "Fight"),
                        new Taunt(true, "Surround the enemy!"),
                        new Follow(Sp(7.9), 30, 2),
                        new HpLessTransition(0.60, "P4Choose"))),
                    BeisaChoose("P4", 0.40, "Assassins", "Disrupt", "Dodge", "Covered"),
                    Group("P4Attacks",
                        BeisaRandom("Disrupt", "P4", 0.40, Concat(Troops("PatrolHArrow", "PatrolV", "Fight"),
                            new Taunt(true, "Disrupt the opponent's movement!"),
                            new Follow(Sp(7.0), 30, 4),
                            new BeisaShoot(7, 3, 120, BeisaAim.Heading, 200, 2000, angleOffset: 60),
                            new BeisaShoot(8, 4, 92.5, BeisaAim.Nearest, 1000, 2810),
                            new BeisaShoot(8, 4, 87.5, BeisaAim.Nearest, 1000, 2810))),
                        BeisaRandom("Dodge", "P4", 0.40, Concat(Troops("FollowKnives", "Edges", "Fight"),
                            new Taunt(true, Enumerable.Repeat("Dodge, parry, come on!", 49).Append("Dodge, parry, get good!").ToArray()),
                            new Follow(Sp(4.5), 30, 5),
                            new BeisaShoot(13, 6, 60, BeisaAim.Turning, 400, 2800, turn: 14),
                            new BeisaShoot(15, 3, 40, BeisaAim.Nearest, 1200, 3000),
                            new BeisaShoot(14, 2, 0, BeisaAim.Nearest, 800, 4600))),
                        BeisaRandom("Covered", "P4", 0.40, Concat(Troops("ChaseKnives", "FollowFalcons", "Fight"),
                            new Taunt(true, "Keep them covered!"),
                            new RoomPath(SanctuaryRoom.Beisa, 3.75, -6, -6, 6, -6, 6, 6, -6, 6),
                            new BeisaShoot(6, 3, 120, BeisaAim.Turning, 400, 2000, turn: 15),
                            new BeisaShoot(9, 5, 12.5, BeisaAim.Heading, 2000, 2600),
                            new BeisaShoot(9, 5, 12.5, BeisaAim.Heading, 2000, 2600, angleOffset: 180),
                            new BeisaFanWall(9, 2000, 3600, true))),
                        BeisaStagger("P4", "Disrupt", "Dodge", "Covered")),
                    BeisaCall("Assassins", "Assassins, formations!", "Steady"),
                    BeisaFixed("Steady", 0, 400, Concat(Troops("Follow", "TrailFar", "Fight"),
                        new Taunt(true, "Keep steady!"),
                        new FlashAfter(200, 0xff0000, 2.0, 1),
                        new BeisaTroops("O3B Ninja", 4),
                        new RoomOrbit(SanctuaryRoom.Beisa, -54, 4.3, 4),
                        new HpLessTransition(0.35, "Charge"))),
                    BeisaFixed("Charge", 200, 3000, Concat(Troops("Follow", "Fight", "Rush"),
                        new Taunt(true, "CHARGE!"),
                        new Charge(Sp(8.0), 14, 2000),
                        new HpLessTransition(0.30, "P6Choose"))),
                    BeisaChoose("P6", 0, "P6Choose", "Outside", "Flank", "Contain"),
                    Group("P6Attacks",
                        BeisaRandom("Outside", "P6", 0, Concat(Troops("FollowBleed", "PatrolSilver", "CircleMid"),
                            new Taunt(true, "Control the outside!"),
                            new RoomPath(SanctuaryRoom.Beisa, 6, true, new double[] { 12, 12, 12, -12, -12, -12, -12, 12 }),
                            new BeisaShoot(10, 3, 35, BeisaAim.Nearest, 600, 2600),
                            new BeisaShoot(20, 2, 35, BeisaAim.Nearest, 600, 2600),
                            new BeisaShoot(18, 2, 50, BeisaAim.Centre, 1000, 3000))),
                        BeisaRandom("Flank", "P6", 0, Concat(Troops("CircleMid", "ZigZag", "Follow"),
                            new Taunt(true, "Flank them!"),
                            new Follow(Sp(2.5), 30, 3),
                            new BeisaShoot(19, 10, 36, BeisaAim.Fixed, 2000, 3000, angleOffset: 9, turn: 9),
                            new BeisaShoot(19, 9, 40, BeisaAim.Fixed, 2000, 3400, angleOffset: 30, turn: 10),
                            new BeisaShoot(19, 8, 45, BeisaAim.Fixed, 2000, 3800, angleOffset: 11.25, turn: 11.25),
                            new BeisaBombs(1810))),
                        BeisaRandom("Contain", "P6", 0, Concat(Troops("PatrolHWall", "FollowBlue", "PatrolV"),
                            new Taunt(true, "Strike through, contain all ends!"),
                            new RoomPath(SanctuaryRoom.Beisa, 6.8, true, new double[] { 0, 0, -12, -12, 0, 0, 12, -12, 0, 0, 12, 12, 0, 0, -12, 12 }),
                            new BeisaShoot(16, 2, 180, BeisaAim.Heading, 600, 2000),
                            new BeisaShoot(16, 1, 0, BeisaAim.Heading, 600, 2000, angleOffset: 180),
                            new BeisaShoot(17, 6, 60, BeisaAim.Turning, 800, 2400, turn: 15))),
                        BeisaStagger("P6", "Outside", "Flank", "Contain"))
                    )
            )
            .Init("O3B Knight", Elite("Brute"))
            .Init("O3B Birdman", Elite("Falconer"))
            .Init("O3B Ninja", Elite("Assassin"))
            .Init("O3B Bird Bomb", Falcon(0.5, 1600, 3800, 5400))
            .Init("O3B Bird Chase", Falcon(5.0, 800, 3000, 4600))
            .Init("O3B Buff Banner", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new BannerAura(5),
                new State("Stand", new TimedTransition(13200, "Warn")), Timed("Warn", 3000, "Gone", new Flash(0xffffff, 1.0, 3)), new State("Gone", new Suicide())))
            .Init("O3B Big Buff Banner", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new BannerAura(15),
                new State("Stand", new TimedTransition(16250, "Gone")), new State("Gone", new Suicide())));

        private static State Falcon(double tilesPerSec, int firstMs, int flashMs, int ringMs)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Fly",
                    new FalconFly(tilesPerSec),
                    new BeisaShoot(0, 3, 10, BeisaAim.Random, 800, firstMs),
                    new TimedTransition(firstMs + 2000, "Wait")),
                new State("Wait", new FalconFly(tilesPerSec), new TimedTransition(flashMs - firstMs - 2000, "Flash")),
                Timed("Flash", ringMs - flashMs, "Burst", new FalconFly(tilesPerSec), new Flash(0xff0000, 0.5, 3)),
                Timed("Burst", 200, "Gone", new Shoot(30, 12, 30, projectileIndex: 1, fixedAngle: 0, coolDown: 999999)),
                new State("Gone", new Suicide()));
        }

        private static State Elite(string kind)
        {
            var arenaH = new double[] { -14, 0, 14, 0 };
            var arenaV = new double[] { 0, -14, 0, 14 };
            var square = new double[] { -8, -8, 8, -8, 8, 8, -8, 8 };
            var zigzag = new double[] { -13, -4, -6, 4, 0, -4, 6, 4, 13, -4, 6, 4, 0, -4, -6, 4 };
            var states = new List<IStateChildren>();
            IStateChildren close = new Orbit(Sp(6), 3, 30, Beisa, radiusVariance: 1);
            IStateChildren near = new Orbit(Sp(4), 6, 30, Beisa, radiusVariance: 2);
            Func<string, IStateChildren[], State> st = (n, c) => new State(n, c);
            IStateChildren behind = kind == "Brute" ? TroopChain.Behind(2.2, 1.2) : TroopChain.Behind(1.2, 1.45);
            switch (kind)
            {
                case "Brute":
                    states.Add(st("Fight", new IStateChildren[] { near, new EliteShoot(5, 25, 4, 15, 1110) }));
                    states.Add(st("Follow", new IStateChildren[] { behind, new EliteShoot(5, 25, 4, 15, 1110) }));
                    states.Add(st("PatrolH", new IStateChildren[] { behind, new EliteShoot(0, 20, 1, 0, 5000, 2000) }));
                    states.Add(st("Square", new IStateChildren[] { TroopChain.Path(1.58, 1.25, 5.0, false, -4, -4, -4, 4, 4, 4, 4, -4), new EliteShoot(5, 25, 1, 0, new Cooldown(600, 200)),
                        new EliteShoot(9, 29, 1, 0, 2610), new EliteShoot(9, 29, 2, 20, 3010, 1300) }));
                    states.Add(st("PatrolHArrow", new IStateChildren[] { TroopChain.Path(1.58, 1.25, 5.0, true, 0, 0, 14, 0, -14, 0), new EliteShoot(3, 23, 3, 20, 1200) }));
                    states.Add(st("FollowKnives", new IStateChildren[] { behind, new EliteShoot(9, 29, 3, 40, 1000) }));
                    states.Add(st("ChaseKnives", new IStateChildren[] { new Follow(Sp(4), 30, 3), new EliteShoot(9, 29, 1, 0, 3010), new EliteShoot(9, 29, 2, 9, 3010, 1500) }));
                    states.Add(st("FollowBleed", new IStateChildren[] { behind, new EliteShoot(8, 28, 1, 0, 1200), new EliteShoot(8, 28, 1, 0, 1200, 200) }));
                    states.Add(st("CircleMid", new IStateChildren[] { new RoomOrbit(SanctuaryRoom.Beisa, -40, 6, 6), new EliteShoot(9, 29, 2, 10, 1400), new EliteShoot(9, 29, 2, 10, 1400, 200) }));
                    states.Add(st("PatrolHWall", new IStateChildren[] { new RoomPath(SanctuaryRoom.Beisa, 4, arenaH), new EliteShoot(9, 29, 2, 10, 1400), new EliteShoot(9, 29, 2, 10, 1400, 200) }));
                    break;
                case "Falconer":
                    states.Add(st("Fight", new IStateChildren[] { near, new EliteShoot(0, 20, 1, 0, 700) }));
                    states.Add(st("TrailMid", new IStateChildren[] { TroopChain.Behind(6.0, 1.5), new EliteShoot(0, 20, 1, 0, 700) }));
                    states.Add(st("TrailFar", new IStateChildren[] { TroopChain.Behind(9.0, 1.5), new EliteShoot(0, 20, 1, 0, 700) }));
                    states.Add(st("PatrolV", new IStateChildren[] { TroopChain.Path(2.0, 1.5, 6.25, true, 0, 0, 0, 14, 0, -14), new EliteShoot(0, 20, 2, 10, 1000), new EliteShoot(1, 21, 1, 0, 1500, 700) }));
                    states.Add(st("Edges", new IStateChildren[] { TroopChain.Path(2.0, 1.5, 10, false, -16, -16, -16, 16, 16, 16, 16, -16), new EliteShoot(0, 20, 1, 0, 2000),
                        new FalconToss("O3B Bird Bomb", FalconToss.How.Inward, 1600, 999999, 6400, 3.5, 24.1) }));
                    states.Add(st("FollowFalcons", new IStateChildren[] { behind, new FalconToss("O3B Bird Bomb", FalconToss.How.NearBeisa, 2000, new Cooldown(3800, 600), 2000, 2.3, 5.9) }));
                    states.Add(st("PatrolSilver", new IStateChildren[] { new RoomPath(SanctuaryRoom.Beisa, 4, square), new EliteShoot(1, 21, 4, 45, 2010),
                        new FalconToss("O3B Bird Chase", FalconToss.How.Release, 0, 7400, 6400) }));
                    states.Add(st("ZigZag", new IStateChildren[] { new RoomPath(SanctuaryRoom.Beisa, 4, zigzag), new EliteShoot(2, 22, 2, 20, 2410), new EliteShoot(2, 22, 2, 20, 2410, 200) }));
                    states.Add(st("FollowBlue", new IStateChildren[] { behind, new EliteShoot(0, 20, 3, 30, 1000),
                        new FalconToss("O3B Bird Bomb", FalconToss.How.Gold, 1600, new Cooldown(4500, 500), 3000) }));
                    break;
                default:
                    states.Add(st("Fight", new IStateChildren[] { near, new EliteShoot(1, 11, 3, 120, 2000) }));
                    states.Add(st("Rush", new IStateChildren[] { near, new EliteShoot(1, 11, 5, 72, 1400) }));
                    states.Add(st("CircleMid", new IStateChildren[] { TroopChain.Circle(2.0, 2.0, 3.6, -90), new EliteShoot(1, 11, 4, 90, 2000) }));
                    states.Add(st("Follow", new IStateChildren[] { close, new EliteShoot(1, 11, 2, 75, 2010) }));
                    states.Add(st("PatrolV", new IStateChildren[] { new RoomPath(SanctuaryRoom.Beisa, 4, arenaV), new EliteShoot(0, 10, 2, 15, 1000) }));
                    break;
            }
            states.Add(new State("Dazed", new Wander(Sp(1.5)), new Flash(0x000000, 1.0, 3),
                new ConditionalEffect(ConditionEffectIndex.Dazed), new ConditionalEffect(ConditionEffectIndex.Unstable), new TimedTransition(6000, "Fight")));
            states.Add(new State("Die", new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new State("Wander", new Wander(Sp(1.5)), new Flash(0xffffff, 0.8, 3), new TimedTransition(2300, "Burst")),
                Timed("Burst", 200, "Dead", new Shoot(30, 6, 60, projectileIndex: 0, fixedAngle: 0, coolDown: 999999)),
                new State("Dead", new Suicide())));
            return new State(Concat(new IStateChildren[] { new EliteGhost(0.1), new BeisaBannerFlash(false) }, states.ToArray()));
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
