using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string Dammah = "O3C Boss";
        private const string RedPortal = "O3C Portal Offensive", GreenPortal = "O3C Portal Defensive", GiantPortal = "O3C Portal Offensive Super",
            GiantFire1 = "O3C Offensive Portal Super Effect 1", GiantFire2 = "O3C Offensive Portal Super Effect 2";
        private const int PortalBlast = 0xFFFF00, DammahBomb = 0xFFA500;

        private static IStateChildren[] Bloodshed(string p)
        {
            return new IStateChildren[]
            {
                new PlaceAround("O3C Counter Portal Visual", 2040, 1.5, 0, -1.5, 0, 3, 0, -3, 0, 4.5, 0, -4.5, 0),
                new PlaceAround("O3C Counter Portal Visual", 2240, 6, 0, -6, 0, 7.5, 0, -7.5, 0),
                new PlaceAround("O3C Counter Portal Visual", 2450, 9, 0, -9, 0, 10.5, 0, -10.5, 0),
                new PlaceAround("O3C Counter Boundary Creator Infrequent", 2040, -16, 0, 15.5, 0),
                new PlaceAround("O3C Counter Boundary Creator Infrequent", 2450, -15, 0, 15, 0),
                new PlaceAround("O3C Counter Boundary Creator Infrequent", 2860, -14, 0, 14, 0),
                new PlaceAround("O3C Counter Boundary Creator Infrequent", 3270, -13, 0, 13, 0),
                new PlaceAround("O3C Counter Boundary Creator Infrequent Offset", 3270, -15.13, 0, 15.13, 0),
                new PlaceAround("O3C Counter Boundary Creator Infrequent", 3560, -12, 0, 12, 0),
                new PlaceAround("O3C Counter Boundary Creator", 3970, -11, 0, 11, 0),
                new PlaceAround("O3C Counter Boundary Creator", 4380, -10, 0, 10, 0),
                new PlaceAround("O3C Counter Boundary Creator", 4780, -9, 0, 9, 0),
                new PlaceAround("O3C Counter Attacker North", 3410, 0, 0),
                new PlaceAround("O3C Counter Attacker South", 3410, 0, 0),
                Timed(p + "Walls", 15500, p + "Stop"),
                Timed(p + "Stop", 1600, p + "Clear", new Order(40, "O3C Counter Attacker North", "Gone"), new Order(40, "O3C Counter Attacker South", "Gone")),
                new State(p + "Clear", new Order(40, "O3C Counter Boundary Creator", "Gone"), new Order(40, "O3C Counter Boundary Creator Infrequent", "Gone"),
                    new Order(40, "O3C Counter Boundary Creator Infrequent Offset", "Gone"), new Order(40, "O3C Counter Portal Visual", "Gone"))
            };
        }

        private static State DammahAttack(string name, int guardMs, int ms, string next, params IStateChildren[] attack)
        {
            return new State(name, Concat(attack, new InvulnerableBelow(0.5), new TimedTransition(ms, "To" + name),
                new TimedEffect(ConditionEffectIndex.Invulnerable, guardMs)));
        }

        private static State AfterAttack(string name, string next)
        {
            return new State("To" + name, new HpLessTransition(0.5, "P2"), new TimedTransition(0, next));
        }

        private static State TwoA(string name, double below)
        {
            return new State(name,
                new Taunt(true, "This room shall burn like a sun, and with it your flesh!"),
                new ConditionalEffect(ConditionEffectIndex.Armored),
                new PlaceAround(GreenPortal, 2840, -14, 2, -14, 10, -10, 14, -2, 14, 6, 14, 14, 6, 14, -2, 14, -10, 10, -14, 2, -14, -6, -14, -14, -6,
                    -14, -14, 14, 14, -4, -4, 4, 4),
                new PlaceAround(GreenPortal, 5900, -14, 6, -6, 14, 2, 14, 10, 14, 14, 2, 14, 10, 14, -6, 6, -14, -2, -14, -10, -14, -14, -2, -14, -10,
                    14, -14, -14, 14, 4, -4, -4, 4),
                new PlaceAround(RedPortal, 3250, 6040, new double[] { 0.71, 0.71, -0.71, 0.71, 0.71, -0.71, -0.71, -0.71 }),
                new DammahShoot(2, 6, 60, 60, 6030, 5490, toward: false),
                new TimedEffect(ConditionEffectIndex.Invulnerable, 6500),
                new HpLessTransition(below, "Out" + name + "Sweep"));
        }

        private static State TwoB(string name, double below)
        {
            var arms = new System.Collections.Generic.List<double>();
            foreach (int r in new[] { 3, 5, 7, 9, 11, 13 })
                arms.AddRange(new double[] { r, 0, -r, 0, 0, r, 0, -r });
            return new State(name,
                new Taunt(true, "A miasma of death and disease follows in my wake!"),
                new ConditionalEffect(ConditionEffectIndex.Armored),
                new PlaceAround(RedPortal, 2840, -14, -14, -14, -6, -14, 2, -14, 10, -10, 14, -2, 14, 6, 14, 14, 14, 14, 6, 14, -2, 14, -10, 10, -14, 2, -14, -6, -14),
                new PlaceAround(RedPortal, 5850, -14, -10, -14, -2, -14, 6, -14, 14, -6, 14, 2, 14, 10, 14, 14, 10, 14, 2, 14, -6, 14, -14, 6, -14, -2, -14, -10, -14),
                new PlaceAround(GreenPortal, 3650, 0, arms.ToArray()),
                new DammahShoot(9, 6, 60, -15, 2430, 4250, 15, toward: false),
                new DammahShoot(9, 6, 60, 15, 2430, 4860, 15, toward: false),
                new TimedEffect(ConditionEffectIndex.Invulnerable, 7400),
                new HpLessTransition(below, "Out" + name + "Sweep"));
        }

        private static State Sweep(string name, string next)
        {
            return Timed("Out" + name + "Sweep", 0, next, new Order(40, RedPortal, "Gone"), new Order(40, GreenPortal, "Gone"),
                new Order(40, GiantPortal, "Gone"));
        }

        private static State DammahPortal(bool red)
        {
            int[] fly = { 10, 11 };
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new EntityNotExistsTransition(Dammah, 60, "Gone"),
                new State("Pick",
                    new BossInTransition("A1", "A"), new BossInTransition("P2A", "Ring"), new BossInTransition("P2A3", "Ring"),
                    new BossInTransition("P2A2", "Ring"), new BossInTransition("P2B", "Arm"), new BossInTransition("P2B2", "Arm"),
                    new BossInTransition("P2B3", "Arm"), new BossInTransition("P3", "Fly"), new BossInTransition("B1", "B"),
                    new TimedTransition(1000, "Gone")),
                red
                    ? new State("A", new DammahMove(-14.7, -1.05, 1.2, 9), new DammahShoot(3, 1, 0, 0, 200),
                        new DammahShoot(0, 1, 0, 45, 2560, 200, rows: 3), new DammahShoot(0, 1, 0, 180, 2560, 530, rows: 3),
                        new DammahShoot(0, 1, 0, 180, 2560, 930, rows: 3))
                    : new State("A", new DammahMove(0, -1.49, 4, 12), new DammahShoot(0, 2, 90, 0, 3050, 730), new DammahShoot(0, 2, 60, 0, 3050, 1130),
                        new DammahShoot(0, 2, 40, 0, 3050, 1530), new DammahShoot(1, 2, 180, 0, 4060, 730), new DammahShoot(1, 2, 180, 0, 4060, 930),
                        new DammahShoot(1, 2, 180, 0, 4060, 1130)),
                red
                    ? new State("B", new DammahMove(-43))
                    : new State("B", new DammahMove(-28.5), new DammahShoot(4, 4, 90, 165, 1630, 0, -31, toward: false)),
                red
                    ? new State("Ring", new DammahMove(0, 3, 0, 13), new SelfBlast(2.5, 90, 1000, 1400, color: PortalBlast, armorPierce: true),
                        new DammahShoot(0, 4, 90, 71, 1010, 1010, 15, toward: false),
                        new DammahShoot(4, 1, 0, 0, 99999, 3020, aim: true, range: 12), new DammahShoot(4, 1, 0, 0, 99999, 8060, aim: true, range: 12),
                        new DammahShoot(4, 1, 0, 0, 99999, 8460, aim: true, range: 12), new TimedTransition(10100, "Gone"))
                    : new State("Ring", new DammahShoot(2, 16, 22.5, 80, 6030, 1000, toward: false)),
                red
                    ? new State("Arm", new SelfBlast(3, 120, 1000, color: PortalBlast, armorPierce: true),
                        new DammahShoot(5, 1, 0, 0, 1010, 0, aim: true, range: 7))
                    : new State("Arm", new DammahMove(28.5, 0, 0, 99, 8000, 0.5), new DammahShoot(6, 1, 0, 0, new Cooldown(2400, 600), 1400, aim: true),
                        new State("ArmPick", new EntityExistsTransition(Dammah, 8, "ArmIn"), new EntityNotExistsTransition(Dammah, 8, "ArmOut")),
                        new State("ArmIn"),
                        new State("ArmOut", new DammahShoot(5, 3, 120, 340, 1010, 1600, 10, toward: false))),
                new State("Fly", new DammahMove(0, 1.9, 0, 99, fromStart: true, wallDeath: true),
                    new DammahShoot(fly[0], 5, 72, red ? 213 : 130, 2040, 200, 35, toward: false),
                    new DammahShoot(fly[1], 5, 72, red ? 213 : 130, 2040, 200, 35, toward: false)),
                Timed("Vanish", 600, "VanishRing", new DammahMove(-43)),
                Timed("VanishRing", 200, "Gone", new DammahShoot(0, 12, 30, 165, 99999, toward: false)),
                new State("Gone", new Suicide()));
        }

        private static State Knife(double angle)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Fire", new Shoot(40, 1, 0, 0, angle, coolDown: 410, coolDownOffset: 3000)),
                new State("Gone", new Suicide()));
        }

        private static State Boundary(int ms)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Fire", new Shoot(40, 1, 0, 0, 90, coolDown: ms), new Shoot(40, 1, 0, 0, 270, coolDown: ms)),
                new State("Gone", new Suicide()));
        }

        private _ OryxSanctuaryDammah = () => Behav()
            .Init(Dammah,
                new State(
                    new HeroicHealthScale(BossShare),
                    new OnDeath(new Order(40, "O3C Final Perimeter NE", "Gone")), new OnDeath(new Order(40, "O3C Final Perimeter NW", "Gone")),
                    new OnDeath(new Order(40, "O3C Final Perimeter SE", "Gone")), new OnDeath(new Order(40, "O3C Final Perimeter SW", "Gone")),
                    new State("Asleep", new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                    new State("Ready", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new PlayerWithinTransition(14, "Greet")),
                    Timed("Greet", 4000, "Speech", new Taunt(true, "Greetings, dogged peons! I am Dammah, and I shall be your unmaker!"),
                        new HitTransition("Hit1")),
                    Timed("Speech", 3000, "A1", new Taunt(true, "Your uprising ends here. Lay down your feeble weapons and accept death."),
                        new HitTransition("Hit1")),
                    Timed("Hit1", 2030, "Warn", new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                    Timed("Warn", 2030, "Ahem", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new Taunt(true, "Do NOT interrupt me, impatient ones!")),
                    Timed("Ahem", 3000, "A1", new Taunt(true, "Ahem... Your uprising ends here. Lay down your feeble weapons and accept death."),
                        new HitTransition("Hit2")),
                    Timed("Hit2", 1220, "K", new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                    new State("K", Concat(Bloodshed("K"), new Taunt(true, "I SAID DO NOT INTERRUPT ME! For this I shall hasten your end!"),
                        new ArenaCondition(ConditionEffectIndex.Sick, 17100), new ReturnToSpawn(false, Sp(5)), new TimedTransition(19300, "ToK"),
                        new TimedEffect(ConditionEffectIndex.Invulnerable, 7000))),
                    AfterAttack("K", "A1"),
                    DammahAttack("A1", 2240, 15000, "B1",
                        new Taunt(true, "I will conjure your demise!"),
                        new PlaceAround(RedPortal, 2030, 6, 6, -6, 6, 6, -6, -6, -6),
                        new PlaceAround(GreenPortal, 2030, 12, 0, -12, 0, 0, 12, 0, -12),
                        new HpDropTransition(0.10, "ToA1")),
                    AfterAttack("A1", "B1"),
                    DammahAttack("B1", 2030, 13100, "C1",
                        new Taunt(true, "I will char you ragged knaves!"),
                        new OrderOnce(40, GreenPortal, "Gone"), new Order(40, RedPortal, "B"),
                        new PlaceAround(GreenPortal, 3450, 12, 0, -12, 0, 0, 12, 0, -12),
                        new DammahShoot(7, 5, 72, 91, 200, 2030, 4.3, toward: false),
                        new DammahShoot(6, 8, 45, -11, 4060, 2030, toward: false),
                        new DammahShoot(6, 8, 45, 11, 4060, 4060, toward: false),
                        new PlaceAround("O3C Backwards Pike Create", 3240, 4060, PlaceAround.Ring(8, 3.6, -11)),
                        new PlaceAround("O3C Backwards Pike Create", 5270, 4060, PlaceAround.Ring(8, 3.6, 11)),
                        new PlaceAround("O3C Pike Speedshot", 4870, 4060, PlaceAround.Ring(8, 1.2, -11)),
                        new PlaceAround("O3C Pike Speedshot", 6900, 4060, PlaceAround.Ring(8, 1.2, 11)),
                        new DammahShoot(3, 2, 90, 45, 99999, 2030, toward: false),
                        new DammahShoot(4, 2, 90, 225, 99999, 2030, toward: false),
                        new DammahShoot(5, 2, 90, 45, 99999, 2030, toward: false),
                        new HpDropTransition(0.15, "Stagger")),
                    Timed("Stagger", 2500, "Lowblow", new Taunt(true, "Gack! N-no..."), new ConditionalEffect(ConditionEffectIndex.ArmorBroken)),
                    Timed("Lowblow", 1000, "K", new Taunt(true, "Hmph, I should expect such low blows from louts like you!")),
                    AfterAttack("B1", "C1"),
                    DammahAttack("C1", 5000, 18100, "D1",
                        new Taunt(true, "SO MUCH POWER!"),
                        Timed("C1Wait", 3650, "C1Giant"),
                        new State("C1Giant", new OrderOnce(40, RedPortal, "Vanish"), new ReturnToSpawn(false, Sp(8)), new TimedTransition(100, "C1Circle"),
                            new PlaceAround(GiantPortal, 0, 0, 0)),
                        new State("C1Circle", new Orbit(Sp(3.18), 3.2, 20, GiantPortal),
                            new Shoot(25, 6, 22.5, 0, coolDown: 2030, coolDownOffset: 500),
                            new State("C1Stream", new Shoot(25, 1, 0, 1, coolDown: 200), new TimedTransition(1400, "C1Rest")),
                            Timed("C1Rest", 2660, "C1Stream"),
                            new SanctuaryBlast(SanctuaryBlast.Where.Players, 1, 2.5, 50, 800, 1060, effect: ConditionEffectIndex.ArmorBroken, effectMs: 3000,
                                color: DammahBomb))),
                    AfterAttack("C1", "D1"),
                    DammahAttack("D1", 7100, 18950, "A1",
                        Concat(Bloodshed("D1"), new Taunt(true, "Breathe your last!"), new ReturnToSpawn(false, Sp(5)),
                            new OrderOnce(40, GiantPortal, "Gone"), new OrderOnce(40, GreenPortal, "Gone"))),
                    AfterAttack("D1", "A1"),
                    new State("P2", new ConditionalEffect(ConditionEffectIndex.Armored), new RandomTransition(0, "P2A", "P2B")),
                    TwoA("P2A", 0.35), Sweep("P2A", "P2B2"),
                    TwoB("P2B2", 0.20), Sweep("P2B2", "P2A3"),
                    TwoA("P2A3", 0.15), Sweep("P2A3", "P3"),
                    TwoB("P2B", 0.35), Sweep("P2B", "P2A2"),
                    TwoA("P2A2", 0.20), Sweep("P2A2", "P2B3"),
                    TwoB("P2B3", 0.15), Sweep("P2B3", "P3"),
                    new State("P3",
                        new Taunt(true, "DISINTEGRATE BEFORE ME!"),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new PlaceAround("O3C Final Perimeter NE", 200, -16, -13, -16, -12, -16, -11, -16, -10, -16, -9, -16, -8, -16, -7, -16, -6,
                            6, 16, 7, 16, 8, 16, 9, 16, 10, 16, 11, 16, 12, 16, 13, 16),
                        new PlaceAround("O3C Final Perimeter SE", 200, -16, 6, -16, 7, -16, 8, -16, 9, -16, 10, -16, 11, -16, 12, -16, 13,
                            6, -16, 7, -16, 8, -16, 9, -16, 10, -16, 11, -16, 12, -16, 13, -16),
                        new PlaceAround("O3C Final Perimeter SW", 200, -13, -16, -12, -16, -11, -16, -10, -16, -9, -16, -8, -16, -7, -16, -6, -16,
                            16, 6, 16, 7, 16, 8, 16, 9, 16, 10, 16, 11, 16, 12, 16, 13),
                        new PlaceAround("O3C Final Perimeter NW", 200, -13, 16, -12, 16, -11, 16, -10, 16, -9, 16, -8, 16, -7, 16, -6, 16,
                            16, -13, 16, -12, 16, -11, 16, -10, 16, -9, 16, -8, 16, -7, 16, -6),
                        new PortalPairs(GreenPortal, RedPortal, 1840, 1830, 57, 45),
                        new TimedEffect(ConditionEffectIndex.Invulnerable, 4200)))
                )
            .Init(RedPortal, DammahPortal(true))
            .Init(GreenPortal, DammahPortal(false))
            .Init(GiantPortal, new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new EntityNotExistsTransition(Dammah, 60, "Dead"),
                new State("Fire", new PlaceAround(GiantFire1, 0, 600, new[] { 0.0, 0.0 }), new PlaceAround(GiantFire2, 0, 600, new[] { 0.0, 0.0 }),
                    new GiantBursts(0, 2015, 1000, 340, -15, -45, -30, -15), new GiantBursts(1, 3020, 1000, 20, 15, 55, 30, 15),
                    new GiantBursts(2, 3020, 600, 105, 15, -25, 0, 15), new GiantBursts(2, 4030, 1000, 15, 15, -25, 0, 15)),
                Timed("Gone", 200, "Dead", new DammahShoot(3, 30, 12, 174, 99999, toward: false)),
                new State("Dead", new Suicide())))
            .Init("O3C Counter Boundary Creator", Boundary(200))
            .Init("O3C Counter Boundary Creator Infrequent", Boundary(410))
            .Init("O3C Counter Boundary Creator Infrequent Offset", Boundary(410))
            .Init("O3C Counter Attacker North", new State(new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Fire", new KnifeRows(0, 1, 90)), new State("Gone", new Suicide())))
            .Init("O3C Counter Attacker South", new State(new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Fire", new KnifeRows(0, 1, 270)), new State("Gone", new Suicide())))
            .Init("O3C Counter Portal Visual", new State(new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Stand"), new State("Gone", new Suicide())))
            .Init("O3C Backwards Pike Create", new State(new ConditionalEffect(ConditionEffectIndex.Invincible),
                Timed("Fire", 200, "Gone", new DammahShoot(0, 1, 0, 0, 99999)), new State("Gone", new Suicide())))
            .Init("O3C Pike Speedshot", new State(new ConditionalEffect(ConditionEffectIndex.Invincible),
                Timed("Fire", 200, "Gone", new DammahShoot(0, 1, 0, 180, 99999)), new State("Gone", new Suicide())))
            .Init(GiantFire1, new State(new ConditionalEffect(ConditionEffectIndex.Invincible), Timed("Stand", 2400, "Dead"), new State("Dead", new Suicide())))
            .Init(GiantFire2, new State(new ConditionalEffect(ConditionEffectIndex.Invincible), Timed("Stand", 3200, "Dead"), new State("Dead", new Suicide())))
            .Init("O3C Final Perimeter NE", Knife(315))
            .Init("O3C Final Perimeter SE", Knife(45))
            .Init("O3C Final Perimeter SW", Knife(135))
            .Init("O3C Final Perimeter NW", Knife(225));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
