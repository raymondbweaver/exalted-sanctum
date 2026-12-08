using System;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using Stage = wServer.realm.worlds.TheMachine.Stage;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static TheMachine MachWorld(Entity h)
        {
            return h.Owner as TheMachine;
        }

        private static void MachSetStage(Entity h, Stage stage)
        {
            var w = MachWorld(h);
            if (w != null && w.Fight < stage) w.Fight = stage;
        }

        private static System.Collections.Generic.IEnumerable<IntStep> MachStyle(int ms, string style)
        {
            return IntStep.At(ms, (h, t) => Interregnum.Style(h, style, t));
        }

        private static System.Collections.Generic.IEnumerable<IntStep> MachCond(int ms, ConditionEffectIndex effect, bool on)
        {
            return IntStep.At(ms, (h, t) => Interregnum.SetCond(h, effect, on));
        }

        private static System.Collections.Generic.IEnumerable<IntStep> MachSay(int ms, string text)
        {
            return IntStep.At(ms, (h, t) => Interregnum.Say(h, text, 3));
        }

        private static readonly Position[] MachCorners = { MachP(48.5f, 32.5f), MachP(32.5f, 16.5f), MachP(16.5f, 32.5f), MachP(32.5f, 48.5f) };
        private static readonly double[] MachCornerFacing = { 180, 90, 0, 270 };

        private static Position MachP(float x, float y)
        {
            return new Position { X = x, Y = y };
        }

        private const string MachCornerKey = "MachCorner", MachLoopKey = "MachLoop";

        private static State MachBreachLoop()
        {
            return new State("breach",
                new IntTimeline(11000, new[] { 0, 1 },
                    IntStep.At(0, (h, t) =>
                    {
                        object n;
                        int loop = h.StateStorage.TryGetValue(MachLoopKey, out n) ? (int)n + 1 : 0;
                        h.StateStorage[MachLoopKey] = loop;
                        Interregnum.Style(h, "", t);
                        Interregnum.SetCond(h, ConditionEffectIndex.Invincible, false);
                        if (loop == 0) Interregnum.SetCond(h, ConditionEffectIndex.Armored, true);
                    }),
                    IntStep.Every(0, 800, 5, (h, t, k) => Interregnum.Volley(h, t, 1, 15, 24, k % 2 == 0 ? 192 : 204)),
                    IntStep.At(2000, (h, t) =>
                    {
                        object n;
                        if (h.StateStorage.TryGetValue(MachLoopKey, out n) && (int)n == 0) Interregnum.SetCond(h, ConditionEffectIndex.Armored, false);
                    }),
                    MachCond(3800, ConditionEffectIndex.Invincible, true),
                    MachStyle(3800, "SetAlt2"),
                    MachStyle(4000, "SetAlt1"),
                    MachStyle(4200, "SetAlt3"),
                    IntStep.At(4400, (h, t) =>
                    {
                        int c = Interregnum.Rand.Next(4);
                        h.StateStorage[MachCornerKey] = c;
                        h.Move(MachCorners[c].X, MachCorners[c].Y);
                        h.UpdateCount++;
                    }),
                    MachStyle(4600, "SetAlt1"),
                    MachStyle(4800, "SetAlt2"),
                    IntStep.Every(5000, 400, 13, (h, t, k) =>
                    {
                        object c;
                        double face = MachCornerFacing[h.StateStorage.TryGetValue(MachCornerKey, out c) ? (int)c : 0];
                        Interregnum.Volley(h, t, 0, 1, 0, face - 77 + 14 * k);
                        Interregnum.Volley(h, t, 0, 1, 0, face + 77 - 14 * k);
                    }),
                    MachStyle(5000, ""),
                    MachCond(5000, ConditionEffectIndex.Invincible, false),
                    MachCond(9800, ConditionEffectIndex.Invincible, true),
                    MachStyle(9800, "SetAlt2"),
                    MachStyle(10000, "SetAlt1"),
                    MachStyle(10200, "SetAlt3"),
                    IntStep.At(10400, (h, t) =>
                    {
                        h.Move(Machine.Centre.X, Machine.Centre.Y);
                        h.UpdateCount++;
                    }),
                    MachStyle(10600, "SetAlt1"),
                    MachStyle(10800, "SetAlt2")
                    ),
                new IntWhen(h => Interregnum.HpShare(h) <= 0.8, "servers1")
                );
        }

        private static State MachServers(string name, double mark, Stage stage, int alt1, int centre, int call, int index, string next)
        {
            return new State(name,
                new IntTimeline(0, null,
                    IntStep.At(0, (h, t) =>
                    {
                        Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, false);
                        Interregnum.SetCond(h, ConditionEffectIndex.Invincible, true);
                        Interregnum.SetShare(h, mark);
                        Interregnum.Style(h, "SetAlt2", t);
                        MachSetStage(h, stage);
                        var w = MachWorld(h);
                        if (w != null) w.FloorBack();
                        MachFirewallsOff(h, t);
                    }),
                    MachStyle(alt1, "SetAlt1"),
                    MachStyle(centre, "SetAlt3"),
                    IntStep.At(centre + 200, (h, t) =>
                    {
                        h.Move(Machine.Centre.X, Machine.Centre.Y);
                        h.UpdateCount++;
                    }),
                    IntStep.At(call, (h, t) => MachCall(h, index, t))
                    ),
                new IntWhen(h => MachWorld(h) != null && MachWorld(h).Group != "" && !MachGroupAlive(h), next, call + 200)
                );
        }

        private static readonly string[][] MachCalls =
        {
            new[] { "USWest", "USNorthWest", "USSouth" }, new[] { "USMidWest", "EUWest", "USEast" }, new[] { "EUEast", "EUNorth" },
            new[] { "Asia", "Australia" }
        };

        internal static readonly System.Collections.Generic.Dictionary<string, string[]> MachGroups =
            new System.Collections.Generic.Dictionary<string, string[]>
        {
            { "USWest", new[] { "USWest", "USWest2", "USWest3" } }, { "USNorthWest", new[] { "USNorthWest", "USSouthWest" } },
            { "USSouth", new[] { "USSouth", "USSouth2", "USSouth3" } }, { "USMidWest", new[] { "USMidWest", "USMidWest2" } },
            { "EUWest", new[] { "EUWest", "EUWest2" } }, { "USEast", new[] { "USEast", "USEast2", "USEast3" } },
            { "EUEast", new[] { "EUEast", "EUSouth", "EUSouthWest" } }, { "EUNorth", new[] { "EUNorth", "EUNorth2" } },
            { "Asia", new[] { "AsiaEast", "AsiaSouthEast" } }, { "Australia", new[] { "Australia" } }
        };

        private static readonly System.Collections.Generic.HashSet<string> MachLateCall = new System.Collections.Generic.HashSet<string>
        {
            "USWest", "USWest2", "USWest3", "USMidWest", "USMidWest2", "USSouth3", "EUWest", "EUNorth2", "EUSouthWest"
        };

        private static void MachCall(Entity h, int index, RealmTime t)
        {
            var w = MachWorld(h);
            if (w == null) return;
            var calls = MachCalls[index];
            string group = w.ForcedGroups.Count > 0 ? w.ForcedGroups.Dequeue() : calls[Interregnum.Rand.Next(calls.Length)];
            if (!MachGroups.ContainsKey(group)) group = calls[0];
            w.Group = group;
            foreach (var id in MachGroups[group])
            {
                var e = Machine.Server(h, id);
                if (e == null) continue;
                if (MachLateCall.Contains(id)) w.Timers.Add(new WorldTimer(200, (world, time) => MachWake(e, time)));
                else MachWake(e, t);
            }
        }

        private static void MachWake(Entity e, RealmTime t)
        {
            if (e.Owner == null) return;
            Interregnum.Switch(e, "wake", t);
            Interregnum.SetCond(e, ConditionEffectIndex.Invincible, true);
            Machine.Flash(e, 0x6DDBA8, 0.2f, 20);
            Machine.Taunt(e);
            Interregnum.Style(e, "", t);
        }

        private static bool MachGroupAlive(Entity h)
        {
            var w = MachWorld(h);
            string[] ids;
            return w != null && MachGroups.TryGetValue(w.Group, out ids) && ids.Any(id => Machine.Server(h, id) != null);
        }

        private static void MachFirewalls(Entity h, string state, RealmTime t)
        {
            foreach (var id in new[] { "Firewall North Spawner", "Firewall South Spawner" })
                foreach (var e in Interregnum.Alive(h, id)) Interregnum.Switch(e, state, t);
        }

        private static void MachFirewallsOff(Entity h, RealmTime t)
        {
            if (h.Owner == null) return;
            if (Interregnum.Alive(h, "Firewall North Spawner").Any(e => e.Size > 0))
                MachFirewalls(h, "shrink", t);
            foreach (var e in Interregnum.Alive(h, "Firewall")) h.Owner.LeaveWorld(e);
        }

        private static void MachBomb(Entity h, RealmTime t)
        {
            var p = Interregnum.RandomPlayer(h);
            if (p == null) return;
            var at = new Position { X = p.X, Y = p.Y };
            Interregnum.Throw(h, at, 0xFF0000, 1000);
            h.Owner.Timers.Add(new WorldTimer(1000, (w, time) =>
            {
                if (h.Owner != null) Interregnum.Aoe(h, at, 3.3f, 60, ConditionEffectIndex.Unstable, 1600, 0xFF0000, true);
            }));
        }

        private static System.Collections.Generic.IEnumerable<IntStep> MachPhaseOpen(string line, int open)
        {
            foreach (var s in MachStyle(0, "SetAlt1")) yield return s;
            foreach (var s in MachStyle(200, "SetAlt2")) yield return s;
            foreach (var s in MachSay(400, line)) yield return s;
            yield return new IntStep(400, (h, t) =>
            {
                Interregnum.Style(h, "", t);
                Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, true);
                Interregnum.SetCond(h, ConditionEffectIndex.Invincible, false);
            });
            foreach (var s in MachCond(open, ConditionEffectIndex.Invulnerable, false)) yield return s;
        }

        private _ TheMachineFight = () => Behav()
            .Init("Null",
                new State(
                    new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                    new State("waiting",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(12, "arrived", true)
                        ),
                    new State("arrived",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(3000, "line")
                        ),
                    new State("line",
                        new IntTimeline(0, null,
                            IntStep.At(0, (h, t) =>
                            {
                                MachSetStage(h, Stage.Breach);
                                Interregnum.Style(h, "SetAlt3", t);
                                Interregnum.SetCond(h, ConditionEffectIndex.Invincible, true);
                                Interregnum.SetCond(h, ConditionEffectIndex.Invulnerable, false);
                                if (!Interregnum.Alive(h, "Disconnector").Any()) Interregnum.SpawnAt(h, "Disconnector", Machine.Centre.X, Machine.Centre.Y);
                            }),
                            MachSay(0, "A breach? This can't be right. You must leave this place at once!"),
                            MachStyle(3000, "SetAlt1"),
                            MachStyle(3400, "SetAlt2"),
                            IntStep.At(3800, (h, t) =>
                            {
                                Interregnum.Style(h, "", t);
                                Machine.Flash(h, 0xFF0000, 0.2f, 10);
                            })
                            ),
                        new TimedTransition(5800, "breach")
                        ),
                    MachBreachLoop(),
                    MachServers("servers1", 0.8, Stage.Servers1, 200, 400, 800, 0, "firewalls"),

                    new State("firewalls",
                        new IntTimeline(0, null,
                            IntStep.At(0, (h, t) => MachSetStage(h, Stage.Firewalls)),
                            MachPhaseOpen("Enable the firewalls!", 3400),
                            IntStep.At(400, (h, t) => { var w = MachWorld(h); if (w != null) w.Exposed(true); }),
                            IntStep.At(600, (h, t) => MachFirewalls(h, "fire", t))
                            ),
                        new IntEvery(400, 1000, null, (h, t, k) => MachBomb(h, t)),
                        new MachineOrbit(4, 5.5, 600),
                        new IntWhen(h => Interregnum.HpShare(h) <= 0.6, "servers2")
                        ),
                    MachServers("servers2", 0.6, Stage.Servers2, 200, 400, 800, 1, "disconnect"),

                    new State("disconnect",
                        new IntTimeline(0, null,
                            IntStep.At(0, (h, t) => MachSetStage(h, Stage.Disconnect)),
                            MachPhaseOpen("Prepare to feel the DISCONNECT between our realities!", 3400)
                            ),
                        new IntEvery(600, 4200, null, (h, t, k) => { var w = MachWorld(h); if (w != null) w.Disconnect(false); }),
                        new IntEvery(1000, 1200, new[] { 2, 3, 4, 5, 6 }, (h, t, k) =>
                        {
                            var p = Machine.Target(h);
                            int n = k % 8 + 1;
                            double aim = p != null ? Interregnum.AngleTo(h, p) : 0;
                            for (int id = 2; id <= 6; id++) Interregnum.Volley(h, t, id, n, 40, aim - 20 * (n - 1));
                        }),
                        new MachineJitter(),
                        new IntWhen(h => Interregnum.HpShare(h) <= 0.4, "servers3")
                        ),
                    MachServers("servers3", 0.4, Stage.Servers3, 200, 400, 800, 2, "crash"),

                    new State("crash",
                        new IntTimeline(0, null,
                            IntStep.At(0, (h, t) => MachSetStage(h, Stage.Crash)),
                            MachPhaseOpen("I hope you're ready to crash and burn!", 3410),
                            IntStep.At(400, (h, t) => { var w = MachWorld(h); if (w != null) w.Exposed(true); }),
                            IntStep.At(600, (h, t) => MachFirewalls(h, "fire", t))
                            ),
                        new IntEvery(1200, 1200, new[] { 7 }, (h, t, k) => Interregnum.Volley(h, t, 7, 3, 120, 20 + 50 * k, turning: true)),
                        new IntEvery(3610, 6000, null, (h, t, k) => { var w = MachWorld(h); if (w != null) w.Disconnect(true); }),
                        new MachineOrbit(1.7, 4, 600),
                        new IntWhen(h => Interregnum.HpShare(h) <= 0.2, "servers4")
                        ),
                    MachServers("servers4", 0.2, Stage.Servers4, 200, 400, 800, 3, "crashing"),

                    new State("crashing",
                        new IntTimeline(0, null,
                            IntStep.At(0, (h, t) => MachSetStage(h, Stage.Crashing)),
                            MachPhaseOpen("The system is crashing!", 3410)
                            ),
                        new IntEvery(1600, 200, new[] { 8 }, (h, t, k) =>
                        {
                            int tri = k % 32 <= 16 ? k % 32 : 32 - k % 32;
                            Interregnum.Volley(h, t, 8, 5, 72, 8 + 8 * tri, turning: true);
                        }),
                        new IntWhen(h => Interregnum.HpShare(h) <= 0.1, "reboot")
                        ),

                    new State("reboot",
                        new IntTimeline(0, null,
                            IntStep.At(0, (h, t) =>
                            {
                                Interregnum.SetShare(h, 0.1);
                                MachSetStage(h, Stage.Reboot);
                            }),
                            MachSay(0, "These dimensions were not meant to meet! What have you done?!"),
                            MachCond(0, ConditionEffectIndex.Invincible, true),
                            IntStep.At(200, (h, t) => MachRifts(h, "SetAlt1", t)),
                            IntStep.At(600, (h, t) => MachRifts(h, "SetAlt2", t)),
                            IntStep.At(1000, (h, t) => MachRifts(h, "SetAlt3", t)),
                            IntStep.At(1400, (h, t) => MachRifts(h, "SetAlt4", t)),
                            IntStep.At(1800, (h, t) => MachRifts(h, "SetAlt5", t)),
                            IntStep.Every(1600, 400, 15, (h, t, k) => MachRiftSpawns(h, 2, 3)),
                            IntStep.Every(1800, 400, 15, (h, t, k) => MachRiftSpawns(h, 0, 1)),
                            MachSay(7000, "REBOOT!"),
                            IntStep.At(7000, (h, t) => { var w = MachWorld(h); if (w != null) w.RebootFlash(); }),
                            IntStep.At(8600, (h, t) => Machine.Sound(h, 0)),
                            MachStyle(8600, "SetAlt2"),
                            IntStep.At(8600, (h, t) => MachRifts(h, "SetAlt4", t)),
                            IntStep.At(8800, (h, t) => MachRifts(h, "SetAlt3", t)),
                            MachStyle(9000, "SetAlt1"),
                            IntStep.At(9000, (h, t) => MachRifts(h, "SetAlt2", t)),
                            IntStep.At(9200, (h, t) => MachRifts(h, "SetAlt1", t)),
                            IntStep.At(9400, (h, t) => Machine.Sound(h, 1)),
                            IntStep.At(9400, (h, t) =>
                            {
                                Interregnum.Style(h, "SetAlt3", t);
                                MachRifts(h, "SetAlt0", t);
                                foreach (var e in h.Owner.StaticObjects.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Rift Spawn").ToList())
                                    h.Owner.LeaveWorld(e);
                            })
                            ),
                        new TimedTransition(10000, "dead")
                        ),
                    new State("dead",
                        new IntTimeline(0, null, IntStep.At(0, (h, t) =>
                        {
                            MachSetStage(h, Stage.Done);
                            Interregnum.SpawnAt(h, "Realm Portal", Machine.Centre.X, Machine.Centre.Y);
                            Interregnum.SpawnAt(h, "TM InnerWorkings Access Point", Machine.Centre.X, Machine.Centre.Y);
                            h.Owner.Timers.Add(new WorldTimer(200, (w, time) =>
                            {
                                foreach (var e in w.StaticObjects.Values.Concat<Entity>(w.Enemies.Values).Where(e => e.ObjectDesc != null &&
                                    (e.ObjectDesc.ObjectId == "Firewall North Spawner" || e.ObjectDesc.ObjectId == "Firewall South Spawner" ||
                                     e.ObjectDesc.ObjectId == "Disconnector")).ToList())
                                    w.LeaveWorld(e);
                            }));
                        })),
                        new Suicide()
                        )
                    ),
                new Threshold(0.0001,
                    new ItemLoot("Server Heart", 0.5),
                    new ItemLoot("Mystery Stat Pot", 0.1),
                    new ItemLoot("Toaster Pet Stone", 0.002),
                    new ItemLoot("Small Futuristic Cloth", 0.05),
                    new ItemLoot("Large Futuristic Cloth", 0.03),
                    new ItemLoot("Brilliance Bow", 0.01),
                    new ItemLoot("Omni-Impotence Ring", 0.01),
                    new ItemLoot("Mister Mango", 0.01),
                    new ItemLoot("Butter Bow", 0.01),
                    new ItemLoot("Caduceus of Current Craziness", 0.01),
                    new ItemLoot("K.I.D.D. Force", 0.01),
                    new ItemLoot("MMace MMurderer", 0.01),
                    new ItemLoot("Blade of Ages", 0.01),
                    new ItemLoot("Groovy Mango", 0.005),
                    new ItemLoot("Baked Bow", 0.005),
                    new ItemLoot("Caduceus Of Enlightened Chaos", 0.005),
                    new ItemLoot("K.I.D.D. Force 2.0", 0.005),
                    new ItemLoot("FFabulous FFlail", 0.005),
                    new ItemLoot("Blade of Blooming", 0.005)
                    )
            )

            .Init("Firewall North Spawner", MachSpawner(90, 0, -1))
            .Init("Firewall South Spawner", MachSpawner(270, 200, 1))

            .Init("Firewall",
                new State(
                    new State("go",
                        new IntEvery(0, 200, new[] { 0 }, (h, t, k) =>
                        {
                            Interregnum.VolleyHere(h, t, 0, 1, 0, 90);
                            Interregnum.VolleyHere(h, t, 0, 1, 0, 270);
                        }),
                        new MachineGoTo((h, ms) =>
                        {
                            object dir;
                            if (ms <= 200 || !h.StateStorage.TryGetValue(MachFirewallDir, out dir)) return null;
                            return new Position { X = (int)dir < 0 ? 10f : 55f, Y = h.Y };
                        }, 4.5),
                        new TimedTransition(5000, "gone")
                        ),
                    new State("gone", new IntTimeline(0, null, IntStep.At(0, (h, t) => h.Owner.LeaveWorld(h))))
                    )
            )

            .Init("Dimensional Rift", new State(new State("rest")))
            .Init("Rift Spawn", new State(new MachineRiftWalk()))
            .Init("Disconnector", new State(new State("rest")))
            .Init("The Inner Workings Portal",
                new State(
                    new State("SetAlt1", new SetStyle("SetAlt1"), new TimedTransition(400, "SetAlt2")),
                    new State("SetAlt2", new SetStyle("SetAlt2"), new TimedTransition(400, "SetAlt3")),
                    new State("SetAlt3", new SetStyle("SetAlt3"), new TimedTransition(400, "SetAlt4")),
                    new State("SetAlt4", new SetStyle("SetAlt4"), new TimedTransition(400, "SetAlt5")),
                    new State("SetAlt5", new SetStyle("SetAlt5"))
                    )
            )

            .Init("TM InnerWorkings Access Point",
                new State(
                    new State("listen",
                        new IntWhen(h => h.Owner != null && h.Owner.Enemies.Values.Concat<Entity>(h.Owner.StaticObjects.Values).Any(e =>
                            e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("EH Ability Bee") && e.Dist(h) <= 15), "bug", 1000)
                        ),
                    new State("bug",
                        new IntTimeline(0, null, MachSecurity(0, "Bug detected in system. Awaiting administrative password to initiate insect confusion protocol.")),
                        new ChatTransition(15, "password", MachPassword),
                        new TimedTransition(15000, "timeout")
                        ),
                    new State("password",
                        new IntTimeline(0, null,
                            MachSecurity(0, "Administrator authenticated. Initiating ICC..."),
                            MachSecurity(2000, "Insect status: Confused."),
                            MachSecurity(4000, "Initiating Context Switch for Insect Confusion Completion."),
                            MachSecurity(6000, "Kernel mode activated. Program Status Word preserved."),
                            MachSecurity(8000, "Summoning Ring 0 resources for Insect Confusion Completion."),
                            IntStep.At(8000, (h, t) => MachInnerPortal(h))
                            )
                        ),
                    new State("timeout",
                        new IntTimeline(0, null,
                            MachSecurity(0, "Request timeout. Consult portal travel admin for 'Insect Confusion Protocol' permissions."))
                        )
                    )
            )

            .Init("USWest", MachServer("USWest", MachP(32.5f, 25.5f), 4000, 0, MachTriangle(0)), MachAbilityLoot())
            .Init("USWest3", MachServer("USWest3", MachP(38.5f, 36.5f), 4000, 0, MachTriangle(1)), MachAbilityLoot())
            .Init("USWest2", MachServer("USWest2", MachP(26.5f, 36.5f), 4000, 0, MachTriangle(2)), MachAbilityLoot())

            .Init("USMidWest", MachServer("USMidWest", MachP(35.5f, 32.5f), 4000, 0, MachMidWest(0)), MachAbilityLoot())
            .Init("USMidWest2", MachServer("USMidWest2", MachP(29.5f, 32.5f), 4000, 0, MachMidWest(4000)), MachAbilityLoot())

            .Init("EUEast", MachServer("EUEast", MachP(35.5f, 32.5f), 4000, 0,
                new IntEvery(200, 400, new[] { 0 }, (h, t, k) => Interregnum.Volley(h, t, 0, 5, 15, Machine.Heading(h) - 30)),
                new MachineSteer(5, 29, Machine.Target, 0, 200, h => Machine.Server(h, "EUSouth") != null ? 29 : 58),
                new IntGuard(ConditionEffectIndex.Invulnerable, h => Machine.Server(h, "EUSouth") != null)), MachAbilityLoot())
            .Init("EUSouth", MachServer("EUSouth", MachP(32.1f, 33f), 4000, 0,
                new MachineSteer(4.5, 360, h => (Entity)Machine.Server(h, "EUEast") ?? Machine.Target(h), 1, 200),
                new IntEvery(200, 1000, new[] { 0 }, (h, t, k) => Interregnum.Volley(h, t, 0, 2, 180, Machine.Heading(h) - 90)),
                new IntGuard(ConditionEffectIndex.Invulnerable, h => Machine.Server(h, "EUSouthWest") != null)), MachAbilityLoot())
            .Init("EUSouthWest", MachServer("EUSouthWest", MachP(29.5f, 32.5f), 4000, 0,
                new MachineSteer(4, 360, h => (Entity)Machine.Server(h, "EUSouth") ?? (Entity)Machine.Server(h, "EUEast") ?? Machine.Target(h), 1, 200),
                new IntEvery(200, 200, new[] { 0 }, (h, t, k) => Interregnum.VolleyHere(h, t, 0, 1, 0, Machine.Heading(h)))), MachAbilityLoot())

            .Init("AsiaSouthEast", MachServer("AsiaSouthEast", MachP(17.5f, 32.5f), 4000, 0, MachAsia()), MachAsiaLoot("Luxurious Leather"))
            .Init("AsiaEast", MachServer("AsiaEast", MachP(47.5f, 32.5f), 4000, 0, MachAsia()), MachAsiaLoot("Regal Ring"))

            .Init("USNorthWest", MachServer("USNorthWest", MachP(19.5f, 32.5f), 4000, 0, MachEdgeRunner()), MachAbilityLoot())
            .Init("USSouthWest", MachServer("USSouthWest", MachP(45.5f, 32.5f), 4000, 0, MachEdgeRunner()), MachAbilityLoot())

            .Init("USSouth", MachServer("USSouth", MachP(35.5f, 32.5f), 4000, 0,
                new MachineOrbit(6, 8, 200),
                new IntEvery(0, 600, new[] { 0 }, (h, t, k) => MachAimed(h, t, 0, 1, 0))), MachAbilityLoot())
            .Init("USSouth2", MachServer("USSouth2", MachP(29.5f, 32.5f), 4000, 0,
                new MachineOrbit(3.3, 6.5, 200, -1),
                new IntEvery(0, 1600, new[] { 0 }, (h, t, k) => MachAimed(h, t, 0, 3, 15)),
                new IntGuard(ConditionEffectIndex.Invulnerable, h => Machine.Server(h, "USSouth") != null)), MachAbilityLoot())
            .Init("USSouth3", MachServer("USSouth3", MachP(32.5f, 32.5f), 4000, 0,
                new MachineOrbit(1.3, 4, 200),
                new IntEvery(0, 2200, new[] { 0 }, (h, t, k) => Interregnum.Volley(h, t, 0, 6, 60, 270, null)),
                new IntGuard(ConditionEffectIndex.Invulnerable, h => Machine.Server(h, "USSouth2") != null)), MachAbilityLoot())

            .Init("EUWest", MachServer("EUWest", MachP(35.5f, 32.5f), 4000, 0,
                new MachineHopper(5, 4.4),
                new IntEvery(1400, 1400, new[] { 0 }, (h, t, k) =>
                {
                    var p = Machine.Target(h);
                    if (p == null) return;
                    double first = Interregnum.AngleTo(h, p) + (Interregnum.Rand.Next(2) == 0 ? -20 : 20) - 30;
                    Interregnum.Volley(h, t, 0, 2, 60, first);
                    Interregnum.Volley(h, t, 0, 2, 20, first + 20);
                })), MachAbilityLoot())
            .Init("EUWest2", MachServer("EUWest2", MachP(29.5f, 32.5f), 4000, 0,
                new MachineHopper(5, 4.4, 9, 2000),
                new IntEvery(0, 200, null, (h, t, k) =>
                    Interregnum.Aoe(h, new Position { X = h.X, Y = h.Y }, 2, 130, ConditionEffectIndex.Nothing, 0, 0xFF0000, false))), MachAbilityLoot())

            .Init("USEast", MachServer("USEast", MachP(32.5f, 20.5f), 4000, 0, MachRotor(4000)), MachAbilityLoot())
            .Init("USEast2", MachServer("USEast2", MachP(23.5f, 38.5f), 4000, 0, MachRotor(2000)), MachAbilityLoot())
            .Init("USEast3", MachServer("USEast3", MachP(41.5f, 38.5f), 4000, 0, MachRotor(0)), MachAbilityLoot())

            .Init("EUNorth", MachServer("EUNorth", MachP(32.5f, 32.5f), 4000, 0,
                new IntEvery(0, 200, new[] { 0 }, (h, t, k) =>
                {
                    Interregnum.Volley(h, t, 0, 1, 0, 103 + 14 * k, null);
                    Interregnum.Volley(h, t, 0, 1, 0, 257 - 14 * k, null);
                    Interregnum.Volley(h, t, 0, 1, 0, 77 - 14 * k, null);
                    Interregnum.Volley(h, t, 0, 1, 0, 283 + 14 * k, null);
                }),
                new IntGuard(ConditionEffectIndex.Invulnerable, h => Machine.Server(h, "EUNorth2") != null)), MachAbilityLoot())
            .Init("EUNorth2", MachServer("EUNorth2", MachP(32.5f, 25.5f), 4000, 0,
                new MachinePath(),
                new IntEvery(0, 600, new[] { 0 }, (h, t, k) => MachAimed(h, t, 0, 1, 0))), MachAbilityLoot())

            .Init("Australia", MachServer("Australia", MachP(32.5f, 32.5f), 4000, 0,
                new MachineSpin(1.365, 0.565, 4000, 280, 8, 200),
                new IntEvery(200, 800, new[] { 0 }, (h, t, k) => Interregnum.Volley(h, t, 0, 15, 24, 282, null)),
                new IntEvery(0, 1000, null, (h, t, k) => MachGrenade(h, k))),
                new Threshold(0.0001,
                    new ItemLoot("Cheater Light Armor", 0.01), new ItemLoot("Cheater Robe", 0.01), new ItemLoot("Cheater Heavy Armor", 0.01),
                    new ItemLoot("Luxurious Leather", 0.005), new ItemLoot("Regal Ring", 0.005)))
            .Init("Australia Leap", new State(new State("rest")));

        internal const string MachPassword = "PPEBTWXD";

        internal const ushort MachInnerPortalType = 0xc500;

        private static System.Collections.Generic.IEnumerable<IntStep> MachSecurity(int ms, string text)
        {
            return IntStep.At(ms, (h, t) => Interregnum.Say(h, text, 10));
        }

        private static bool machInnerPortalMissing;

        private static void MachInnerPortal(Entity h)
        {
            if (h.Owner == null) return;
            if (!h.Manager.GameData.ObjectTypeToElement.ContainsKey(MachInnerPortalType))
            {
                if (!machInnerPortalMissing) log.Warn("The Machine: no object 0x" + MachInnerPortalType.ToString("x4") + " (The Inner Workings Portal) in the data; #1991");
                machInnerPortalMissing = true;
                return;
            }
            var e = Entity.Resolve(h.Manager, MachInnerPortalType);
            e.Move(Machine.Centre.X, Machine.Centre.Y - 3);
            h.Owner.EnterWorld(e);
        }

        private const string MachFirewallDir = "MachFirewallDir";

        private static State MachSpawner(double angle, int lag, int dir)
        {
            return new State(
                new State("idle"),
                new State("fire",
                    new IntTimeline(0, null,
                        IntStep.At(lag, (h, t) => Machine.Size(h, 40)),
                        IntStep.At(lag + 200, (h, t) => Machine.Size(h, 80)),
                        IntStep.At(lag + 400, (h, t) => Machine.Size(h, 110))
                        ),
                    new IntEvery(lag + 600, 200, new[] { 0 }, (h, t, k) => Interregnum.Volley(h, t, 0, 1, 0, angle)),
                    new IntEvery(lag + 600, 2200, null, (h, t, k) =>
                    {
                        var f = Interregnum.SpawnAt(h, "Firewall", h.X, h.Y);
                        if (f != null) f.StateStorage[MachFirewallDir] = dir;
                    })
                    ),
                new State("shrink",
                    new IntTimeline(0, null,
                        IntStep.At(lag + 200, (h, t) => Machine.Size(h, 69)),
                        IntStep.At(lag + 400, (h, t) => Machine.Size(h, 28)),
                        IntStep.At(lag + 600, (h, t) => Machine.Size(h, 0))
                        ),
                    new TimedTransition(lag + 800, "idle")
                    )
                );
        }

        private static void MachRifts(Entity h, string style, RealmTime t)
        {
            foreach (var e in h.Owner.StaticObjects.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Dimensional Rift").ToList())
                Interregnum.Style(e, style, t);
        }

        private static void MachRiftSpawns(Entity h, int a, int b)
        {
            foreach (var i in new[] { a, b })
                for (int n = 0; n < 2; n++) Interregnum.SpawnAt(h, "Rift Spawn", TheMachine.Rifts[i].X, TheMachine.Rifts[i].Y);
        }

        private static void MachAimed(Entity h, RealmTime t, int id, int count, double gap)
        {
            var p = Machine.Target(h);
            if (p == null) return;
            Interregnum.Volley(h, t, id, count, gap, Interregnum.AngleTo(h, p) - gap * (count - 1) / 2);
        }

        private const string MachLeapKey = "MachLeap";

        private static void MachGrenade(Entity h, int k)
        {
            var p = Machine.Target(h);
            if (p == null || h.Owner == null) return;
            Entity from = h;
            object last;
            if (k > 0 && h.StateStorage.TryGetValue(MachLeapKey, out last))
            {
                var at0 = (Position)last;
                from = Interregnum.SpawnAt(h, "Australia Leap", at0.X, at0.Y) ?? h;
            }
            var at = new Position { X = p.X, Y = p.Y };
            h.StateStorage[MachLeapKey] = at;
            Interregnum.Throw(from, at, 0xFF0000, 1200);
            var leap = from == h ? null : from;
            h.Owner.Timers.Add(new WorldTimer(1200, (w, time) =>
            {
                if (h.Owner == null) return;
                Interregnum.Aoe(h, at, 3, 111, ConditionEffectIndex.Unstable, 2200, 0xFF0000, true);
            }));
            if (leap != null)
                h.Owner.Timers.Add(new WorldTimer(200, (w, time) => { if (leap.Owner != null) leap.Owner.LeaveWorld(leap); }));
        }

        private static State MachServer(string id, Position place, int fightMs, int openMs, params IStateChildren[] fight)
        {
            var children = new System.Collections.Generic.List<IStateChildren>(fight);
            children.Add(new IntTimeline(0, null, MachCond(openMs, ConditionEffectIndex.Invincible, false)));
            return new State(
                new HeroicHealthScale(HeroicHealthScale.DungeonBossShare),
                new State("dormant",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new IntTimeline(0, null, MachStyle(0, "SetAlt1"))
                    ),
                new State("wake",
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new MachineGoTo((h, ms) => ms > 200 ? place : (Position?)null, 8.5),
                    new TimedTransition(fightMs, "fight")
                    ),
                new State("fight", children.ToArray())
                );
        }

        private static readonly Position[] MachTriangleCorners = { MachP(32.5f, 25.5f), MachP(38.5f, 36.5f), MachP(26.5f, 36.5f) };
        private static readonly double[] MachTriangleSides = { 60, 180, 300 };
        private const string MachTriangleKey = "MachTriangle";

        private static IStateChildren[] MachTriangle(int first)
        {
            Func<Entity, int> corner = h => { object c; return h.StateStorage.TryGetValue(MachTriangleKey, out c) ? (int)c : first; };
            return new IStateChildren[]
            {
                new IntTimeline(2800, new[] { 0, 1 },
                    IntStep.Every(0, 200, 9, (h, t, k) => Interregnum.Volley(h, t, 0, 1, 0, MachTriangleSides[corner(h)])),
                    IntStep.Every(0, 400, 5, (h, t, k) => MachAimed(h, t, 1, 1, 0)),
                    IntStep.At(1800, (h, t) => h.StateStorage[MachTriangleKey] = (corner(h) + 1) % 3)
                    ),
                new MachineGoTo((h, ms) => MachTriangleCorners[corner(h)], 12.5)
            };
        }

        private static IStateChildren[] MachMidWest(int turn)
        {
            return new IStateChildren[]
            {
                new IntTimeline(8000, new[] { 0 },
                    IntStep.Every(turn, 200, 20, (h, t, k) => Interregnum.Volley(h, t, 0, 4, 90, 180 + 30 * (k % 3), turning: true))),
                new MachineWander(5, 3, (h, ms) => { int m = ms % 8000; return m < turn || m >= turn + 4000; })
            };
        }

        private static IStateChildren[] MachAsia()
        {
            return new IStateChildren[]
            {
                new IntEvery(0, 200, new[] { 0 }, (h, t, k) => Interregnum.VolleyHere(h, t, 0, 1, 0, Machine.Heading(h))),
                new MachineSteer(5, 36, Machine.Target, 0, 200)
            };
        }

        private static IStateChildren[] MachEdgeRunner()
        {
            return new IStateChildren[]
            {
                new MachineOrbit(13, 6),
                new IntEvery(0, 200, new[] { 1 }, (h, t, k) => Interregnum.VolleyHere(h, t, 1, 1, 0, Interregnum.Polar(h) + 90)),
                new IntEvery(0, 400, new[] { 0 }, (h, t, k) =>
                    Interregnum.Volley(h, t, 0, 1, 0, Math.Atan2(Machine.Centre.Y - h.Y, Machine.Centre.X - h.X) * 180 / Math.PI))
            };
        }

        private static IStateChildren[] MachRotor(int lag)
        {
            return new IStateChildren[]
            {
                new MachineOrbit(8, 4.5, 200),
                new IntTimeline(6000, new[] { 0, 1 },
                    IntStep.At(lag, (h, t) => Interregnum.Volley(h, t, 0, 12, 30, 270, null)),
                    IntStep.At(lag + 600, (h, t) => Interregnum.Volley(h, t, 1, 12, 30, 270, null)),
                    IntStep.At(lag + 1000, (h, t) => Interregnum.Volley(h, t, 0, 12, 30, 225, null)),
                    IntStep.At(lag + 1600, (h, t) => Interregnum.Volley(h, t, 1, 12, 30, 225, null)))
            };
        }

        private static readonly string[] MachAbilityItems =
        {
            "Mirror Cloak", "Archerang", "Spelling Spell", "Tome of Moral Support", "Challenger Helm", "Shield of Pogmur", "Seal of Eternal Life",
            "Lightning in a Bottle", "Epiphany Skull", "Helium Trap", "Karma Orb", "Fool's Prism", "Honey Scepter Supreme", "Unshuriken",
            "NSFWakizashi", "Lullaby", "Recursion Mace", "Paper Machete", "Sigil of the Rubber Duck"
        };

        private static Threshold MachAbilityLoot()
        {
            return new Threshold(0.0001, MachAbilityItems.Select(i => (ILootDef)new ItemLoot(i, 0.005)).ToArray());
        }

        private static Threshold MachAsiaLoot(string own)
        {
            return new Threshold(0.0001,
                new ItemLoot("Cheater Light Armor", 0.01), new ItemLoot("Cheater Robe", 0.01), new ItemLoot("Cheater Heavy Armor", 0.01),
                new ItemLoot(own, 0.005));
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
