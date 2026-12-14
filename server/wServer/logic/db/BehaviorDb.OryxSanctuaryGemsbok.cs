using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string Gemsbok = "Treasurer Gemsbok";

        private static readonly int[] FastChain = { 2, 3, 4, 5, 0 }, SlowChain = { 7, 8, 9, 10, 6 }, BChain = { 14, 15, 16, 17, 18 };

        private static State Jump(string name, char spot, string next, params IStateChildren[] more)
        {
            return Timed(name, 400, next, Concat(new IStateChildren[] { new ConditionalEffect(ConditionEffectIndex.Invincible), new VaultJump(spot) }, more));
        }

        private static GemChain Chain(int firstMs = 200)
        {
            return new GemChain(FastChain, 4, 24, firstMs);
        }

        private static GemChain SpikeRing(int id, int firstMs)
        {
            return new GemChain(new[] { id }, 16, 22.5, firstMs, startAngle: 281.25);
        }

        private static State[] Window(string name, int lineMs, string line, string next)
        {
            return new[]
            {
                Timed(name, lineMs, name + "Line", new CoinToss(Vault.Artifacts, "Spin", max: 1)),
                Timed(name + "Line", 3000, name + "Check", new SayLine(line), new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                new State(name + "Check", new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new HpLessTransition(0.70, "P1Coffin"), new TimedTransition(0, name + "More")),
                Timed(name + "More", 2000, next, new ConditionalEffect(ConditionEffectIndex.Invulnerable), new CoinToss(Vault.Artifacts, "Spin", max: 1))
            };
        }

        private static State[] Stagger(string name, string line, string next)
        {
            return new[]
            {
                Timed(name, 200, name + "Broken", new SayLine(line)),
                Timed(name + "Broken", 600, name + "Home", new ConditionalEffect(ConditionEffectIndex.ArmorBroken)),
                Jump(name + "Home", 'C', next)
            };
        }

        private static State Counter(string name, string line)
        {
            return Timed(name, 1500, "P3DAgain", new SendTo("Gone", Vault.Shuffles), new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new SayLine(line), new ArenaCondition(ConditionEffectIndex.Slowed, 30000), new ArenaCondition(ConditionEffectIndex.Quiet, 30000));
        }

        private static State ArtifactStates()
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new State("Idle"),
                new State("Spin", new ArtifactOrbit(2, -720, 5)),
                Timed("Home", 2000, "OrbitSpikes", new ConditionalEffect(ConditionEffectIndex.Invincible), new ArtifactHome()),
                Timed("Home3", 2000, "Orbit", new ConditionalEffect(ConditionEffectIndex.Invincible), new ArtifactHome()),
                new State("OrbitSpikes", new ArtifactOrbit(3, -96, 3, gemId: 1, gemFirstMs: 800, gemRel: 100, spikeId: 0, spikeBurst: true)),
                new State("Orbit", new ArtifactOrbit(3, -96, 3, gemId: 1, gemFirstMs: 800, gemRel: 100, spikeId: 5, spikeMs: 600, spikeFirstMs: 800)),
                Timed("OutStart", 600, "Outer", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                new State("Outer", new ArtifactOrbit(11, -42, 6, gemId: 4, gemFirstMs: 600, gemRel: 94, spikeId: 5, spikeMs: 800, spikeFirstMs: 600, spikeBoth: true)),
                Timed("ChargeAim", 400, "Charge", new ArtifactCharge(false)),
                new State("Charge", new ArtifactCharge()),
                new State("Gone", new Suicide()));
        }

        private static State ShuffleStates()
        {
            return new State(
                new State("Wait", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                new State("RightOpen", new HpLessTransition(0.87, "Tell")),
                Timed("Tell", 400, "Gone", new ShootAtGemsbok(), new SendTo("P3Wha", Gemsbok)),
                new State("WrongOpen", new HpLessTransition(0.87, "Wrong")),
                Timed("Wrong", 400, "Gone", new SendTo("P3Counter", Gemsbok)),
                new State("Gone", new Suicide()));
        }

        private _ OryxSanctuaryGemsbok = () => Behav()
            .Init(Gemsbok,
                new State(
                    new HeroicHealthScale(BossShare),
                    new OnDeath(new CoinShower()),
                    new OnDeath(new Order(40, Vault.Artifacts[0], "Gone")), new OnDeath(new Order(40, Vault.Artifacts[1], "Gone")),
                    new OnDeath(new Order(40, Vault.Artifacts[2], "Gone")), new OnDeath(new Order(40, Vault.Shuffles[0], "Gone")),
                    new OnDeath(new Order(40, Vault.Shuffles[1], "Gone")), new OnDeath(new Order(40, Vault.Shuffles[2], "Gone")),
                    new State("Asleep", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                    new State("Ready", new ConditionalEffect(ConditionEffectIndex.Invincible), new PlayerWithinTransition(12, "ToCentre")),
                    Timed("ToCentre", 800, "Intro", new ConditionalEffect(ConditionEffectIndex.Invincible), new VaultJump('C', 0)),
                    Timed("Intro", 3600, "P1ALine", new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new SayLine("Let's see how well you can negotiate for your lives!")),

                    new State("P1A", new HpDropTransition(0.04, "P1AStagger"),
                        Timed("P1ALine", 200, "P1AJump", new ClearDecoys("Your amateur decoys won't fool me!"), new GemToss("G", 0, 0, 1)),
                        Jump("P1AJump", 'W', "P1AChain"),
                        Timed("P1AChain", 2400, "P1W1", Chain())),
                    new State("P1AStaggers", Stagger("P1AStagger", "URK!", "P1W1")),
                    new State("P1W1s", Window("P1W1", 1200, "This brutish battle is beneath me!", "P1BLine")),
                    new State("P1B", new HpDropTransition(0.04, "P1BStagger"),
                        Timed("P1BLine", 200, "P1BJump", new ClearDecoys("You think I'm not wise to such simple decoy trickery?"), new GemToss("G", 0, 0, 1)),
                        Jump("P1BJump", 'N', "P1BChainN", new OrderInner("Home")),
                        Timed("P1BChainN", 2200, "P1BRing", Chain()),
                        Timed("P1BRing", 200, "P1BJumpC", SpikeRing(11, 0), new GemToss("Y", 0, 0, 1)),
                        Jump("P1BJumpC", 'C', "P1BChainC"),
                        Timed("P1BChainC", 2400, "P1W2", Chain())),
                    new State("P1BStaggers", Stagger("P1BStagger", "ACK!", "P1W2")),
                    new State("P1W2s", Window("P1W2", 800, "You're pushing your luck, beggars!", "P1ALine")),
                    Timed("P1Coffin", 2000, "P2Gold", new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new SayLine("You're going home in a peasant's coffin!")),

                    new State("P2", new HpLessTransition(0.40, "P3Start"),
                        Timed("P2Gold", 10400, "P2CE", new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new SayLine("The realm's gold stands beneath your feet!"), new SetHpShare(0.70), new Scepter(),
                            new CoinToss(Vault.Artifacts, "OutStart", onlyEmpty: false, retire: "Gone"),
                            new GemToss("BGYR", 2000, 400, 15, 2.5),
                            new GemChain(FastChain, 4, 24, 2400, 200, 1200, 8, twoWay: true, startAngle: 52, turn: 37)),
                        Timed("P2CE", 4000, "P2CJump", new ClearDecoys("I'll be repossessing those decoys of yours!"), new VaultJump('E', 0),
                            new GemToss("B", 0, 1000, 4), new GemChain(BChain, 3, 10, 1200, centres: new double[] { -50, 0, 50 }), SpikeRing(19, 3600)),
                        Jump("P2CJump", 'S', "P2CS"),
                        Timed("P2CS", 6000, "P2CE", new GemToss("G", 0, 1000, 6),
                            new GemChain(new[] { 12 }, 1, 0, 1000, periodMs: 400, rounds: 99),
                            new GemChain(new[] { 12 }, 2, 20, 1000, periodMs: 600, rounds: 99),
                            new GemChain(new[] { 12 }, 2, 65, 1000, periodMs: 600, rounds: 99))),

                    Timed("P3Start", 200, "P3Heads", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                    new State("P3", new HpLessTransition(0.10, "P4Start"),
                        Timed("P3Heads", 2000, "P3Toss", new ConditionalEffect(ConditionEffectIndex.Invincible), new VaultJump('C', 0),
                            new SayLine("Heads I win, tails you lose!"), new SetHpShare(0.40)),
                        Timed("P3Toss", 1000, "P3Shuffle", new ConditionalEffect(ConditionEffectIndex.Invincible),
                            new CoinToss(Vault.Shuffles, "Wait", 1000, onlyEmpty: false)),
                        Timed("P3Shuffle", 16440, "P3Late", new ConditionalEffect(ConditionEffectIndex.Invincible), new ShuffleChests()),
                        Timed("P3Wha", 200, "P3Hit", new SayLine("Wha-"), new SendTo("Gone", Vault.Shuffles)),
                        Timed("P3Hit", 600, "P3No", new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                        Timed("P3No", 1600, "P3Pay", new SayLine("NO!"), new ConditionalEffect(ConditionEffectIndex.ArmorBroken)),
                        Timed("P3Pay", 2000, "P3D", new SayLine("YOU'LL PAY FOR THAT CHEAP SHOT!"), new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                        Counter("P3Counter", "Wrong choice, fraudsters!"),
                        Counter("P3Late", "Time is money!"),
                        Timed("P3D", 2200, "P3DJumpW", new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ClearDecoys("You think I'm not wise to such simple decoy trickery?"), new CoinToss(Vault.Artifacts, "Spin")),
                        Timed("P3DAgain", 2200, "P3DJumpW", new ClearDecoys("You think I'm not wise to such simple decoy trickery?"),
                            new CoinToss(Vault.Artifacts, "Spin")),
                        Jump("P3DJumpW", 'W', "P3DW", new OrderInner("Home3")),
                        Timed("P3DW", 2000, "P3DJumpN", new GemChain(SlowChain, 6, 30, 0, 0),
                            new GemPattern(3, System.Tuple.Create('Y', 45.0, 7.0), System.Tuple.Create('G', -45.0, 7.0),
                                System.Tuple.Create('B', -22.5, 7.0), System.Tuple.Create('R', 22.5, 7.0))),
                        Jump("P3DJumpN", 'N', "P3DN"),
                        Timed("P3DN", 2000, "P3DJumpC", new GemChain(SlowChain, 6, 30, 0, 0),
                            new GemPattern(3, System.Tuple.Create('Y', 22.5, 10.0), System.Tuple.Create('G', 45.0, 10.0),
                                System.Tuple.Create('B', -45.0, 10.0), System.Tuple.Create('R', -22.5, 10.0))),
                        Jump("P3DJumpC", 'C', "P3DRest"),
                        Timed("P3DRest", 2000, "P3DAgain")),

                    Timed("P4Start", 3200, "P4Guard", new ConditionalEffect(ConditionEffectIndex.Invincible), new SetHpShare(0.10), new VaultJump('C', 0)),
                    new State("P4",
                        new SayLine("Impoverished rats! Laugh now, but the rich will always take their place above you!"),
                        new GemChain(SlowChain, 3, 30, 0, 0, 2000, 999, twoWay: true, startAngle: 110, turn: 20),
                        new GemCross(),
                        new SendCharges(),
                        Timed("P4Guard", 5400, "P4Open", new ConditionalEffect(ConditionEffectIndex.Invulnerable)),
                        new State("P4Open", new ConditionalEffect(ConditionEffectIndex.Armored)))))
            .Init(Vault.Artifacts[0], ArtifactStates())
            .Init(Vault.Artifacts[1], ArtifactStates())
            .Init(Vault.Artifacts[2], ArtifactStates())
            .Init(Vault.Shuffles[0], ShuffleStates())
            .Init(Vault.Shuffles[1], ShuffleStates())
            .Init(Vault.Shuffles[2], ShuffleStates());
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
