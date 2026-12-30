using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed class PluginJson
    {
        private const int MaxNumber = 1000000000;
        private readonly JObject o;
        private readonly HashSet<string> read = new HashSet<string>(StringComparer.Ordinal);
        public readonly string At;
        private bool wrong;

        public PluginJson(JToken token, string at)
        {
            At = at;
            o = token as JObject;
            if (o == null) throw Refuse("it is not { }");
        }

        public PluginRefusedException Refuse(string why)
        {
            var e = new PluginRefusedException(At + ": " + why).At(o);
            e.Follows = wrong;
            return e;
        }

        private PluginRefusedException Field(string why, JToken where) { return new PluginRefusedException(At + ": " + why).At(where ?? o); }

        private void Wrong(string why, JToken where)
        {
            PluginLint.Fault(Field(why, where));
            wrong = true;
        }

        public IEnumerable<string> Fields { get { return o.Properties().Select(p => p.Name); } }

        public bool Has(string field) { return o[field] != null; }

        public JToken Take(string field)
        {
            read.Add(field);
            return o[field];
        }

        public string OneOf(params string[] fields)
        {
            var there = fields.Where(Has).ToList();
            if (there.Count != 1) throw Field((there.Count == 0 ? "it has none of " : "it has " + string.Join(" and ", there) + "; only one of ") + string.Join(", ", fields) + (there.Count == 0 ? "" : " goes"), null);
            return there[0];
        }

        public void Done()
        {
            foreach (var unknown in o.Properties().Where(p => !read.Contains(p.Name))) Wrong("the field \"" + unknown.Name + "\" is not known here", unknown);
        }

        public string Text(string field, int max, string normal = null)
        {
            var v = Take(field);
            if (v == null && normal != null) return normal;
            string s = v != null && v.Type == JTokenType.String ? ((string)v).Trim() : "";
            if (s.Length == 0 || s.Length > max || s.Any(char.IsControl)) throw Field(field + " is not a text of 1 to " + max + " characters", v);
            return s;
        }

        public int Number(string field, int min, int max, int? normal = null)
        {
            var v = Take(field);
            if (v == null && normal != null) return normal.Value;
            return NumberOf(v, min, max, field);
        }

        public int Value(JToken v, string what) { return NumberOf(v, -MaxNumber, MaxNumber, what); }

        private int NumberOf(JToken v, int min, int max, string what)
        {
            int n;
            if (v == null || v.Type != JTokenType.Integer || !int.TryParse(v.ToString(), out n) || n < min || n > max) { Wrong(what + " is not a whole number of " + min + " to " + max, v); return min; }
            return n;
        }

        public float Real(JToken v, float min, float max, string what)
        {
            if (v == null || (v.Type != JTokenType.Integer && v.Type != JTokenType.Float)) { Wrong(what + " is not a number", v); return min; }
            double d = (double)v;
            if (!(d >= min && d <= max)) { Wrong(what + " is not " + min + " to " + max, v); return min; }
            return (float)d;
        }

        public bool Flag(string field, bool normal)
        {
            var v = Take(field);
            if (v == null) return normal;
            if (v.Type != JTokenType.Boolean) { Wrong(field + " is not true or false", v); return normal; }
            return (bool)v;
        }

        public JArray List(string field, int max)
        {
            var v = Take(field);
            if (v == null) return new JArray();
            return ListOf(v, max, field);
        }

        public JArray ListOf(JToken v, int max, string what)
        {
            var list = v as JArray;
            if (list == null || list.Count > max) throw Refuse(what + " is not a list of at most " + max);
            return list;
        }

        public Dictionary<string, T> Named<T>(string field, int max, Func<JToken, string, T> make)
        {
            var all = new Dictionary<string, T>(StringComparer.Ordinal);
            var v = Take(field);
            if (v == null) return all;
            var named = v as JObject;
            if (named == null || named.Count > max)
            {
                Wrong(field + " is not { } with at most " + max + " names", v);
                PluginLint.Lose("named");
                return all;
            }
            foreach (var p in named.Properties())
            {
                if (!PluginLint.Kept(() =>
                {
                if (p.Name.Length < 1 || p.Name.Length > 32 || p.Name.Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_')))
                    throw Refuse(field + ": \"" + p.Name + "\" is not a name of 1 to 32 letters, digits, - and _");
                all[p.Name] = make(p.Value, At + ", " + field + "." + p.Name);
                }, p.Value)) PluginLint.Lose("named", p.Name);
            }
            return all;
        }

        public string Known<T>(JToken v, IDictionary<string, T> names, string what)
        {
            if (v == null || v.Type != JTokenType.String || !names.ContainsKey((string)v)) throw Field(what + " \"" + v + "\" is not one of this world's: " + (names.Count == 0 ? "it has none" : string.Join(", ", names.Keys)), v).About("named", v == null ? "" : v.ToString());
            return (string)v;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
