using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string Leucoryx = "Archbishop Leucoryx";
        private static readonly string[] LeucoryxCandles = { "Archbishop CandleHandle 1", "Archbishop CandleHandle 2", "Archbishop CandleHandle 3", "Archbishop CandleHandle 4" };

        private static PatternShot P(int id, double angle, double fwd = 0, double side = 0) { return new PatternShot(id, angle, fwd, side); }

        private static PatternShoot Shotgun(int a, int b, int c)
        {
            var volleyA = new[] { P(a, 0), P(a, 22.5), P(a, -22.5), P(a, 67.5), P(a, -67.5), P(a, 90), P(a, -90),
                P(b, 0), P(b, -22.5), P(b, 67.5), P(b, 90), P(b, -90), P(c, 0), P(c, 90), P(c, -90) };
            return new PatternShoot(2650, new[] { volleyA, new[] { P(a, 22.5), P(a, -67.5) } }, new[] { 0, 400 }, 1240);
        }

        private static PatternShoot Arrows(int slow, int mid, int fast)
        {
            return new PatternShoot(1013, new[] { new[] { P(slow, 0, -2, -1), P(mid, 0, -2, -0.5), P(fast, 0, -2, 0), P(mid, 0, -2, 0.5), P(slow, 0, -2, 1) } },
                new[] { 0 }, 1220);
        }

        private static readonly string[] LeucoryxAttacks = { "Walls", "Shotgun", "Bombs", "Sweep", "Shuriken" };

        private static string[] Others(string phase, string attack)
        {
            return System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(LeucoryxAttacks, a => a != attack), a => phase + a));
        }

        private static PatternShoot Shurikens(int id, double forward)
        {
            var one = new PatternShot[11];
            for (int i = 0; i < 11; i++) one[i] = P(id, 12 * (i - 5));
            var two = new PatternShot[10];
            for (int i = 0; i < 5; i++) { two[i] = P(id, -6 - 12 * i); two[5 + i] = P(id, 6 + 12 * i); }
            return new PatternShoot(1000, new[] { one, two }, new[] { 0, 500 }, 1220, forward);
        }

        private static State LeucoryxAttack(string name, string[] others, string threshold, double share, string counter, params IStateChildren[] attack)
        {
            return new State(name,
                Concat(attack, new Flash(0xff0000ff, 0.4, 3), new HpLessTransition(share, threshold), new RandomTransition(10100, others),
                    new OrbReachedTransition(counter),
                    new State(name + "Guard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3250, name + "Open")),
                    new State(name + "Open")));
        }

        private static State CounterState(string name, string back, string threshold, double share, bool chaos, bool centre, string taunt)
        {
            var parts = new System.Collections.Generic.List<IStateChildren>
            {
                new Taunt(true, taunt), new Flash(chaos ? 0xff0000ffu : 0xffffffffu, 0.4, 3),
                new AnimationObject(chaos ? "Chaos Counter Animation Object" : "Light Counter Animation Object"),
                new LeucoryxCounter(chaos, centre), new TimedTransition(8000, back)
            };
            if (threshold != null) parts.Add(new HpLessTransition(share, threshold));
            return new State(name, parts.ToArray());
        }

        private static IStateChildren[] CandleCorner(double stabAngle, double[] stabSides, int stabOffset, double wheelAngle, bool stabs, bool wheels)
        {
            var list = new System.Collections.Generic.List<IStateChildren>();
            if (stabs)
            {
                var v = new PatternShot[stabSides.Length];
                for (int i = 0; i < v.Length; i++) v[i] = P(1, 0, -2, stabSides[i]);
                list.Add(new PatternShoot(607, new[] { v }, new[] { stabOffset }, 0, stabAngle));
            }
            if (wheels)
            {
                PatternShot[] fan(double side) => new[] { P(4, -30, 0, side), P(4, -10, 0, side), P(4, 10, 0, side), P(4, 30, 0, side) };
                list.Add(new PatternShoot(8100, new[] { fan(-2), fan(2) }, new[] { 0, 400 }, 200, wheelAngle));
            }
            return list.ToArray();
        }

        private static State Candle(double stabAngle, double[] stabSides, int stabOffset, double wheelAngle, bool p1)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Asleep"),
                new State("Corner", CandleCorner(stabAngle, stabSides, stabOffset, wheelAngle, p1, p1)),
                new State("Orbit",
                    new Orbit(Sp(2.97), 6.8, 20, Leucoryx, 0, 0, true),
                    new PatternShoot(2440, new[]
                    {
                        new[] { P(0, 0, 0, -1), P(0, 0, 0, 0), P(0, 0, 0, 1) },
                        new[] { P(2, 135), P(2, 165), P(2, -165), P(2, -135) },
                        new[] { P(2, 135), P(2, 165), P(2, -165), P(2, -135) },
                        new[] { P(2, 135), P(2, 165), P(2, -165), P(2, -135) }
                    }, new[] { 0, 1430, 1840, 2250 }, 0, null, Leucoryx)),
                new State("Home", Concat(new IStateChildren[] { new ReturnToSpawn(false, Sp(12)) }, CandleCorner(stabAngle, stabSides, stabOffset, wheelAngle, true, true))),
                new State("Gone", new Suicide()));
        }

        private static State Orb(uint flash)
        {
            return new State(
                new State("Idle", new Orbit(Sp(1), 2, 5, "Archbishop Lantern", 0, 0, true)),
                new State("Called",new Flash(flash, 2, 100), new ChangeSize(10, 80), new Orbit(Sp(flash == 0xfff86600 ? 1.5 : 2), 0.3, 30, Leucoryx, 0, 0),
                    new EntityExistsTransition(Leucoryx, 1.2, "Reached")),
                new State("CalledSlow", new Flash(flash, 2, 100), new ChangeSize(10, 80), new Orbit(Sp(flash == 0xfff86600 ? 0.5 : 1), 0.3, 30, Leucoryx, 0, 0),
                    new EntityExistsTransition(Leucoryx, 1.2, "Reached")),
                new State("Reached", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new AbsorbOrb(Leucoryx, 3), new ChangeSize(-10, 0),
                    new TimedTransition(1200, "Gone")),
                new State("Gone", new Suicide()));
        }

        private _ OryxSanctuaryLeucoryx = () => Behav()
            .Init(Leucoryx,
                new State(
                    new HeroicHealthScale(BossShare),
                    new OnDeath(new Order(40, "Orb of Light", "Gone")),
                    new OnDeath(new Order(40, "Orb of Chaos", "Gone")),
                    new OnDeath(new Order(40, LeucoryxCandles[0], "Gone")), new OnDeath(new Order(40, LeucoryxCandles[1], "Gone")),
                    new OnDeath(new Order(40, LeucoryxCandles[2], "Gone")), new OnDeath(new Order(40, LeucoryxCandles[3], "Gone")),
                    new State("Asleep", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                    Timed("Waking", 5500, "Ready", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new SetStyle("SetAlt2")),
                    new State("Ready", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new SetStyle(""), new PlayerWithinTransition(16, "Gather")),
                    Timed("Gather", 6000, "P1Walls", new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                    new State("P1",
                        new Taunt(true, "The only salvation here is born of blood!"),
                        new Order(40, "Archbishop Lantern", "Light"),
                        new CallOrbs("Orb of Light", "Called"),
                        CandlesToState("Corner"),
                        LeucoryxAttack("P1Walls", Others("P1", "Walls"), "To75", 0.75, "P1Counter", new LeucoryxWalls(new[] { 41, 42, 43, 42, 41 }, 90)),
                        LeucoryxAttack("P1Shotgun", Others("P1", "Shotgun"), "To75", 0.75, "P1Counter", Shotgun(23, 24, 25)),
                        LeucoryxAttack("P1Bombs", Others("P1", "Bombs"), "To75", 0.75, "P1Counter", new LeucoryxBombs(180, "Archi Split Chaos", 0, 11), Arrows(41, 42, 43)),
                        LeucoryxAttack("P1Sweep", Others("P1", "Sweep"), "To75", 0.75, "P1Counter", new LeucoryxSweep(27, 29, 0, 11)),
                        LeucoryxAttack("P1Shuriken", Others("P1", "Shuriken"), "To75", 0.75, "P1Counter", Shurikens(38, 90)),
                        CounterState("P1Counter", "P1Walls", "To75", 0.75, false, false, "I feel complete in the light of Oryx!")),
                    Timed("To75", 4980, "P2", new SetHpShare(0.75), new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "The corruption of your minds has mislead you. Do not worry, for I shall lay the truth bare!"),
                        new MoveTo(0, 11, Sp(5), true), CandlesToState("Orbit")),
                    new State("P2",
                        new Taunt(true, "Let your transgressions be scorched away in my ceremony!"),
                        new CallOrbs("Orb of Light", "CalledSlow"),
                        new HpLessTransition(0.5, "Transform"),
                        new State("P2Spiral", new LeucoryxSpiral(4, 4, 9, "Light Ray"), new OrbReachedTransition("P2Counter")),
                        CounterState("P2Counter", "P2Spiral", null, 0, false, true, "I am WHOLE!")),
                    Timed("Transform", 400, "Transforming", new ConditionalEffect(ConditionEffectIndex.Invincible), new AnimationObject("Transform Animation Object")),
                    Timed("Transforming", 1400, "To50", new ConditionalEffect(ConditionEffectIndex.Invincible), new SetStyle("SetAlt3")),
                    Timed("To50", 5090, "P3Bombs", new EndAnimationObject(), new SetHpShare(0.5), new SetStyle("SetAlt1"), new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "Very well. Some souls require more direct instruction..."), new SanctuaryEvent("Chaos"),
                        new Order(40, "Orb of Light", "Gone"), new Order(40, "Archbishop Lantern", "Chaos"), new MoveTo(0, 10, Sp(2.5), true),
                        CandlesToState("Home")),
                    new State("P3",
                        new SetStyle("SetAlt1"),
                        new Taunt(true, "Chaso Xiflis'TOh Lehek Quantinista!"),
                        new CallOrbs("Orb of Chaos", "Called"),
                        LeucoryxAttack("P3Bombs", Others("P3", "Bombs"), "To25", 0.30, "P3Counter", new LeucoryxBombs(220, "Archi Split", 0, 11), Arrows(44, 45, 46)),
                        LeucoryxAttack("P3Walls", Others("P3", "Walls"), "To25", 0.30, "P3Counter", new LeucoryxWalls(new[] { 44, 45, 46, 45, 44 }, -90)),
                        LeucoryxAttack("P3Shotgun", Others("P3", "Shotgun"), "To25", 0.30, "P3Counter", Shotgun(35, 36, 37)),
                        LeucoryxAttack("P3Sweep", Others("P3", "Sweep"), "To25", 0.30, "P3Counter", new LeucoryxSweep(33, 34, 0, 11)),
                        LeucoryxAttack("P3Shuriken", Others("P3", "Shuriken"), "To25", 0.30, "P3Counter", Shurikens(39, -90)),
                        CounterState("P3Counter", "P3Bombs", "To25", 0.30, true, false, "The symphony of screaming chaos, it is like a joyous choir to my ears!")),
                    Timed("To25", 5020, "P4", new SetHpShare(0.25), new SetStyle("SetAlt1"), new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt(true, "From the Scripture of Lord Oryx, 1 Ruthven 5:20, \"As for those who persist in sin, rebuke them in the presence of all, so that the rest may stand in fear.\""),
                        new MoveTo(0, -10, Sp(5), true), CandlesToState("Orbit")),
                    new State("P4",
                        new SetStyle("SetAlt1"),
                        new Taunt(true, "You dismiss the chance to repent? Nonetheless, I will ensure your souls are redeemed, misguided ones..."),
                        new CallOrbs("Orb of Chaos", "CalledSlow"),
                        new State("P4Spiral", new LeucoryxSpiral(18, 5, 7.2, "Chaos Ray"), new OrbReachedTransition("P4Counter")),
                        CounterState("P4Counter", "P4Spiral", null, 0, true, true, "BE REBORN IN THE MAJESTY OF MY GOD!"))))
            .Init(LeucoryxCandles[0], Candle(0, new[] { -3.0, -1, 1, 3 }, 200, 52.4, true))
            .Init(LeucoryxCandles[1], Candle(180, new[] { -2.0, 0, 2 }, 0, 127.6, true))
            .Init(LeucoryxCandles[2], Candle(0, new[] { -3.0, -1, 1, 3 }, 200, -50.2, false))
            .Init(LeucoryxCandles[3], Candle(180, new[] { -2.0, 0, 2, 4 }, 0, -129.8, false))
            .Init("Archbishop Lantern", new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("Off"),
                new State("Light", new Spawn("Orb of Light", 1, 0, 5000)),
                new State("Chaos", new Spawn("Orb of Chaos", 1, 0, 5000))))
            .Init("Orb of Light", Orb(0xfff86600))
            .Init("Orb of Chaos", Orb(0xff0000ff))
            .Init("Light Ray", Ray(300))
            .Init("Chaos Ray", Ray(325))
            .Init("Archi Split", SplitOrb())
            .Init("Archi Split Chaos", SplitOrb())
            .Init("Transform Animation Object", new State(new Decay(3000)))
            .Init("Light Counter Animation Object", new State(new Decay(8000)))
            .Init("Chaos Counter Animation Object", new State(new Decay(8000)));

        private static State Ray(int damage)
        {
            return new State(
                new Slide(10),
                Timed("Mark", 1420, "Strike"),
                Timed("Strike", 1030, "Gone", new HolyRay(1.0, damage)),
                new State("Gone", new Suicide()));
        }

        private static State SplitOrb()
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                Timed("Land", 1210, "Burst", new Flash(0xffff0000, 0.4, 3)),
                Timed("Burst", 200, "Gone", new Shoot(25, 6, 60, projectileIndex: 0, fixedAngle: 0, coolDown: 99999)),
                new State("Gone", new Suicide()));
        }

        private static OrderAll CandlesToState(string state) { return new OrderAll(40, LeucoryxCandles, state); }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
