using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using wServer.realm;
using wServer.realm.worlds;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {

        private static IEnumerable<IStateChildren> TezBeams(int count, double gap, Cooldown coolDown, int offset = 0)
        {
            for (int id = 0; id <= 4; id++)
                yield return new Shoot(20, count, gap, id, coolDown: coolDown, coolDownOffset: offset);
        }

        private static IEnumerable<IStateChildren> TezBeamScript(int firstMs, int loopMs, params int[] countGapPairs)
        {
            for (int id = 0; id <= 4; id++)
            {
                var v = new List<EncoreVolley>();
                for (int i = 0; i + 1 < countGapPairs.Length; i += 2)
                    v.Add(new EncoreVolley(i == 0 ? 0 : loopMs, id, countGapPairs[i], countGapPairs[i + 1], null));
                yield return new EncoreVolleys(v.ToArray(), firstMs: firstMs, loopMs: loopMs);
            }
        }

        private static readonly double[] TezBoltOrder = { 0, 180, 270, 90, 225, 45, 135, 315 };

        private static EncoreVolleys TezBoltCycle(int id, int firstMs, int startAt = 0)
        {
            var v = new EncoreVolley[TezBoltOrder.Length];
            for (int i = 0; i < v.Length; i++) v[i] = new EncoreVolley(i == 0 ? 0 : 200, id, 1, 0, TezBoltOrder[(i + startAt) % v.Length]);
            return new EncoreVolleys(v, firstMs: firstMs, loopMs: 200);
        }

        private static State With(string name, IEnumerable<IStateChildren> a, params IStateChildren[] b)
        {
            return new State(name, a.Concat(b).ToArray());
        }

        private static readonly string[] AdultNames =
            { "Adult Basilisk", "Adult Basilisk 2", "Adult Basilisk 3", "Adult Basilisk 4", "Adult Basilisk 5", "Adult Basilisk 6" };

        private static IEnumerable<IStateChildren> OrderAdults(string state)
        {
            return AdultNames.Select(n => (IStateChildren)new Order(40, n, state));
        }

        private static State TezPhase(string name, double hold, IEnumerable<IStateChildren> children)
        {
            return new State(name, new IStateChildren[] { new PuppetHold(hold) }.Concat(children).ToArray());
        }

        private static State TezState()
        {
            const uint Wake = 0xFF4800;
            return new State(
                new ThicketDeath(),
                new ThicketHealthScale(),
                new State("dormant",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new PlayerWithinTransition(10, "waiting")
                    ),
                new State("waiting",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new TimedTransition(10400, "wake")
                    ),
                new State("wake",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new Flash(Wake, 0.2, 15),
                    new TimedTransition(3000, "p1")
                    ),
                With("p1", TezBeams(1, 0, 1200, 600),
                    new Follow(EncoreSpeed(2.25), 20, 1),
                    new Shoot(20, 2, 180, 6, coolDown: 1000),
                    new Shoot(20, 8, 45, 5, fixedAngle: 270 + 157.5, coolDown: 1400, coolDownOffset: 400),
                    new HpLessTransition(0.9, "p2"),
                    new State("p1guard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(5200, "p1open")),
                    new State("p1open")
                    ),
                TezPhase("p2", 0.9, OrderAdults("p2").Concat(new IStateChildren[]
                {
                    new ThicketSpawn(0, 0, "Adult Basilisk", "Adult Basilisk 2", "Adult Basilisk 3"),
                    new HpLessTransition(0.75, "p3"),
                    new State("p2guard",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new ConditionalEffect(ConditionEffectIndex.Armored),
                        new TimedTransition(3200, "p2bolts")
                        ),
                    new State("p2bolts",
                        new Follow(EncoreSpeed(3.75), 20, 1),
                        TezBoltCycle(19, 0)
                        )
                })),
                TezPhase("p3", 0.75, OrderAdults("p3").Concat(new IStateChildren[]
                {
                    new ThicketSpawn(0, 0, "Adult Basilisk 4", "Adult Basilisk 5", "Adult Basilisk 6"),
                    new Flash(Wake, 0.2, 15),
                    new ReturnToSpawn(false, EncoreSpeed(10)),
                    new HpLessTransition(0.62, "p4"),
                    new State("p3guard",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Shoot(20, 10, 36, 7, fixedAngle: 288 + 162, coolDown: 999999, coolDownOffset: 3000),
                        new TimedTransition(3200, "p3teeth")
                        ),
                    new State("p3teeth",
                        new Shoot(20, 3, 15, 9, coolDown: 200)
                        )
                })),
                TezPhase("p4", 0.62, OrderAdults("p4").Concat(new IStateChildren[]
                {
                    new Flash(Wake, 0.2, 15),
                    new ReturnToSpawn(false, EncoreSpeed(10)),
                    new Shoot(20, 10, 36, 7, coolDown: 800, coolDownOffset: 800),
                    new HpLessTransition(0.55, "p5"),
                    new State("p4guard",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3200, "p4rings")
                        ),
                    new State("p4rings",
                        new ConditionalEffect(ConditionEffectIndex.ArmorBroken),
                        new EncoreVolleys(new[] { new EncoreVolley(0, 20, 20, 18, 180), new EncoreVolley(400, 20, 20, 18, 189) }, loopMs: 400)
                        )
                })),
                TezPhase("p5", 0.55, OrderAdults("p5").Concat(TezBeamScript(0, 800, 1, 0, 2, 40)).Concat(new IStateChildren[]
                {
                    new ThicketFlash(0xFFFF00, 0, 0),
                    new HpLessTransition(0.40, "p6"),
                    new State("p5guard",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Wander(EncoreSpeed(1.8)),
                        new StayCloseToSpawn(EncoreSpeed(1.8), 1, true),
                        new TimedTransition(2000, "p5step")
                        ),
                    new State("p5step",
                        new Wander(EncoreSpeed(1.8)),
                        new StayCloseToSpawn(EncoreSpeed(1.8), 1, true),
                        new TimedTransition(2200, "p5chase")
                        ),
                    new State("p5chase",
                        new Follow(EncoreSpeed(7.0), 20, 1)
                        )
                })),
                TezPhase("p6", 0.40, OrderAdults("p6").Concat(new IStateChildren[]
                {
                    new ReturnToSpawn(true, EncoreSpeed(3.0)),
                    new Wander(EncoreSpeed(1.2)),
                    new StayCloseToSpawn(EncoreSpeed(1.2), 1, true),
                    TezShields(10, 10, 13, 295, 1000),
                    TezShields(10, 10, 13, 115, 1000),
                    TezShields(11, 15, 8, 34, 1000),
                    TezShields(11, 15, 8, 214, 1000),
                    new HpLessTransition(0.25, "p7"),
                    new State("p6guard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3200, "p6open")),
                    new State("p6open")
                })),
                TezPhase("p7", 0.25, OrderAdults("p7").Concat(new IStateChildren[]
                {
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReturnToSpawn(false, EncoreSpeed(4.5)),
                    new ThicketBomb(3.5, 115, 0xE90054, 1600, 1000, range: 20, minRange: 7.25, coolDownOffset: 1000),
                    new Shoot(20, 10, 36, 7, coolDown: 1000, coolDownOffset: 2000),
                    new State("p7web", new TimedTransition(3500, "p7wait")),
                    new State("p7wait", new EntitiesNotExistsTransition(40, "p8", AdultNames))
                })),
                With("p8", TezBeamScript(1000, 1000, 1, 0, 2, 40, 2, 80),
                    new ThicketFlash(0xFF0000, 10, 6000),
                    new Shoot(20, 10, 36, 5, fixedAngle: 270 + 162, coolDown: 999999, coolDownOffset: 1000),
                    TezBoltCycle(19, 1200),
                    new State("p8guard",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("p8still", new TimedTransition(400, "p8run")),
                        new State("p8run", new Follow(EncoreSpeed(4.5), 30, 1)),
                        new TimedTransition(3200, "p8open")
                        ),
                    new State("p8open", new Follow(EncoreSpeed(4.5), 30, 1))
                    )
                );
        }

        private static EncoreVolleys TezShields(int id, int count, double gap, double first, int firstMs)
        {
            var v = new List<EncoreVolley>();
            for (int i = 0; i < 6; i++) v.Add(new EncoreVolley(i == 0 ? 0 : 3000, id, count, gap, first + (i < 3 ? 0 : 90)));
            return new EncoreVolleys(v.ToArray(), firstMs: firstMs, loopMs: 3000);
        }

        private static readonly int[,] AdultVertex = { { -5, -7 }, { 5, -7 }, { -9, 0 }, { 9, 0 }, { -5, 7 }, { 5, 7 } };
        private static readonly double[,] AdultWeb = { { 0, 55, 120 }, { 180, 125, 60 }, { 0, 300, 60 }, { 180, 240, 120 }, { 0, 305, 240 }, { 180, 235, 300 } };

        private static State AdultState(int n)
        {
            int i = n - 1;
            const string Tez = "Tezcacoatl the Great Basilisk";
            var web = new List<IStateChildren>();
            for (int k = 0; k < 3; k++) web.Add(new Shoot(30, 1, null, 5 + k, fixedAngle: AdultWeb[i, k], coolDown: 200));
            return new State(
                new State("p2",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Follow(EncoreSpeed(4.5), 20, 1),
                    new Shoot(2, 1, null, 0, coolDown: 800)
                    ),
                new State("p3",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Orbit(EncoreSpeed(3.5 + i), 6.5, 30, Tez, 0, 0, reverse: true),
                    new Shoot(10, 10, 36, 1, fixedAngle: 270 + 162, coolDown: 1100, coolDownOffset: 1000)
                    ),
                new State("p4",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new State("p4circle",
                        new Orbit(EncoreSpeed(3.5 + i), 6.5, 30, Tez, 0, 0, reverse: true),
                        new Shoot(10, 10, 36, 1, fixedAngle: 270 + 162, coolDown: 1100),
                        new TimedTransition(3200, "p4walk")
                        ),
                    new State("p4walk",
                        new Follow(EncoreSpeed(3.5), 20, 1),
                        new Shoot(10, 8, 45, 3, fixedAngle: 180 + 157.5, coolDown: 999999)
                        )
                    ),
                new State("p5",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Orbit(EncoreSpeed(6.0), 1.5, 30, Tez, 0, 0, reverse: true),
                    TezBoltCycle(2, 0, i)
                    ),
                new State("p6",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new Orbit(EncoreSpeed(4.5 + 0.5 * i), 4.0 + 0.9 * i, 30, Tez, 0, 0, reverse: n % 2 == 0),
                    new Shoot(10, 1, null, 8, fixedAngle: 90, coolDown: 2000)
                    ),
                new State("p7",
                    new MoveTo(SecludedThicket.TezX + AdultVertex[i, 0], SecludedThicket.TezY + AdultVertex[i, 1], EncoreSpeed(8.5), true, true),
                    new State("p7go",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3000, "p7web")
                        ),
                    new State("p7web", new IStateChildren[]
                    {
                        new ThicketFlash(0x0000FF, 1.0, 120),
                        new Shoot(10, 8, 45, 3, fixedAngle: 180 + 157.5, coolDown: 1000),
                        new Shoot(12, 1, null, 4, coolDown: 1100),
                        new State("p7guard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(200, "p7armor")),
                        new State("p7armor", new ConditionalEffect(ConditionEffectIndex.Armored), new TimedTransition(3000, "p7open")),
                        new State("p7open")
                    }.Concat(web).ToArray())
                    )
                );
        }

        private _ Thicket = () => Behav()
            .Init("Tezcacoatl the Great Basilisk", TezState())
            .Init("Adult Basilisk", AdultState(1))
            .Init("Adult Basilisk 2", AdultState(2))
            .Init("Adult Basilisk 3", AdultState(3))
            .Init("Adult Basilisk 4", AdultState(4))
            .Init("Adult Basilisk 5", AdultState(5))
            .Init("Adult Basilisk 6", AdultState(6));
    }

    partial class BehaviorDb
    {

        private static readonly string[] Tribesmen = { "Bird Tribesman", "Insect Tribesman", "Demon Tribesman" };

        private static EncoreVolleys DoradoSpikes3()
        {
            var v = new List<EncoreVolley>();
            foreach (var a in new[] { 15, 345, 315 })
                for (int k = 0; k < 3; k++) v.Add(new EncoreVolley(k == 0 && v.Count > 0 ? 1610 : 0, 0, 18, 5, a + 120 * k));
            return new EncoreVolleys(v.ToArray(), firstMs: 400, loopMs: 1610);
        }

        private static EncoreVolleys DoradoSpikes4()
        {
            var v = new List<EncoreVolley>();
            foreach (var a in new[] { 330, 15, 330 })
                for (int k = 0; k < 4; k++) v.Add(new EncoreVolley(k == 0 && v.Count > 0 ? 1800 : 0, 0, 13, 5, a + 90 * k));
            return new EncoreVolleys(v.ToArray(), firstMs: 800, loop: false);
        }

        private static State DoradoTribe(string name, double hold, string next, params IStateChildren[] extra)
        {
            return new State(name, new IStateChildren[]
            {
                new PuppetHold(hold),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new DoradoSummon(),
                new State(name + "throw", new TimedTransition(2000, name + "fight")),
                new State(name + "fight",
                    new Shoot(20, 10, 36, 7, coolDown: 600),
                    new FlashRepeat(0x000000, 1.0, 1, 1000),
                    new EntitiesNotExistsTransition(40, next, Tribesmen)
                    )
            }.Concat(extra).ToArray());
        }

        private static State DoradoZones(string name, bool threeQuarters, bool either)
        {
            return new State(name,
                new State(name + "calm", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(2000, name + "mark")),
                new State(name + "mark",
                    new DoradoMark(threeQuarters, either),
                    new State(name + "guard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(200, name + "armor")),
                    new State(name + "armor", new ConditionalEffect(ConditionEffectIndex.Armored), new TimedTransition(2400, name + "open")),
                    new State(name + "open"),
                    new TimedTransition(4600, name + "after")
                    ),
                new State(name + "after", new TimedTransition(2000, name + "calm"))
                );
        }

        private static State DoradoState()
        {
            return new State(
                new ThicketDeath(),
                new ThicketHealthScale(),
                new State("dormant",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new PlayerWithinTransition(8.5, "waking")
                    ),
                new State("waking",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new TimedTransition(1810, "blink")
                    ),
                new State("blink",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new ThicketFlash(0x000000, 7.0, 1),
                    new ThicketRoom(ThicketRoom.Call.DoradoWoke),
                    new TimedTransition(7210, "p1")
                    ),
                new State("p1",
                    DoradoSpikes3(),
                    new HpLessTransition(0.8, "t1"),
                    new State("p1guard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(3030, "p1open")),
                    new State("p1open")
                    ),
                DoradoTribe("t1", 0.8, "p2"),
                new State("p2",
                    new PuppetHold(0.8),
                    new Shoot(20, 2, 0, 6, coolDown: 1200),
                    new ThicketSpawnEvery("El Dorado Spirit", 2000),
                    new HpLessTransition(0.6, "t2"),
                    DoradoZones("p2z", false, false)
                    ),
                DoradoTribe("t2", 0.6, "p3", new ThicketSpawnEvery("El Dorado Spirit", 2000)),
                new State("p3",
                    new Shoot(20, 2, 0, 6, coolDown: 1200),
                    new ThicketThrow("Jungle Flame", "ST Summon Helper", 1600, 1600),
                    new HpLessTransition(0.4, "t3"),
                    DoradoZones("p3z", true, false)
                    ),
                DoradoTribe("t3", 0.4, "p4", new ThicketThrow("Jungle Flame", "ST Summon Helper", 1600, 1400)),
                new State("p4",
                    new ThicketSpawnEvery("El Dorado Spirit", 1000),
                    new ThicketThrow("Jungle Flame", "ST Summon Helper", 1600, 2400),
                    new State("p4spikes",
                        DoradoSpikes4(),
                        new ThicketBomb(2.5, 45, 0x8A2BE2, 1600, 800, range: 20),
                        new State("p4guard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(200, "p4open")),
                        new State("p4open"),
                        new TimedTransition(6220, "p4pause")
                        ),
                    new State("p4pause",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(1810, "p4mark")
                        ),
                    new State("p4mark",
                        new DoradoMark(false, true),
                        new State("p4mguard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(200, "p4marmor")),
                        new State("p4marmor", new ConditionalEffect(ConditionEffectIndex.Armored), new TimedTransition(2400, "p4mopen")),
                        new State("p4mopen"),
                        new TimedTransition(4600, "p4spikes")
                        )
                    )
                );
        }

        private static State TribesmanState(string hello, string rageLine, uint colour, bool stunImmune, State fight, State rage)
        {
            var root = new List<IStateChildren> { new ThicketDeath(), new ThicketHealthScale() };
            if (stunImmune) root.Add(new ConditionalEffect(ConditionEffectIndex.StunImmune));
            root.Add(new State("arrive",
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new ThicketSizes(200, 1, 60, 100),
                new SetStyle("SetAlt1"),
                new State("arrive0", new TimedTransition(800, "arrive1")),
                new State("arrive1", new Taunt(hello), new TimedTransition(200, "arrive2")),
                new State("arrive2", new SetStyle(""), new TimedTransition(2000, "fight"))
                ));
            root.Add(new State("fight", new IStateChildren[]
            {
                new HpLessTransition(0.27, "rage"),
                new State("fightguard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, fight.Name))
            }.Concat(new IStateChildren[] { fight }).ToArray()));
            root.Add(new State("rage",
                new ThicketFlash(colour, 1, 999),
                new Taunt(rageLine),
                new ThicketSizes(200, 100, 110, 120, 130, 140),
                new State("rageguard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(2000, rage.Name)),
                rage
                ));
            return new State(root.ToArray());
        }

        private static readonly double[] BirdBolts = { 264, 224, 272, 256, 248, 216, 280, 240, 232 };

        private static EncoreVolleys BirdRing(double[] firsts, int firstMs)
        {
            var v = new EncoreVolley[firsts.Length];
            for (int i = 0; i < v.Length; i++) v[i] = new EncoreVolley(i == 0 ? 0 : 200, 1, 5, 72, firsts[i]);
            return new EncoreVolleys(v, firstMs: firstMs, loopMs: 200);
        }

        private static State BirdFight()
        {
            var corners = new[] { new[] { 51.5f, 61.5f }, new[] { 77.5f, 61.5f }, new[] { 77.5f, 77.5f }, new[] { 51.5f, 77.5f } };
            string[] names = { "NW", "NE", "SE", "SW" };
            int[] legMs = { 3100, 1900, 3100, 1900 };
            var states = new List<IStateChildren>
            {
                new State("birdfirst",
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new MoveTo(corners[0][0], corners[0][1], EncoreSpeed(6.5), false, true),
                    new Shoot(20, 1, null, 0, coolDown: 800),
                    new TimedTransition(2500, "atNW")
                    )
            };
            for (int i = 0; i < 4; i++)
            {
                int n = (i + 1) % 4;
                states.Add(new State("at" + names[i], BirdRing(BirdBolts, 500), new TimedTransition(3600, "go" + names[n])));
                states.Add(new State("go" + names[n],
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new MoveTo(corners[n][0], corners[n][1], EncoreSpeed(8.5), false, true),
                    new Shoot(20, 1, null, 0, coolDown: 800),
                    new TimedTransition(legMs[n], "at" + names[n])
                    ));
            }
            return new State("bird", states.ToArray());
        }

        private static State BirdRage()
        {
            return new State("birdrage",
                new Follow(EncoreSpeed(8.0), 30, 1),
                new Shoot(20, 1, null, 0, coolDown: 600),
                BirdRing(new double[] { 264, 224, 272, 256, 248, 216 }, 0)
                );
        }

        private static EncoreVolleys InsectSpikes()
        {
            var v = new EncoreVolley[9];
            for (int i = 0; i < 9; i++) v[i] = new EncoreVolley(i == 0 ? 0 : 400, 0, i + 1, 40, null);
            return new EncoreVolleys(v, loopMs: 400);
        }

        private static State InsectFight()
        {
            return new State("insect",
                new ThicketBreathingOrbit("El Dorado", 1.45, 5.2, 4800, 8.4, 140, true),
                InsectSpikes(),
                new Shoot(20, 1, null, 1, coolDown: 1400, coolDownOffset: 400),
                new State("insectarmor", new ConditionalEffect(ConditionEffectIndex.Armored), new TimedTransition(3000, "insectopen")),
                new State("insectopen")
                );
        }

        private static State InsectRage()
        {
            return new State("insectrage",
                new State("insectdash",
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new Follow(EncoreSpeed(10), 30, 4),
                    new Shoot(20, 1, null, 1, coolDown: 600),
                    new TimedTransition(600, "insectstand")
                    ),
                new State("insectstand",
                    new Shoot(20, 9, 40, 0, coolDown: 400),
                    new Shoot(20, 1, null, 1, coolDown: 600),
                    new TimedTransition(2000, "insectdash")
                    )
                );
        }

        private static State DemonFight()
        {
            return new State("demon",
                new State("demonchase",
                    new Follow(EncoreSpeed(6.5), 30, 1),
                    new Shoot(20, 4, 13, 0, coolDown: 400),
                    new TimedTransition(6000, "demoncircle")
                    ),
                new State("demoncircle",
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new ConditionalEffect(ConditionEffectIndex.StunImmune),
                    new Orbit(EncoreSpeed(5.9), 1.96, 30, "El Dorado", 0, 0),
                    new Shoot(20, 1, null, 1, coolDown: 200),
                    new TimedTransition(5000, "demonchase")
                    )
                );
        }

        private static State DemonRage()
        {
            return new State("demonrage",
                new Follow(EncoreSpeed(8.0), 30, 1),
                new Shoot(20, 1, null, 1, coolDown: 1000),
                new Shoot(20, 4, 13, 0, coolDown: 1200, coolDownOffset: 600),
                new Shoot(20, 2, 65, 0, coolDown: 1200),
                new Shoot(20, 2, 39, 0, coolDown: 1200)
                );
        }

        private static State SpiritState()
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new Decay(1800),
                new State("drift", new Wander(EncoreSpeed(3.5)), new TimedTransition(600, "blink")),
                new State("blink", new ThicketFlash(0x000000, 1, 1), new TimedTransition(1000, "skull")),
                new State("skull", new Shoot(20, 1, null, 0, coolDown: 999999))
                );
        }

        private static State FlameState()
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new Decay(5200),
                new Shoot(1.2, 1, null, 0, coolDown: 200)
                );
        }

        private static State MaskBird(double angle)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("idle"),
                new State("fire", new EncoreVolleys(new[] { new EncoreVolley(0, 0, 1, 0, angle), new EncoreVolley(200, 0, 1, 0, angle),
                    new EncoreVolley(200, 0, 1, 0, angle) }, loopMs: 1400))
                );
        }

        private static State MaskInsect(double inward)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("idle"),
                new State("fire", new EncoreVolleys(new[] { new EncoreVolley(0, 0, 4, 45, inward - 67.5), new EncoreVolley(1000, 0, 5, 45, inward - 90) },
                    loopMs: 1000))
                );
        }

        private static State MaskDemon(double inward)
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("idle"),
                new State("fire", new Shoot(30, 1, null, 0, fixedAngle: inward, coolDown: 200))
                );
        }

        private _ ThicketDorado = () => Behav()
            .Init("El Dorado", DoradoState())
            .Init("Bird Tribesman", TribesmanState("You disturb our ritual!", "I lay down my life for you, El Dorado!", 0x001EE5, true, BirdFight(), BirdRage()))
            .Init("Insect Tribesman", TribesmanState("You spit upon the gods!", "Oh great effigy, harness my strength in the afterlife!", 0x65B200, false, InsectFight(), InsectRage()))
            .Init("Demon Tribesman", TribesmanState("The gods have never forgotten your insult!", "The idol may use my powers!", 0xBF0000, true, DemonFight(), DemonRage()))
            .Init("El Dorado Spirit", SpiritState())
            .Init("Jungle Flame", FlameState())
            .Init("ST B1", MaskBird(33)).Init("ST B2", MaskBird(147)).Init("ST B3", MaskBird(327)).Init("ST B4", MaskBird(213))
            .Init("ST I1", MaskInsect(90)).Init("ST I2", MaskInsect(0)).Init("ST I3", MaskInsect(180)).Init("ST I4", MaskInsect(270))
            .Init("ST D1", MaskDemon(90)).Init("ST D2", MaskDemon(90)).Init("ST D3", MaskDemon(90)).Init("ST D4", MaskDemon(90))
            .Init("ST D5", MaskDemon(180)).Init("ST D6", MaskDemon(180)).Init("ST D7", MaskDemon(0)).Init("ST D8", MaskDemon(0))
            .Init("ST D9", MaskDemon(270)).Init("ST D10", MaskDemon(270)).Init("ST D11", MaskDemon(270)).Init("ST D12", MaskDemon(270));
    }

    partial class BehaviorDb
    {

        private const string Xolotl = "Xolotl the Lightning God";

        private static EncoreVolleys XolotlWays(int ways, int count, int everyMs, double firstOfFirst, double turn, int firstMs = 0)
        {
            var v = new EncoreVolley[ways];
            for (int i = 0; i < ways; i++) v[i] = new EncoreVolley(0, 0, count, 9, firstOfFirst + 360.0 / ways * i);
            return new EncoreVolleys(v, firstMs: firstMs, loopMs: everyMs, loopTurn: turn);
        }

        private static EncoreVolleys XolotlRing(int count, int everyMs, int firstMs = 0)
        {
            double gap = 360.0 / count;
            return new EncoreVolleys(new[] { new EncoreVolley(0, 2, count, gap, 180), new EncoreVolley(everyMs, 2, count, gap, 180 + gap / 2) },
                firstMs: firstMs, loopMs: everyMs);
        }

        private static IEnumerable<EncoreVolley> Balls(int volleys, int count, int firstAfter)
        {
            for (int i = 0; i < volleys; i++) yield return new EncoreVolley(i == 0 ? firstAfter : 200, 1, count, count == 4 ? 15 : 13, null);
        }

        private static readonly string[] XolotlWakeLine = { "You have made a great mistake killing Mixcoatl. Now you shall be my next sacrifice!" };
        private static readonly string[] XolotlPhase3 =
        {
            "I will avenge the Masked Party God!", "You killed my acolytes, and I shall return the favor!",
            "You destroyed the idol, now I will strike you down!", "You have slain a great beast, but you will fall before me!"
        };
        private static readonly string[] XolotlCries = { "GYAAAAACK!", "BYOOOOORT!", "GAZOOOORT!" };

        private static readonly string[][] XolotlCycleLines =
        {
            new[] { "Your feeble attacks cannot hurt a god!", "Nothing you do can touch me!", "I am invincible with the storm on my side!" },
            new[] { "Laughable! Is that all the strength you can muster?", "Only an attack far beyond your comprehension could harm me as I now am!" },
            new[] { "Nothing short of a lightning strike could penetrate my defenses!" },
            new[]
            {
                "Your feeble attacks cannot hurt a god!", "Nothing you do can touch me!", "I am invincible with the storm on my side!",
                "Laughable! Is that all the strength you can muster?", "Only an attack far beyond your comprehension could harm me as I now am!",
                "Nothing short of a lightning strike could penetrate my defenses!"
            }
        };

        private static readonly Position[] XolotlCorners =
        {
            new Position { X = 10.96f, Y = 10.96f }, new Position { X = -10.96f, Y = 10.96f },
            new Position { X = -10.96f, Y = -10.96f }, new Position { X = 10.96f, Y = -10.96f }
        };

        private static State XolotlStorm(string name, string huff)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                XolotlWays(4, 3, 1000, 351, 45),
                new Shoot(25, 1, null, 3, coolDown: 1200),
                new ThicketBomb(3.7, 140, 0xFFFF00, 1000, 600, effect: ConditionEffectIndex.Sick, effectMs: 4000, offsets: XolotlCorners),
                new ThicketBomb(2.5, 140, 0xFFFF00, 400, 600, range: 40, minRange: 10.8, allBeyond: true, effect: ConditionEffectIndex.Sick, effectMs: 4000),
                new XolotlCoward(10.8, "Face me, you coward!", "You cannot hope to escape the storm!", "Hiding back there will do you no good, fool!"),
                new State(name + "0", new TimedTransition(200, name + "1")),
                new State(name + "1",
                    new SetStyle("SetAnimstormy"),
                    new Order(30, "Storm Generator", "swirl"),
                    new Shoot(25, 1, null, 1, coolDown: 600),
                    new XolotlTargets(null, 3600, groups: true)
                    ),
                new TimedTransition(20050, huff)
                );
        }

        private static State XolotlHuff(string name, string[] cycle, string next)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new Order(30, "Storm Generator", "quiet"),
                new State(name + "a",
                    new Taunt("Huff... huff..."),
                    new ThicketFlash(0x0000FF, 1.0, 8),
                    new SetStyle("SetAnimhurt"),
                    new XolotlTargets("Lightning Target", 3000),
                    new TimedTransition(12040, name + "b")
                    ),
                new State(name + "b",
                    new Taunt(cycle),
                    new Flash(0xFF0000, 0.2, 20),
                    new XolotlTargets("Lightning Target", 3000, 1960),
                    new TimedTransition(4000, next)
                    )
                );
        }

        private static State XolotlState()
        {
            return new State(
                new ThicketDeath(),
                new ThicketHealthScale(),
                new State("dormant",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new PlayerWithinTransition(15, "wake")
                    ),
                new State("wake",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new Flash(0xFF4800, 1.0, 4),
                    new TimedTransition(4000, "hello")
                    ),
                new State("hello",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new Taunt(XolotlWakeLine),
                    new Flash(0xFF4800, 0.2, 15),
                    new ThicketRoom(ThicketRoom.Call.Flood1Later),
                    new TimedTransition(3000, "p1")
                    ),
                new State("p1",
                    new HpLessTransition(0.9, "p2"),
                    new State("p1gun",
                        new Wander(EncoreSpeed(1.8)),
                        new StayCloseToSpawn(EncoreSpeed(1.8), 1, true),
                        XolotlWays(2, 5, 400, 342, 45),
                        new State("p1gunguard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(2200, "p1gunopen")),
                        new State("p1gunopen"),
                        new TimedTransition(4000, "p1chase")
                        ),
                    new State("p1chase",
                        new Follow(EncoreSpeed(4.5), 30, 1),
                        new EncoreVolleys(Balls(7, 1, 0).Concat(Balls(5, 2, 200)).ToArray(), loopMs: 200),
                        new State("p1chaseguard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "p1chaseopen")),
                        new State("p1chaseopen"),
                        new TimedTransition(4000, "p1gun")
                        )
                    ),
                new State("p2",
                    new Taunt("Eltak Xifls'TOh Audraxas Qualtinero!"),
                    new ThicketRoom(ThicketRoom.Call.Chant),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReturnToSpawn(false, EncoreSpeed(15)),
                    new State("p2a", new TimedTransition(1000, "p2b")),
                    new State("p2b", new ThicketSpawn(0, 0, "Lightning Target"), new TimedTransition(200, "p2c")),
                    new State("p2c", new SetStyle("SetAnimini"), new ThicketFlash(0xFFFF00, 0.5, 40), new TimedTransition(200, "p2d")),
                    new State("p2d", new SetStyle("SetAnimstormy"),
                        new State("p2d1", new TimedTransition(2000, "p2d2")),
                        new State("p2d2", new SetStyle("")),
                        new EntityNotExistsTransition("Lightning Target", 40, "p2gwuh")),
                    new State("p2gwuh",
                        new Taunt("Gwuh huh huh! Now you fear the power you are up against!"),
                        new SetStyle(""),
                        new TimedTransition(3000, "p3")
                        )
                    ),
                new State("p3",
                    new Taunt(XolotlPhase3),
                    new ThicketFlash(0xFFFF00, 0, 0),
                    new Wander(EncoreSpeed(1.8)),
                    new StayCloseToSpawn(EncoreSpeed(1.8), 2, true),
                    XolotlWays(4, 5, 1000, 342, 45),
                    new EncoreVolleys(new[]
                    {
                        new EncoreVolley(0, 1, 1, 0, null), new EncoreVolley(400, 1, 1, 0, null), new EncoreVolley(400, 1, 1, 0, null),
                        new EncoreVolley(200, 1, 2, 13, null), new EncoreVolley(400, 1, 2, 13, null), new EncoreVolley(400, 1, 2, 13, null)
                    }, firstMs: 200, loopMs: 200),
                    new XolotlTargets("Lightning Target", 5000),
                    new HpLessTransition(0.7, "p4"),
                    new State("p3guard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(2200, "p3open")),
                    new State("p3open")
                    ),
                new State("p4",
                    new Taunt("Oryx does not take kindly to intruders in his castle. He has offered quite the bounty for your charred corpses!"),
                    new XolotlTargets("Lightning Target 2", 4000),
                    new HpLessTransition(0.5, "p5"),
                    new State("p4a",
                        new Follow(EncoreSpeed(7.5), 30, 1),
                        new Shoot(25, 1, null, 1, coolDown: 200),
                        new Shoot(25, 4, 15, 1, coolDown: 600, coolDownOffset: 400),
                        new ThicketBomb(5.0, 50, 0xFFA500, 1000, 1200, range: 7, minRange: 3, effect: ConditionEffectIndex.Slowed, effectMs: 1600),
                        new HpLessTransition(0.65, "p4b"),
                        new State("p4aguard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(2200, "p4aopen")),
                        new State("p4aopen")
                        ),
                    new State("p4b",
                        new ReturnToSpawn(false, EncoreSpeed(15)),
                        XolotlRing(20, 600, 800),
                        new ThicketBomb(1.6, 120, 0xFF0000, 800, 600, range: 6.5, minRange: 2, coolDownOffset: 800),
                        new State("p4bguard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "p4bbroken")),
                        new State("p4bbroken", new ConditionalEffect(ConditionEffectIndex.ArmorBroken))
                        )
                    ),
                new State("p5",
                    new Taunt("Mixcoatl's ritual awakens the great power of the totems!"),
                    new ReturnToSpawn(false, EncoreSpeed(15)),
                    new XolotlTargets("Lightning Target 3", 5000),
                    new HpLessTransition(0.3, "p6"),
                    new State("p5guard",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new State("p5still", new TimedTransition(1000, "p5dance")),
                        new State("p5dance",
                            new SetStyle("SetAnimdance"),
                            new Order(30, "Lightning Totem", "awake"),
                            new TimedTransition(4000, "p5open"))
                        ),
                    new State("p5open",
                        new SetStyle(""),
                        new Wander(EncoreSpeed(1.8)),
                        new StayCloseToSpawn(EncoreSpeed(1.8), 2, true),
                        XolotlWays(4, 5, 800, 342, 45),
                        new TimedTransition(6800, "p5break")
                        ),
                    new State("p5break",
                        new ThicketFlash(0xFF0000, 0.2, 5),
                        XolotlRing(20, 800, 1000),
                        new State("p5breakguard", new ConditionalEffect(ConditionEffectIndex.Invulnerable), new TimedTransition(1000, "p5broken")),
                        new State("p5broken", new ConditionalEffect(ConditionEffectIndex.ArmorBroken)),
                        new TimedTransition(5000, "p5open")
                        )
                    ),
                new State("p6",
                    new Taunt("Static electricity permeates the air!"),
                    new Order(30, "Lightning Totem", "field"),
                    XolotlRing(10, 1000, 800),
                    new XolotlTargets("Lightning Target X", 1000),
                    new HpLessTransition(0.1, "p7"),
                    new State("p6inner",
                        new Orbit(EncoreSpeed(5.0), 5.5, 30, "Storm Generator", 0, 0),
                        new State("p6guard",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new ConditionalEffect(ConditionEffectIndex.Armored),
                            new TimedTransition(2000, "p6open")),
                        new State("p6open"),
                        new TimedTransition(5600, "p6outer")
                        ),
                    new State("p6outer",
                        new Orbit(EncoreSpeed(7.0), 11.5, 30, "Storm Generator", 0, 0),
                        new State("p6outerarmor", new ConditionalEffect(ConditionEffectIndex.Armored), new TimedTransition(2000, "p6outeropen")),
                        new State("p6outeropen")
                        )
                    ),
                new State("p7",
                    new PuppetHold(0.1),
                    new Taunt("Your brittle armor cannot withstand the might of the storm!"),
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ReturnToSpawn(false, EncoreSpeed(5.0)),
                    new Order(30, "Lightning Totem", "brittle"),
                    new ThicketStyleCycle(200, "SetAlt3", "SetAlt4", "SetAlt5", "SetAlt6"),
                    new EncoreVolleys(Balls(7, 1, 0).Concat(Balls(5, 2, 800)).Concat(Balls(5, 4, 1000)).ToArray(), firstMs: 200, loopMs: 1200),
                    new State("p7a", new TimedTransition(1000, "p7b")),
                    new State("p7b", new EntitiesNotExistsTransition(40, "p8", "Lightning Totem"))
                    ),
                new State("p8",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new State("roar",
                        new Taunt("The roar of thunder shall be the last sound you hear!"),
                        new SetStyle("SetAlt1"),
                        new ThicketRoom(ThicketRoom.Call.Flood2Later),
                        new TimedTransition(1410, "storm1")
                        ),
                    XolotlStorm("storm1", "huff1"),
                    XolotlHuff("huff1", XolotlCycleLines[0], "storm2"),
                    XolotlStorm("storm2", "huff2"),
                    XolotlHuff("huff2", XolotlCycleLines[1], "storm3"),
                    XolotlStorm("storm3", "huff3"),
                    XolotlHuff("huff3", XolotlCycleLines[2], "storm4"),
                    XolotlStorm("storm4", "huff4"),
                    XolotlHuff("huff4", XolotlCycleLines[3], "storm4")
                    ),
                new State("struck",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new Taunt(XolotlCries),
                    new ThicketFlash(0xFFFFFF, 0.1, 16),
                    new State("struck0", new TimedTransition(200, "struck1")),
                    new State("struck1", new SetStyle("SetAnimele"), new TimedTransition(1600, "struck2")),
                    new State("struck2", new Shoot(30, 60, 6, 4, fixedAngle: 177, coolDown: 999999), new ThicketRoom(ThicketRoom.Call.RealmPortal),
                        new TimedTransition(200, "struck3")),
                    new State("struck3", new Suicide())
                    )
                );
        }

        private static State TotemState()
        {
            return new State(
                new ThicketDeath(),
                new ThicketHealthScale(),
                new State("idle", new ConditionalEffect(ConditionEffectIndex.Invincible)),
                new State("awake",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new State("awakedance",
                        new Shoot(6, 1, null, 1, coolDown: 1000),
                        new ThicketBomb(3.0, 55, 0xFFC538, 1600, 900, range: 9.4, minRange: 5, effect: ConditionEffectIndex.Silenced, effectMs: 4000),
                        new TimedTransition(4000, "awakeafter")
                        ),
                    new State("awakeafter",
                        new Shoot(6, 1, null, 1, coolDown: 600),
                        new ThicketBomb(3.0, 75, 0xFFC538, 1600, 1700, range: 9.4, minRange: 5, effect: ConditionEffectIndex.Silenced, effectMs: 4000)
                        )
                    ),
                new State("field",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new EncoreVolleys(new[] { new EncoreVolley(0, 0, 6, 60, 180), new EncoreVolley(1000, 0, 6, 60, 210) }, firstMs: 200, loopMs: 1000)
                    ),
                new State("brittle",
                    new ThicketFlash(0x0000FF, 1.0, 3),
                    new EncoreVolleys(new[]
                    {
                        new EncoreVolley(0, 0, 5, 72, 216), new EncoreVolley(600, 0, 5, 72, 252), new EncoreVolley(600, 0, 5, 72, 216),
                        new EncoreVolley(600, 0, 5, 72, 252)
                    }, loopMs: 2200),
                    new Shoot(6, 1, null, 1, coolDown: 1200, coolDownOffset: 200),
                    new XolotlTargets("Lightning Target T", 3000, 3000, near: true),
                    new State("brittlearmor", new ConditionalEffect(ConditionEffectIndex.Armored), new TimedTransition(3200, "brittleopen")),
                    new State("brittleopen")
                    )
                );
        }

        private static State StormState()
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new State("quiet"),
                new State("swirl",
                    new EncoreVolleys(new[] { new EncoreVolley(0, 3, 4, 90, 12) }, loopMs: 200, loopTurn: 9),
                    new EncoreVolleys(new[] { new EncoreVolley(0, 4, 4, 0, 90) }, loopMs: 200)
                    )
                );
        }

        private static State Crosshair(LightningCrosshair how)
        {
            return new State(new ConditionalEffect(ConditionEffectIndex.Invincible), how);
        }

        private static State CrosshairTravel(double angle)
        {
            return Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Travel, 5.0, angle: angle, distance: 8, waitMs: 2000, trigger: 0));
        }

        private _ ThicketXolotl = () => Behav()
            .Init(Xolotl, XolotlState())
            .Init("Lightning Totem", TotemState())
            .Init("Storm Generator", StormState())
            .Init("Lightning Target", Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Chase, 6.5)))
            .Init("Lightning Target 2", Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Circle, 7.2, radius: 9, angularSpeed: 45.8, aroundXolotl: true)))
            .Init("Lightning Target 3", Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Travel, 4.5, distance: 2, waitMs: 6000, randomAngle: true)))
            .Init("Lightning Target X", Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Circle, 10, radius: 3, angularSpeed: -191, aroundXolotl: true)))
            .Init("Lightning Target T", Crosshair(new LightningCrosshair(LightningCrosshair.Mode.Circle, 8.1, radius: 5, angularSpeed: -92.8)))
            .Init("Lightning Target N", CrosshairTravel(270)).Init("Lightning Target E", CrosshairTravel(0))
            .Init("Lightning Target S", CrosshairTravel(90)).Init("Lightning Target W", CrosshairTravel(180))
            .Init("Lightning Target NE", CrosshairTravel(315)).Init("Lightning Target NW", CrosshairTravel(225))
            .Init("Lightning Target SE", CrosshairTravel(45)).Init("Lightning Target SW", CrosshairTravel(135))
            .Init("Lightning Strike", new State(new ConditionalEffect(ConditionEffectIndex.Invincible), new PlaySound(0), new Decay(400)));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
