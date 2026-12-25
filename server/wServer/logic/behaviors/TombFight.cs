using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal sealed class TombScript
    {
        internal sealed class Phase
        {
            public double Line;
            public bool Artifacts;
            public int Length;
            public string Text = "", TextOdds = "";
            public readonly List<(int ms, int id, int count, double gap, bool aimed, double first)> Volleys =
                new List<(int, int, int, double, bool, double)>();
            public readonly List<(int ms, int length, ConditionEffectIndex effect)> Windows = new List<(int, int, ConditionEffectIndex)>();
            public readonly List<(int ms, string text, string odds)> Lines = new List<(int, string, string)>();
            public readonly List<(double under, string text, string odds)> HealthLines = new List<(double, string, string)>();
            public readonly List<(int ms, double dx, double dy)> Path = new List<(int, double, double)>();
            public int Turn = -1;
        }

        internal const string Resource = "wServer.realm.worlds.tomb.fight.txt";
        private static Dictionary<string, List<Phase>> all;

        internal static List<Phase> Of(string boss)
        {
            if (all == null) all = Read();
            return all.TryGetValue(boss, out var p) ? p : null;
        }

        private static Dictionary<string, List<Phase>> Read()
        {
            var d = new Dictionary<string, List<Phase>>();
            List<Phase> boss = null;
            Phase ph = null;
            var inv = CultureInfo.InvariantCulture;
            using (var s = typeof(RealmManager).Assembly.GetManifestResourceStream(Resource))
            using (var r = new StreamReader(s))
            {
                string line;
                while ((line = r.ReadLine()) != null)
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    var w = line.Split(' ');
                    if (w[0] == "boss") { d[line.Substring(5)] = boss = new List<Phase>(); continue; }
                    if (w[0] == "phase" && boss != null)
                    {
                        var (odds, text) = Odds(w.Skip(5));
                        boss.Add(ph = new Phase
                        {
                            Line = double.Parse(w[2], inv), Artifacts = w[3] == "1", Length = int.Parse(w[4]), Text = text, TextOdds = odds
                        });
                        continue;
                    }
                    if (ph == null) continue;
                    switch (w[0])
                    {
                        case "v":
                            ph.Volleys.Add((int.Parse(w[1]), int.Parse(w[2]), int.Parse(w[3]), double.Parse(w[4], inv), w[5] == "a",
                                double.Parse(w[6], inv)));
                            break;
                        case "c":
                            ph.Windows.Add((int.Parse(w[1]), int.Parse(w[2]),
                                w[3] == "Armored" ? ConditionEffectIndex.Armored : ConditionEffectIndex.Invulnerable));
                            break;
                        case "s":
                            var (so, st) = Odds(w.Skip(2));
                            ph.Lines.Add((int.Parse(w[1]), st, so));
                            break;
                        case "h":
                            var (ho, ht) = Odds(w.Skip(2));
                            ph.HealthLines.Add((double.Parse(w[1], inv), ht, ho));
                            break;
                        case "m":
                            ph.Path.Add((int.Parse(w[1]), double.Parse(w[2], inv), double.Parse(w[3], inv)));
                            break;
                    }
                }
            }
            foreach (var b in d.Values)
                foreach (var p in b)
                {
                    p.Volleys.Sort((a, c) => a.ms.CompareTo(c.ms));
                    var lines = p.Lines.OrderBy(l => l.ms).ToList();
                    p.Lines.Clear();
                    p.Lines.AddRange(lines);
                    double turned = 0;
                    for (int i = 1; i < p.Path.Count; i++)
                    {
                        double a0 = Math.Atan2(p.Path[i - 1].dy, p.Path[i - 1].dx), a1 = Math.Atan2(p.Path[i].dy, p.Path[i].dx);
                        turned += Math.IEEERemainder(a1 - a0, 2 * Math.PI);
                    }
                    if (Math.Abs(turned) > 0.1) p.Turn = Math.Sign(turned);
                }
            return d;
        }

        private static (string odds, string text) Odds(IEnumerable<string> words)
        {
            string t = string.Join(" ", words);
            if (!t.StartsWith('@')) return ("", t);
            int sp = t.IndexOf(' ');
            return sp < 0 ? (t, "") : (t.Substring(0, sp), t.Substring(sp + 1));
        }
    }

    internal class TombFight : Behavior
    {
        private static readonly Dictionary<string, (string name, string artifact)> Who = new Dictionary<string, (string, string)>
        {
            { "Tomb Defender", ("Bes", "Pyramid Artifact") },
            { "Tomb Support", ("Nut", "Sphinx Artifact") },
            { "Tomb Attacker", ("Geb", "Nile Artifact") },
        };
        private const int Bubble = 10, SpawnLinesBy = 400;
        internal const double AimRange = 20, PathSpeed = 8;
        internal const double CircleSpeed = 3.5, MinRadius = 3, MaxRadius = 8, DashOver = 6;
        internal const int StillAfterWaking = 200;

        internal sealed class Fight
        {
            public List<TombScript.Phase> Phases;
            public string Name, Artifact;
            public bool Engaged;
            public int Phase, Ms, Loop, NextVolley, NextLine, SinceWake, Turn;
            public int NextHealthLine;
            public bool HealthLineDue;
            public double AnchorX, AnchorY;
            public bool Invulnerable, Armored;
            public int Volleys;
            public readonly List<string> Fired = new List<string>();
            public Dictionary<string, int> Picks;
        }

#pragma warning disable CS0649
        internal static int ForcedLines;
#pragma warning restore CS0649

        private static readonly ConditionalWeakTable<World, Dictionary<string, int>> picks = new ConditionalWeakTable<World, Dictionary<string, int>>();

        private static bool Says(Fight f, string odds)
        {
            if (odds.Length == 0) return true;
            string o = odds.Substring(1);
            int colon = o.IndexOf(':');
            if (colon < 0)
                return ForcedLines == 1 || (ForcedLines == 0 && Random.NextDouble() < double.Parse(o, CultureInfo.InvariantCulture));
            string group = o.Substring(0, colon);
            var pick = o.Substring(colon + 1).Split('/');
            if (!f.Picks.TryGetValue(group, out int mine))
                f.Picks[group] = mine = ForcedLines > 0 ? Math.Min(ForcedLines, int.Parse(pick[1])) : 1 + Random.Next(int.Parse(pick[1]));
            var run = pick[0].Split('-');
            return mine >= int.Parse(run[0]) && mine <= int.Parse(run[run.Length - 1]);
        }

        private static readonly ConditionalWeakTable<Entity, Fight> fights = new ConditionalWeakTable<Entity, Fight>();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var me = host as Enemy;
            if (me == null || host.Owner == null) return;
            var f = state as Fight;
            if (f == null)
            {
                state = f = Start(host);
                if (f == null) return;
            }
            f.SinceWake += time.thisTickTimes;
            if (!f.Engaged)
            {
                if (me.HP >= me.MaxHP)
                {
                    Walk(host, f, f.Phases[0], time);
                    return;
                }
                f.Engaged = true;
                TombAncients.Log(f.Name + " engaged at " + me.HP + "/" + me.MaxHP);
            }
            double share = NestFire.Share(host) * 100;
            HealthLines(host, f, share);
            while (f.Phase + 1 < f.Phases.Count && share < f.Phases[f.Phase + 1].Line)
                Enter(host, f, f.Phase + 1, time);

            var ph = f.Phases[f.Phase];
            int from = f.Ms, to = f.Ms + time.thisTickTimes;
            Play(host, f, ph, from, to, time);
            f.Ms = to;
            if (ph.Length > 0 && f.Ms >= ph.Length)
            {
                f.Ms -= ph.Length;
                f.Loop++;
                f.NextVolley = f.NextLine = 0;
                Play(host, f, ph, 0, f.Ms, time);
            }
            Windows(host, f, ph);
            Walk(host, f, ph, time);
        }

        private static void HealthLines(Entity host, Fight f, double share)
        {
            var lines = f.Phases[0].HealthLines;
            if (f.HealthLineDue)
            {
                var l = lines[f.NextHealthLine++];
                if (Says(f, l.odds)) NestFire.Say(host, f.Name, l.text, Bubble);
                f.HealthLineDue = false;
            }
            else if (f.NextHealthLine < lines.Count && share < lines[f.NextHealthLine].under)
                f.HealthLineDue = true;
        }

        private static Fight Start(Entity host)
        {
            string boss = host.ObjectDesc.ObjectId;
            var phases = TombScript.Of(boss);
            if (phases == null || phases.Count == 0 || !Who.ContainsKey(boss)) return null;
            var tomb = host.Owner as TombAncients;
            var f = new Fight
            {
                Phases = phases, Name = Who[boss].name, Artifact = Who[boss].artifact, Turn = phases[0].Turn,
                AnchorX = tomb?.Anchor?.X ?? host.X, AnchorY = tomb?.Anchor?.Y ?? host.Y,
                Picks = host.Owner != null ? picks.GetValue(host.Owner, _ => new Dictionary<string, int>()) : new Dictionary<string, int>()
            };
            fights.Remove(host);
            fights.Add(host, f);
            foreach (var l in phases[0].Lines.Where(l => l.ms <= SpawnLinesBy))
                if (Says(f, l.odds)) NestFire.Say(host, f.Name, l.text, Bubble);
            f.NextLine = phases[0].Lines.Count(l => l.ms <= SpawnLinesBy);
            TombAncients.Log(f.Name + " wakes at " + host.X + "," + host.Y);
            return f;
        }

        private static void Enter(Entity host, Fight f, int phase, RealmTime time)
        {
            f.Phase = phase;
            f.Ms = f.Loop = f.NextVolley = f.NextLine = 0;
            var ph = f.Phases[phase];
            f.Turn = ph.Turn;
            if (ph.Text.Length > 0 && Says(f, ph.TextOdds)) NestFire.Say(host, f.Name, ph.Text, Bubble);
            if (ph.Artifacts)
                for (int i = 1; i <= 3; i++)
                    NestFire.Make(host.Owner, f.Artifact + " " + i, host.X, host.Y);
            TombAncients.Log(f.Name + " phase " + phase + " at " + (NestFire.Share(host) * 100).ToString("0.0") + "%"
                + (ph.Artifacts ? " with artifacts" : ""));
        }

        private static void Play(Entity host, Fight f, TombScript.Phase ph, int from, int to, RealmTime time)
        {
            while (f.NextVolley < ph.Volleys.Count && ph.Volleys[f.NextVolley].ms < to)
            {
                var v = ph.Volleys[f.NextVolley++];
                if (v.ms < from) continue;
                double aim = v.aimed ? TdFire.Aim(host, AimRange) : double.NaN;
                if (double.IsNaN(aim)) TdFire.First(host, time, v.id, v.first, v.count, v.gap);
                else LibraryShots.Fire(host, v.id, host.X, host.Y, aim, time, v.count, v.gap);
                f.Volleys++;
                if (f.Fired.Count < 400) f.Fired.Add(v.id + "x" + v.count);
            }
            while (f.NextLine < ph.Lines.Count && ph.Lines[f.NextLine].ms < to)
            {
                var l = ph.Lines[f.NextLine++];
                if (l.ms >= from && f.Loop == 0 && Says(f, l.odds)) NestFire.Say(host, f.Name, l.text, Bubble);
            }
        }

        private static void Windows(Entity host, Fight f, TombScript.Phase ph)
        {
            bool inv = false, arm = false;
            foreach (var w in ph.Windows)
                if (f.Ms >= w.ms && f.Ms < w.ms + w.length)
                {
                    if (w.effect == ConditionEffectIndex.Armored) arm = true;
                    else inv = true;
                }
            if (inv != f.Invulnerable) NestFire.On(host, ConditionEffectIndex.Invulnerable, f.Invulnerable = inv);
            if (arm != f.Armored) NestFire.On(host, ConditionEffectIndex.Armored, f.Armored = arm);
        }

        private static void Walk(Entity host, Fight f, TombScript.Phase ph, RealmTime time)
        {
            if (ph.Path.Count == 0 || f.SinceWake <= StillAfterWaking) return;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed) || host.HasConditionEffect(ConditionEffects.Petrified)) return;
            int ms = f.Phase == 0 ? f.SinceWake : f.Ms;
            if (ph.Length > 0) ms %= ph.Length;
            int i = Math.Max(0, Math.Min(ph.Path.Count - 1, ms / 200));
            var a = ph.Path[i];
            var b = i + 1 < ph.Path.Count ? ph.Path[i + 1] : a;
            double t = b.ms > a.ms ? Math.Max(0, Math.Min(1, (ms - a.ms) / (double)(b.ms - a.ms))) : 0;
            double px = a.dx + (b.dx - a.dx) * t, py = a.dy + (b.dy - a.dy) * t;
            double pathSpeed = b.ms > a.ms ? Math.Sqrt((b.dx - a.dx) * (b.dx - a.dx) + (b.dy - a.dy) * (b.dy - a.dy)) * 1000 / (b.ms - a.ms) : 0;
            if (pathSpeed > DashOver)
            {
                NestFire.Toward(host, time, f.AnchorX + px, f.AnchorY + py, PathSpeed);
                return;
            }
            Circle(host, f, Math.Max(MinRadius, Math.Min(MaxRadius, Math.Sqrt(px * px + py * py))), time);
        }

        private static void Circle(Entity host, Fight f, double radius, RealmTime time)
        {
            double dx = host.X - f.AnchorX, dy = host.Y - f.AnchorY, r = Math.Sqrt(dx * dx + dy * dy);
            double step = CircleSpeed * time.thisTickTimes / 1000.0;
            double angle = r < 0.01 ? 0 : Math.Atan2(dy, dx);
            double dr = Math.Max(-step / 2, Math.Min(step / 2, radius - r));
            double nr = Math.Max(0.5, r + dr);
            double dAngle = f.Turn * Math.Sqrt(Math.Max(0, step * step - dr * dr)) / nr;
            for (int tries = 0; tries < 2; tries++)
            {
                double na = angle + dAngle;
                if (host.ValidateAndMove((float)(f.AnchorX + nr * Math.Cos(na)), (float)(f.AnchorY + nr * Math.Sin(na))))
                {
                    host.UpdateCount++;
                    return;
                }
                f.Turn = -f.Turn;
                dAngle = -dAngle;
            }
        }

        internal static string Describe(Entity e)
        {
            if (!fights.TryGetValue(e, out var f)) return "asleep";
            return (f.Engaged ? "p" + f.Phase + "@" + f.Ms + (f.Loop > 0 ? "L" + f.Loop : "") : "idle") + "/v" + f.Volleys
                + (f.Invulnerable ? "/inv" : "") + (f.Armored ? "/arm" : "")
                + (e.HasConditionEffect(ConditionEffects.Paralyzed) ? "/par" : "") + (e.HasConditionEffect(ConditionEffects.Stasis) ? "/stasis" : "");
        }

        internal static IReadOnlyList<string> Fired(Entity e)
        {
            return fights.TryGetValue(e, out var f) ? f.Fired : (IReadOnlyList<string>)new string[0];
        }
    }

    internal static class TombTraps
    {
        internal const int Every = 3000, Flight = 1600;
        internal const double BlastOffset = 0.2;
        internal const double OnSwitch = 0.55;
        internal const int Count = 1200, SwitchTurns = 1000;
        internal const double Room = 10;
    }

    internal static class TombPriests
    {
        internal const int HealAmount = 100, HealEvery = 400;
        internal const double HealRange = 12;
        internal const double ExplodeUnder = 0.1, BlackUnder = 1 / 3.0, PriestYellowUnder = 0.85, PriestessYellowUnder = 0.75;
        internal const int BurstAt = 1000;
        internal const double Chase = 0.53;
        internal const string PriestName = "Worshipping Priest", PriestessName = "Worshipping Priestess";
    }

    internal class TombPriestStages : Behavior
    {
        private readonly string name, yellowLine, blackLine;
        private readonly double yellowUnder, yellowPeriod, yellowChance, blackChance;
        private readonly int yellowRepeats;

        private sealed class Stages
        {
            public bool Yellow, Black;
            public int GrowMs = -1;
        }

        public TombPriestStages(string name, double yellowUnder, double yellowPeriod, int yellowRepeats, string yellowLine, double yellowChance,
            string blackLine, double blackChance)
        {
            this.name = name; this.yellowUnder = yellowUnder; this.yellowPeriod = yellowPeriod; this.yellowRepeats = yellowRepeats;
            this.yellowLine = yellowLine; this.yellowChance = yellowChance; this.blackLine = blackLine; this.blackChance = blackChance;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Stages();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Stages;
            if (s == null || host.Owner == null) return;
            double share = NestFire.Share(host);
            if (s.GrowMs >= 0)
            {
                s.GrowMs += time.thisTickTimes;
                int size = s.GrowMs >= 400 ? 130 : s.GrowMs >= 200 ? 120 : host.Size;
                if (size > host.Size) { host.Size = size; host.UpdateCount++; }
                if (s.GrowMs >= 400) s.GrowMs = -1;
            }
            if (!s.Yellow && share < yellowUnder)
            {
                s.Yellow = true;
                s.GrowMs = 0;
                NestFire.Flash(host, 0xFFFF00, yellowPeriod, yellowRepeats);
                if (Random.NextDouble() < yellowChance) NestFire.Say(host, name, yellowLine, 10);
            }
            if (!s.Black && share < TombPriests.BlackUnder)
            {
                s.Black = true;
                NestFire.Flash(host, 0x000000, 1.0, 100);
                if (Random.NextDouble() < blackChance) NestFire.Say(host, name, blackLine, 10);
            }
        }
    }

    internal class TombPriestBurst : Behavior
    {
        private const double LineChance = 2 / 6.0;
        private readonly bool priestess;

        public TombPriestBurst(bool priestess) { this.priestess = priestess; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var me = host as Enemy;
            if (me == null || host.Owner == null) return;
            if (priestess && (TombFight.ForcedLines == 1 || (TombFight.ForcedLines == 0 && Random.NextDouble() < LineChance)))
                NestFire.Say(host, TombPriests.PriestessName, "The power... it's too much!", 10);
            TdFire.First(host, time, 0, 0, 12, 30);
            me.Death(time);
        }
    }

    internal class TombSarcophagus : Behavior
    {
        internal const double FireUnder = 0.8;
        private static readonly int[] Rings = { 12, 16, 20 };
        private static readonly double[] RingFirst = { 270, 274, 270 }, RingGap = { 30, 22, 18 };
        internal const int RingEvery = 1000;

        private sealed class Sarc
        {
            public int Fired = -1, Ms;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Sarc();
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => (e.Host.Owner as TombAncients)?.SarcophagusDied(e.Host, e.Time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Sarc;
            if (s == null || host.Owner == null) return;
            if (s.Fired < 0)
            {
                if (NestFire.Share(host) >= FireUnder) return;
                s.Fired = 0;
                s.Ms = RingEvery;
            }
            if (s.Fired >= Rings.Length) return;
            s.Ms += time.thisTickTimes;
            if (s.Ms < RingEvery) return;
            s.Ms = 0;
            int i = s.Fired++;
            TdFire.First(host, time, 0, RingFirst[i], Rings[i], RingGap[i]);
        }
    }
    internal sealed class TombVolley
    {
        public readonly bool Aimed;
        public readonly int Id, Count, Every, At;
        public readonly double First, Gap, Range;

        private TombVolley(bool aimed, double range, int id, int count, double first, double gap, int every, int at)
        {
            Aimed = aimed; Range = range; Id = id; Count = count; First = first; Gap = gap; Every = every; At = at;
        }

        internal static TombVolley Ring(int id, int count, double first, double gap, int every, int at = 0, double near = 0)
        {
            return new TombVolley(false, near, id, count, first, gap, every, at);
        }

        internal static TombVolley Aim(double range, int id, int count, double gap, int every, int at = 0)
        {
            return new TombVolley(true, range, id, count, 0, gap, every, at);
        }

        internal static TombVolley[] Burst(int n, int apart, Func<int, int, TombVolley> volley)
        {
            return Enumerable.Range(0, n).Select(k => volley(k, k * apart)).ToArray();
        }
    }

    internal sealed class TombPhase
    {
        public readonly double Under;
        public readonly TombVolley[] Volleys;

        public TombPhase(double under, params TombVolley[] volleys) { Under = under; Volleys = volleys; }
    }

    internal class TombGuard : Behavior, IShootsProjectiles
    {
        private readonly TombPhase[] phases;

        private sealed class Clock
        {
            public int Phase = -1;
            public int[] Wait;
        }

        public TombGuard(params TombPhase[] phases) { this.phases = phases; }

        public TombGuard(params TombVolley[] volleys) : this(new TombPhase(1, volleys)) { }

        public IEnumerable<int> ProjectileIds { get { return phases.SelectMany(p => p.Volleys).Select(v => v.Id).Distinct(); } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Clock();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Clock;
            if (s == null || host.Owner == null) return;
            double share = NestFire.Share(host);
            int phase = Math.Max(0, s.Phase);
            while (phase + 1 < phases.Length && share < phases[phase + 1].Under) phase++;
            var volleys = phases[phase].Volleys;
            bool entered = phase != s.Phase;
            if (entered)
            {
                s.Phase = phase;
                s.Wait = volleys.Select(v => v.At).ToArray();
            }
            for (int i = 0; i < volleys.Length; i++)
            {
                if (s.Wait[i] == int.MaxValue) continue;
                if (!entered) s.Wait[i] -= time.thisTickTimes;
                if (s.Wait[i] > 0) continue;
                if (host.HasConditionEffect(ConditionEffects.Stunned)) { s.Wait[i] = 0; continue; }
                Fire(host, time, volleys[i]);
                s.Wait[i] = volleys[i].Every > 0 ? volleys[i].Every + Math.Max(s.Wait[i], -time.thisTickTimes) : int.MaxValue;
            }
        }

        private static void Fire(Entity host, RealmTime time, TombVolley v)
        {
            var player = v.Range > 0 ? host.GetNearestEntity(v.Range, null) : null;
            if (v.Range > 0 && player == null) return;
            if (!v.Aimed) { TdFire.First(host, time, v.Id, v.First, v.Count, v.Gap); return; }
            if (player != null) TdFire.At(host, time, v.Id, Math.Atan2(player.Y - host.Y, player.X - host.X) * 180 / Math.PI, v.Count, v.Gap);
        }
    }

    internal class TombMummyBurst : Behavior, IShootsProjectiles
    {
        public IEnumerable<int> ProjectileIds { get { yield return 0; } }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var me = host as Enemy;
            if (me == null || host.Owner == null) return;
            double aim = TdFire.Aim(host, 15);
            TdFire.First(host, time, 0, double.IsNaN(aim) ? 0 : aim - 180, 12, 30);
            me.Death(time);
        }
    }

    internal class TombSay : Behavior
    {
        private readonly string name, line;
        private readonly int bubble;

        public TombSay(string name, string line, int bubble) { this.name = name; this.line = line; this.bubble = bubble; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var player = host.GetNearestEntity(20, null);
            NestFire.Say(host, name, line.Replace("{PLAYER}", player == null ? "" : player.Name), bubble);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 1:47 PM EST December 25th, 2026
