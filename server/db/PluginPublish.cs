using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;
using log4net;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed class PluginClientPart
    {
        public const string Feature = "content.1";
        private const int MaxCell = 512;
        private static readonly Regex SheetName = new Regex(@"^[A-Za-z0-9_-]{1,40}\z", RegexOptions.None, TimeSpan.FromSeconds(1));

        private readonly string id;
        private readonly Dictionary<string, string> sheets = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> sounds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> cells = new Dictionary<string, int>(StringComparer.Ordinal);

        public readonly SortedDictionary<string, byte[]> Files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);

        public PluginClientPart(PluginManifest manifest, PluginFiles files)
        {
            id = manifest.Id;
            var paths = files.Paths.Where(p => p.StartsWith("client/", StringComparison.OrdinalIgnoreCase)).ToList();
            if (paths.Count > ContentCatalog.MaxFiles) throw new PluginRefusedException("it holds " + paths.Count + " files under client\\, and " + ContentCatalog.MaxFiles + " are allowed");
            long total = 0;
            string sheetList = null;
            foreach (var path in paths) if (!PluginLint.Kept(() =>
            {
                string inside = path.Substring("client/".Length), part = ContentCatalog.PartOf(inside);
                if (part == null) throw new PluginRefusedException(path + " is not a file a client takes (data\\*.xml, sheets\\sheets.json, sheets\\*.png, audio\\sfx and audio\\music with .ogg or .wav; no other type, and plain letters in its name)");
                var bytes = files.Read(path);
                total += bytes.Length;
                if (total > ContentCatalog.MaxPlugin) throw new PluginRefusedException("its client files are bigger than " + (ContentCatalog.MaxPlugin >> 20) + " MB");
                if (inside.StartsWith("data/", StringComparison.OrdinalIgnoreCase)) return;
                if (Array.IndexOf(manifest.Host, Feature) < 0) 
                {
                    PluginLint.Fault(new PluginRefusedException(path + " needs \"" + Feature + "\" in plugin.json's requires.host").About("feature", Feature));
                    PluginLint.Lose("feature", Feature);
                }
                string wrong = bytes.Length == 0 ? "it is empty" : ContentCatalog.WrongBytes(inside, bytes);
                if (wrong != null) throw new PluginRefusedException(path + ": " + wrong);
                if (inside.Equals("sheets/sheets.json", StringComparison.OrdinalIgnoreCase)) { sheetList = path; return; }
                Files[Published(inside)] = bytes;
                AddSound(path, inside);
            })) { PluginLint.Lose("file", Path.GetFileName(path)); PluginLint.Lose("sound", Path.GetFileNameWithoutExtension(path)); }
            if (sheetList != null) Files[Published("sheets/sheets.json")] = PluginLint.Kept(() => ReadSheets(sheetList, files.Read(sheetList)), new byte[0]);
            else if (Files.Keys.Any(f => f.StartsWith(Published("sheets/"), StringComparison.Ordinal))) throw new PluginRefusedException("it has pictures under client\\sheets and no sheets.json that names them");
        }

        private string Published(string inside) { return ContentCatalog.Root + id + "/" + inside.ToLowerInvariant(); }

        private void AddSound(string path, string inside)
        {
            if (!inside.StartsWith("audio/", StringComparison.OrdinalIgnoreCase)) return;
            bool music = inside.StartsWith("audio/music/", StringComparison.OrdinalIgnoreCase);
            string name = inside.Substring(music ? "audio/music/".Length : "audio/sfx/".Length);
            name = name.Substring(0, name.Length - Path.GetExtension(name).Length).ToLowerInvariant();
            if (!music && !sounds.TryAdd(name, id + ":" + name)) throw new PluginRefusedException(path + ": there are two sounds of that name");
        }

        public string Track(string name)
        {
            string own = Published("audio/music/" + name);
            return Files.ContainsKey(own + ".ogg") || Files.ContainsKey(own + ".wav") ? id + ":" + name.ToLowerInvariant() : name;
        }

        private byte[] ReadSheets(string path, byte[] json)
        {
            JArray list;
            try { list = JArray.Parse(new UTF8Encoding(false, true).GetString(json)); }
            catch (Exception e) when (e is Newtonsoft.Json.JsonException || e is DecoderFallbackException) { PluginLint.Lose("sheet"); throw new PluginRefusedException(path + " cannot be read: " + e.Message); }
            var made = new JArray();
            PluginLint.Read(path, list);
            foreach (var t in list) PluginLint.Kept(() =>
            {
                var o = t as JObject;
                PluginLint.Lose("sheet", o == null ? "" : o["name"] + "");
                string name = o == null || o["name"] == null || o["name"].Type != JTokenType.String ? "" : (string)o["name"], at = path + ", \"" + name + "\"";
                if (o == null || !SheetName.IsMatch(name)) throw new PluginRefusedException(at + ": a sheet's name has 1 to 40 letters, digits, - and _");
                if (!sheets.TryAdd(name, id + ":" + name)) throw new PluginRefusedException(at + ": the name is there twice");
                PluginManifest.NoOther(o, at, "name", "file", "mask", "cellW", "cellH", "kind", "sheetW", "sheetH", "facing");
                string kind = (string)o["kind"] ?? "static", facing = (string)o["facing"] ?? "right";
                if (kind != "static" && kind != "char") throw new PluginRefusedException(at + ": its kind is neither static nor char");
                if (facing != "right" && facing != "down") throw new PluginRefusedException(at + ": its facing is neither right nor down");
                if (kind == "static") cells[name] = CellsOf(Files[Picture(o, "file", at)], Number(o, "cellW", 1, at), Number(o, "cellH", 1, at));
                made.Add(new JObject
                {
                    ["name"] = id + ":" + name, ["file"] = Picture(o, "file", at), ["mask"] = Picture(o, "mask", at),
                    ["cellW"] = Number(o, "cellW", 1, at), ["cellH"] = Number(o, "cellH", 1, at), ["kind"] = kind,
                    ["sheetW"] = Number(o, "sheetW", 0, at), ["sheetH"] = Number(o, "sheetH", 0, at), ["facing"] = facing
                });
                PluginLint.Find("sheet", name);
            }, t);
            return Encoding.UTF8.GetBytes(made.ToString(Newtonsoft.Json.Formatting.None));
        }

        private static int CellsOf(byte[] png, int w, int h) { return (png[18] << 8 | png[19]) / w * ((png[22] << 8 | png[23]) / h); }

        public string SheetOf(string name, out int pictures)
        {
            string full;
            cells.TryGetValue(name, out pictures);
            return sheets.TryGetValue(name, out full) ? full : null;
        }

        public string SoundOf(string name)
        {
            string full;
            return sounds.TryGetValue(name, out full) ? full : null;
        }

        private string Picture(JObject o, string field, string at)
        {
            var v = o[field];
            if (field == "mask" && (v == null || v.Type == JTokenType.Null)) return null;
            string file = v != null && v.Type == JTokenType.String ? Published("sheets/" + (string)v) : null;
            if (file == null || !Files.ContainsKey(file) || !file.EndsWith(".png", StringComparison.Ordinal)) throw new PluginRefusedException(at + ": its " + field + " is no picture under client\\sheets").At(v ?? o).About("file", v + "");
            return file;
        }

        private static int Number(JObject o, string field, int min, string at)
        {
            var v = o[field];
            if (v == null && min == 0) return 0;
            if (v == null || v.Type != JTokenType.Integer || (long)v < min || (long)v > (min == 0 ? ContentCatalog.MaxPicture : MaxCell)) throw new PluginRefusedException(at + ": " + field + " is not a size").At(v ?? o);
            return (int)v;
        }

        public void Name(XElement e)
        {
            if (sheets.Count == 0 && sounds.Count == 0) return;
            string full;
            foreach (var d in e.Descendants())
            {
                if (!d.HasElements)
                {
                    if (d.Name == "File" && sheets.TryGetValue(d.Value.Trim(), out full)) d.Value = full;
                    else if (IsSound(d.Name.LocalName) && sounds.TryGetValue(d.Value.Trim(), out full)) d.Value = full;
                }
                foreach (var a in d.Attributes().Where(a => IsSound(a.Name.LocalName)))
                    if (sounds.TryGetValue(a.Value.Trim(), out full)) a.Value = full;
            }
        }

        private static bool IsSound(string name) { return name.EndsWith("sound", StringComparison.OrdinalIgnoreCase); }
    }

    public sealed class PluginPublish
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (PluginPublish));

        public const string FolderName = "plugin-content";
        public static string DefaultFolder { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FolderName); } }
        private static readonly TimeSpan KeepUnused = TimeSpan.FromDays(7);

        private readonly Dictionary<string, byte[]> bytes = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        public ContentCatalog Catalog { get; } = new ContentCatalog();
        public string Revision { get { return Catalog.Revision; } }
        public Dictionary<string, byte[]> Contents() { return Catalog.Files.ToDictionary(f => f.Path, f => bytes[f.Sha256]); }

        internal bool Effects;
        internal readonly SortedSet<string> Features = new SortedSet<string>(StringComparer.Ordinal);

        internal void Add(string path, byte[] file)
        {
            if (file.Length > ContentCatalog.MaxFile) throw new InvalidOperationException(path + " is too big for a client");
            string hash = ContentCatalog.HashOf(file);
            bytes[hash] = file;
            int id = path.IndexOf('/', ContentCatalog.Root.Length) + 1;
            Catalog.Files.Add(new ContentFile { Path = path, Sha256 = hash, Size = file.Length, Part = ContentCatalog.PartOf(path.Substring(id)) });
        }

        internal void Finish()
        {
            if (Catalog.Files.Count > 0) Catalog.Needs.Add(PluginClientPart.Feature);
            if (Catalog.Files.Count > 0 && Effects) Catalog.Needs.Add(PluginEffectRules.Feature);
            if (Catalog.Files.Count > 0) Catalog.Needs.AddRange(Features);
            Catalog.Files.Sort((a, b) => string.CompareOrdinal(a.Path, b.Path));
            Catalog.Revision = Catalog.MakeRevision();
            string wrong = Catalog.Wrong();
            if (wrong != null) log.Error("The plugins' content for the clients is not sound: " + wrong);
            else if (!Catalog.Empty) log.InfoFormat("Plugin content for the clients: {0} files, {1} KB, revision {2}", Catalog.Files.Count, (Catalog.Files.Sum(f => f.Size) + 1023) / 1024, Revision.Substring(0, 16));
        }

        public void Publish(string folder)
        {
            string files = Path.Combine(folder, "files"), current = Path.Combine(folder, "current.json");
            try
            {
                if (Catalog.Empty) { if (File.Exists(current)) File.Delete(current); return; }
                Directory.CreateDirectory(files);
                foreach (var f in bytes)
                {
                    string path = Path.Combine(files, f.Key);
                    if (File.Exists(path) && ContentCatalog.HashOf(File.ReadAllBytes(path)) == f.Key) continue;
                    WriteWhole(path, f.Value);
                }
                WriteWhole(current, Catalog.ToJson());
                foreach (var path in Directory.GetFiles(files))
                    if (!bytes.ContainsKey(Path.GetFileName(path)) && File.GetLastWriteTimeUtc(path) < DateTime.UtcNow - KeepUnused) File.Delete(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                log.Error("The plugins' content could not be written to " + folder + "; players cannot fetch it and are not let in", e);
            }
            finally { Drop(); }
        }

        public void Drop() { bytes.Clear(); }

        private static void WriteWhole(string path, byte[] content)
        {
            string tmp = path + ".tmp";
            File.WriteAllBytes(tmp, content);
            File.Move(tmp, path, true);
        }
    }
}
// Last modified by raymond at 11:49 AM EST December 30th, 2026
