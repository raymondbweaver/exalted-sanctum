using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{
    internal sealed class TombScript
    {
        internal sealed class Phase
        {
            public double Line;
            public bool Artifacts;
            public int Length;
            public string Text = "";
            public readonly List<(int ms, int id, int count, double gap, bool aimed, double first)> Volleys =
                new List<(int, int, int, double, bool, double)>();
            public readonly List<(int ms, int length, ConditionEffectIndex effect)> Windows = new List<(int, int, ConditionEffectIndex)>();
            public readonly List<(int ms, string text)> Lines = new List<(int, string)>();
            public readonly List<(int ms, double dx, double dy)> Path = new List<(int, double, double)>();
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
                    switch (w[0])
                    {
                        case "boss":
                            d[line.Substring(5)] = boss = new List<Phase>();
                            break;
                        case "phase":
                            boss.Add(ph = new Phase
                            {
                                Line = double.Parse(w[2], inv), Artifacts = w[3] == "1", Length = int.Parse(w[4]),
                                Text = string.Join(" ", w.Skip(5))
                            });
                            break;
                        case "v":
                            ph.Volleys.Add((int.Parse(w[1]), int.Parse(w[2]), int.Parse(w[3]), double.Parse(w[4], inv), w[5] == "a",
                                double.Parse(w[6], inv)));
                            break;
                        case "c":
                            ph.Windows.Add((int.Parse(w[1]), int.Parse(w[2]),
                                w[3] == "Armored" ? ConditionEffectIndex.Armored : ConditionEffectIndex.Invulnerable));
                            break;
                        case "s":
                            ph.Lines.Add((int.Parse(w[1]), string.Join(" ", w.Skip(2))));
                            break;
                        case "m":
                            ph.Path.Add((int.Parse(w[1]), double.Parse(w[2], inv), double.Parse(w[3], inv)));
                            break;
                    }
                }
            }
            foreach (var b in d.Values)
                foreach (var p in b)
                    p.Volleys.Sort((a, c) => a.ms.CompareTo(c.ms));
            return d;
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

        internal sealed class Fight
        {
            public List<TombScript.Phase> Phases;
            public string Name, Artifact;
            public bool Engaged;
            public int Phase, Ms, Loop, NextVolley, NextLine;
            public double AnchorX, AnchorY;
            public bool Invulnerable, Armored;
            public int Volleys;
            public readonly List<string> Fired = new List<string>();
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
            if (!f.Engaged)
            {
                if (me.HP >= me.MaxHP) return;
                f.Engaged = true;
                TombAncients.Log(f.Name + " engaged at " + me.HP + "/" + me.MaxHP);
            }
            double share = NestFire.Share(host) * 100;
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

        private static Fight Start(Entity host)
        {
            string boss = host.ObjectDesc.ObjectId;
            var phases = TombScript.Of(boss);
            if (phases == null || phases.Count == 0 || !Who.ContainsKey(boss)) return null;
            var tomb = host.Owner as TombAncients;
            var f = new Fight
            {
                Phases = phases, Name = Who[boss].name, Artifact = Who[boss].artifact,
                AnchorX = tomb?.Anchor?.X ?? host.X, AnchorY = tomb?.Anchor?.Y ?? host.Y
            };
            fights.Remove(host);
            fights.Add(host, f);
            foreach (var l in phases[0].Lines.Where(l => l.ms <= SpawnLinesBy))
                NestFire.Say(host, f.Name, l.text, Bubble);
            f.NextLine = phases[0].Lines.Count(l => l.ms <= SpawnLinesBy);
            TombAncients.Log(f.Name + " wakes at " + host.X + "," + host.Y);
            return f;
        }

        private static void Enter(Entity host, Fight f, int phase, RealmTime time)
        {
            f.Phase = phase;
            f.Ms = f.Loop = f.NextVolley = f.NextLine = 0;
            var ph = f.Phases[phase];
            if (ph.Text.Length > 0) NestFire.Say(host, f.Name, ph.Text, Bubble);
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
                else LibraryShots.Fire(host, v.id, host.X, host.Y, aim, time, v.count, v.gap, true);
                f.Volleys++;
                if (f.Fired.Count < 400) f.Fired.Add(v.id + "x" + v.count);
            }
            while (f.NextLine < ph.Lines.Count && ph.Lines[f.NextLine].ms < to)
            {
                var l = ph.Lines[f.NextLine++];
                if (l.ms >= from && f.Loop == 0) NestFire.Say(host, f.Name, l.text, Bubble);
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
            if (ph.Path.Count == 0) return;
            int i = Math.Max(0, Math.Min(ph.Path.Count - 1, f.Ms / 200));
            var a = ph.Path[i];
            var b = i + 1 < ph.Path.Count ? ph.Path[i + 1] : a;
            double t = b.ms > a.ms ? Math.Max(0, Math.Min(1, (f.Ms - a.ms) / (double)(b.ms - a.ms))) : 0;
            NestFire.Toward(host, time, f.AnchorX + a.dx + (b.dx - a.dx) * t, f.AnchorY + a.dy + (b.dy - a.dy) * t, PathSpeed);
        }

        internal static string Describe(Entity e)
        {
            if (!fights.TryGetValue(e, out var f)) return "asleep";
            return (f.Engaged ? "p" + f.Phase + "@" + f.Ms + (f.Loop > 0 ? "L" + f.Loop : "") : "idle") + "/v" + f.Volleys
                + (f.Invulnerable ? "/inv" : "") + (f.Armored ? "/arm" : "");
        }

        internal static IReadOnlyList<string> Fired(Entity e)
        {
            return fights.TryGetValue(e, out var f) ? f.Fired : (IReadOnlyList<string>)new string[0];
        }
    }

    internal class TombSarcophagus : Behavior
    {
        internal const double FireUnder = 0.9;
        private static readonly int[] Rings = { 12, 16, 20 };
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
            int n = Rings[s.Fired++];
            TdFire.First(host, time, 0, 0, n, 360.0 / n);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
