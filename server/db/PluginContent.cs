using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;
using Newtonsoft.Json.Linq;

namespace db
{
    public sealed class PluginMap
    {
        public string Plugin, Name, World, Portal, Json;
        public int Capacity, Lifetime;
    }

    internal sealed partial class PluginContent
    {
        internal sealed class Def
        {
            public string Full, Class = "", DisplayName;
            public bool Ground, FromServer, Item, Enemy;
            public int SlotType, QuickStack;
            public XElement Element;
        }

        private static readonly string[] ClassesNotTaken = { "Player", "Skin", "Pet", "PetSkin", "PetAbility", "PetBehavior", "PetProjectile", "Emote", "Entrance" };
        private static readonly string[] ItemClasses = { "Equipment", "Dye" };
        private static readonly string[] ObjectReferences = { "objectId", "targetId", "newId", "undeadId", "newItem" };
        private static readonly string[] IdEffects = { "Create", "CreatePortal", "CreateObject", "Exchange", "UnlockForgeBlueprint" };
        private static readonly string[] ServerFolders = { "server/data/", "server/worlds/", "server/maps/", "server/encounters/" };
        private static readonly string[] LootKinds = { "Weapon", "Ability", "Armor", "Ring" };
        private static readonly Regex MapName = new Regex(@"^[A-Za-z0-9_-]{1,40}\z", RegexOptions.None, TimeSpan.FromSeconds(1));
        private const int MaxMapSize = 2048, MaxMapKinds = 32767, MaxName = 60;

        private readonly PluginManifest manifest;
        private readonly PluginFiles files;
        private readonly XmlData data;
        private readonly IDictionary<string, PluginContent> loaded;

        public readonly Dictionary<string, Def> Objects = new Dictionary<string, Def>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, Def> Grounds = new Dictionary<string, Def>(StringComparer.OrdinalIgnoreCase);
        public readonly List<XElement> Roots = new List<XElement>();
        public readonly List<XElement> Loot = new List<XElement>();
        public readonly List<PluginMap> Maps = new List<PluginMap>();
        public readonly PluginClientPart Client;
        public readonly List<KeyValuePair<string, XElement>> ClientRoots = new List<KeyValuePair<string, XElement>>();
        public long ClientBytes { get { return Client.Files.Values.Sum(f => (long)f.Length) + clientData; } }
        private long clientData;

        public IEnumerable<Def> Defs { get { return Objects.Values.Concat(Grounds.Values); } }

        public PluginContent(PluginManifest manifest, PluginFiles files, XmlData data, IDictionary<string, PluginContent> loaded)
        {
            this.manifest = manifest;
            this.files = files;
            this.data = data;
            this.loaded = loaded;
            var paths = files.Paths;
            foreach (var path in paths.Where(p => IsIn(p, "server/") && !ServerFolders.Any(f => IsIn(p, f))))
                PluginLint.Fault(Refuse(path + " is in no folder the servers read (" + string.Join(", ", ServerFolders) + ")"));
            Client = PluginLint.Kept(() => new PluginClientPart(manifest, files), null);
            foreach (var path in paths.Where(p => IsIn(p, "client/data/") || IsIn(p, "server/data/"))) PluginLint.Kept(() => ReadXml(path));
            foreach (var d in Objects.Values) PluginLint.Kept(() => Resolve(d), d.Element);
            foreach (var d in Objects.Values) PluginLint.Kept(() => CheckShotProfiles(d), d.Element);
            foreach (var d in Grounds.Values) PluginLint.Kept(() => CheckWalking(d), d.Element);
            foreach (var d in Defs) { if (Client != null) Client.Name(d.Element); PluginLint.Kept(() => Try(d), d.Element); }
            foreach (var chest in Loot) PluginLint.Kept(() => ResolveLoot(chest), chest);
            ResolveRecipes();
            foreach (var path in paths.Where(p => IsIn(p, "server/worlds/"))) if (!PluginLint.Kept(() => ReadWorld(path))) PluginLint.Lose("world");
            foreach (var path in paths.Where(p => IsIn(p, "server/maps/") && !mapsOfWorlds.Contains(p))) PluginLint.Kept(() => ReadMap(path));
            PluginLint.Kept(CheckMapNames);
            ReadEnemies();
            if (PluginLint.Faults > 0) throw Refuse("");
        }

        private static bool IsIn(string path, string folder) { return path.StartsWith(folder, StringComparison.OrdinalIgnoreCase); }

