using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using log4net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace db
{
    public sealed class PluginManifest
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (PluginManifest));

        public const int Schema = 1;
        public static readonly string[] HostFeatures = { "data.1", "maps.1", "loot.1", PluginClientPart.Feature, "worlds.1", "recipes.1", "enemies.1", "bosses.1", "shots.1", ExaltedSanctum.Protocol.PluginEffectRules.Feature, ExaltedSanctum.Protocol.PluginEffectRules.ThrowFeature, ExaltedSanctum.Protocol.GroundSlip.Feature, "hidden.1", "worlds.2", ExaltedSanctum.Protocol.PluginLookRules.Feature, ExaltedSanctum.Protocol.PluginPanelRules.Feature, PluginBossKinds.SecondFeature, PluginEnemyKinds.SecondFeature,
            ExaltedSanctum.Protocol.PluginBeneathRules.Feature, ExaltedSanctum.Protocol.ShotCover.SeenFeature, ExaltedSanctum.Protocol.PluginPanelRules.PictureFeature, ExaltedSanctum.Protocol.PluginTrailRules.Feature, PluginBossKinds.ThirdFeature, PluginEnemyKinds.ThirdFeature, PluginWorldDef.ThirdFeature,
            ExaltedSanctum.Protocol.PluginBeneathRules.MoreFeature };

        private static readonly Regex IdRule = new Regex(@"^[a-z][a-z0-9-]{2,23}\z", RegexOptions.None, TimeSpan.FromSeconds(1));
        private static readonly Regex VersionRule = new Regex(@"^\d{1,5}\.\d{1,5}\.\d{1,5}\z", RegexOptions.None, TimeSpan.FromSeconds(1));
        private static readonly string[] Fields = { "schema", "id", "name", "version", "enabled", "requires" };

        public string Id { get; private set; }
        public string Name { get; private set; }
        public Version Version { get; private set; }
        public bool Enabled { get; private set; }
        public string[] Host { get; private set; }
        public Dictionary<string, Version> Plugins { get; } = new Dictionary<string, Version>(StringComparer.Ordinal);

        public static PluginManifest Parse(byte[] json, string fileName)
        {
            JObject o = ReadObject(json, "plugin.json");
            var m = new PluginManifest { Id = fileName.ToLowerInvariant(), Version = new Version(1, 0, 0), Host = HostFeatures };
            PluginLint.Kept(() => m.ReadHead(o, fileName), o);
            PluginLint.Kept(() =>
            {
                m.Name = Text(o, "name");
                if (m.Name.Length > 60 || m.Name.Any(char.IsControl)) throw new PluginRefusedException("plugin.json: name is longer than 60 characters or not plain text");
            }, o["name"]);
            PluginLint.Kept(() => { m.Version = ReadVersion(Text(o, "version"), "version"); }, o["version"]);
            var enabled = o["enabled"];
            if (enabled != null && enabled.Type != JTokenType.Boolean) PluginLint.Fault(new PluginRefusedException("plugin.json: enabled is not true or false"), enabled);
            else m.Enabled = enabled == null || (bool)enabled;
            if (!PluginLint.Kept(() => m.ReadRequires(o["requires"]), o["requires"])) m.Host = HostFeatures;
            NoOther(o, "plugin.json", Fields);
            return m;
        }

        internal static void NoOther(JObject o, string at, params string[] fields)
        {
            foreach (var p in o.Properties().Where(p => Array.IndexOf(fields, p.Name) < 0))
                PluginLint.Fault(new PluginRefusedException(at + ": the field \"" + p.Name + "\" is not known here (" + string.Join(", ", fields) + ")"), p);
        }

        private void ReadHead(JObject o, string fileName)
        {
            int schema = Number(o, "schema");
            if (schema != Schema) throw new PluginRefusedException("plugin.json has schema " + schema + "; this server reads " + Schema);
            string id = Text(o, "id");
            if (!IdRule.IsMatch(id)) throw new PluginRefusedException("plugin.json: the id \"" + id + "\" is not 3 to 24 of a-z, 0-9 and -, starting with a letter");
            if (!string.Equals(id, fileName, StringComparison.OrdinalIgnoreCase)) throw new PluginRefusedException("its id is \"" + id + "\", not its folder's or zip's name").At(o["id"]);
            Id = id;
        }

        private void ReadRequires(JToken requires)
        {
            Host = new string[0];
            if (requires == null) throw new PluginRefusedException("plugin.json has no requires");
            var r = requires as JObject;
            var host = r != null ? r["host"] as JArray : null;
            if (host == null || host.Any(h => h.Type != JTokenType.String)) throw new PluginRefusedException("plugin.json: requires.host is not a list of feature names");
            Host = host.Select(h => (string)h).ToArray();
            NoOther(r, "plugin.json, requires", "host", "plugins");
            var others = r["plugins"];
            if (others == null) return;
            if (!(others is JObject)) throw new PluginRefusedException("plugin.json: requires.plugins is not a list of names with versions");
            foreach (var p in ((JObject)others).Properties())
            {
                if (p.Value.Type != JTokenType.String) throw new PluginRefusedException("plugin.json: requires.plugins." + p.Name + " is not a version");
                Plugins[p.Name] = ReadVersion((string)p.Value, "requires.plugins." + p.Name);
            }
        }

        internal static JObject ReadObject(byte[] json, string path)
        {
            try
            {
                using (var text = new StreamReader(new MemoryStream(json), new UTF8Encoding(false, true)))
                using (var reader = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None })
                {
                    var o = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                    PluginLint.Read(path, o);
                    return o;
                }
            }
            catch (Exception e) when (e is JsonException || e is DecoderFallbackException)
            {
                var broken = e as JsonReaderException;
                throw new PluginRefusedException(path + " cannot be read: " + e.Message).At(null, broken == null ? 0 : broken.LineNumber, broken == null ? 0 : broken.LinePosition);
            }
        }

        private static int Number(JObject o, string field)
        {
            var v = o[field];
            int n;
            if (v == null || v.Type != JTokenType.Integer || !int.TryParse(v.ToString(), out n)) throw new PluginRefusedException("plugin.json has no " + field + ", or it is not a number");
            return n;
        }

        private static string Text(JObject o, string field)
        {
            var v = o[field];
            if (v == null || v.Type != JTokenType.String || ((string)v).Trim().Length == 0) throw new PluginRefusedException("plugin.json has no " + field + ", or it is not text");
            return ((string)v).Trim();
        }

        private static Version ReadVersion(string text, string field)
        {
            if (!VersionRule.IsMatch(text)) throw new PluginRefusedException("plugin.json: " + field + " \"" + text + "\" is not major.minor.patch");
            return Version.Parse(text);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
