using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class JmFormatException : Exception
    {
        public JmFormatException(string message) : base(message) { }
    }

    public sealed class JmMap
    {
        public const int MaxSize = 2048;
        public const int MaxKinds = 32767;

        public readonly int Width, Height;
        public string[] Ground { get; }
        public string[] Object { get; }
        public string[] ObjectName { get; }
        public string[] Region { get; }
        public int ExtraLayers;

        public JmMap(int width, int height)
        {
            if (width < 1 || height < 1 || width > MaxSize || height > MaxSize)
                throw new JmFormatException("A map must be 1 to " + MaxSize + " tiles a side, not " + width + "x" + height + ".");
            Width = width; Height = height;
            int n = width * height;
            Ground = new string[n]; Object = new string[n]; ObjectName = new string[n]; Region = new string[n];
        }

        public int Index(int x, int y) { return x + y * Width; }
        public bool Contains(int x, int y) { return x >= 0 && y >= 0 && x < Width && y < Height; }

        [DataContract] private sealed class Thing
        {
            [DataMember(Name = "id", EmitDefaultValue = false)] public string Id;
            [DataMember(Name = "name", EmitDefaultValue = false)] public string Name;
        }
        [DataContract] private sealed class Kind
        {
            [DataMember(Name = "ground", EmitDefaultValue = false)] public string Ground;
            [DataMember(Name = "objs", EmitDefaultValue = false)] public Thing[] Objs;
            [DataMember(Name = "regions", EmitDefaultValue = false)] public Thing[] Regions;
        }
        [DataContract] private sealed class Document
        {
            [DataMember(Name = "width")] public int Width;
            [DataMember(Name = "height")] public int Height;
            [DataMember(Name = "dict")] public Kind[] Dict;
            [DataMember(Name = "data")] public string Data;
        }

        public static JmMap Parse(string json)
        {
            Document doc;
            try
            {
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes((json ?? "").TrimStart('﻿'))))
                    doc = (Document)new DataContractJsonSerializer(typeof(Document)).ReadObject(stream);
            }
            catch (Exception e) when (e is SerializationException || e is InvalidCastException || e is ArgumentException) { throw new JmFormatException("Not a .jm map: " + e.Message); }
            if (doc == null || doc.Dict == null || doc.Data == null) throw new JmFormatException("Not a .jm map: dict or data is missing.");

            var map = new JmMap(doc.Width, doc.Height);
            byte[] packed;
            try { packed = Convert.FromBase64String(doc.Data); }
            catch (FormatException) { throw new JmFormatException("The data of the map is not base64."); }
            var raw = Inflate(packed, map.Width * map.Height * 2);

            for (int i = 0, n = map.Width * map.Height; i < n; i++)
            {
                int k = raw[i * 2] << 8 | raw[i * 2 + 1];
                if (k >= doc.Dict.Length)
                    throw new JmFormatException("Tile " + (i % map.Width) + "," + (i / map.Width) + " uses kind " + k + " but the map has only " + doc.Dict.Length + ".");
                var kind = doc.Dict[k];
                if (kind == null) continue;
                map.Ground[i] = kind.Ground;
                if (kind.Objs != null && kind.Objs.Length > 0)
                {
                    map.Object[i] = kind.Objs[0].Id;
                    map.ObjectName[i] = string.IsNullOrEmpty(kind.Objs[0].Name) ? null : kind.Objs[0].Name;
                    map.ExtraLayers += kind.Objs.Length - 1;
                }
                if (kind.Regions != null && kind.Regions.Length > 0)
                {
                    map.Region[i] = kind.Regions[0].Id;
                    map.ExtraLayers += kind.Regions.Length - 1;
                }
            }
            return map;
        }

        public string ToJson()
        {
            var kinds = new Dictionary<string, int>();
            var dict = new List<Kind>();
            int n = Width * Height;
            var raw = new byte[n * 2];
            for (int i = 0; i < n; i++)
            {
                string key = Ground[i] + "\0" + Object[i] + "\0" + ObjectName[i] + "\0" + Region[i];
                int k;
                if (!kinds.TryGetValue(key, out k))
                {
                    if (dict.Count >= MaxKinds) throw new JmFormatException("The map has more than " + MaxKinds + " different kinds of tile.");
                    kinds[key] = k = dict.Count;
                    dict.Add(new Kind
                    {
                        Ground = Ground[i],
                        Objs = Object[i] == null ? null : new[] { new Thing { Id = Object[i], Name = ObjectName[i] } },
                        Regions = Region[i] == null ? null : new[] { new Thing { Id = Region[i] } },
                    });
                }
                raw[i * 2] = (byte)(k >> 8);
                raw[i * 2 + 1] = (byte)k;
            }
            var doc = new Document { Width = Width, Height = Height, Dict = dict.ToArray(), Data = Convert.ToBase64String(Deflate(raw)) };
            using (var stream = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(Document)).WriteObject(stream, doc);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        private static byte[] Deflate(byte[] raw)
        {
            using (var output = new MemoryStream())
            {
                output.WriteByte(0x78); output.WriteByte(0x9C);
                using (var deflate = new DeflateStream(output, CompressionMode.Compress, true)) deflate.Write(raw, 0, raw.Length);
                uint a = 1, b = 0;
                foreach (byte v in raw) { a = (a + v) % 65521; b = (b + a) % 65521; }
                uint adler = b << 16 | a;
                for (int shift = 24; shift >= 0; shift -= 8) output.WriteByte((byte)(adler >> shift));
                return output.ToArray();
            }
        }

        private static byte[] Inflate(byte[] packed, int size)
        {
            if (packed.Length < 6 || (packed[0] & 0x0F) != 8 || (packed[0] << 8 | packed[1]) % 31 != 0) throw new JmFormatException("The data of the map is not zlib.");
            var raw = new byte[size];
            int got = 0, read;
            var extra = new byte[1];
            try
            {
                using (var input = new MemoryStream(packed, 2, packed.Length - 2))
                using (var inflate = new DeflateStream(input, CompressionMode.Decompress))
                {
                    while (got < size && (read = inflate.Read(raw, got, size - got)) > 0) got += read;
                    if (got == size && inflate.Read(extra, 0, 1) > 0) throw new JmFormatException("The data of the map is longer than its width and height.");
                }
            }
            catch (InvalidDataException) { throw new JmFormatException("The data of the map is damaged."); }
            if (got < size) throw new JmFormatException("The data of the map is shorter than its width and height.");
            return raw;
        }
    }

    public sealed class JmCatalog
    {
        public sealed class Entry
        {
            public string Id, Class = "";
            public bool Blocks;
            public bool Placeable = true;
            public bool Listed = true;
        }

        public static readonly string[] Regions =
        {
            "Spawn", "Realm Portals", "Store 1", "Store 2", "Store 3", "Store 4", "Store 5", "Store 6", "Store 7", "Store 8", "Store 9",
            "Vault", "Gifting Chest", "Loot", "Defender", "Hallway", "Hallway 1", "Hallway 2", "Hallway 3", "Enemy", "Outside Arena",
            "Setpiece1", "Setpiece2", "Setpiece3", "Potion Chest", "Forge Chest",
        };

        public Dictionary<string, Entry> Grounds { get; } = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, Entry> Objects { get; } = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        public void AddGround(string id, bool noWalk) { Grounds[id] = new Entry { Id = id, Blocks = noWalk }; }

        static readonly HashSet<string> NotPlaceable = new HashSet<string> { "Player", "Skin", "PetSkin", "Dye", "Emote", "Pet", "Projectile" };

        static readonly HashSet<string> NotListed = new HashSet<string> { "Summon", "Undead", "Decoy", "PlayerSpawnedObject" };
        static readonly Regex HelperName = new Regex(@"\b(Helper|Decoy)\b", RegexOptions.IgnoreCase);

        public void AddObject(string id, string cls, bool item, bool blocks)
        {
            bool placeable = !item && !NotPlaceable.Contains(cls ?? "");
            Objects[id] = new Entry { Id = id, Class = cls ?? "", Blocks = blocks, Placeable = placeable,
                Listed = placeable && !NotListed.Contains(cls ?? "") && !HelperName.IsMatch(id) };
        }

        public void AddXml(string xml)
        {
            var doc = XDocument.Parse(xml);
            foreach (var g in doc.Descendants("Ground"))
            {
                var id = (string)g.Attribute("id");
                if (id != null) AddGround(id, g.Element("NoWalk") != null);
            }
            foreach (var o in doc.Descendants("Object"))
            {
                var id = (string)o.Attribute("id");
                if (id != null) AddObject(id, (string)o.Element("Class"), o.Element("Item") != null, o.Element("OccupySquare") != null || o.Element("FullOccupy") != null);
            }
        }

        public static JmCatalog FromFolder(string folder)
        {
            var catalog = new JmCatalog();
            foreach (var file in Directory.GetFiles(folder, "*.xml")) catalog.AddXml(File.ReadAllText(file));
            return catalog;
        }

        public static bool IsRegion(string id) { return Array.IndexOf(Regions, id.Replace('_', ' ')) >= 0; }
    }

    public sealed class JmIssue
    {
        public bool IsError;
        public string Message;
        public int X = -1, Y = -1, Count = 1;
        public override string ToString()
        {
            return (IsError ? "error: " : "warning: ") + Message + (X < 0 ? "" : " (at " + X + "," + Y + (Count > 1 ? " and " + (Count - 1) + " more" : "") + ")");
        }
    }

    public static class JmValidator
    {
        private static readonly string[] SellKeys = { "mcost", "mcur", "stars" }, MerchantKeys = { "mtype", "mcount", "mtime" };
        private static readonly string[] NumberKeys = { "size", "eff", "conn", "mtype", "mcount", "mtime", "mcost", "mcur", "stars", "every" };
        private static readonly string[] TextKeys = { "name", "say", "style" };

        public static List<JmIssue> Check(JmMap map, JmCatalog catalog)
        {
            var found = new Dictionary<string, JmIssue>();
            Action<bool, string, int, int> add = (error, message, x, y) =>
            {
                JmIssue issue;
                if (found.TryGetValue(message, out issue)) issue.Count++;
                else found[message] = new JmIssue { IsError = error, Message = message, X = x, Y = y };
            };

            bool spawn = false;
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    int i = map.Index(x, y);
                    string ground = map.Ground[i], obj = map.Object[i], region = map.Region[i];
                    JmCatalog.Entry g = null, o = null;
                    if (ground != null && !catalog.Grounds.TryGetValue(ground, out g)) add(true, "Unknown ground \"" + ground + "\"", x, y);
                    if (obj != null)
                    {
                        if (!catalog.Objects.TryGetValue(obj, out o)) add(true, "Unknown object \"" + obj + "\"", x, y);
                        else if (!o.Placeable) add(true, "\"" + obj + "\" is a " + (o.Class == "" ? "kind of item" : o.Class) + " and cannot be placed on a map", x, y);
                    }
                    else if (map.ObjectName[i] != null) add(false, "A name with no object is ignored", x, y);
                    if (o != null && map.ObjectName[i] != null) CheckName(map.ObjectName[i], o, x, y, add);
                    if (region != null && !JmCatalog.IsRegion(region)) add(true, "Unknown region \"" + region + "\"", x, y);
                    if (region == null || !JmCatalog.IsRegion(region) || region != "Spawn") continue;
                    if (Walkable(g, ground, o)) spawn = true;
                    else add(false, "A Spawn tile cannot be stood on", x, y);
                }
            var issues = found.Values.OrderByDescending(v => v.IsError).ToList();
            if (!spawn) issues.Add(new JmIssue { Message = NoSpawn });
            if (map.ExtraLayers > 0) issues.Add(new JmIssue { Message = "The file stacks objects or regions on a tile. The server uses only the first of each, so the other " + map.ExtraLayers + " are dropped." });
            return issues;
        }

        public const string NoSpawn = "No Spawn region anyone can stand on: a player arriving here is put at 0,0";

        private static bool Walkable(JmCatalog.Entry ground, string groundId, JmCatalog.Entry obj)
        {
            return groundId != null && (ground == null || !ground.Blocks) && (obj == null || !obj.Blocks);
        }

        private static void CheckName(string name, JmCatalog.Entry obj, int x, int y, Action<bool, string, int, int> add)
        {
            foreach (var item in name.Split(';'))
            {
                if (item.Length == 0) continue;
                var kv = item.Split(':');
                string key = kv[0];
                bool text = Array.IndexOf(TextKeys, key) >= 0;
                if (!text && Array.IndexOf(NumberKeys, key) < 0) { add(false, "The server ignores \"" + key + "\" in an object's name", x, y); continue; }
                if (kv.Length < 2) { add(true, "\"" + item + "\" in an object's name has no value", x, y); continue; }
                if (!text && !IsNumber(kv[1])) add(true, "\"" + item + "\" in an object's name is not a number", x, y);
                if ((key == "say" || key == "every") && obj.Id != "Nexus Crier") add(false, key + " only works on the Nexus Crier, not on \"" + obj.Id + "\"", x, y);
                if (key == "conn" && obj.Class != "ConnectedWall" && obj.Class != "CaveWall") add(true, "conn only works on a ConnectedWall or CaveWall, not on \"" + obj.Id + "\"", x, y);
                bool merchant = obj.Class == "Merchant" || obj.Class == "ClosedGiftChest";
                if (Array.IndexOf(MerchantKeys, key) >= 0 && !merchant) add(true, key + " only works on a Merchant, not on \"" + obj.Id + "\"", x, y);
                if (Array.IndexOf(SellKeys, key) >= 0 && !merchant && obj.Class != "GuildMerchant") add(true, key + " only works on a shop, not on \"" + obj.Id + "\"", x, y);
            }
        }

        private static bool IsNumber(string text)
        {
            int v;
            return text.StartsWith("0x", StringComparison.Ordinal)
                ? int.TryParse(text.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)
                : int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
