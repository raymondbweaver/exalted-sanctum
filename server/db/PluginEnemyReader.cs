using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using Newtonsoft.Json.Linq;

namespace db
{
    public sealed class PluginEnemy
    {
        public string Plugin, Name;
        public JObject Root;
    }

    internal sealed partial class PluginEnemyReader
    {
        internal interface INames
        {
            string Enemy(string name, string at);
            string Thing(string name, string at);
            string Item(string name, string at);
            string Ground(string name, string at);
            JObject Effect(JToken effect, string at);
            void Needs(string feature, string at);
        }

        private const int MaxStates = 100, MaxDepth = 8, MaxParts = 40, MaxLines = 20, MaxLine = 200, MaxName = 40;
        private static readonly string[] StateFields = { "do", "move", "next", "states" };

        private readonly INames names;
        private readonly HashSet<int> shots, looks, sounds;
        private readonly List<KeyValuePair<string, int>> shotNames;
        private readonly HashSet<string> states = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> children = new List<string>();

        public IEnumerable<string> Children { get { return children; } }
        public bool HasLoot { get; private set; }
        public bool Warns { get; private set; }
        public bool Throws { get; private set; }

        internal PluginEnemyReader(XElement enemy, INames names)
        {
            this.names = names;
            shots = new HashSet<int>(enemy.Elements("Projectile").Select(IdOf));
            looks = new HashSet<int>(enemy.Elements("AltTexture").Select(IdOf)) { 0 };
            sounds = new HashSet<int>(enemy.Elements("Sound").Select(IdOf));
            shotNames = enemy.Elements("Projectile").Select(p => new KeyValuePair<string, int>(((string)p.Element("ObjectId") ?? "").Trim(), IdOf(p))).ToList();
        }

        private static int IdOf(XElement e) { return e.Attribute("id") == null ? 0 : Utils.FromString(e.Attribute("id").Value); }

        private static PluginRefusedException Refuse(string at, string message) { return new PluginRefusedException(at + ": " + message); }

        internal JObject Read(JObject file, string at)
        {
            Known(file, StateFields.Concat(new[] { "enemy", "loot" }), at);
            NameStates(file, at, 1);
            var root = ReadState(file, at);
            var loot = file["loot"];
            if (loot != null)
            {
                root["loot"] = ReadParts(loot, PluginEnemyKinds.Loot, at + ", loot", "loot row");
                HasLoot = true;
            }
            return root;
        }

        private static void Known(JObject o, IEnumerable<string> fields, string at)
        {
            foreach (var unknown in o.Properties().Where(p => !fields.Contains(p.Name)).ToList()) PluginLint.Fault(Refuse(at, "it has the unknown field \"" + unknown.Name + "\""), unknown);
        }

        private static List<JObject> Parts(JToken list, string at, int most)
        {
            var array = list as JArray;
            if (array == null || array.Any(t => !(t is JObject))) throw Refuse(at, "it is not a list of { }");
            if (array.Count > most) throw Refuse(at, "it has more than " + most + " parts");
            return array.Cast<JObject>().ToList();
        }

        private void NameStates(JObject parent, string at, int depth)
        {
            if (parent["states"] == null) return;
            if (depth > MaxDepth) throw Refuse(at, "its states lie more than " + MaxDepth + " deep");
            foreach (var s in Parts(parent["states"], at + ", states", MaxStates))
            {
                var name = s["name"];
                if (name == null || name.Type != JTokenType.String || ((string)name).Trim().Length == 0 || ((string)name).Length > MaxName)
                    throw Refuse(at, "a state has no name of 1 to " + MaxName + " characters");
                if (!states.Add((string)name)) throw Refuse(at, "it has two states \"" + name + "\"");
                if (states.Count > MaxStates) throw Refuse(at, "it has more than " + MaxStates + " states");
                NameStates(s, at, depth + 1);
            }
        }

        private JObject ReadState(JObject state, string at)
        {
            var made = new JObject();
            int captures = Around(state["do"] as JArray, at);
            if (state["do"] != null) made["do"] = ReadParts(state["do"], PluginEnemyKinds.Behaviors, at, "behaviour");
            if (state["move"] != null) made["move"] = ReadParts(state["move"], PluginEnemyKinds.Movements, at, "movement");
            if (state["next"] != null) made["next"] = ReadParts(state["next"], PluginEnemyKinds.Transitions, at, "transition");
            if (state["states"] == null) { around.RemoveRange(captures, around.Count - captures); return made; }
            var list = new JArray();
            foreach (JObject s in (JArray)state["states"]) PluginLint.Kept(() =>
            {
                string name = (string)s["name"], where = at + ", state \"" + name + "\"";
                Known(s, StateFields.Concat(new[] { "name" }), where);
                var child = ReadState(s, where);
                child.AddFirst(new JProperty("name", name));
                list.Add(child);
            }, s);
            made["states"] = list;
            around.RemoveRange(captures, around.Count - captures);
            return made;
        }

