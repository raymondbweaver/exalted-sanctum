using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed partial class PluginEnemyReader
    {
        private const int MaxPhases = 30, MaxSteps = 500, MaxStepDepth = 8;
        private static readonly string[] CompareFields = { "is", "not", "atLeast", "atMost" };

        private readonly List<string[]> worldNames = new List<string[]>();
        private int steps, stepDepth;

        public IEnumerable<string[]> WorldNames { get { return worldNames; } }

        internal JObject ReadBoss(JObject file, string at)
        {
            inPhases = true;
            Known(file, PluginBossKinds.Boss.Select(p => p.Name).Concat(new[] { "enemy", "phases", "loot" }), at);
            var made = PluginLint.Kept(() => ReadParams(Only(file, PluginBossKinds.Boss), PluginBossKinds.Boss, at), new JObject());
            var phases = Parts(file["phases"], at + ", phases", MaxPhases);
            if (phases.Count == 0) throw Refuse(at, "it has no phases");
            var known = new List<string>();
            int faults = PluginLint.Faults;
            foreach (var p in phases)
            {
                var name = p["name"];
                if (name == null || name.Type != JTokenType.String || ((string)name).Trim().Length == 0 || ((string)name).Length > MaxName)
                    throw Refuse(at, "phase " + (known.Count + 1) + " has no name of 1 to " + MaxName + " characters");
                if (known.Contains((string)name)) throw Refuse(at, "it has two phases \"" + name + "\"");
                known.Add((string)name);
            }
            made["phases"] = new JArray(phases.Select((p, i) => PluginLint.Kept(() => ReadPhase(p, known, i, at + ", phase \"" + known[i] + "\""), new JObject(), p)));
            if (PluginLint.Faults == faults)
            {
                AllReached(made["phases"], known, at);
                var unbrought = mustBring.FirstOrDefault(k => !children.Contains(k[1], StringComparer.OrdinalIgnoreCase));
                if (unbrought != null)
                    throw Refuse(unbrought[0], "killed names \"" + unbrought[1] + "\", which no step of this boss spawns");
            }
            if (file["loot"] != null)
            {
                made["loot"] = ReadParts(file["loot"], PluginEnemyKinds.Loot, at + ", loot", "loot row");
                HasLoot = true;
            }
            return made;
        }

        private static JObject Only(JObject o, PluginParam[] ps) { return new JObject(o.Properties().Where(p => ps.Any(q => q.Name == p.Name))); }

        private JObject ReadPhase(JObject phase, List<string> names, int index, string at)
        {
            Known(phase, new[] { "name", "until", "holdHpAt", "shield", "next", "move", "run" }, at);
            var made = new JObject { { "name", names[index] } };
            StartPhase();
            int faults = PluginLint.Faults;
            if (phase["move"] != null) made["move"] = ReadParts(phase["move"], BossMoves, at, "movement");
            made["run"] = ReadSteps(phase["run"] ?? new JArray(), at);
            if (phase["holdHpAt"] != null) made["holdHpAt"] = Value(phase["holdHpAt"], new PluginParam("holdHpAt", PluginParamType.Number, true, 0.001, 1), at);
            ReadShield(phase, made, at);
            stepLost = PluginLint.Faults > faults;
            CheckSaved();
            if (phase["until"] == null)
            {
                if (phase["next"] != null) throw Refuse(at, "it has a next and no until, so it never ends");
                return made;
            }
            var until = ReadUntil(phase["until"], at + ", until");
            made["until"] = until;
            foreach (var test in until["all"] ?? new JArray(until))
            {
                if (test.Count() != 1) continue;
                if (test["hpBelow"] != null && made["holdHpAt"] != null && (double)made["holdHpAt"] > (double)test["hpBelow"])
                    throw Refuse(at, "holdHpAt is above until's hpBelow, so it never ends");
                if (test["done"] != null && Endless((JArray)made["run"])) throw Refuse(at, "it ends when its steps are done, and one of them repeats without times");
            }
            var next = phase["next"];
            if (next == null)
            {
                if (index + 1 == names.Count) throw Refuse(at, "it is the last and has an until: say in next which phase follows");
                next = names[index + 1];
            }
            var all = next is JArray ? next.Children().ToList() : new List<JToken> { next };
            if (all.Count == 0) throw Refuse(at, "next names no phase");
            foreach (var n in all)
                if (n.Type != JTokenType.String || !names.Contains((string)n)) throw Refuse(at, "next names the phase " + n.ToString(Newtonsoft.Json.Formatting.None) + ", which this boss does not have");
            made["next"] = new JArray(all);
            return made;
        }

        private JObject ReadTest(JToken token, string at)
        {
            var o = token as JObject;
            if (o == null || o.Count == 0) throw Refuse(at, "it is not { } with " + string.Join(", ", PluginBossKinds.Until.Select(p => p.Name)) + " or var");
            Known(o, PluginBossKinds.Until.Select(p => p.Name).Concat(CompareFields).Concat(new[] { "var" }), at);
            int makes = children.Count;
            var made = ReadParams(Only(o, PluginBossKinds.Until), PluginBossKinds.Until, at);
            children.RemoveRange(makes, children.Count - makes);
            if (made["done"] != null && !(bool)made["done"]) throw Refuse(at, "done is not true");
            CheckKilled(made, at);
            if (o["var"] == null)
            {
                if (CompareFields.Any(f => o[f] != null)) throw Refuse(at, "it compares, and names no var");
                return made;
            }
            string name = TextOf(o["var"], "var", at);
            var compare = new JObject();
            foreach (var f in CompareFields.Where(f => o[f] != null)) compare[f] = Value(o[f], new PluginParam(f, PluginParamType.Whole, true, -1000000000, 1000000000), at);
            if (compare.Count == 0) throw Refuse(at, "var is compared with nothing: is, not, atLeast or atMost");
            worldNames.Add(new[] { at, name });
            compare["name"] = name;
            made["var"] = compare;
            return made;
        }

        private static void AllReached(JToken phases, List<string> names, string at)
        {
            var reached = new HashSet<string> { names[0] };
            var todo = new Queue<string>(reached);
            while (todo.Count > 0)
            {
                var next = phases[names.IndexOf(todo.Dequeue())]["next"];
                if (next != null) foreach (var n in next.Select(t => (string)t).Where(reached.Add)) todo.Enqueue(n);
            }
            var never = names.FirstOrDefault(n => !reached.Contains(n));
            if (never != null) throw Refuse(at, "the phase \"" + never + "\" never comes: none before it ends and leads there");
        }

        private static bool Endless(JArray run) { return run.Any(s => (string)s["step"] == "repeat" && s["times"] == null); }

        private JArray ReadSteps(JToken list, string at)
        {
            if (++stepDepth > MaxStepDepth) throw Refuse(at, "its steps lie more than " + MaxStepDepth + " deep");
            var made = new JArray();
            foreach (var s in Parts(list, at + ", run", MaxParts))
            {
                if (++steps > MaxSteps) throw Refuse(at, "the boss has more than " + MaxSteps + " steps");
                string where = at + ", step " + (made.Count + 1);
                if (Endless(made)) throw Refuse(where, "it never comes: the repeat before it has no times");
                int depth = stepDepth;
                made.Add(PluginLint.Kept(() => ReadStep(s, where), new JObject { { "step", "wait" } }, s));
                stepDepth = depth;
            }
            stepDepth--;
            return made;
        }

        private JObject ReadStep(JObject s, string at)
        {
            var named = s.Properties().Select(p => p.Name).Where(PluginBossKinds.Steps.ContainsKey).ToList();
            if (named.Count > 1) throw Refuse(at, "it is more than one step: " + string.Join(", ", named));
            if (named.Count == 0) throw Refuse(at, "\"" + (s.Properties().Select(p => p.Name).FirstOrDefault() ?? "{ }") + "\" is not a step a plugin can use (" + string.Join(", ", PluginBossKinds.Steps.Keys) + ")");
            string name = named[0];
            at += " (" + name + ")";
            var kind = PluginBossKinds.Steps[name];
            if (kind.Since != null) names.Needs(kind.Since, at);
            JObject given;
            if (kind.Main == null)
            {
                Known(s, new[] { name }, at);
                given = s[name] as JObject;
                if (given == null) throw Refuse(at, "it is not { \"" + name + "\": { " + string.Join(", ", kind.Params.Select(p => p.Name)) + " } }");
                Known(given, kind.Params.Select(p => p.Name), at);
            }
            else
            {
                Known(s, kind.Params.Select(p => p.Name).Where(p => p != kind.Main).Concat(new[] { name }), at);
                given = new JObject(s.Properties().Where(p => p.Name != name)) { { kind.Main, s[name] } };
            }
            var made = ReadParams(given, kind.Params, at);
            made.AddFirst(new JProperty("step", name));
            if (name == "repeat" && !((JArray)made["steps"]).Any(t => PluginBossKinds.Steps[(string)t["step"]].TakesTime))
                throw Refuse(at, "nothing in it takes time: a round needs a wait, warn, sweep, move or repeat");
            if (name == "sweep" && One(made["ms"]) && One(made["every"]) && (double)made["every"] > (double)made["ms"]) throw Refuse(at, "every is above ms");
            if (made["aim"] != null && (name == "shoot" && made["angle"] != null || name == "sweep" && (bool)made["aimed"])) throw Refuse(at, "it has both aim and " + (name == "shoot" ? "angle" : "aimed"));
            CheckTrail(made, at);
            ThirdStep(name, made, given, at);
            if (name == "warn") { Warns = true; Throws |= made["throw"] != null; }
            if (name == "tiles") worldNames.Add(new[] { at, (string)made["name"], (string)made["to"] });
            if (name == "set" || name == "add") worldNames.Add(new[] { at, (string)made["pair"][0] });
            return made;
        }

        private static bool One(JToken t) { return t.Type == JTokenType.Integer || t.Type == JTokenType.Float; }

        private JToken BossValue(JToken v, PluginParam p, string at)
        {
            switch (p.Type)
            {
                case PluginParamType.Sum:
                case PluginParamType.WholeSum:
                case PluginParamType.Angle: return SumOf(v, p, at);
                case PluginParamType.NamedShot: return NamedShot(v, p, at);
                case PluginParamType.Steps: return ReadSteps(v, at);
                case PluginParamType.Shape:
                    if (v.Type != JTokenType.String || (string)v != "circle") throw Refuse(at, "its shape is not \"circle\", the only one");
                    return v;
                case PluginParamType.Sound: return OwnId(v, p, at, sounds, "Sound");
                case PluginParamType.At:
                    if (v is JObject && v[PluginBossKinds.Saved] != null) return SavedSpot((JObject)v, at + ", " + p.Name);
                    if (v is JObject)
                    {
                        Known((JObject)v, PluginBossKinds.Spot.Select(q => q.Name), at + ", " + p.Name);
                        return ReadParams((JObject)v, PluginBossKinds.Spot, at + ", " + p.Name);
                    }
                    return new JObject { { "from", Place(v, p, at) }, { "angle", 0 }, { "distance", 0 } };
                case PluginParamType.Place: return Place(v, p, at);
                case PluginParamType.Blow:
                    if (!(v is JObject)) throw Refuse(at, p.Name + " is not { " + string.Join(", ", PluginBossKinds.Blow.Select(q => q.Name)) + " }");
                    Known((JObject)v, PluginBossKinds.Blow.Select(q => q.Name), at + ", " + p.Name);
                    var blow = ReadParams((JObject)v, PluginBossKinds.Blow, at + ", " + p.Name);
                    if (blow["effect"] != null != (int)blow["effectMs"] > 0) throw Refuse(at, "effect and effectMs belong together");
                    return blow;
                case PluginParamType.Tiles:
                case PluginParamType.TileState: return TextOf(v, p.Name, at);
                case PluginParamType.Pair:
                    var pair = v as JArray;
                    if (pair == null || pair.Count != 2) throw Refuse(at, "it is not [\"variable\", number]");
                    return new JArray(TextOf(pair[0], "the variable", at), Value(pair[1], new PluginParam("the number", PluginParamType.Whole, true, -1000000000, 1000000000), at));
                default: return SecondValue(v, p, at);
            }
        }

        private static JToken Place(JToken v, PluginParam p, string at)
        {
            if (v.Type != JTokenType.String || Array.IndexOf(PluginBossKinds.Places, (string)v) < 0)
                throw Refuse(at, p.Name + " is none of " + string.Join(", ", PluginBossKinds.Places) + ", nor { from, angle, distance } or { saved, index, angle, distance }");
            return v;
        }

        private static JToken SumOf(JToken v, PluginParam p, string at)
        {
            bool angle = p.Type == PluginParamType.Angle, whole = p.Type == PluginParamType.WholeSum;
            string wanted = p.Name + (angle ? " is not a number from -360 to 360" : " is not a " + (whole ? "whole " : "") + "number from " + Range(p)) + " or a sum such as \"7.5 * round\"";
            double least = angle ? -360 : p.Min, most = angle ? 360 : p.Max, n;
            if (v.Type == JTokenType.String)
            {
                string why;
                var sum = PluginSum.Parse((string)v, out why);
                if (sum == null) throw Refuse(at, p.Name + " \"" + v + "\" is not a sum: " + why);
                if (!sum.Constant) return v;
                n = sum.Eval(new PluginSum.Values());
            }
            else if (v.Type == JTokenType.Integer || v.Type == JTokenType.Float) n = (double)v;
            else throw Refuse(at, wanted);
            if (!(n >= least && n <= most) || whole && Math.Abs(n - Math.Round(n)) > 1e-9) throw Refuse(at, wanted);
            return n;
        }

        private static bool IsNamed(string full, string name) { return string.Equals(full, name, StringComparison.OrdinalIgnoreCase) || full.EndsWith(":" + name, StringComparison.OrdinalIgnoreCase); }

        private JToken NamedShot(JToken v, PluginParam p, string at)
        {
            if (v.Type != JTokenType.String) return OwnId(v, p, at, shots, "Projectile");
            var ids = shotNames.Where(s => IsNamed(s.Key, ((string)v).Trim())).Select(s => s.Value).ToList();
            if (ids.Count != 1) throw Refuse(at, "shot \"" + v + "\" is the ObjectId of " + ids.Count.ToString(CultureInfo.InvariantCulture) + " of this enemy's Projectiles; it has to be of one, or an id");
            return ids[0];
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
