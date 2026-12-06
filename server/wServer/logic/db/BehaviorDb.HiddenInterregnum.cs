using System;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using wServer.realm.worlds;
using Stage = wServer.realm.worlds.HiddenInterregnum.Stage;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static Behavior IntScale()
        {
            return new HeroicHealthScale(HeroicHealthScale.DungeonBossShare);
        }

        private static HiddenInterregnum IntWorld(Entity h)
        {
            return h.Owner as HiddenInterregnum;
        }

        private static void IntSetStage(Entity h, Stage stage)
        {
            var w = IntWorld(h);
            if (w != null && w.Fight < stage) w.Fight = stage;
        }

        private static IEnumerableSteps IntStyles(int first, params string[] styles)
        {
            return new IEnumerableSteps(styles.Select((s, i) => new IntStep(first + 200 * i, (h, t) => Interregnum.Style(h, s, t))));
        }

        private static readonly string[] IntOpen = { "SetAlt1", "SetAlt2", "SetAlt3", "SetAlt4", "SetAlt5" };
        private static readonly string[] IntClose = { "SetAlt4", "SetAlt3", "SetAlt2", "SetAlt1" };

        private static System.Collections.Generic.IEnumerable<IntStep> IntCloseAndGo(int first)
        {
            foreach (var s in IntStyles(first, IntClose)) yield return s;
            yield return new IntStep(first + 800, (h, t) =>
            {
                Interregnum.Style(h, "SetAlt2", t);
                if (h.Owner != null) h.Owner.LeaveWorld(h);
            });
        }

        private static IntEvery IntFinaleRings(int first)
        {
            return new IntEvery(first, 1400, new[] { 1 }, (h, t, k) => Interregnum.Volley(h, t, 1, 10, 36, 295 + 25 * k, aimed: false));
        }

        private static readonly string[] IntWandererHelpers =
        {
            "Motmg Wanderer Portal", "Motmg Wanderer Shadow Portal", "Motmg Wanderer Shadow", "Motmg Wanderer Sword",
            "Motmg Finale Wanderer Portal 1", "Motmg Finale Wanderer Portal 2", "Motmg Finale Wanderer Portal 3", "Motmg Finale Wanderer Portal 4"
        };

        private static void IntClearHelpers(Entity h)
        {
            foreach (var id in IntWandererHelpers)
                foreach (var e in Interregnum.Alive(h, id)) h.Owner.LeaveWorld(e);
        }

        private static void IntDaggers(Entity h, RealmTime t)
        {
            foreach (var id in new[] { 26, 28, 29 })
                for (int i = 0; i < 6; i++) Interregnum.Volley(h, t, id, 1, 0, Interregnum.Rand.NextDouble() * 360);
        }

        private static readonly double[][] DodgeFan =
        {
            new double[] { 180 }, new double[] { 180 }, new[] { 158.2, 201.8 }, new[] { 170.5, 189.5 }, new[] { 168.7, 191.3 },
            new[] { 171.9, 188.1 }, new[] { 172.9, 187.1 }, new[] { 173.7, 186.3 }, new[] { 174.3, 185.7 }, new[] { 174.8, 185.2 },
            new[] { 175.2, 184.8 }, new[] { 175.6, 184.4 }, new double[] { 180 }
        };

        private static void IntDodgeFan(Entity h, RealmTime t, int firstId, int crossId)
        {
            for (int i = 0; i < DodgeFan.Length; i++)
                foreach (var a in DodgeFan[i]) Interregnum.Volley(h, t, firstId + i, 4, 90, a, aimed: false);
            foreach (var deg in new[] { 45, 90, 0, 315, 135, 180, 270, 225 })
            {
                double r = deg * Math.PI / 180;
                Interregnum.Volley(h, t, crossId, 4, 90, 225,
                    new Position { X = h.X + (float)Math.Cos(r), Y = h.Y + (float)Math.Sin(r) }, aimed: false);
            }
        }

        private static readonly double[][] SwordsA =
        {
            new double[] { 5, 0 }, new double[] { 5, 120 }, new double[] { 5, 240 }, new double[] { 11, 0 }, new double[] { 11, 120 },
            new double[] { 11, 240 }, new double[] { 11, 60 }, new double[] { 11, 180 }, new double[] { 11, 300 }
        };
        private static readonly double[][] SwordsB =
        {
            new double[] { 8, 0 }, new double[] { 8, 72 }, new double[] { 8, 288 }, new double[] { 8, 144 }, new double[] { 8, 216 }
        };

        private static void IntThrowSwords(Entity h, double[][] layout)
        {
            foreach (var s in layout)
            {
                double a = s[1] * Math.PI / 180;
                var at = Interregnum.At(h, s[0] * Math.Cos(a), s[0] * Math.Sin(a));
                Interregnum.ThrowObject(h, at, "Wanderer Sword Mids Blockers Fast", 1600);
                h.Owner.Timers.Add(new WorldTimer(1660, (w, t) =>
                {
                    if (w.Players != null && h.Owner == w) Interregnum.SpawnAt(h, "Motmg Wanderer Sword", at.X, at.Y);
                }));
            }
        }

        private static System.Collections.Generic.IEnumerable<IntStep> IntQuiet(int first, int count)
        {
            return IntStep.Every(first, 1000, count, (h, t, k) => Interregnum.QuietRing(h));
        }

        private static System.Collections.Generic.IEnumerable<IntStep> IntCond(int ms, ConditionEffectIndex effect, bool on)
        {
            return IntStep.At(ms, (h, t) => Interregnum.SetCond(h, effect, on));
        }

        private static Entity IntSpawnSwitch(Entity h, string id, double dx, double dy, string state)
        {
            var e = Interregnum.Spawn(h, id, dx, dy);
            if (e != null) Interregnum.SwitchFresh(e, state);
            return e;
        }

        private const string IntHealed = "IntWandererHealed";

        private static readonly int[] IntDodgeIds = Enumerable.Range(40, 26).Concat(new[] { 0, 66, 67, 73, 75 }).ToArray();

        private _ HiddenInterregnumFight = () => Behav()
            .Init("INT Merc Spawner D",
                new State(
                    new State("wait",
                        new IntWhen(h => h.Owner.Players.Count > 0, "warm")
                        ),
                    new State("warm",
                        new TimedTransition(3700, "open")
                        ),
                    new State("open",
                        new IntTimeline(0, null,
                            IntStyles(0, IntOpen),
                            IntStep.At(1630, (h, t) =>
                            {
                                var c = Interregnum.Centre(h);
                                Interregnum.SpawnMerc(h, "INT Merc D", c.X, c.Y, t);
                                IntSetStage(h, Stage.Ozuchi);
                            }),
                            IntStyles(1830, ""),
                            IntStyles(3040, "SetAlt5", "SetAlt4", "SetAlt3", "SetAlt2", "SetAlt1", "")
                            ),
                        new IntWhen(h => IntWorld(h) != null && IntWorld(h).Fight == Stage.MercsDown && !Interregnum.Alive(h, "INT Merc D").Any(), "wanderer")
                        ),
                    new State("wanderer",
                        new IntTimeline(0, null,
                            IntStyles(200, IntOpen),
                            IntStep.At(800, (h, t) => Interregnum.Flash(h, 0.2f, 7)),
                            IntStep.At(3810, (h, t) =>
                            {
                                Interregnum.Spawn(h, "MOTMG Wanderer Boss Hard", 0, 0);
                                IntSetStage(h, Stage.Wanderer);
                            }),
                            IntStyles(6220, "SetAlt4", "SetAlt3", "SetAlt2", "SetAlt1", "")
                            )
                        )
                    )
            )

            .Init("INT Merc D",
                new State(
                    IntScale(),
                    new State("intro",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new IntTimeline(0, null,
                            IntStep.At(2810, (h, t) => Interregnum.Say(h, "You've arrived, have you finally decided to accept your fate and end Oryx's tyranny?", 10)),
                            IntStyles(3010, ""),
                            IntStep.At(9020, (h, t) => Interregnum.Say(h, "Are you so blinded by selflishness that you can not see the bigger picture? We will be vindicated!", 10)),
                            IntStep.At(15030, (h, t) => Interregnum.Say(h, "ENOUGH! I will cut you down where you stand.", 10))
                            ),
                        new TimedTransition(28060, "attack")
                        ),
                    new State("attack",
                        new IntTimeline(0, null, IntStyles(200, "Attack")),
                        new IntEvery(0, 2000, new[] { 25 }, (h, t, k) => Interregnum.Volley(h, t, 25, 9, 30, 330, aimed: false)),
                        new IntEvery(0, 200, new[] { 47 }, (h, t, k) => Interregnum.Volley(h, t, 47, 2, 180, 180, aimed: false)),
                        new IntTimeline(0, new[] { 35, 36, 37, 41, 42, 43, 44, 45, 46, 48, 49, 50 },
                            IntStep.Every(2000, 200, 6, (h, t, k) =>
                            {
                                foreach (var id in new[] { 35, 36, 49, 50, 41, 42, 43, 44, 45, 46 }) Interregnum.Volley(h, t, id, 2, 180, 0, aimed: false);
                            }),
                            IntStep.Every(2200, 200, 4, (h, t, k) =>
                            {
                                foreach (var id in new[] { 37, 48 }) Interregnum.Volley(h, t, id, 2, 180, 0, aimed: false);
                            }),
                            IntStep.Every(4000, 200, 6, (h, t, k) =>
                            {
                                foreach (var id in new[] { 37, 48, 49, 50, 41, 42, 43, 44, 45, 46 }) Interregnum.Volley(h, t, id, 2, 180, 0, aimed: false);
                            })
                            ),
                        new State("guard",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(5200, "open")
                            ),
                        new State("open",
                            new HpLessTransition(0.66, "called")
                            ),
                        new State("called",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(2010, "izel")
                            )
                        ),
                    new State("izel",
                        new IntTimeline(0, null,
                            IntStep.At(0, (h, t) =>
                            {
                                Interregnum.Spawn(h, "INT Merc Spawner A", 2.5, 0);
                                IntSetStage(h, Stage.Izel);
                            }),
                            IntStyles(200, ""),
                            IntStep.At(4610, (h, t) => Interregnum.SetShare(h, 0.66))
                            ),
                        new IntEvery(4410, 2200, new[] { 38 }, (h, t, k) => Interregnum.Volley(h, t, 38, 8, 15, 82.5 + 45 * k, aimed: false)),
                        new IntGuard(ConditionEffectIndex.Invulnerable, h => IntWorld(h) == null || !IntWorld(h).IzelDown),
                        new IntWhen(h => IntWorld(h) != null && IntWorld(h).IzelDown && Interregnum.HpShare(h) < 0.33, "rotation")
                        ),
                    new State("rotation",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new IntTimeline(0, null,
                            IntStep.At(0, (h, t) =>
                            {
                                Interregnum.SetShare(h, 0.33);
                                Interregnum.Spawn(h, "INT Merc Spawner B", 12, 0);
                                Interregnum.Spawn(h, "INT Merc Spawner C", -12, 0);
                                IntSetStage(h, Stage.RammNefret);
                            })
                            ),
                        new IntMoveTo(0, 12, 5, 200),
                        new IntRotationSpin(40, 6630, 9040),
                        new IntStageTransition(Stage.Finale, "finale")
                        ),
                    new State("finale",
                        new IntMoveTo(0, 0, 5, 400),
                        new IntTimeline(0, null,
                            IntStep.At(1810, (h, t) =>
                            {
                                Interregnum.Flash(h, 0.2f, 7);
                                Interregnum.Throw(h, Interregnum.At(h, 8, 0), 0xFFC600, 1600);
                                Interregnum.Throw(h, Interregnum.At(h, -8, 0), 0xFFC600, 1600);
                            }),
                            IntStep.At(3420, (h, t) =>
                            {
                                Interregnum.Spawn(h, "INT Finale Portal Outer", -8, 0);
                                Interregnum.Spawn(h, "INT Finale Portal Outer", 8, 0);
                            }),
                            IntStep.At(4030, (h, t) => Interregnum.SetShare(h, 0.5))
                            ),
                        new IntGuard(ConditionEffectIndex.Invulnerable, h => IntWorld(h) == null || IntWorld(h).FinaleDown.Count < 3),
                        new IntWhen(h => IntWorld(h) != null && IntWorld(h).FinaleDown.Count >= 3 && (h as realm.entities.Enemy).HP <= 1, "despawn")
                        ),
                    new State("despawn",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new IntTimeline(0, null, IntStep.At(0, (h, t) =>
                        {
                            Interregnum.Style(h, "DespawnAnim", t);
                            IntSetStage(h, Stage.MercsDown);
                        })),
                        new TimedTransition(5630, "die")
                        ),
                    new State("die", new Suicide())
                    ),
                IntMercLoot("Vindication Star")
            )

            .Init("INT Merc Spawner A",
                new State(
                    new IntTimeline(0, null,
                        IntStyles(200, IntOpen),
                        IntStep.At(1810, (h, t) => Interregnum.SpawnMerc(h, "INT Merc A", h.X, h.Y, t)),
                        IntStyles(2000, ""),
                        IntStyles(3210, "SetAlt5", "SetAlt4", "SetAlt3", "SetAlt2", "SetAlt1"),
                        IntStep.At(4210, (h, t) =>
                        {
                            Interregnum.Style(h, "SetAlt2", t);
                            if (h.Owner != null) h.Owner.LeaveWorld(h);
                        })
                        )
                    )
            )

            .Init("INT Merc A",
                new State(
                    IntScale(),
                    new State("spawn",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3200, "fight")
                        ),
                    new State("fight",
                        new IzelCircle(),
                        new IntTimeline(0, null, IntStep.At(200, (h, t) =>
                        {
                            Interregnum.Style(h, "", t);
                            if (!Interregnum.Alive(h, "INT Left Anchor").Any()) Interregnum.Spawn(h, "INT Left Anchor", 0, 12);
                            if (!Interregnum.Alive(h, "INT Right Anchor").Any()) Interregnum.Spawn(h, "INT Right Anchor", 0, -12);
                        })),
                        new State("pre",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(200, "lightning")
                            ),
                        new State("lightning",
                            new IzelLightning(),
                            new State("open",
                                new HpLessTransition(0.30, "held")
                                ),
                            new State("held",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new IntTimeline(0, null, IntStep.At(0, (h, t) => { if (IntWorld(h) != null) IntWorld(h).IzelDown = true; }))
                                )
                            ),
                        new IntStageTransition(Stage.RammNefret, "rotation")
                        ),
                    new State("rotation",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new IntTimeline(0, null, IntStep.At(0, (h, t) => Interregnum.SetShare(h, 0.30))),
                        new IntMoveTo(0, -12, 5, 200),
                        new IntRotationSpin(5, 6630, 9040),
                        new IntStageTransition(Stage.Finale, "finale")
                        ),
                    IntFinaleState("A", 0, -8, 0, 4030, 7430, 8230),
                    IntDespawn()
                    ),
                IntMercLoot("Scepter of MotMG", "Vindication Sheath")
            )

            .Init("INT Merc Spawner B", IntSpinner("INT Merc B"))
            .Init("INT Merc Spawner C", IntSpinner("INT Merc C"))

            .Init("INT Merc B",
                new State(
                    IntScale(),
                    new State("fight",
                        new IntTimeline(0, null,
                            IntStyles(3620, ""),
                            IntStyles(5020, "SpinAttack")
                            ),
                        new IntEvery(3420, 1000, null, (h, t, k) =>
                            Interregnum.Aoe(h, new Position { X = h.X, Y = h.Y }, 1f, 100, ConditionEffectIndex.Nothing, 0, 0xFF0000, true)),
                        new IntMoveTo(0, 0, 10, 3820),
                        new IntGuard(ConditionEffectIndex.Invulnerable, h => IntWorld(h) == null || !IntWorld(h).NefretDown),
                        new State("warm",
                            new TimedTransition(4820, "bombs")
                            ),
                        new State("bombs",
                            new RammBombs()
                            ),
                        new IntWhen(h => IntWorld(h) != null && IntWorld(h).NefretDown && Interregnum.HpShare(h) < 0.30, "finale")
                        ),
                    IntFinaleState("B", -5, 6, 1, 3820, 7230, 8030, true, true),
                    IntDespawn()
                    ),
                IntMercLoot("Poison of MotMG", "Vindication Prism")
            )

            .Init("INT Merc C",
                new State(
                    IntScale(),
                    new State("fight",
                        new IntTimeline(0, null,
                            IntStyles(4820, "")
                            ),
                        new IntEvery(4620, 200, new[] { 3 }, (h, t, k) => Interregnum.Volley(h, t, 3, 2, 180, 105 + 15 * k, aimed: false)),
                        new IntOrbit(6, 5, 1, 5020),
                        new State("guard",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new TimedTransition(4820, "open")
                            ),
                        new State("open",
                            new HpLessTransition(0.30, "held")
                            ),
                        new State("held",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new IntTimeline(0, null, IntStep.At(0, (h, t) => { if (IntWorld(h) != null) IntWorld(h).NefretDown = true; }))
                            ),
                        new IntStageTransition(Stage.Finale, "finale")
                        ),
                    IntFinaleState("C", 5, 6, 2, 4030, 7430, 8230),
                    IntDespawn()
                    ),
                IntMercLoot("Vindication Orb")
            )

            .Init("INT Finale Portal Outer",
                new State(
                    new State("live",
                        new IntTimeline(0, null, IntStyles(200, IntOpen)),
                        new IntEvery(1210, 3610, new[] { 0 }, (h, t, k) => Interregnum.Volley(h, t, 0, 11, 360.0 / 11, Interregnum.Rand.NextDouble() * 360, aimed: false)),
                        new IntOrbit(0.65, 2, 1, 1610, new Position { X = -0.42f, Y = 0 }),
                        new IntStageTransition(Stage.MercsDown, "close")
                        ),
                    new State("close",
                        new IntTimeline(0, null, IntCloseAndGo(200))
                        )
                    )
            )

            .Init("INT Lightning Beam 2",
                new State(
                    new IntTimeline(0, null,
                        IntStep.At(1, (h, t) => Interregnum.Effect(h, EffectType.CircleTelegraph, 1.0f, 0.7f)),
                        IntStep.At(1000, (h, t) => Interregnum.SpawnAt(h, "INT Lightning Beam Strike 2", h.X, h.Y)),
                        IntStep.At(1200, (h, t) => { if (h.Owner != null) h.Owner.LeaveWorld(h); })
                        )
                    )
            )
            .Init("INT Lightning Beam Strike 2",
                new State(
                    new IntTimeline(0, null,
                        IntStep.At(1, (h, t) => Interregnum.Effect(h, EffectType.HolyBeam, 1.0f, 0)),
                        IntStep.At(200, (h, t) => Interregnum.Aoe(h, new Position { X = h.X, Y = h.Y }, 1.4f, 150, ConditionEffectIndex.Slowed, 4000, 0xFFFF00, true)),
                        IntStep.At(400, (h, t) => { if (h.Owner != null) h.Owner.LeaveWorld(h); })
                        )
                    )
            )

            .Init("MOTMG Wanderer Boss Hard",
                new State(
                    IntScale(),
                    new State("arrive",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new IntTimeline(0, null,
                            IntStep.At(4010, (h, t) => Interregnum.Say(h, "So you wish to stop us? Why?", 3)),
                            IntStep.At(6430, (h, t) => Interregnum.Say(h, "Do we not share the same goals?", 3)),
                            IntStep.At(8830, (h, t) => Interregnum.Say(h, "No matter, I will not let you get in our way!", 3))
                            ),
                        new TimedTransition(10440, "dodge")
                        ),
                    new State("cycle",
                        new IntWhen(h => (h as realm.entities.Enemy).HP <= 1, "beaten"),
                        new State("dodge",
                            new IntMoveTo(0, 0, 10),
                            new IntTimeline(0, IntDodgeIds,
                                IntStep.At(0, (h, t) =>
                                {
                                    Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, true);
                                    Interregnum.Say(h, "Dodge this!", 10);
                                    Interregnum.Flash(h, 0.2f, 20);
                                }),
                                IntQuiet(4210, 10),
                                IntStep.Every(4210, 2400, 5, (h, t, k) => Interregnum.Volley(h, t, 73, 4, 90, 202.5 + 22.5 * k, aimed: false)),
                                IntStep.Every(4210, 800, 13, (h, t, k) =>
                                {
                                    int j = k / 2;
                                    Interregnum.Volley(h, t, 66, 4, 90, k % 2 == 0 ? 232 + 17 * j : 225 - 25 * j, aimed: false);
                                    Interregnum.Volley(h, t, 67, 4, 90, k % 2 == 0 ? 213 - 17 * j : 220 + 25 * j, aimed: false);
                                }),
                                IntStep.At(4410, (h, t) => IntDodgeFan(h, t, 53, 75)),
                                IntStep.At(7820, (h, t) => IntDodgeFan(h, t, 40, 0)),
                                IntCond(8420, ConditionEffectIndex.Invulnerable, false),
                                IntCond(14030, ConditionEffectIndex.Invulnerable, true)
                                ),
                            new TimedTransition(15830, "talk2")
                            ),
                        new State("talk2",
                            new IntTimeline(0, null,
                                IntStep.At(0, (h, t) => Interregnum.Say(h, "I have been watching you, you heroes have repeatedly done the impossible, you have felled the Mad God countless times.", 3)),
                                IntStep.At(2410, (h, t) => Interregnum.Say(h, "But what has any of it achieved?", 3)),
                                IntStep.At(4830, (h, t) => Interregnum.Say(h, "He always returns...", 3))
                                ),
                            new TimedTransition(7430, "ram")
                            ),
                        new State("ram",
                            new IntMoveTo(0, 0, 10),
                            new IntTimeline(0, new[] { 26, 28, 29 },
                                IntStep.At(0, (h, t) => Interregnum.Say(h, "Ram Through!", 10)),
                                IntQuiet(0, 19),
                                IntStep.At(2410, (h, t) =>
                                {
                                    foreach (var d in new[] { -1, 1 })
                                        foreach (var e in new[] { -1, 1 }) IntSpawnSwitch(h, "Motmg Wanderer Shadow Portal", 9.19 * d, 9.19 * e, "ram");
                                }),
                                IntStep.At(2610, (h, t) => Interregnum.Flash(h, 0.4f, 3)),
                                IntStep.Every(3810, 600, 5, (h, t, k) => IntDaggers(h, t)),
                                IntCond(4010, ConditionEffectIndex.Invulnerable, false),
                                IntCond(4010, ConditionEffectIndex.Armored, true),
                                IntCond(6810, ConditionEffectIndex.Armored, false),
                                IntCond(6810, ConditionEffectIndex.Invulnerable, true),
                                IntCond(8820, ConditionEffectIndex.Invulnerable, false),
                                IntCond(13830, ConditionEffectIndex.Invulnerable, true),
                                IntStep.Every(15840, 600, 5, (h, t, k) => IntDaggers(h, t)),
                                IntCond(16040, ConditionEffectIndex.Invulnerable, false),
                                IntCond(16040, ConditionEffectIndex.Armored, true),
                                IntCond(18840, ConditionEffectIndex.Armored, false),
                                IntCond(18840, ConditionEffectIndex.Invulnerable, true)
                                ),
                            new State("ramWait",
                                new TimedTransition(7020, "ramCharge")
                                ),
                            new State("ramCharge",
                                new WandererCharge(),
                                new TimedTransition(6810, "ramBack")
                                ),
                            new State("ramBack",
                                new IntMoveTo(0, 0, 10)
                                ),
                            new TimedTransition(20850, "talk3")
                            ),
                        new State("talk3",
                            new IntTimeline(0, null,
                                IntStep.At(0, (h, t) => Interregnum.Say(h, "You are all merely an inconvenience to him.", 3)),
                                IntStep.At(2400, (h, t) => Interregnum.Say(h, "You can never truly defeat him, and no matter how legendary your heroes are, they all eventually find their end.", 3)),
                                IntStep.At(4880, (h, t) => Interregnum.Say(h, "I have seen it, again and again.", 3)),
                                IntStep.At(7280, (h, t) => Interregnum.Say(h, "I am not willing to witness it any longer.", 3))
                                ),
                            new TimedTransition(8680, "flurry")
                            ),
                        new State("flurry",
                            new IntMoveTo(0, 0, 10),
                            new IntTimeline(0, new[] { 1, 2, 33 },
                                IntStep.At(0, (h, t) =>
                                {
                                    Interregnum.Say(h, "Sword Flurry!", 10);
                                    Interregnum.Flash(h, 0.2f, 20);
                                }),
                                IntStep.At(2400, (h, t) =>
                                {
                                    IntSpawnSwitch(h, "Motmg Wanderer Portal", 0, 12.5, "flurry");
                                    IntSpawnSwitch(h, "Motmg Wanderer Portal", -12.5, 0, "flurry");
                                    IntSpawnSwitch(h, "Motmg Wanderer Portal", 0, -12.5, "flurry");
                                    IntSpawnSwitch(h, "Motmg Wanderer Portal", 12.5, 0, "flurry");
                                }),
                                IntQuiet(2400, 13),
                                IntStep.Every(3610, 200, 56, (h, t, k) => Interregnum.Volley(h, t, 2, 3, 120, 245 + 5 * k, aimed: false)),
                                IntStep.Every(3810, 600, 6, (h, t, k) => Interregnum.Volley(h, t, 1, 3, 120, 300, aimed: false)),
                                IntStep.Every(11440, 600, 6, (h, t, k) => Interregnum.Volley(h, t, 1, 3, 120, 300, aimed: false)),
                                IntStep.Every(4610, 1810, 6, (h, t, k) => Interregnum.Volley(h, t, 33, 10, 36, 185 + 5 * k, aimed: false)),
                                IntCond(6820, ConditionEffectIndex.Invulnerable, false),
                                IntCond(14850, ConditionEffectIndex.Invulnerable, true)
                                ),
                            new TimedTransition(16650, "talk4")
                            ),
                        new State("talk4",
                            new IntTimeline(0, null,
                                IntStep.At(0, (h, t) => Interregnum.Say(h, "What do you not understand, do you truly believe this endless cycle will result in your victory?", 3)),
                                IntStep.At(3620, (h, t) => Interregnum.Say(h, "Can you not see that this is the only way?", 3))
                                ),
                            new TimedTransition(9050, "shade")
                            ),
                        new State("shade",
                            new IntMoveTo(0, 0, 10),
                            new IntTimeline(0, new[] { 9 },
                                IntStep.At(0, (h, t) => Interregnum.Say(h, "Shadestep!", 10)),
                                IntStep.At(2410, (h, t) =>
                                {
                                    IntSpawnSwitch(h, "Motmg Wanderer Shadow Portal", 0, 14, "shade");
                                    IntSpawnSwitch(h, "Motmg Wanderer Shadow Portal", -14, 0, "shade");
                                    IntSpawnSwitch(h, "Motmg Wanderer Shadow Portal", 0, -14, "shade");
                                    IntSpawnSwitch(h, "Motmg Wanderer Shadow Portal", 14, 0, "shade");
                                    IntSpawnSwitch(h, "Motmg Wanderer Portal", -10.61, 9.61, "shade");
                                    IntSpawnSwitch(h, "Motmg Wanderer Portal", -10.61, -9.61, "shade");
                                    IntSpawnSwitch(h, "Motmg Wanderer Portal", 9.61, -10.61, "shade");
                                    IntSpawnSwitch(h, "Motmg Wanderer Portal", 9.61, 10.61, "shade");
                                }),
                                IntStep.At(2610, (h, t) => Interregnum.Flash(h, 0.4f, 3)),
                                IntQuiet(3610, 10),
                                IntStep.Every(3610, 800, 5, (h, t, k) => IntShadeFan(h, t, 3 + 2 * k)),
                                IntStep.Every(8620, 800, 5, (h, t, k) => IntShadeFan(h, t, 3 + 2 * k)),
                                IntCond(3810, ConditionEffectIndex.Invulnerable, false),
                                IntCond(3810, ConditionEffectIndex.Armored, true),
                                IntCond(13300, ConditionEffectIndex.Armored, false),
                                IntCond(13300, ConditionEffectIndex.Invulnerable, true),
                                IntStep.At(13400, (h, t) => IntClearHelpers(h))
                                ),
                            new State("shadeWait",
                                new TimedTransition(4010, "shadeWalk")
                                ),
                            new State("shadeWalk",
                                new WandererStalk(),
                                new TimedTransition(9200, "shadeBack")
                                ),
                            new State("shadeBack",
                                new IntMoveTo(0, 0, 10)
                                ),
                            new TimedTransition(13500, "dodge")
                            )
                        ),
                    new State("beaten",
                        new IntMoveTo(0, 0, 10),
                        new IntTimeline(0, null,
                            IntStep.At(0, (h, t) =>
                            {
                                Interregnum.SetCond(h, ConditionEffectIndex.Armored, false);
                                Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, false);
                            }),
                            IntStep.At(200, (h, t) => Interregnum.Say(h, "You are stronger than I, more determined than I.", 3)),
                            IntStep.At(1000, (h, t) => IntClearHelpers(h)),
                            IntStep.At(2810, (h, t) => Interregnum.Say(h, "Perhaps you will find a way to free the realm yourselves...", 3)),
                            IntStep.At(5810, (h, t) => Interregnum.Say(h, "No...", 3)),
                            IntStep.At(8620, (h, t) => Interregnum.Say(h, "I have countless others depending on my success.", 3))
                            ),
                        new TimedTransition(11020, "finale")
                        ),
                    new State("finale",
                        new IntWhen(h => h.StateStorage.ContainsKey(IntHealed) && (h as realm.entities.Enemy).HP <= 1, "dying"),
                        new IntTimeline(0, null,
                            IntStep.At(0, (h, t) => Interregnum.Say(h, "I will not let you take this from us!", 3)),
                            IntStep.At(1010, (h, t) =>
                            {
                                Interregnum.SetShare(h, 1);
                                Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, true);
                                h.StateStorage[IntHealed] = true;
                            }),
                            IntStep.At(5030, (h, t) =>
                            {
                                for (int i = 0; i < 4; i++)
                                {
                                    double a = i * Math.PI / 2, b = a + Math.PI / 4;
                                    IntSpawnSwitch(h, "Motmg Finale Wanderer Portal 1", 3 * Math.Cos(a), 3 * Math.Sin(a), "ring");
                                    IntSpawnSwitch(h, "Motmg Finale Wanderer Portal 4", 12 * Math.Cos(b), 12 * Math.Sin(b), "ring");
                                }
                            }),
                            IntStep.At(9040, (h, t) => IntThrowSwords(h, SwordsA)),
                            IntQuiet(9040, 5),
                            IntCond(9240, ConditionEffectIndex.Invulnerable, false),
                            IntStep.At(13310, (h, t) =>
                            {
                                for (int i = 0; i < 4; i++)
                                {
                                    double b = i * Math.PI / 2 + Math.PI / 4;
                                    IntSpawnSwitch(h, "Motmg Finale Wanderer Portal 2", 6 * Math.Cos(b), 6 * Math.Sin(b), "ring");
                                }
                            }),
                            IntCond(13510, ConditionEffectIndex.Invulnerable, true),
                            IntStep.At(22730, (h, t) =>
                            {
                                for (int i = 0; i < 4; i++)
                                {
                                    double a = i * Math.PI / 2;
                                    IntSpawnSwitch(h, "Motmg Finale Wanderer Portal 3", 9 * Math.Cos(a), 9 * Math.Sin(a), "ring");
                                }
                            })
                            ),
                        new State("finaleStart",
                            new TimedTransition(17310, "finaleLoop")
                            ),
                        new State("finaleLoop",
                            new IntTimeline(19460, new[] { 2 },
                                IntStep.At(0, (h, t) => IntThrowSwords(h, SwordsA)),
                                IntQuiet(0, 6),
                                IntCond(210, ConditionEffectIndex.Invulnerable, false),
                                IntStep.At(5020, (h, t) => IntThrowSwords(h, SwordsB)),
                                IntCond(5620, ConditionEffectIndex.Invulnerable, true),
                                IntQuiet(9420, 7),
                                IntCond(9620, ConditionEffectIndex.Invulnerable, false),
                                IntStep.At(10630, (h, t) => IntThrowSwords(h, SwordsA)),
                                IntStep.Every(15440, 200, 20, (h, t, k) => Interregnum.Volley(h, t, 2, 3, 120, 245 + 5 * k, aimed: false)),
                                IntCond(15640, ConditionEffectIndex.Invulnerable, true)
                                )
                            )
                        ),
                    new State("dying",
                        new IntTimeline(0, null, IntStep.At(0, (h, t) =>
                        {
                            IntSetStage(h, Stage.Done);
                            Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, true);
                        })),
                        new TimedTransition(400, "dead")
                        ),
                    new State("dead",
                        new IntTimeline(0, null, IntStep.At(0, (h, t) =>
                        {
                            IntClearHelpers(h);
                            Interregnum.SpawnAt(h, "Realm Portal", h.X, h.Y);
                        })),
                        new Suicide()
                        )
                    ),
                new Threshold(0.0001,
                    new ItemLoot("Adventurer's Belt", 0.01),
                    new ItemLoot("Backpack", 0.005),
                    new TierLoot(10, ItemType.Weapon, 0.1),
                    new TierLoot(11, ItemType.Weapon, 0.08),
                    new TierLoot(12, ItemType.Weapon, 0.05),
                    new TierLoot(5, ItemType.Ability, 0.1),
                    new TierLoot(6, ItemType.Ability, 0.05),
                    new TierLoot(11, ItemType.Armor, 0.1),
                    new TierLoot(12, ItemType.Armor, 0.05),
                    new TierLoot(6, ItemType.Ring, 0.05),
                    new ItemLoot("Wine Cellar Incantation", 0.01),
                    new ItemLoot("Greater Potion of Attack", 0.1),
                    new ItemLoot("Greater Potion of Defense", 0.1),
                    new ItemLoot("Greater Potion of Speed", 0.1),
                    new ItemLoot("Greater Potion of Dexterity", 0.1),
                    new ItemLoot("Greater Potion of Vitality", 0.1),
                    new ItemLoot("Greater Potion of Wisdom", 0.1),
                    new ItemLoot("Lucky Clover", 0.02),
                    new ItemLoot("Grapes of Wrath", 0.05),
                    new ItemLoot("Chocolate Cream Sandwich Cookie", 0.05),
                    new TierLoot(13, ItemType.Weapon, 0.02),
                    new TierLoot(13, ItemType.Armor, 0.02),
                    new ItemLoot("Interregnum Quiver", 0.004),
                    new ItemLoot("Interregnum Morning Star", 0.004),
                    new ItemLoot("Interregnum Blades", 0.004),
                    new ItemLoot("Interregnum Tachi", 0.004),
                    new ItemLoot("Interregnum Flail", 0.004),
                    new ItemLoot("Interregnum Longbow", 0.004),
                    new ItemLoot("Interregnum Spellblade", 0.004),
                    new ItemLoot("Light Syndicate Attire", 0.004),
                    new ItemLoot("Interregnum Ring 1", 0.004),
                    new ItemLoot("Interregnum Ring 2", 0.004),
                    new ItemLoot("Interregnum Ring 3", 0.004)
                )
            )

            .Init("Motmg Wanderer Shadow Portal",
                new State(
                    new State("idle"),
                    new State("ram",
                        new IntTimeline(0, null,
                            IntStyles(2200, IntOpen),
                            IntStep.Every(3000, 5015, 3, (h, t, k) =>
                            {
                                var s = Interregnum.SpawnAt(h, "Motmg Wanderer Shadow", h.X, h.Y);
                                if (s != null) Interregnum.SwitchFresh(s, "dash");
                            }),
                            IntCloseAndGo(16830)
                            )
                        ),
                    new State("shade",
                        new State("shadeWait", new TimedTransition(2200, "shadeLoop")),
                        new State("shadeLoop",
                            new IntTimeline(5020, null,
                                IntStyles(0, IntOpen),
                                IntStep.At(810, (h, t) =>
                                {
                                    var s = Interregnum.SpawnAt(h, "Motmg Wanderer Shadow", h.X, h.Y);
                                    double a = Interregnum.Polar(h);
                                    if (s != null) Interregnum.SwitchFresh(s, Math.Cos(a * Math.PI / 180) > 0.5 || Math.Sin(a * Math.PI / 180) < -0.5 ? "fan" : "fanLong");
                                }),
                                IntStyles(1610, "SetAlt4", "SetAlt3", "SetAlt2", "SetAlt1", "")
                                )
                            )
                        )
                    )
            )
            .Init("Motmg Wanderer Shadow",
                new State(
                    new State("idle"),
                    new State("dash", new ShadowDash()),
                    new State("fan", new ShadowFan(800)),
                    new State("fanLong", new ShadowFan(1000))
                    )
            )
            .Init("Motmg Wanderer Portal",
                new State(
                    new State("idle"),
                    new State("flurry",
                        new IntTimeline(0, null, IntStyles(200, IntOpen), IntCloseAndGo(12650)),
                        new State("flurryWait", new TimedTransition(1410, "flurrySpin")),
                        new State("flurrySpin",
                            new IntOrbit(12.5, 4, -1),
                            new IntTimeline(0, new[] { 2 },
                                IntStep.Every(0, 400, 28, (h, t, k) => Interregnum.VolleyHere(h, t, 2, 5, 15, Interregnum.Polar(h) - 30))),
                            new PortalArrows(0, 10840),
                            new TimedTransition(10850, "flurryStill")
                            ),
                        new State("flurryStill")
                        ),
                    new State("shade",
                        new IntTimeline(0, new[] { 0 },
                            IntStyles(200, IntOpen),
                            IntStep.Every(1400, 1200, 20, (h, t, k) => Interregnum.Volley(h, t, 0, 16, 22.5, 275 + 5 * k, aimed: false)))
                        )
                    )
            )
            .Init("Motmg Finale Wanderer Portal 1", IntFinaleRing(3, -1, 2000, 225, true))
            .Init("Motmg Finale Wanderer Portal 2", IntFinaleRing(6, 1, 2000, 270, false))
            .Init("Motmg Finale Wanderer Portal 3", IntFinaleRing(9, -1, 2000, 270, false))
            .Init("Motmg Finale Wanderer Portal 4", IntFinaleRing(12, 1, 3010, 225, false))
            .Init("Motmg Wanderer Sword", new State(new WandererSwordLanded()));

        private static State IntFinaleRing(double radius, int dir, int firstMs, double start, bool atMiddle)
        {
            return new State(
                new State("idle"),
                new State("ring",
                    new IntTimeline(0, null, IntStyles(200, IntOpen)),
                    new IntOrbit(radius, 4, dir, 1400),
                    new FinaleRingShots(firstMs, start, atMiddle)
                    )
                );
        }

        private static void IntShadeFan(Entity h, RealmTime t, int count)
        {
            var p = Interregnum.NearestPlayer(h);
            double aim = p != null ? Interregnum.AngleTo(h, p) : 90;
            Interregnum.Volley(h, t, 9, count, 20, aim - 20 * (count - 1) / 2.0);
        }

        private static State IntSpinner(string merc)
        {
            return new State(
                new State("spin",
                    new IntTimeline(0, null,
                        IntStyles(200, IntOpen),
                        IntStep.At(1810, (h, t) => Interregnum.SpawnMerc(h, merc, h.X, h.Y, t))
                        ),
                    new IntRotationSpin(1, 6430, 8820),
                    new IntStageTransition(Stage.Finale, "close")
                    ),
                new State("close",
                    new IntTimeline(0, null, IntCloseAndGo(410))
                    )
                );
        }

        private static State IntFinaleState(string name, double ax, double ay, int slot, int ringMs, int walkMs, int openMs, bool unStyle = false,
            bool bringsFinale = false)
        {
            return new State("finale",
                new IntTimeline(0, null, IntStep.At(0, (h, t) => { if (bringsFinale) IntSetStage(h, Stage.Finale); })),
                new IntMoveTo(ax, ay, 5, 400),
                new IntTimeline(0, null,
                    IntStyles(200, unStyle ? new[] { "" } : new string[0]),
                    IntStep.At(4030, (h, t) => Interregnum.SetShare(h, 0.30))
                    ),
                IntFinaleRings(ringMs),
                new IntAnchorWalk(slot, walkMs),
                new State("finaleGuard",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new TimedTransition(openMs, "finaleOpen")
                    ),
                new State("finaleOpen",
                    new HpLessTransition(0.05, "finaleHeld")
                    ),
                new State("finaleHeld",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new IntTimeline(0, null, IntStep.At(0, (h, t) => { if (IntWorld(h) != null) IntWorld(h).FinaleDown.Add(name); }))
                    ),
                new IntStageTransition(Stage.MercsDown, "despawn")
                );
        }

        private static State IntDespawn()
        {
            return new State(
                new State("despawn",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new IntTimeline(0, null, IntStyles(0, "DespawnAnim")),
                    new TimedTransition(4010, "die")
                    ),
                new State("die", new Suicide())
                );
        }

        private static Threshold IntMercLoot(params string[] own)
        {
            var items = new System.Collections.Generic.List<ILootDef>
            {
                new TierLoot(10, ItemType.Weapon, 0.1),
                new TierLoot(11, ItemType.Weapon, 0.05),
                new TierLoot(12, ItemType.Weapon, 0.025),
                new ItemLoot("Heavy Syndicate Attire", 0.004),
                new ItemLoot("Mystic Syndicate Attire", 0.004),
                new ItemLoot("Light Syndicate Attire", 0.004),
                new ItemLoot("Interregnum Ring 1", 0.003),
                new ItemLoot("Interregnum Ring 2", 0.003),
                new ItemLoot("Interregnum Ring 3", 0.003),
                new ItemLoot("Grapes of Wrath", 0.03),
                new ItemLoot("Chocolate Cream Sandwich Cookie", 0.03),
                new ItemLoot("Adventurer's Belt", 0.005),
                new ItemLoot("Backpack", 0.003),
                new ItemLoot("Lucky Clover", 0.01),
                new ItemLoot("Agents of Oryx Shard x1", 0.06)
            };
            foreach (var id in own) items.Add(new ItemLoot(id, 0.005));
            return new Threshold(0.0001, items.ToArray());
        }
    }

    internal class IEnumerableSteps : System.Collections.Generic.IEnumerable<IntStep>
    {
        private readonly System.Collections.Generic.List<IntStep> steps;

        public IEnumerableSteps(System.Collections.Generic.IEnumerable<IntStep> steps)
        {
            this.steps = steps.ToList();
        }

        public System.Collections.Generic.IEnumerator<IntStep> GetEnumerator() { return steps.GetEnumerator(); }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() { return steps.GetEnumerator(); }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
