using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using wServer.logic.behaviors;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public partial class KogboldSteamworks
    {
        internal const int InnerLeft = 110, InnerTop = 170, InnerRight = 152, InnerBottom = 212;
        internal const int WakeVulnerableMs = 600, HitToLineMs = 2020, LineToWindupMs = 1210, PortalMs = 200;
        internal const int DoorX = 153, DoorTop = 189, DoorBottom = 193, DoorMs = 14300;
        internal const int WalkwayLeft = 148, WalkwayRight = 152;

        private static readonly string[][] Tiers =
        {
            new[] { "pushapart", "semispiral", "scatter" }, new[] { "crush", "minefield", "sawblade" }, new[] { "fury", "storm", "riptear" }
        };
        internal static readonly string[] AllProtocols = { "windup", "pushapart", "semispiral", "scatter", "crush", "minefield", "sawblade", "fury", "storm", "riptear" };
        private static readonly string[] Stages = { "t90", "t70", "t48", "t33", "t17", "death" };
        private static readonly double[] SlotMarks = { 0.90, 0.70, 0.48, 0.33, 0.17, 0 };
        private static readonly Dictionary<string, string> ProtocolLines = new Dictionary<string, string>
        {
            { "windup", "...Initiate defense protocol: Windup" }, { "pushapart", "Running defense protocol: Push Apart" },
            { "semispiral", "Running defense protocol: Semi-Spiral" }, { "scatter", "Running defense protocol: Scatter" },
            { "crush", "Running Enforcer protocol: Crush Them" },
            { "minefield", "Running Enforcer protocol: Minefield" }, { "sawblade", "Running Enforcer protocol: Sawblade" },
            { "fury", "Running Extermination protocol: Draconic Fury" }, { "storm", "Running Extermination protocol: Energy Storm" },
            { "riptear", "Running Extermination protocol: Rip and Tear" }
        };
        private static readonly Dictionary<string, string> ProtocolKeys = new Dictionary<string, string>
        {
            { "windup", "windup.solo" }, { "pushapart", "pushapart" }, { "semispiral", "semispiral.solo" }, { "scatter", "scatter.a1" },
            { "crush", "crush.solo" }, { "minefield", "minefield.solo" }, { "sawblade", "sawblade" }, { "fury", "fury.solo" },
            { "storm", "storm" }, { "riptear", "riptear.solo" }
        };
        private static readonly Dictionary<string, string[]> StageRuns = new Dictionary<string, string[]>
        {
            { "", new[] { "windup", "pushapart", "crush", "sawblade", "fury", "storm" } },
            { ".solo", new[] { "windup", "semispiral", "minefield", "crush", "riptear", "fury" } },
            { ".a1", new[] { "windup", "scatter", "crush", "sawblade", "riptear", "fury" } },
            { ".a2", new[] { "windup", "pushapart", "sawblade", "crush", "fury", "storm" } }
        };
        private static readonly Dictionary<string, string[]> StageKept = new Dictionary<string, string[]>
        {
            { ".a1", new[] { "t70" } }, { ".a2", new[] { "t48" } }
        };
        private static readonly Dictionary<string, int> LoopMs = new Dictionary<string, int>
        {
            { "windup", 30200 }, { "semispiral", 36300 }, { "minefield", 45450 }, { "crush", 48420 }, { "riptear", 14560 }, { "fury", 18000 }
        };

        internal string[] Protocols = Draw(wServer.logic.Behavior.Random);
        private string[] order, keys;

        internal static string[] Draw(Random rand)
        {
            var two = Tiers[1].OrderBy(x => rand.Next()).Take(2).ToArray();
            var three = Tiers[2].OrderBy(x => rand.Next()).Take(2).ToArray();
            return new[] { "windup", Tiers[0][rand.Next(Tiers[0].Length)], two[0], two[1], three[0], three[1] };
        }

        internal static bool CanDraw(string[] p)
        {
            return p.Length == 6 && p[0] == "windup" && Tiers[0].Contains(p[1]) && Tiers[1].Contains(p[2]) && Tiers[1].Contains(p[3]) && p[2] != p[3]
                && Tiers[2].Contains(p[4]) && Tiers[2].Contains(p[5]) && p[4] != p[5];
        }

        private void Lay()
        {
            order = new string[12];
            keys = new string[12];
            for (int i = 0; i < 6; i++)
            {
                string p = Protocols[i];
                order[2 * i] = p;
                keys[2 * i] = ProtocolKeys[p];
                string next = i < 5 ? Protocols[i + 1] : null;
                string best = "";
                int bestScore = -1;
                foreach (var run in StageRuns)
                {
                    string[] kept;
                    if (StageKept.TryGetValue(run.Key, out kept) && !kept.Contains(Stages[i])) continue;
                    int score = (run.Value[i] == p ? 2 : 0) + (i < 5 && run.Value[i + 1] == next ? 1 : 0);
                    if (score > bestScore) { best = run.Key; bestScore = score; }
                }
                order[2 * i + 1] = Stages[i];
                keys[2 * i + 1] = Stages[i] + best;
            }
        }

        private sealed class Ev
        {
            public char Kind;
            public int Ms;
            public string[] F;
            public Ev Next;
            public int Warn;
        }

        private const int GlideMs = 450;

        private sealed class Glide
        {
            public float X0, Y0, X1, Y1;
            public double T0, T1;
        }

        private readonly Dictionary<Entity, Glide> glides = new Dictionary<Entity, Glide>();

        private static float[] MoveTo(Ev ev)
        {
            int at = ev.Kind == 'M' ? 0 : 1;
            return new[] { F(ev.F[at]), F(ev.F[at + 1]) };
        }

        private static string Mover(Ev ev) { return ev.Kind == 'M' ? "C" : ev.F[0]; }

        private static void LinkMoves(Segment seg)
        {
            var last = new Dictionary<string, Ev>();
            foreach (var ev in seg.Events)
            {
                if (ev.Kind == 'S' || ev.Kind == 'R') { last.Remove(ev.F[0]); continue; }
                if (ev.Kind != 'M' && ev.Kind != 'H') continue;
                string who = Mover(ev);
                Ev prev;
                if (last.TryGetValue(who, out prev) && ev.Ms - prev.Ms <= GlideMs) prev.Next = ev;
                last[who] = ev;
            }
        }

        private void StartGlide(Entity e, Ev ev)
        {
            if (ev.Next == null) { glides.Remove(e); return; }
            var to = MoveTo(ev.Next);
            ToWorld(ref to[0], ref to[1]);
            glides[e] = new Glide { X0 = e.X, Y0 = e.Y, X1 = to[0], Y1 = to[1], T0 = ev.Ms, T1 = ev.Next.Ms };
        }

        private void StepGlides()
        {
            if (glides.Count == 0) return;
            foreach (var kv in glides.ToArray())
            {
                var e = kv.Key;
                var g = kv.Value;
                if (e.Owner != this) { glides.Remove(e); continue; }
                double f = g.T1 > g.T0 ? Math.Max(0, Math.Min(1, (stageClock - g.T0) / (g.T1 - g.T0))) : 1;
                e.Move((float)(g.X0 + (g.X1 - g.X0) * f), (float)(g.Y0 + (g.Y1 - g.Y0) * f));
                e.UpdateCount++;
                if (f >= 1) glides.Remove(e);
            }
        }

        private sealed class Segment
        {
            public string Name;
            public int Length;
            public string Group;
            public readonly List<Ev> Floor = new List<Ev>();
            public readonly List<Ev> Events = new List<Ev>();
        }

        private static Dictionary<string, Segment> show;
        private static readonly object showLock = new object();

        private static Dictionary<string, Segment> Show()
        {
            lock (showLock)
            {
                if (show != null) return show;
                var all = new Dictionary<string, Segment>();
                Segment seg = null;
                foreach (var res in new[] { "kogbold", "kogbold-solo", "kogbold-a1", "kogbold-a2" }.Select(n => "wServer.realm.worlds." + n + ".show.txt"))
                {
                    using (var s = typeof(KogboldSteamworks).Assembly.GetManifestResourceStream(res))
                    using (var r = new System.IO.StreamReader(s))
                    {
                        string line;
                        while ((line = r.ReadLine()) != null)
                        {
                            if (line.Length == 0) continue;
                            if (line[0] == '#')
                            {
                                var h = line.Substring(1).Trim().Split(' ');
                                seg = new Segment { Name = h[0], Length = int.Parse(h[1]), Group = h.Length > 2 ? h[2] : null };
                                all[seg.Name] = seg;
                                continue;
                            }
                            if (seg == null) throw new System.IO.InvalidDataException("kogbold show " + res + ": an event line before its first # segment header");
                            char kind = line[0];
                            int keep = kind == 'S' ? 6 : kind == 'F' || kind == 'Q' ? 4 : kind == 'T' || kind == 'W' ? 4 : kind == 'L' || kind == 'N' ? 2 : kind == 'A' ? 7 : 99;
                            var parts = line.Substring(2).Split(new[] { ' ' }, keep);
                            var ev = new Ev { Kind = kind, Ms = int.Parse(parts[0]), F = parts.Skip(1).ToArray() };
                            (kind == 'F' || kind == 'Q' ? seg.Floor : seg.Events).Add(ev);
                        }
                    }
                }
                foreach (var g in all.Values)
                {
                    g.Events.Sort((a, b) => a.Ms.CompareTo(b.Ms));
                    RebuildCrushers(g);
                    LinkMoves(g);
                }
                return show = all;
            }
        }

        private Entity core;
        private int stage = -1;
        private double stageClock;
        private int nextEvent, lap;
        private double wokeAt = -1;
        private bool presenceSaid, finished;
        private double idleAt, idleX, idleY;
        private double portalAt = -1;
        private float portalX, portalY;
        private double hitAt = -1, lineAt;
        private bool protocolSaid;
        private readonly Dictionary<int, Entity> helpers = new Dictionary<int, Entity>();
        private readonly List<Entity> generators = new List<Entity>();
        private readonly Dictionary<Entity, double> shieldUntil = new Dictionary<Entity, double>();
        private double fightAt = -1;
        internal bool DoorShut { get; private set; }
        private double generatorsGoneAt = -1;

        internal Entity Core { get { return core; } }
        internal string StageName { get { return stage < 0 ? (core == null ? "none" : wokeAt < 0 ? "asleep" : "waking") : finished ? "done" : order[stage]; } }
        internal int GeneratorsAlive { get { return generators.Count(g => g.Owner == this); } }
        internal int GeneratorsShielded { get { return generators.Count(g => g.Owner == this && g.HasConditionEffect(ConditionEffects.Invulnerable)); } }
        internal bool WalkwayVented { get { return walkwayAt >= 0; } }
        internal int Laps { get { return lap; } }

        private void AddCore()
        {
            if (core != null) return;
            core = BossAdd("KSW Factory Control Core", CoreX, CoreY);
            Hold(core, ConditionEffectIndex.Invulnerable, true);
            BossAdd("Steamworks Hardmode Loot", CoreX, CoreY - 4);
            BossAdd("Steamworks Vit Exaltation", CoreX + 1, CoreY);
        }

        internal string ProtocolList { get { return string.Join(",", Protocols); } }

        internal string SegmentName { get { return keys == null || stage < 0 || finished ? "-" : keys[stage]; } }

        internal bool SetProtocols(string[] six)
        {
            if (order != null || !CanDraw(six)) return false;
            Protocols = six;
            return true;
        }

        internal readonly Queue<int> MachinePhases = new Queue<int>();

        internal static void Hold(Entity e, ConditionEffectIndex effect, bool on)
        {
            if (e == null) return;
            bool has = e.HasConditionEffect((ConditionEffects)ConditionEffect.Flag(effect));
            if (has == on) return;
            e.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = on ? -1 : 0 });
        }

        private void IdleCore(double seconds)
        {
            if (core.Owner != this) return;
            double dx = WorldX(CoreX, CoreY) - core.X, dy = WorldY(CoreX, CoreY) - core.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (presenceSaid)
            {
                double f = d <= 7.5 * seconds ? 1 : 7.5 * seconds / d;
                core.Move(core.X + (float)(dx * f), core.Y + (float)(dy * f));
                core.UpdateCount++;
                return;
            }
            if (Clock >= idleAt)
            {
                idleAt = Clock + 200;
                double way = wServer.logic.Behavior.Random.Next(8) * Math.PI / 4;
                bool back = d > 5;
                idleX = back ? 4 * dx / d : 2 * Math.Round(Math.Cos(way));
                idleY = back ? 4 * dy / d : 2 * Math.Round(Math.Sin(way));
            }
            core.Move(core.X + (float)(idleX * seconds), core.Y + (float)(idleY * seconds));
            core.UpdateCount++;
        }

        private void StepPortal()
        {
            if (portalAt < 0 || Clock < portalAt) return;
            portalAt = -1;
            Add("Realm Portal", portalX, portalY);
        }

        private void StepCore(RealmTime time)
        {
            if (core == null || finished) return;
            if (stage < 0)
            {
                IdleCore(time.thisTickTimes / 1000.0);
                if (wokeAt < 0)
                {
                    if (Players.Values.Any(p => p.Owner == this && InBoss(p, InnerLeft, InnerTop, InnerRight, InnerBottom))) wokeAt = Clock;
                    return;
                }
                double since = Clock - wokeAt;
                if (since >= WakeVulnerableMs && !presenceSaid) Hold(core, ConditionEffectIndex.Invulnerable, false);
                var hurt = core as Enemy;
                if (hitAt < 0 && !presenceSaid && since >= WakeVulnerableMs && hurt != null && hurt.HP < hurt.MaxHP) hitAt = Clock;
                if (hitAt >= 0 && Clock - hitAt >= HitToLineMs && !presenceSaid)
                {
                    presenceSaid = true;
                    lineAt = Clock;
                    Hold(core, ConditionEffectIndex.Invulnerable, true);
                    Say(core, "Hostile presence detected...");
                }
                if (presenceSaid && Clock - lineAt >= LineToWindupMs)
                {
                    var c = core as Enemy;
                    if (c != null) c.HP = c.MaxHP;
                    core.UpdateCount++;
                    fightAt = Clock;
                    Begin(0, time);
                }
                return;
            }
            if (!DoorShut)
            {
                if (Clock >= fightAt + DoorMs)
                {
                    Walkway();
                    Door(true);
                }
            }
            var seg = Show()[keys[stage]];
            stageClock += time.thisTickTimes * Speed;
            while (nextEvent < seg.Events.Count && seg.Events[nextEvent].Ms <= stageClock)
                Play(seg.Events[nextEvent++], time);
            StepGlides();
            StepCrushers(time);
            Guard(seg, time);
            if (finished) return;
            if (stageClock >= seg.Length) Next(time);
        }

        private bool IsProtocol { get { return stage >= 0 && stage % 2 == 0; } }

        private void Guard(Segment seg, RealmTime time)
        {
            var c = core as Enemy;
            if (c == null || core.Owner != this)
            {
                finished = true;
                return;
            }
            if (!IsProtocol)
            {
                Hold(core, ConditionEffectIndex.Invulnerable, true);
                Hold(core, ConditionEffectIndex.Armored, false);
                return;
            }
            foreach (var kv in shieldUntil.ToArray())
                if (kv.Key.Owner != this || Clock >= kv.Value)
                {
                    if (kv.Key.Owner == this) Hold(kv.Key, ConditionEffectIndex.Invulnerable, false);
                    shieldUntil.Remove(kv.Key);
                }
            double mark = SlotMarks[stage / 2];
            c.HpFloor = Math.Max(1, (int)Math.Ceiling(mark * c.MaxHP));
            bool shielded = generators.Any(g => g.Owner == this);
            if (!shielded && generatorsGoneAt < 0 && generators.Count > 0) generatorsGoneAt = Clock;
            Hold(core, ConditionEffectIndex.Invulnerable, shielded || generators.Count == 0 && lap == 0 || generatorsGoneAt >= 0 && Clock < generatorsGoneAt + 200);
            Hold(core, ConditionEffectIndex.Armored, Armored(order[stage], stageClock));
            if (c.HP <= c.HpFloor)
            {
                Hold(core, ConditionEffectIndex.Invulnerable, true);
                Next(time);
            }
        }

        internal static bool Armored(string stageName, double ms)
        {
            switch (stageName)
            {
                case "pushapart": return ms >= 200;
                case "crush": return ms >= 15210 && (ms - 15210) % 24210 < 12100;
                case "minefield": return ms >= 15120 && (ms - 15120) % 15145 < 3040;
                case "sawblade": return ms >= 11840 && (ms - 11840) % 7840 < 2000;
                default: return false;
            }
        }

        private void Next(RealmTime time)
        {
            string name = order[stage];
            var c = core as Enemy;
            bool passed = !IsProtocol || c != null && c.HP <= c.HpFloor;
            if (!passed && LoopMs.ContainsKey(name))
            {
                stageClock -= LoopMs[name];
                glides.Clear();
                foreach (var h in helpers.Where(h => !(h.Value is Enemy)).ToArray())
                {
                    Remove(h.Value);
                    helpers.Remove(h.Key);
                }
                var events = Show()[keys[stage]].Events;
                nextEvent = 0;
                while (nextEvent < events.Count && events[nextEvent].Ms < stageClock) nextEvent++;
                lap++;
                return;
            }
            if (!passed)
            {
                ClearHelpers(true);
                glides.Clear();
                stageClock = 0;
                nextEvent = 0;
                lap++;
                ApplyFloor(Show()[keys[stage]]);
                return;
            }
            if (stage == order.Length - 1)
            {
                Finish(time);
                return;
            }
            Begin(stage + 1, time);
        }

        private void Begin(int index, RealmTime time)
        {
            ClearHelpers(false);
            generators.Clear();
            shieldUntil.Clear();
            glides.Clear();
            generatorsGoneAt = -1;
            if (order == null) Lay();
            stage = index;
            if (!IsProtocol) protocolSaid = false;
            stageClock = 0;
            nextEvent = 0;
            lap = 0;
            var c = core as Enemy;
            if (c != null && order[stage] == "death") c.HpFloor = Math.Max(1, c.HP);
            Hold(core, ConditionEffectIndex.Invulnerable, true);
            ApplyFloor(Show()[keys[stage]]);
        }

        private void ApplyFloor(Segment seg)
        {
            foreach (var ev in seg.Floor)
            {
                if (ev.Kind == 'Q') SetFloor(int.Parse(ev.F[0]), int.Parse(ev.F[1]), ev.F[2], seg.Group);
                else BossGround(int.Parse(ev.F[0]), int.Parse(ev.F[1]), TurnedGround(ev.F[2]));
            }
        }

        private ushort Ground(string name)
        {
            ushort t;
            return Manager.GameData.IdToTileType.TryGetValue(name.Trim(), out t) ? t : (ushort)0;
        }

        private void ClearHelpers(bool keepGenerators)
        {
            foreach (var h in helpers.ToArray())
            {
                if (keepGenerators && generators.Contains(h.Value)) continue;
                Remove(h.Value);
                helpers.Remove(h.Key);
            }
        }

        private double walkwayAt = -1;

        private void Walkway()
        {
            walkwayAt = Clock;
            ushort vent = Ground("KSW Steam Vent Active");
            for (int x = WalkwayLeft; x <= WalkwayRight; x++)
                for (int y = DoorTop; y <= DoorBottom; y++)
                    BossGround(x, y, vent);
        }

        private void Door(bool shut)
        {
            DoorShut = shut;
            ushort wall = Manager.GameData.IdToObjectType["KSW Steel Wall"];
            for (int y = DoorTop; y <= DoorBottom; y++)
            {
                if (shut) BossGround(DoorX, y, Ground("KSW Void No Walk"));
                BossObject(DoorX, y, shut ? wall : (ushort)0);
            }
        }

        private void Finish(RealmTime time)
        {
            finished = true;
            ClearHelpers(false);
            portalX = core.X;
            portalY = core.Y;
            portalAt = Clock + PortalMs;
            var c = core as Enemy;
            if (c != null && core.Owner == this)
            {
                c.HpFloor = 0;
                c.Death(time);
            }
        }

        private static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        private Entity Actor(string id)
        {
            if (id == "C") return core;
            if (id == "B") return controller;
            Entity e;
            return helpers.TryGetValue(int.Parse(id), out e) && e.Owner == this ? e : null;
        }

        private void Play(Ev ev, RealmTime time)
        {
            var f = ev.F;
            switch (ev.Kind)
            {
                case 'L':
                {
                    if (lap > 0) break;
                    string text = f[0];
                    if (text.Contains(" protocol: "))
                    {
                        if (protocolSaid) break;
                        protocolSaid = true;
                        text = ProtocolLines[order[IsProtocol ? stage : stage + 1]];
                    }
                    Say(core, text);
                    break;
                }
                case 'N':
                    if (lap == 0) { core.Name = f[0]; core.UpdateCount++; }
                    break;
                case 'Y':
                    core.SetPresentationStyle(f[0] == "-" ? "" : f[0], time);
                    break;
                case 'M':
                    core.Move(WorldX(F(f[0]), F(f[1])), WorldY(F(f[0]), F(f[1])));
                    core.UpdateCount++;
                    StartGlide(core, ev);
                    break;
                case 'T':
                    BossGround(int.Parse(f[0]), int.Parse(f[1]), TurnedGround(f[2]));
                    break;
                case 'W':
                    SetFloor(int.Parse(f[0]), int.Parse(f[1]), f[2], Show()[keys[stage]].Group);
                    break;
                case 'S':
                {
                    int h = int.Parse(f[0]);
                    string kind = f[4].Trim();
                    bool generator = kind == "KSW Shield Generator";
                    if (generator && lap > 0) break;
                    Entity e;
                    if (helpers.TryGetValue(h, out e)) { Remove(e); helpers.Remove(h); }
                    ObjectDesc desc;
                    ushort type;
                    if (!Manager.GameData.IdToObjectType.TryGetValue(kind, out type) || !Manager.GameData.ObjectDescs.TryGetValue(type, out desc)) break;
                    e = BossAdd(kind, F(f[2]), F(f[3]));
                    if (f[1] != "-") e.SetPresentationStyle(f[1], time);
                    helpers[h] = e;
                    CrusherMade(h, e, ev);
                    if (generator)
                    {
                        generators.Add(e);
                        Hold(e, ConditionEffectIndex.Invulnerable, true);
                        shieldUntil[e] = Clock + (order[stage] == "windup" ? 12850 : 6840) / Speed;
                    }
                    break;
                }
                case 'H':
                {
                    var e = Actor(f[0]);
                    if (e == null || generators.Contains(e)) break;
                    e.Move(WorldX(F(f[1]), F(f[2])), WorldY(F(f[1]), F(f[2])));
                    e.UpdateCount++;
                    StartGlide(e, ev);
                    break;
                }
                case 'Z':
                {
                    var e = Actor(f[0]);
                    if (e == null) break;
                    e.SetPresentationStyle(f[1] == "-" ? "" : f[1], time);
                    CrusherStyled(e, f[1]);
                    break;
                }
                case 'R':
                {
                    int h = int.Parse(f[0]);
                    Entity e;
                    if (!helpers.TryGetValue(h, out e) || generators.Contains(e)) break;
                    Remove(e);
                    helpers.Remove(h);
                    break;
                }
                case 'V':
                {
                    var e = Actor(f[0]);
                    if (e == null) break;
                    int id = int.Parse(f[1]), count = int.Parse(f[3]);
                    double first = double.Parse(f[2], CultureInfo.InvariantCulture), gap = double.Parse(f[4], CultureInfo.InvariantCulture);
                    bool aimed = f[5] == "1";
                    double middle = AngleToWorld(first + gap * (count - 1) / 2);
                    if (aimed)
                    {
                        var p = Nearest(e, 30);
                        if (p != null) middle = Math.Atan2(p.Y - e.Y, p.X - e.X) * 180 / Math.PI;
                    }
                    LibraryShots.Fire(e, id, e.X, e.Y, middle, time, count, gap);
                    break;
                }
                case 'A':
                {
                    ushort origin;
                    if (!Manager.GameData.IdToObjectType.TryGetValue(f[5].Trim(), out origin)) origin = core.ObjectType;
                    IceSculptorFire.Blast(this, core, origin, WorldX(F(f[0]), F(f[1])), WorldY(F(f[0]), F(f[1])), F(f[2]), int.Parse(f[3]),
                        uint.Parse(f[4], NumberStyles.HexNumber));
                    break;
                }
            }
        }

        private Player Nearest(Entity from, double range)
        {
            Player best = null;
            double bestD = range * range;
            foreach (var p in Players.Values)
            {
                if (p.Owner != this || p.HasConditionEffect(ConditionEffects.Invisible)) continue;
                double d = (p.X - from.X) * (p.X - from.X) + (p.Y - from.Y) * (p.Y - from.Y);
                if (d <= bestD) { bestD = d; best = p; }
            }
            return best;
        }

    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