        private JArray ReadParts(JToken list, IReadOnlyDictionary<string, PluginParam[]> kinds, string at, string what)
        {
            var made = new JArray();
            foreach (var part in Parts(list, at + ", " + what + "s", MaxParts)) PluginLint.Kept(() =>
            {
                var type = part["type"];
                if (type == null || type.Type != JTokenType.String) throw Refuse(at, "a " + what + " has no type");
                PluginParam[] ps;
                if (!kinds.TryGetValue((string)type, out ps)) throw Refuse(at, "\"" + type + "\" is not a " + what + " a plugin can use (" + string.Join(", ", kinds.Keys) + ")");
                string where = at + ", " + type;
                if (PluginEnemyKinds.Second.Contains((string)type)) names.Needs(PluginEnemyKinds.SecondFeature, where);
                var one = ReadParams(part, ps, where);
                one.AddFirst(new JProperty("type", (string)type));
                Together(one, where);
                ThirdPart(one, part, where);
                Throws |= (string)one["type"] == "Grenade" && one["thrown"] == null || (string)one["type"] == "TossObject" && one["picture"] == null;
                Warns |= (string)one["type"] == "WarnSaved" || (string)one["type"] == "HealAlly";
                made.Add(one);
            }, part);
            return made;
        }

        private JObject ReadParams(JObject part, PluginParam[] ps, string at)
        {
            Known(part, ps.Select(p => p.Name).Concat(new[] { "type" }), at);
            var made = new JObject();
            int faults = PluginLint.Faults;
            foreach (var p in ps) PluginLint.Kept(() =>
            {
                var v = part[p.Name];
                if (v != null && p.Since != null) names.Needs(inPhases && p.Since == PluginEnemyKinds.ThirdFeature ? PluginBossKinds.ThirdFeature : p.Since, at + ", " + p.Name);
                if (v != null) made[p.Name] = Value(v, p, at);
                else if (p.Required) throw Refuse(at, "it has no " + p.Name);
                else if (p.Default != null) made[p.Name] = Value(JToken.FromObject(p.Default), p, at);
            }, part[p.Name] ?? part);
            PluginLint.Enough(faults);
            return made;
        }

        private static void Together(JObject part, string at)
        {
            Func<string, double> num = name => part[name] == null ? 0 : (double)part[name];
            if (num("coolDownVariance") > 0 && num("coolDownVariance") >= num("coolDown")) throw Refuse(at, "coolDownVariance is not below coolDown");
            if (((string)part["type"] == "Grenade" || (string)part["type"] == "WarnSaved") && part["effect"] != null != num("effectMs") > 0) throw Refuse(at, "effect and effectMs belong together");
            if ((string)part["type"] == "Effect")
            {
                var kind = ExaltedSanctum.Protocol.PluginEffectRules.Find((string)part["effect"]["kind"]);
                if (kind.Ends != (part["end"] != null)) throw Refuse(at, kind.Ends ? "a " + kind.Name + " needs an end" : "a " + kind.Name + " has no end");
                if ((bool)part["aim"] && kind.IndexOf("angle") < 0) throw Refuse(at, "a " + kind.Name + " has no angle to aim");
            }
            CheckTrail(part, at);
            if ((string)part["type"] == "TossObject" && part["angle"] != null && (bool)part["randomToss"]) throw Refuse(at, "it has both angle and randomToss");
        }

        private static string TextOf(JToken v, string name, string at)
        {
            if (v.Type != JTokenType.String || ((string)v).Trim().Length == 0) throw Refuse(at, name + " is not a text");
            return (string)v;
        }

        private static JArray ListOf(JToken v, PluginParam p, string at, int least, Func<JToken, JToken> read)
        {
            var list = v as JArray;
            if (list == null || list.Count < least || list.Count > MaxParts) throw Refuse(at, p.Name + " is not a list of " + least + " to " + MaxParts);
            return new JArray(list.Select(read));
        }

        private static string Range(PluginParam p)
        {
            return p.Min.ToString(CultureInfo.InvariantCulture) + " to " + p.Max.ToString(CultureInfo.InvariantCulture);
        }

