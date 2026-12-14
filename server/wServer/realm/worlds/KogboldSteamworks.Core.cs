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
        internal const int WakeVulnerableMs = 600, PresenceMs = 4030, WindupMs = 5240;
        internal const int DoorX = 153, DoorTop = 189, DoorBottom = 193, DoorMs = 23690;

        private static readonly string[] Order = { "windup", "t90", "pushapart", "t70", "crush", "t48", "sawblade", "t33", "fury", "t17", "storm", "death" };
        private static readonly Dictionary<string, double> Marks = new Dictionary<string, double>
        {
            { "windup", 0.90 }, { "pushapart", 0.70 }, { "crush", 0.48 }, { "sawblade", 0.33 }, { "fury", 0.17 }, { "storm", 0 }
        };

        private sealed class Ev
        {
            public char Kind;
            public int Ms;
            public string[] F;
        }

        private sealed class Segment
        {
            public string Name;
            public int Length;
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
                using (var s = typeof(KogboldSteamworks).Assembly.GetManifestResourceStream("wServer.realm.worlds.kogbold.show.txt"))
                using (var r = new System.IO.StreamReader(s))
                {
                    string line;
                    while ((line = r.ReadLine()) != null)
                    {
                        if (line.Length == 0) continue;
                        if (line[0] == '#')
                        {
                            var h = line.Substring(1).Trim().Split(' ');
                            seg = new Segment { Name = h[0], Length = int.Parse(h[1]) };
                            all[seg.Name] = seg;
                            continue;
                        }
                        char kind = line[0];
                        int keep = kind == 'S' ? 6 : kind == 'F' ? 4 : kind == 'T' ? 4 : kind == 'L' || kind == 'N' ? 2 : kind == 'A' ? 7 : 99;
                        var parts = line.Substring(2).Split(new[] { ' ' }, keep);
                        var ev = new Ev { Kind = kind, Ms = int.Parse(parts[0]), F = parts.Skip(1).ToArray() };
                        (kind == 'F' ? seg.Floor : seg.Events).Add(ev);
                    }
                }
                foreach (var g in all.Values) g.Events.Sort((a, b) => a.Ms.CompareTo(b.Ms));
                return show = all;
            }
        }

        private Entity core;
        private int stage = -1;
        private double stageClock;
        private int nextEvent, lap;
        private double wokeAt = -1;
        private bool presenceSaid, finished;
        private readonly Dictionary<int, Entity> helpers = new Dictionary<int, Entity>();
        private readonly List<Entity> generators = new List<Entity>();
        private double fightAt = -1;
        internal bool DoorShut { get; private set; }
        private double generatorsGoneAt = -1;

        internal Entity Core { get { return core; } }
        internal string StageName { get { return stage < 0 ? (core == null ? "none" : wokeAt < 0 ? "asleep" : "waking") : finished ? "done" : Order[stage]; } }
        internal int GeneratorsAlive { get { return generators.Count(g => g.Owner == this); } }
        internal int Laps { get { return lap; } }

        private void AddCore()
        {
            if (core != null) return;
            core = Add("KSW Factory Control Core", CoreX, CoreY);
            Hold(core, ConditionEffectIndex.Invulnerable, true);
        }

        internal static void Hold(Entity e, ConditionEffectIndex effect, bool on)
        {
            if (e == null) return;
            bool has = e.HasConditionEffect((ConditionEffects)ConditionEffect.Flag(effect));
            if (has == on) return;
            e.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = on ? -1 : 0 });
        }

        private void StepCore(RealmTime time)
        {
            if (core == null || finished) return;
            if (stage < 0)
            {
                if (wokeAt < 0)
                {
                    if (Players.Values.Any(p => p.Owner == this && Inside(p, InnerLeft, InnerTop, InnerRight, InnerBottom))) wokeAt = Clock;
                    return;
                }
                double since = Clock - wokeAt;
                if (since >= WakeVulnerableMs && since < PresenceMs) Hold(core, ConditionEffectIndex.Invulnerable, false);
                if (since >= PresenceMs && !presenceSaid)
                {
                    presenceSaid = true;
                    Hold(core, ConditionEffectIndex.Invulnerable, true);
                    Say(core, "Hostile presence detected...");
                }
                if (since >= WindupMs)
                {
                    var c = core as Enemy;
                    if (c != null) c.HP = c.MaxHP;
                    core.UpdateCount++;
                    fightAt = Clock;
                    Begin(0, time);
                }
                return;
            }
            if (!DoorShut && Clock >= fightAt + DoorMs) Door(true);
            var seg = Show()[Order[stage]];
            stageClock += time.thisTickTimes * Speed;
            while (nextEvent < seg.Events.Count && seg.Events[nextEvent].Ms <= stageClock)
                Play(seg.Events[nextEvent++], time);
            Guard(seg, time);
            if (finished) return;
            if (stageClock >= seg.Length) Next(time);
        }

        private bool IsProtocol { get { return stage >= 0 && Marks.ContainsKey(Order[stage]); } }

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
            double mark = Marks[Order[stage]];
            c.HpFloor = Math.Max(1, (int)Math.Ceiling(mark * c.MaxHP));
            bool shielded = generators.Any(g => g.Owner == this);
            if (!shielded && generatorsGoneAt < 0 && generators.Count > 0) generatorsGoneAt = Clock;
            Hold(core, ConditionEffectIndex.Invulnerable, shielded || generators.Count == 0 && lap == 0 || generatorsGoneAt >= 0 && Clock < generatorsGoneAt + 200);
            Hold(core, ConditionEffectIndex.Armored, Armored(Order[stage], stageClock));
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
                case "crush": return ms >= 15080 && ms < 27130;
                case "sawblade": return ms >= 11840 && (ms - 11840) % 7840 < 2000;
                default: return false;
            }
        }

        private void Next(RealmTime time)
        {
            string name = Order[stage];
            var c = core as Enemy;
            bool passed = !IsProtocol || c != null && c.HP <= c.HpFloor;
            if (!passed)
            {
                ClearHelpers(true);
                stageClock = 0;
                nextEvent = 0;
                lap++;
                ApplyFloor(Show()[name]);
                return;
            }
            if (name == "death")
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
            generatorsGoneAt = -1;
            stage = index;
            stageClock = 0;
            nextEvent = 0;
            lap = 0;
            var c = core as Enemy;
            if (c != null && Order[stage] == "death") c.HpFloor = Math.Max(1, c.HP);
            Hold(core, ConditionEffectIndex.Invulnerable, true);
            ApplyFloor(Show()[Order[stage]]);
        }

        private void ApplyFloor(Segment seg)
        {
            foreach (var ev in seg.Floor) SetGround(int.Parse(ev.F[0]), int.Parse(ev.F[1]), Ground(ev.F[2]));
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

        private void Door(bool shut)
        {
            DoorShut = shut;
            ushort wall = Manager.GameData.IdToObjectType["KSW Steel Wall"];
            for (int y = DoorTop; y <= DoorBottom; y++)
            {
                if (shut) SetGround(DoorX, y, Ground("KSW Void No Walk"));
                PutObject(DoorX, y, shut ? wall : (ushort)0);
            }
        }

        private void Finish(RealmTime time)
        {
            finished = true;
            ClearHelpers(false);
            float x = core.X, y = core.Y;
            var c = core as Enemy;
            if (c != null && core.Owner == this)
            {
                c.HpFloor = 0;
                c.Death(time);
            }
            Add("Realm Portal", x, y);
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
                    if (lap == 0) Say(core, f[0]);
                    break;
                case 'N':
                    if (lap == 0) { core.Name = f[0]; core.UpdateCount++; }
                    break;
                case 'Y':
                    core.SetPresentationStyle(f[0] == "-" ? "" : f[0], time);
                    break;
                case 'M':
                    core.Move(F(f[0]), F(f[1]));
                    core.UpdateCount++;
                    break;
                case 'T':
                    SetGround(int.Parse(f[0]), int.Parse(f[1]), Ground(f[2]));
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
                    e = Add(kind, F(f[2]), F(f[3]));
                    if (f[1] != "-") e.SetPresentationStyle(f[1], time);
                    helpers[h] = e;
                    if (generator)
                    {
                        generators.Add(e);
                        e.ApplyConditionEffect(new ConditionEffect
                        {
                            Effect = ConditionEffectIndex.Invulnerable, DurationMS = (int)((Order[stage] == "windup" ? 12850 : 6840) / Speed)
                        });
                    }
                    break;
                }
                case 'H':
                {
                    var e = Actor(f[0]);
                    if (e != null && !generators.Contains(e)) e.Move(F(f[1]), F(f[2]));
                    break;
                }
                case 'Z':
                {
                    var e = Actor(f[0]);
                    if (e != null) e.SetPresentationStyle(f[1] == "-" ? "" : f[1], time);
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
                    double middle = first + gap * (count - 1) / 2;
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
                    IceSculptorFire.Blast(this, core, origin, F(f[0]), F(f[1]), F(f[2]), int.Parse(f[3]),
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
// Last modified by raymond at 1:10 AM EST December 14th, 2026