        private static PluginRefusedException Refuse(string message) { return new PluginRefusedException(message); }

        private void Needs(string feature, string path)
        {
            if (Array.IndexOf(manifest.Host, feature) >= 0) return;
            PluginLint.Fault(Refuse(path + " needs \"" + feature + "\" in plugin.json's requires.host").About("feature", feature));
            PluginLint.Lose("feature", feature);
        }

        private void ReadXml(string path)
        {
            if (!path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) throw Refuse(path + " is not an .xml file");
            Needs("data.1", path);
            XElement root;
            try
            {
                using (var reader = XmlReader.Create(new MemoryStream(files.Read(path)), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                    root = XElement.Load(reader, LoadOptions.SetLineInfo);
            }
            catch (XmlException e) { PluginLint.Lose("name"); throw Refuse(path + " cannot be read: " + e.Message).At(null, e.LineNumber, e.LinePosition); }
            bool server = IsIn(path, "server/");
            if (!server && (clientData += files.Read(path).Length) > ContentCatalog.MaxDefinitions) throw Refuse("its files under client\\data are bigger than " + (ContentCatalog.MaxDefinitions >> 20) + " MB");
            string child;
            switch (root.Name.LocalName)
            {
                case "Objects": child = "Object"; break;
                case "GroundTypes": child = "Ground"; break;
                case "QuestChests":
                    if (!server) throw Refuse(path + ": loot belongs under server\\, where no player reads it");
                    Needs("loot.1", path);
                    foreach (var chest in root.Elements()) { chest.AddAnnotation(path); Loot.Add(chest); }
                    return;
                case "Forge":
                    if (server) throw Refuse(path + ": recipes belong under client\\, for players see them");
                    Needs("recipes.1", path);
                    ReadRecipes(root, path);
                    ClientRoots.Add(new KeyValuePair<string, XElement>(path.Substring("client/".Length), root));
                    return;
                default: throw Refuse(path + ": a plugin cannot hold <" + root.Name.LocalName + ">");
            }
            foreach (var e in root.Elements())
            {
                if (!PluginLint.Kept(() =>
                {
                    if (e.Name != child) throw Refuse(path + ": <" + e.Name.LocalName + "> in <" + root.Name.LocalName + ">");
                    Define(e, path, child == "Ground", server);
                }, e)) PluginLint.Lose("name", ((string)e.Attribute("id") ?? "").Trim());
            }
            Roots.Add(root);
            if (!server) ClientRoots.Add(new KeyValuePair<string, XElement>(path.Substring("client/".Length), root));
        }

        private void Define(XElement e, string path, bool ground, bool server)
        {
            string name = ((string)e.Attribute("id") ?? "").Trim();
            if (name.Length == 0 || name.Length > MaxName || name.IndexOfAny(new[] { ':', '|', ',' }) >= 0 || name.Any(char.IsControl))
                throw Refuse(path + ": \"" + name + "\" is not a name of 1 to " + MaxName + " characters without : | and ,");
            string at = path + ", \"" + name + "\"";
            if (e.Attribute("type") != null) throw Refuse(at + ": it has a type; the server gives the numbers");
            if (e.Attribute("ext") != null) throw Refuse(at + ": it has ext, which a plugin cannot use");
            if (e.Descendants("Object").Concat(e.Descendants("Ground")).Any()) throw Refuse(at + ": it holds another object");
            var defs = ground ? Grounds : Objects;
            if (defs.ContainsKey(name)) throw Refuse(at + ": the name is there twice");
            var d = new Def { Full = manifest.Id + ":" + name, Ground = ground, FromServer = server, Element = e };
            if (ground ? data.IdToTileType.ContainsKey(d.Full) : data.IdToObjectType.ContainsKey(d.Full)) throw Refuse(at + ": the base game has a \"" + d.Full + "\"");
            d.DisplayName = ((string)e.Element("DisplayId") ?? "").Trim();
            if (d.DisplayName.Length == 0)
            {
                d.DisplayName = name;
                e.Elements("DisplayId").Remove();
                e.Add(new XElement("DisplayId", name));
            }
            if (!ground)
            {
                d.Class = (string)e.Element("Class") ?? "";
                if (d.Class.Trim().Length == 0) throw Refuse(at + ": it has no Class");
                if (d.Class != d.Class.Trim()) throw Refuse(at + ": its Class has spaces around it");
                if (Array.IndexOf(ClassesNotTaken, d.Class) >= 0) throw Refuse(at + ": a plugin cannot add a " + d.Class + " yet");
                d.Item = Array.IndexOf(ItemClasses, d.Class) >= 0;
                d.Enemy = e.Element("Enemy") != null;
            }
            e.SetAttributeValue("id", d.Full);
            e.AddAnnotation(at);
            defs[name] = d;
        }

        private string Full(string name, bool ground, bool fromServer, string at, string what)
        {
            name = (name ?? "").Trim();
            string kind = ground ? "ground" : "object";
            int colon = name.IndexOf(':');
            string owner = colon > 0 ? name.Substring(0, colon) : manifest.Id;
            PluginContent other;
            if (owner == manifest.Id) other = this;
            else if (!loaded.TryGetValue(owner, out other) || !manifest.Plugins.ContainsKey(owner)) other = null;
            Def d;
            if (other != null && (ground ? other.Grounds : other.Objects).TryGetValue(name.Substring(colon + 1), out d))
            {
                if (d.FromServer && !fromServer) throw Refuse(at + ": " + what + " \"" + name + "\", which is defined only under server\\");
                return d.Full;
            }
            if (ground ? data.IdToTileType.ContainsKey(name) : data.IdToObjectType.ContainsKey(name)) return name;
            if (colon > 0 && owner != manifest.Id && loaded.ContainsKey(owner) && !manifest.Plugins.ContainsKey(owner))
                throw Refuse(at + ": " + what + " \"" + name + "\", but plugin.json does not require " + owner);
            throw Refuse(at + ": " + what + " \"" + name + "\", which is no " + kind + " of this plugin or the base game").About("name", owner == manifest.Id ? name.Substring(colon + 1) : name);
        }

        private void Resolve(Def d)
        {
            string at = d.Element.Annotation<string>();
            Func<string, string, string> full = (name, what) => Full(name, false, d.FromServer, at, what);
            foreach (var e in d.Element.Descendants().ToList())
            {
                string tag = e.Name.LocalName;
                if (tag == "ObjectId" || tag == "SuccessorId" || tag == "SpecialSpawn") e.Value = full(e.Value, "its " + tag + " is");
                if (tag == "GroundId" && e.Parent.Name == "ShotProfile") e.Value = Full(e.Value, true, d.FromServer, at, "it is seen over");
                foreach (var a in e.Attributes().Where(a => Array.IndexOf(ObjectReferences, a.Name.LocalName) >= 0)) a.Value = full(a.Value, "its " + tag + " names");
                var id = e.Attribute("id");
                if (id == null || tag.IndexOf("Activate", StringComparison.Ordinal) < 0 || Array.IndexOf(IdEffects, e.Value.Trim()) < 0) continue;
                id.Value = string.Join(",", id.Value.Split(',').Select(n => full(n, "it makes")));
            }
        }

        private static void Try(Def d)
        {
            string at = d.Element.Annotation<string>();
            try
            {
                var item = Describe(d) as Item;
                if (item == null) return;
                d.SlotType = item.SlotType;
                d.QuickStack = item.QuickslotMax;
            }
            catch (Exception e) { throw Refuse(at + " cannot be read: " + e.Message); }
            if (d.Element.Element("SlotType") == null) throw Refuse(at + ": it is an item without a SlotType");
        }

        private static object Describe(Def d)
        {
            if (d.Ground) return new TileDesc(PluginIds.FirstGround, d.Element);
            if (d.Item) return new Item(PluginIds.FirstObject, d.Element);
            if (d.Class == "Portal" || d.Class == "GuildHallPortal") return new PortalDesc(PluginIds.FirstObject, d.Element);
            return new ObjectDesc(PluginIds.FirstObject, d.Element);
        }

        private void ResolveLoot(XElement chest)
        {
            string path = chest.Annotation<string>(), name = ((string)chest.Attribute("id") ?? "").Trim(), at = path + ", \"" + name + "\"";
            Def enemy;
            if (chest.Name != "Chest" || !Objects.TryGetValue(name, out enemy) || !enemy.Enemy) throw Refuse(at + ": loot is for an enemy of this plugin").About("name", name);
            if (Loot.Count(c => string.Equals((string)c.Attribute("id"), enemy.Full, StringComparison.OrdinalIgnoreCase)) > 0) throw Refuse(at + ": its loot is there twice");
            chest.SetAttributeValue("id", enemy.Full);
            NoOther(chest, at, "id");
            foreach (var row in chest.Elements()) PluginLint.Kept(() =>
            {
                if (row.Name == "Tier") NoOther(row, at + ", <Tier>", "kind", "tier", "chance");
                else if (row.Name == "OneOf") NoOther(row, at + ", <OneOf>", "chance");
                else if (row.Name == "Item") NoOther(row, at + ", <Item>", "id", "chance");
                double chance;
                if (!double.TryParse((string)row.Attribute("chance"), NumberStyles.Float, CultureInfo.InvariantCulture, out chance) || !(chance > 0 && chance <= 1))
                    throw Refuse(at + ": a row's chance is not above 0 and at most 1");
                int tier;
                if (row.Name == "Tier")
                {
                    if (Array.IndexOf(LootKinds, (string)row.Attribute("kind")) < 0 || !int.TryParse((string)row.Attribute("tier"), out tier))
                        throw Refuse(at + ": a Tier row needs a tier and the kind " + string.Join(", ", LootKinds));
                }
                else if (row.Name == "OneOf") row.Value = string.Join("|", row.Value.Split('|').Select(n => ItemName(n, at)));
                else if (row.Name == "Item") row.SetAttributeValue("id", ItemName((string)row.Attribute("id"), at));
                else throw Refuse(at + ": <" + row.Name.LocalName + "> is not a loot row");
            }, row);
        }

        private static void NoOther(XElement e, string at, params string[] attributes)
        {
            foreach (var a in e.Attributes().Where(a => Array.IndexOf(attributes, a.Name.LocalName) < 0))
                PluginLint.Fault(Refuse(at + ": the attribute " + a.Name.LocalName + " is not known here (" + string.Join(", ", attributes) + ")"), e);
        }

        private string ItemName(string name, string at)
        {
            string full = Full(name, false, true, at, "it drops");
            ushort type;
            bool item = data.IdToObjectType.TryGetValue(full, out type) ? data.Items.ContainsKey(type) : Find(full).Item;
            if (!item) throw Refuse(at + ": it drops \"" + name + "\", which is not an item");
            return full;
        }

        private Def Find(string full)
        {
            int colon = full.IndexOf(':');
            string owner = full.Substring(0, colon);
            return (owner == manifest.Id ? this : loaded[owner]).Objects[full.Substring(colon + 1)];
        }

        private void ReadMap(string path)
        {
            string file = path.Substring("server/maps/".Length), name = file.Split('.')[0];
            bool map = string.Equals(file, name + ".jm", StringComparison.OrdinalIgnoreCase);
            if (!map && !string.Equals(file, name + ".reg.json", StringComparison.OrdinalIgnoreCase)) throw Refuse(path + " is neither a .jm map nor its .reg.json");
            if (!MapName.IsMatch(name)) throw Refuse(path + ": a map's name has only letters, digits, - and _");
            if (!map)
            {
                if (!files.Has("server/maps/" + name + ".jm")) throw Refuse(path + " has no " + name + ".jm beside it");
                return;
            }
            Needs("maps.1", path);
            string regPath = "server/maps/" + name + ".reg.json";
            if (!files.Has(regPath)) throw Refuse(path + " has no " + name + ".reg.json beside it");
            var reg = PluginManifest.ReadObject(files.Read(regPath), regPath);
            var m = new PluginMap { Plugin = manifest.Id, Name = manifest.Id + ":" + name };
            if (reg["replaces"] != null) throw Refuse(regPath + ": a plugin adds worlds and replaces none");
            PluginManifest.NoOther(reg, regPath, "world", "portal", "capacity", "lifetime");
            m.World = TextOf(reg, "world", regPath);
            if (m.World.Length > 40) throw Refuse(regPath + ": world is longer than 40 characters");
            string portal = TextOf(reg, "portal", regPath);
            Def d;
            if (!Objects.TryGetValue(portal, out d) || d.Class != "Portal") throw Refuse(regPath + ": the portal \"" + portal + "\" is not a Portal of this plugin").About("name", portal);
            if (Maps.Any(o => o.Portal == d.Full) || Worlds.Any(o => o.Portal == d.Full)) throw Refuse(regPath + ": the portal \"" + portal + "\" already leads into another map");
            m.Portal = d.Full;
            m.Capacity = NumberOf(reg, "capacity", 10, 1, 85, regPath);
            m.Lifetime = NumberOf(reg, "lifetime", 30, 0, 3600, regPath);
            var json = PluginManifest.ReadObject(files.Read(path), path);
            CheckMap(json, path);
            m.Json = json.ToString(Newtonsoft.Json.Formatting.None);
            Maps.Add(m);
        }

        private static string TextOf(JObject o, string field, string path)
        {
            var v = o[field];
            if (v == null || v.Type != JTokenType.String || ((string)v).Trim().Length == 0) throw Refuse(path + " has no " + field);
            return ((string)v).Trim();
        }

        private static int NumberOf(JObject o, string field, int normal, int min, int max, string path)
        {
            var v = o[field];
            int n;
            if (v == null) return normal;
            if (v.Type != JTokenType.Integer || !int.TryParse(v.ToString(), out n) || n < min || n > max) throw Refuse(path + ": " + field + " is not " + min + " to " + max);
            return n;
        }

        private void CheckMap(JObject map, string path, bool needsSpawn = true)
        {
            int w = NumberOf(map, "width", 0, 1, MaxMapSize, path), h = NumberOf(map, "height", 0, 1, MaxMapSize, path);
            PluginManifest.NoOther(map, path, "width", "height", "dict", "data");
            var dict = map["dict"] as JArray;
            if (w < 1 || h < 1 || dict == null || dict.Count == 0 || dict.Count > MaxMapKinds) throw Refuse(path + " is not a map: its width, height or dict is missing");
            var spawns = new HashSet<int>();
            int faults = PluginLint.Faults, n = 0;
            foreach (var one in dict) PluginLint.Kept(() =>
            {
                int i = n++;
                var kind = one as JObject;
                if (kind == null) throw Refuse(path + ": its kind of tile " + i + " is not one");
                PluginManifest.NoOther(kind, path + ": its kind of tile " + i, "ground", "objs", "regions");
                var ground = kind["ground"];
                if (ground != null && ground.Type != JTokenType.Null) kind["ground"] = Full((string)ground, true, true, path, "it has the ground");
                foreach (var o in Things(kind, "objs", path))
                {
                    string full = Full((string)o["id"], false, true, path, "it has the object");
                    ushort type;
                    if (data.IdToObjectType.TryGetValue(full, out type) ? data.Items.ContainsKey(type) : Find(full).Item) throw Refuse(path + ": it has the item \"" + (string)o["id"] + "\" on a square");
                    o["id"] = full;
                }
                if (Things(kind, "regions", path).Any(r => (string)r["id"] == "Spawn")) spawns.Add(i);
            }, one);
            bool spawn = false;
            foreach (int kind in Squares((string)map["data"], w * h, path))
            {
                if (kind >= dict.Count) throw Refuse(path + ": a square has the kind " + kind + ", and there are " + dict.Count);
                spawn |= spawns.Contains(kind);
            }
            if (!spawn && needsSpawn && PluginLint.Faults == faults) throw Refuse(path + ": it has no Spawn region");
        }

        private static IEnumerable<JObject> Things(JObject kind, string field, string path)
        {
            var v = kind[field];
            if (v == null || v.Type == JTokenType.Null) return Enumerable.Empty<JObject>();
            var list = v as JArray;
            if (list == null || list.Any(t => !(t is JObject) || t["id"] == null || t["id"].Type != JTokenType.String)) throw Refuse(path + ": a kind of tile's " + field + " is not a list of ids");
            foreach (JObject t in list) PluginManifest.NoOther(t, path + ": a kind of tile's " + field, "id", "name");
            return list.Cast<JObject>();
        }

        private static List<int> Squares(string data, int count, string path)
        {
            var raw = new byte[count * 2];
            try
            {
                using (var stream = new ZLibStream(new MemoryStream(Convert.FromBase64String(data ?? "")), CompressionMode.Decompress))
                {
                    int got = 0, n;
                    while (got < raw.Length && (n = stream.Read(raw, got, raw.Length - got)) > 0) got += n;
                    if (got < raw.Length || stream.ReadByte() >= 0) throw Refuse(path + ": its data does not fit its width and height");
                }
            }
            catch (Exception e) when (e is FormatException || e is InvalidDataException) { throw Refuse(path + ": its data is damaged"); }
            var squares = new List<int>(count);
            for (int i = 0; i < count; i++) squares.Add(raw[i * 2] << 8 | raw[i * 2 + 1]);
            return squares;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
