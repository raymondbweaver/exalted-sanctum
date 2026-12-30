using System;
using System.Globalization;
using System.Linq;
using ExaltedSanctum.Protocol;
using Newtonsoft.Json.Linq;

namespace db
{
    public static class PluginEffectReader
    {
        internal interface IContent
        {
            string Sheet(string name, int lastPicture, string at);
            string Sound(string name, string at);
        }

        private static PluginRefusedException Refuse(string at, string why) { return new PluginRefusedException(at + ": " + why); }

        internal static PluginEffect Read(JToken token, IContent content, string at)
        {
            var o = token as JObject;
            if (o == null) throw Refuse(at, "the effect is not { }");
            var name = o["kind"];
            var kind = name != null && name.Type == JTokenType.String ? PluginEffectRules.Find((string)name) : null;
            if (kind == null) throw Refuse(at, "\"" + name + "\" is not a kind of effect (" + string.Join(", ", PluginEffectRules.Kinds.Select(k => k.Name)) + ")");
            at += ", " + kind.Name;
            var unknown = o.Properties().FirstOrDefault(p => p.Name != "kind" && p.Name != "ms" && kind.IndexOf(p.Name) < 0);
            if (unknown != null) throw Refuse(at, "it has the unknown field \"" + unknown.Name + "\"");

            var e = new PluginEffect(kind);
            if (o["ms"] != null) e.Ms = (int)Number(o["ms"], true, PluginEffectRules.MinMs, kind.MaxMs, "ms", at);
            else if (kind.NormalMs == 0) throw Refuse(at, "it has no ms");
            string text = null;
            for (int i = 0; i < kind.Params.Length; i++)
            {
                var p = kind.Params[i];
                var v = o[p.Name];
                if (v == null) { if (p.Required) throw Refuse(at, "it has no " + p.Name); continue; }
                if (!p.IsText) { e.Numbers[i] = Value(v, p, at); continue; }
                if (v.Type != JTokenType.String) throw Refuse(at, p.Name + " is not a text");
                text = (string)v;
            }
            if (kind.IndexOf("sheet") >= 0) e.Content = content.Sheet(text, (int)e["index"] + (int)e["frames"] - 1, at);
            else if (text != null) e.Content = content.Sound(text, at);
            string wrong = e.WrongParams();
            if (wrong != null) throw Refuse(at, wrong);
            return e;
        }

        internal static float Value(JToken v, EffectParam p, string at)
        {
            switch (p.Type)
            {
                case EffectParamType.Flag:
                    if (v.Type != JTokenType.Boolean) throw Refuse(at, p.Name + " is not true or false");
                    return (bool)v ? 1 : 0;
                case EffectParamType.Colour:
                    string text = v.Type == JTokenType.String ? (string)v : "";
                    int colour;
                    if (text.Length != 8 || !text.StartsWith("0x", StringComparison.Ordinal) || !int.TryParse(text.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out colour))
                        throw Refuse(at, p.Name + " is not a colour such as \"0xff8800\"");
                    return colour;
                case EffectParamType.Choice:
                    int which = v.Type == JTokenType.String ? Array.IndexOf(p.Choices, (string)v) : -1;
                    if (which < 0) throw Refuse(at, p.Name + " is none of " + string.Join(", ", p.Choices));
                    return which;
                default: return Number(v, p.Type == EffectParamType.Whole, p.Min, p.Max, p.Name, at);
            }
        }

        private static float Number(JToken v, bool whole, float min, float max, string name, string at)
        {
            float n = v.Type == JTokenType.Integer || !whole && v.Type == JTokenType.Float ? (float)(double)v : float.NaN;
            if (!(n >= min && n <= max))
                throw Refuse(at, string.Format(CultureInfo.InvariantCulture, "{0} is not a {1}number from {2} to {3}", name, whole ? "whole " : "", min, max));
            return n;
        }

        internal static JObject Write(PluginEffect e)
        {
            var o = new JObject { ["kind"] = e.Kind.Name, ["ms"] = e.Ms };
            for (int i = 0; i < e.Numbers.Length; i++) o[e.Kind.Params[i].Name] = e.Kind.Params[i].IsText ? (JToken)e.Content : e.Numbers[i];
            return o;
        }

        public static PluginEffect FromChecked(JObject o)
        {
            var e = new PluginEffect(PluginEffectRules.Find((string)o["kind"])) { Ms = (int)o["ms"] };
            for (int i = 0; i < e.Numbers.Length; i++)
                if (e.Kind.Params[i].IsText) e.Content = (string)o[e.Kind.Params[i].Name]; else e.Numbers[i] = (float)o[e.Kind.Params[i].Name];
            return e;
        }

        internal static string Name(string name, string at)
        {
            if (name == "*" || name.Length >= 1 && name.Length <= 32 && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_')) return name;
            throw Refuse(at, "\"" + name + "\" is not an effect's name of 1 to 32 letters, digits, - and _");
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
