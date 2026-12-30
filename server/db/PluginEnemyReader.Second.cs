using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed partial class PluginEnemyReader
    {
        private static readonly IReadOnlyDictionary<string, PluginParam[]> BossMoves =
            PluginEnemyKinds.Movements.Where(m => m.Key != "DashSaved").ToDictionary(m => m.Key, m => m.Value);

        private bool inPhases, stepLost;
        private readonly List<string> around = new List<string>();
        private readonly List<string[]> savedUses = new List<string[]>(), needed = new List<string[]>(), mustBring = new List<string[]>(), areaNames = new List<string[]>();
        private readonly HashSet<string> marks = new HashSet<string>(StringComparer.Ordinal);

        public IEnumerable<string[]> AreaNames { get { return areaNames; } }

        private void StartPhase()
        {
            around.Clear();
            savedUses.Clear();
            needed.Clear();
            marks.Clear();
            StartPhaseThird();
        }

        private void CheckSaved()
        {
            if (stepLost) return;
            var u = savedUses.FirstOrDefault(s => !around.Contains(s[1]));
            if (u != null) throw Refuse(u[0], "no capture of this phase saves \"" + u[1] + "\"");
            CheckDirected();
            u = needed.FirstOrDefault(s => !marks.Contains(s[1]));
            if (u != null) throw Refuse(u[0], "no step of this phase marks \"" + u[1] + "\"");
        }

        private int Around(JArray behaviors, string at)
        {
            int before = around.Count;
            foreach (var b in (behaviors ?? new JArray()).OfType<JObject>().Where(b => b["type"]?.Type == JTokenType.String && (string)b["type"] == "Capture"))
            {
                if (b["name"] == null) continue;
                directed[Capture(b["name"], at + ", Capture", true)] = Yes(b["bearings"]) || Yes(b["frame"]);
            }
            return before;
        }

        private string Capture(JToken v, string at, bool once)
        {
            string name = NameOf(v, at);
            if (once && around.Contains(name)) throw Refuse(at, "\"" + name + "\" is captured already, here or in a state round it");
            if (!around.Contains(name)) around.Add(name);
            if (around.Count > PluginEnemyKinds.MaxCaptures) throw Refuse(at, "more than " + PluginEnemyKinds.MaxCaptures + " captures in one " + (inPhases ? "phase" : "state and those round it"));
            return name;
        }

        private static string NameOf(JToken v, string at)
        {
            string name = PluginEffectReader.Name(TextOf(v, "the name", at), at);
            if (name == "*") throw Refuse(at, "\"*\" is not a name here");
            return name;
        }

        private JObject ReadUntil(JToken token, string at)
        {
            var o = token as JObject;
            if (o == null || o["all"] == null) return ReadTest(token, at);
            names.Needs(PluginBossKinds.SecondFeature, at + ", all");
            Known(o, new[] { "all" }, at);
            var tests = Parts(o["all"], at + ", all", PluginBossKinds.MaxTests);
            if (tests.Count < 2) throw Refuse(at, "all is not a list of 2 to " + PluginBossKinds.MaxTests + " tests");
            return new JObject { { "all", new JArray(tests.Select((t, i) => ReadTest(t, at + ", all " + (i + 1)))) } };
        }

        private string MarkedBy(JToken v, string at)
        {
            string wanted = NameOf(v, at);
            if (!stepLost && !marks.Contains(wanted)) throw Refuse(at, "no step of this phase marks \"" + wanted + "\"");
            return wanted;
        }

        private void CheckKilled(JObject test, string at)
        {
            if (test["times"] != null && test["marked"] == null) throw Refuse(at, "times says how often, and marked is missing");
            if (test["after"] != null && test["marked"] == null && test["order"] == null) throw Refuse(at, "after counts from a mark: marked and order are missing");
            if (test["killed"] == null)
            {
                if (test["kills"] != null) throw Refuse(at, "kills says how many, and killed is missing");
                return;
            }
            mustBring.Add(new[] { at, (string)test["killed"] });
        }

        private void ReadShield(JObject phase, JObject made, string at)
        {
            if (phase["shield"] == null) return;
            names.Needs(PluginBossKinds.SecondFeature, at + ", shield");
            made["shield"] = Value(phase["shield"], new PluginParam("shield", PluginParamType.Flag), at);
            if ((bool)made["shield"] && made["holdHpAt"] == null) throw Refuse(at, "shield belongs to a holdHpAt");
        }

        private static void CheckTrail(JObject part, string at)
        {
            if (part["trail"] == null) return;
            var kind = PluginEffectRules.Find((string)part["trail"]["kind"]);
            if (kind.Ends || kind.Name == "tint" || kind.Name == "shake" || kind.Name == "sound") throw Refuse(at, "a trail cannot be of the kind " + kind.Name);
        }

        private JObject SavedSpot(JObject v, string at)
        {
            var kinds = PluginBossKinds.SavedSpot;
            names.Needs(PluginBossKinds.SecondFeature, at);
            Known(v, kinds.Select(k => k.Name), at);
            var made = ReadParams(v, kinds, at);
            made.AddFirst(new JProperty("from", PluginBossKinds.Saved));
            Placed(made, at);
            return made;
        }

        private JToken SecondValue(JToken v, PluginParam p, string at)
        {
            switch (p.Type)
            {
                case PluginParamType.Capture: return inPhases ? Capture(v, at, false) : NameOf(v, at);
                case PluginParamType.CapturePlace:
                    if (Array.IndexOf(PluginEnemyKinds.CapturePlaces, TextOf(v, p.Name, at)) < 0) throw Refuse(at, p.Name + " is none of " + string.Join(", ", PluginEnemyKinds.CapturePlaces));
                    return v;
                case PluginParamType.Saved:
                    string saved = NameOf(v, at);
                    if (inPhases) savedUses.Add(new[] { at, saved });
                    else if (!around.Contains(saved)) throw Refuse(at, "no Capture in its state or one round it saves \"" + saved + "\"");
                    return saved;
                case PluginParamType.SavedAt:
                    var spot = v as JObject ?? new JObject { { PluginBossKinds.Saved, v } };
                    var kinds = PluginBossKinds.SavedSpot.Take(2).ToArray();
                    Known(spot, kinds.Select(k => k.Name), at + ", " + p.Name);
                    return ReadParams(spot, kinds, at + ", " + p.Name);
                case PluginParamType.Mark:
                    string mark = NameOf(v, at);
                    marks.Add(mark);
                    return mark;
                case PluginParamType.Needs:
                    string need = NameOf(v, at);
                    needed.Add(new[] { at + ", needs", need });
                    return need;
                case PluginParamType.Marked:
                    return MarkedBy(v, at);
                case PluginParamType.Order:
                    var order = v as JArray;
                    if (order == null || order.Count < 2 || order.Count > PluginBossKinds.MaxOrder) throw Refuse(at, "order is not a list of 2 to " + PluginBossKinds.MaxOrder + " marks");
                    return new JArray(order.Select(m => MarkedBy(m, at + ", order")));
                case PluginParamType.Area:
                    string area = TextOf(v, p.Name, at);
                    areaNames.Add(new[] { at, area });
                    return area;
                case PluginParamType.Empty:
                    string what = TextOf(v, p.Name, at);
                    if (what != PluginBossKinds.Reset && what != PluginBossKinds.Pause) throw Refuse(at, p.Name + " is neither " + PluginBossKinds.Reset + " nor " + PluginBossKinds.Pause);
                    return what;
                case PluginParamType.Grounds: return Grounds(v, p, at);
                default: throw Refuse(at, p.Name + " cannot be read");
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