        private JToken Value(JToken v, PluginParam p, string at)
        {
            switch (p.Type)
            {
                case PluginParamType.Number:
                    if (v.Type != JTokenType.Integer && v.Type != JTokenType.Float || !((double)v >= p.Min && (double)v <= p.Max))
                        throw Refuse(at, p.Name + " is not a number from " + Range(p));
                    return (double)v;
                case PluginParamType.Whole:
                    if (v.Type != JTokenType.Integer || !((double)v >= p.Min && (double)v <= p.Max)) throw Refuse(at, p.Name + " is not a whole number from " + Range(p));
                    if (p.Name == "coolDown" && (int)v > 0 && (int)v < 200) throw Refuse(at, "coolDown is neither 0 nor at least 200");
                    return (int)v;
                case PluginParamType.Flag:
                    if (v.Type != JTokenType.Boolean) throw Refuse(at, p.Name + " is not true or false");
                    return (bool)v;
                case PluginParamType.Colour: return Colour(v, p, at);
                case PluginParamType.Texts: return Texts(v, p, at);
                case PluginParamType.Self: return Condition(v, p, at, PluginEnemyKinds.OnSelf);
                case PluginParamType.Ailment: return Condition(v, p, at, PluginEnemyKinds.OnPlayers);
                case PluginParamType.Shot: return OwnId(v, p, at, shots, "Projectile");
                case PluginParamType.Look: return OwnId(v, p, at, looks, "AltTexture");
                case PluginParamType.State:
                    string state = TextOf(v, p.Name, at);
                    if (!states.Contains(state)) throw Refuse(at, "it leads to the state \"" + state + "\", which this enemy does not have");
                    return state;
                case PluginParamType.Enemy:
                    string child = names.Enemy(TextOf(v, p.Name, at), at);
                    children.Add(child);
                    return child;
                case PluginParamType.Thing: return names.Thing(TextOf(v, p.Name, at), at);
                case PluginParamType.Things: return ListOf(v, p, at, 1, t => names.Thing(TextOf(t, p.Name, at), at));
                case PluginParamType.Item: return names.Item(TextOf(v, p.Name, at), at);
                case PluginParamType.Items: return ListOf(v, p, at, 2, t => names.Item(TextOf(t, p.Name, at), at));
                case PluginParamType.Kind:
                    if (Array.IndexOf(PluginEnemyKinds.LootKinds, TextOf(v, p.Name, at)) < 0) throw Refuse(at, p.Name + " is none of " + string.Join(", ", PluginEnemyKinds.LootKinds));
                    return (string)v;
                case PluginParamType.Effect: return names.Effect(v, at);
                case PluginParamType.Name: return PluginEffectReader.Name(TextOf(v, p.Name, at), at);
                case PluginParamType.Where:
                    if (Array.IndexOf(PluginEnemyKinds.Places, TextOf(v, p.Name, at)) < 0) throw Refuse(at, p.Name + " is none of " + string.Join(", ", PluginEnemyKinds.Places));
                    return (string)v;
                case PluginParamType.Volleys:
                    return ListOf(v, p, at, 1, t =>
                    {
                        if (!(t is JObject) || t["type"] != null) throw Refuse(at, "a volley is not { projectile, count, gap, angleOffset }");
                        return ReadParams((JObject)t, PluginEnemyKinds.VolleyPart, at);
                    });
                case PluginParamType.Loot:
                    return ReadParts(v, PluginEnemyKinds.Loot.Where(k => k.Key != "Threshold").ToDictionary(k => k.Key, k => k.Value), at, "loot row");
                default: return BossValue(v, p, at);
            }
        }

        private static JToken Colour(JToken v, PluginParam p, string at)
        {
            string text = TextOf(v, p.Name, at);
            uint colour;
            if (text.Length != 8 || !text.StartsWith("0x", StringComparison.Ordinal) || !uint.TryParse(text.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out colour))
                throw Refuse(at, p.Name + " is not a colour such as \"0xff8800\"");
            return colour;
        }

        private static JToken Texts(JToken v, PluginParam p, string at)
        {
            var lines = v is JArray ? v.Children().ToList() : new List<JToken> { v };
            if (lines.Count == 0 || lines.Count > MaxLines || lines.Any(l => l.Type != JTokenType.String || ((string)l).Trim().Length == 0 || ((string)l).Length > MaxLine))
                throw Refuse(at, p.Name + " is not a text, or a list of 1 to " + MaxLines + ", each of 1 to " + MaxLine + " characters");
            return new JArray(lines);
        }

        private static JToken Condition(JToken v, PluginParam p, string at, ConditionEffectIndex[] allowed)
        {
            string name = TextOf(v, p.Name, at);
            if (!allowed.Any(c => c.ToString() == name)) throw Refuse(at, p.Name + " \"" + name + "\" is none of " + string.Join(", ", allowed));
            return name;
        }

        private static JToken OwnId(JToken v, PluginParam p, string at, HashSet<int> ids, string element)
        {
            if (v.Type != JTokenType.Integer || !((double)v >= 0 && (double)v <= 255) || !ids.Contains((int)v))
                throw Refuse(at, p.Name + " " + v.ToString(Newtonsoft.Json.Formatting.None) + " is no " + element + " id of this enemy");
            return (int)v;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
