using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace db
{
    internal sealed partial class PluginContent : PluginWorldReader.IPlugin
    {
        public readonly List<PluginWorldDef> Worlds = new List<PluginWorldDef>();
        public readonly List<XElement> Recipes = new List<XElement>();

        private readonly HashSet<string> mapsOfWorlds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> readMaps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private void ReadWorld(string path)
        {
            string file = path.Substring("server/worlds/".Length);
            string name = file.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? file.Substring(0, file.Length - 5) : "";
            if (!MapName.IsMatch(name)) throw Refuse(path + " is not NAME.json with a name of letters, digits, - and _");
            Needs("worlds.1", path);
            var world = PluginWorldReader.Read(this, name, PluginManifest.ReadObject(files.Read(path), path), path);
            if (world.Hidden.Count > 0) Needs("hidden.1", path);
            Worlds.Add(world);
        }

        private void CheckMapNames()
        {
            var map = Maps.FirstOrDefault(m => Worlds.Any(w => string.Equals(w.Name, m.Name, StringComparison.OrdinalIgnoreCase)));
            if (map != null) throw Refuse("server/worlds and server/maps both have a dungeon called " + map.Name);
        }

        string PluginWorldReader.IPlugin.Id { get { return manifest.Id; } }

        void PluginWorldReader.IPlugin.Panels(string at)
        {
            Needs(ExaltedSanctum.Protocol.PluginPanelRules.Feature, at);
            ClientFeatures.Add(ExaltedSanctum.Protocol.PluginPanelRules.Feature);
        }

        void PluginWorldReader.IPlugin.Controls(string at) { Needs("worlds.2", at); }

        string PluginWorldReader.IPlugin.Full(string name, bool ground, string at, string what) { return Full(name, ground, true, at, what); }

        XElement PluginWorldReader.IPlugin.ObjectOf(string full)
        {
            ushort type;
            return data.IdToObjectType.TryGetValue(full, out type) ? data.ObjectTypeToElement[type] : Find(full).Element;
        }

        string PluginWorldReader.IPlugin.Track(string name) { return Client.Track(name); }

        bool PluginWorldReader.IPlugin.IsItem(string full) { return IsItem(full); }

        private bool IsItem(string full)
        {
            ushort type;
            return data.IdToObjectType.TryGetValue(full, out type) ? data.Items.ContainsKey(type) : Find(full).Item;
        }

        string PluginWorldReader.IPlugin.Entrance(string name, string at)
        {
            Def d;
            if (!Objects.TryGetValue(name, out d) || d.Class != "Portal") throw Refuse(at + ": the portal \"" + name + "\" is not a Portal of this plugin").About("name", name);
            if (d.Element.Element("TeleportingPortal") != null) throw Refuse(at + ": the portal \"" + name + "\" is a TeleportingPortal, which leads out of no world");
            if (Maps.Any(m => m.Portal == d.Full) || Worlds.Any(w => w.Portal == d.Full)) throw Refuse(at + ": the portal \"" + name + "\" already leads into another map");
            return d.Full;
        }

        string PluginWorldReader.IPlugin.Map(string file, bool needsSpawn, string at)
        {
            string path = "server/maps/" + file;
            if (!file.EndsWith(".jm", StringComparison.OrdinalIgnoreCase) || !MapName.IsMatch(file.Substring(0, file.Length - 3)) || !files.Has(path))
                throw Refuse(at + ": there is no map server/maps/" + file);
            mapsOfWorlds.Add(path);
            string key = path + (needsSpawn ? "|spawn" : ""), json;
            if (readMaps.TryGetValue(key, out json)) return json;
            var map = PluginManifest.ReadObject(files.Read(path), path);
            CheckMap(map, path, needsSpawn);
            return readMaps[key] = map.ToString(Newtonsoft.Json.Formatting.None);
        }

        private static readonly string[] RecipeFields = { "id", "can", "gives", "costs", "forgefire", "dismantleForgefire", "tab", "labels", "items", "hide", "desc" };
        private static readonly string[] RecipeCan = { "dismantle", "craft", "blueprint", "ingredient" };

        private void ReadRecipes(XElement root, string path)
        {
            foreach (var r in root.Elements()) PluginLint.Kept(() =>
            {
                string name = ((string)r.Attribute("id") ?? "").Trim(), at = path + ", the recipe of \"" + name + "\"";
                if (r.Name != "Recipe") throw Refuse(path + ": <" + r.Name.LocalName + "> in <Forge>; a plugin has recipes only");
                var odd = r.Attributes().FirstOrDefault(a => Array.IndexOf(RecipeFields, a.Name.LocalName) < 0);
                if (odd != null) throw Refuse(at + ": it has " + odd.Name.LocalName + ", which a plugin's recipe does not");
                if (r.HasElements) throw Refuse(at + ": it holds <" + r.Elements().First().Name.LocalName + ">; a recipe has attributes only");
                r.AddAnnotation(at);
            }, r);
            Recipes.Add(root);
        }

        private void ResolveRecipes()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in Recipes.SelectMany(f => f.Elements()).Where(r => r.Annotation<string>() != null)) PluginLint.Kept(() =>
            {
                string at = r.Annotation<string>();
                Def item;
                if (!Objects.TryGetValue(((string)r.Attribute("id") ?? "").Trim(), out item) || !item.Item) throw Refuse(at + ": it is not an item of this plugin").About("name", ((string)r.Attribute("id") ?? "").Trim());
                if (item.FromServer) throw Refuse(at + ": it is defined only under server\\, and players see recipes");
                if (!seen.Add(item.Full)) throw Refuse(at + ": it has two");
                r.SetAttributeValue("id", item.Full);
                var can = ((string)r.Attribute("can") ?? "").Split(',');
                if (can.Any(c => Array.IndexOf(RecipeCan, c) < 0)) throw Refuse(at + ": can is a list of " + string.Join(", ", RecipeCan) + ", with commas and no spaces");
                foreach (var four in new[] { "gives", "costs" })
                {
                    var amounts = ((string)r.Attribute(four) ?? "0,0,0,0").Split(',');
                    int n;
                    if (amounts.Length != 4 || amounts.Any(v => !int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n))) throw Refuse(at + ": " + four + " is not four amounts");
                }
                foreach (var one in new[] { "forgefire", "dismantleForgefire", "tab" })
                {
                    int n;
                    if (r.Attribute(one) != null && !int.TryParse((string)r.Attribute(one), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n)) throw Refuse(at + ": " + one + " is not a number");
                }
                if (r.Attribute("items") != null) r.SetAttributeValue("items", string.Join(";", ((string)r.Attribute("items")).Split(';').Select(i => Ingredient(i, at))));
            }, r);
        }

        private string Ingredient(string text, string at)
        {
            int colon = text.LastIndexOf(':'), n = 1;
            if (colon > 0 && int.TryParse(text.Substring(colon + 1), NumberStyles.None, CultureInfo.InvariantCulture, out n)) text = text.Substring(0, colon);
            else n = 1;
            if (n < 1 || n > 16) throw Refuse(at + ": it takes " + n + " of \"" + text + "\"");
            string full = Full(text, false, false, at, "it takes");
            if (!IsItem(full)) throw Refuse(at + ": it takes \"" + text + "\", which is not an item");
            return full + ":" + n;
        }

        internal void NumberRecipes()
        {
            Func<string, string> number = full =>
            {
                ushort type;
                return data.IdToObjectType.TryGetValue(full, out type) ? "0x" + type.ToString("x4") : (string)Find(full).Element.Attribute("type");
            };
            foreach (var r in Recipes.SelectMany(f => f.Elements()))
            {
                r.SetAttributeValue("type", number((string)r.Attribute("id")));
                if (r.Attribute("items") != null)
                    r.SetAttributeValue("items", string.Join(";", ((string)r.Attribute("items")).Split(';').Select(i => number(i.Substring(0, i.LastIndexOf(':'))) + i.Substring(i.LastIndexOf(':')))));
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
