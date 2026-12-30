using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;
using log4net;

namespace db
{
    public sealed class PluginSet
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (PluginSet));

        private sealed class Candidate
        {
            public string Id;
            public PluginManifest Manifest;
            public PluginFiles Files;
        }

        internal sealed class Bound
        {
            public readonly List<XElement> Roots = new List<XElement>();
            public readonly List<XElement> Loot = new List<XElement>();
            public readonly List<XElement> Recipes = new List<XElement>();
            public List<PluginLedgerRow> Ledger = new List<PluginLedgerRow>();
            public bool LedgerLost;
        }

        private readonly Dictionary<string, Candidate> candidates = new Dictionary<string, Candidate>(StringComparer.Ordinal);
        private readonly HashSet<string> disabled = new HashSet<string>(StringComparer.Ordinal);
        private readonly IPluginLedger ledger;
        private int freeObjects, freeGrounds;

        public List<string> Loaded { get; } = new List<string>();
        public SortedDictionary<string, string> Refused { get; } = new SortedDictionary<string, string>(StringComparer.Ordinal);
        public List<PluginMap> Maps { get; } = new List<PluginMap>();
        public List<PluginWorldDef> Worlds { get; } = new List<PluginWorldDef>();
        public IEnumerable<string> Disabled { get { return disabled.OrderBy(d => d, StringComparer.Ordinal); } }
        public int FreeObjects { get { return freeObjects; } }
        public int FreeGrounds { get { return freeGrounds; } }
        public List<PluginEnemy> Enemies { get; } = new List<PluginEnemy>();
        public List<PluginEnemy> Bosses { get; } = new List<PluginEnemy>();
        public string ContentHash { get; private set; } = "";
        public PluginPublish Client { get; } = new PluginPublish();

        public static string DefaultFolder { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plugins"); } }

        public static PluginSet Read(string folder, IPluginLedger ledger = null)
        {
            return new PluginSet(folder, ledger);
        }

        public static PluginSet ReadAtStart(string connection)
        {
            return new PluginSet(DefaultFolder, new PluginLedgerTable(connection, Path.Combine(DefaultFolder, "ids.json")));
        }

        private PluginSet(string folder, IPluginLedger ledger)
        {
            this.ledger = ledger;
            if (!Directory.Exists(folder)) return;
            try
            {
                foreach (var path in Directory.GetFileSystemEntries(folder).OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)) ReadOne(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                log.Error("The plugins folder " + folder + " could not be read; no plugin is loaded", e);
                candidates.Clear();
            }
            string ids = Path.Combine(folder, "ids.json");
            this.ledger = ledger ?? (candidates.Count > 0 || File.Exists(ids) ? new PluginLedgerFile(ids) : null);
        }

        private void Refuse(string id, string why)
        {
            candidates.Remove(id);
            Refused[id] = why;
            PluginLint.Refused(id, why);
            log.ErrorFormat("plugin {0} refused: {1}", id, why);
        }

        private void ReadOne(string path)
        {
            string file = Path.GetFileName(path);
            if (file.StartsWith("_") || file.StartsWith(".") || file.StartsWith("ids.json", StringComparison.OrdinalIgnoreCase)) return;
            bool folder = Directory.Exists(path);
            if (!folder && !file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) { log.WarnFormat("plugins\\{0} is neither a plugin's folder nor a zip", file); return; }
            string id = (folder ? file : Path.GetFileNameWithoutExtension(file)).ToLowerInvariant();
            if (Refused.ContainsKey(id) || disabled.Contains(id) || candidates.ContainsKey(id)) { disabled.Remove(id); Refuse(id, "it is there twice, as a folder and as a zip"); return; }
            PluginLint.Turn(id);
            try
            {
                var files = folder ? PluginFiles.FromFolder(path) : PluginFiles.FromZip(path, id);
                var manifest = PluginManifest.Parse(files.Read("plugin.json"), id);
                if (!manifest.Enabled)
                {
                    disabled.Add(id);
                    log.InfoFormat("plugin {0} is disabled (enabled is false in its plugin.json)", id);
                    return;
                }
                foreach (var p in files.Paths.Where(p => p != "plugin.json" && !p.StartsWith("server/", StringComparison.OrdinalIgnoreCase) && !p.StartsWith("client/", StringComparison.OrdinalIgnoreCase)))
                    log.WarnFormat("plugin {0}: {1} is not used; its content goes under server\\ and client\\", id, p);
                candidates[id] = new Candidate { Id = id, Manifest = manifest, Files = files };
            }
            catch (PluginRefusedException e) { Refuse(id, e.Message); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Refuse(id, "it cannot be read: " + e.Message); }
        }

        internal Bound Bind(XmlData data)
        {
            var bound = new Bound();
            if (ledger == null) return bound;
            string clash = BaseInRange(data);
            if (clash != null)
                foreach (var id in candidates.Keys.ToList()) Refuse(id, clash);

            var contents = new Dictionary<string, PluginContent>(StringComparer.Ordinal);
            foreach (var c in InOrder()) Prepare(c, data, contents);
            RefuseTooMuch(contents);
            try
            {
                ledger.Update(book =>
                {
                    bound.Ledger = book.Rows;
                    bool changed = false;
                    foreach (var id in contents.Keys.OrderBy(i => i, StringComparer.Ordinal).ToList())
                    {
                        string missing = candidates[id].Manifest.Plugins.Keys.FirstOrDefault(p => !contents.ContainsKey(p));
                        string why = missing != null ? "it needs " + missing + ", which was refused" : NumberRefusal(contents[id], book);
                        if (why == null) { changed |= Number(id, contents[id], book); continue; }
                        contents.Remove(id);
                        Refuse(id, why);
                    }
                    freeObjects = book.Free(PluginLedgerRow.Object);
                    freeGrounds = book.Free(PluginLedgerRow.Ground);
                    return changed;
                });
            }
            catch (PluginLedgerException e)
            {
                bound.LedgerLost = bound.Ledger.Count == 0;
                foreach (var id in contents.Keys.ToList()) Refuse(id, "its numbers could not be kept: " + e.Message);
                contents.Clear();
                if (bound.LedgerLost) log.Error("The plugins' ledger could not be read; every plugin item is kept sealed: " + e.Message);
            }
            DropOrphans(contents);
            if (contents.Count + Refused.Count + disabled.Count + bound.Ledger.Count == 0 && !bound.LedgerLost) return bound;
            Finish(bound, contents);
            return bound;
        }

        private static string BaseInRange(XmlData data)
        {
            var o = data.ObjectTypeToId.Where(p => PluginIds.IsObject(p.Key)).Select(p => p.Value).FirstOrDefault();
            if (o != null) return "the base's object \"" + o + "\" has a number in the plugins' range";
            var g = data.TileTypeToId.Where(p => PluginIds.IsGround(p.Key)).Select(p => p.Value).FirstOrDefault();
            return g != null ? "the base's ground \"" + g + "\" has a number in the plugins' range" : null;
        }

        private List<Candidate> InOrder()
        {
            foreach (var c in candidates.Values.ToList())
            {
                var unknown = c.Manifest.Host.Where(f => Array.IndexOf(PluginManifest.HostFeatures, f) < 0).ToList();
                PluginLint.Turn(c.Id);
                if (PluginLint.On) { foreach (var f in unknown) PluginLint.Refused(c.Id, "plugin.json: it needs \"" + f + "\", which this server does not have (it has " + string.Join(", ", PluginManifest.HostFeatures) + ")"); continue; }
                string lacks = unknown.FirstOrDefault();
                if (lacks != null) Refuse(c.Id, "it needs \"" + lacks + "\", which this server does not have (it has " + string.Join(", ", PluginManifest.HostFeatures) + ")");
            }
            var order = new List<Candidate>();
            var left = candidates.Values.OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
            while (left.Count > 0)
            {
                var ready = left.Where(c => c.Manifest.Plugins.Keys.All(p => order.Any(o => o.Id == p) || !candidates.ContainsKey(p))).ToList();
                if (ready.Count == 0)
                {
                    foreach (var c in left) Refuse(c.Id, "it and the plugins it needs form a circle: " + string.Join(", ", left.Select(l => l.Id)));
                    break;
                }
                foreach (var c in ready)
                {
                    left.Remove(c);
                    string lacks = Lacks(c);
                    if (lacks == null) order.Add(c); else Refuse(c.Id, lacks);
                }
            }
            return order;
        }

        private string Lacks(Candidate c)
        {
            foreach (var need in c.Manifest.Plugins)
            {
                Candidate other;
                if (!candidates.TryGetValue(need.Key, out other))
                    return "it needs " + need.Key + ", which " + (Refused.ContainsKey(need.Key) ? "was refused" : disabled.Contains(need.Key) ? "is disabled" : "is not here");
                if (other.Manifest.Version < need.Value) return "it needs " + need.Key + " " + need.Value + ", and " + other.Manifest.Version + " is here";
            }
            return null;
        }

        private void Prepare(Candidate c, XmlData data, Dictionary<string, PluginContent> contents)
        {
            string lacks = Lacks(c);
            if (lacks != null) { Refuse(c.Id, lacks); return; }
            PluginLint.Turn(c.Id);
            try { contents[c.Id] = new PluginContent(c.Manifest, c.Files, data, contents); }
            catch (PluginRefusedException e) { Refuse(c.Id, e.Message); }
            catch (Exception) when (PluginLint.Faults > 0) { Refuse(c.Id, ""); }
            catch (Exception e)
            {
                log.Error("plugin " + c.Id + " could not be read", e);
                Refuse(c.Id, "it could not be read (" + e.GetType().Name + ": " + e.Message + ")");
            }
        }

        private void RefuseTooMuch(Dictionary<string, PluginContent> contents)
        {
            long room = ContentCatalog.MaxAll / 8 * 7;
            foreach (var id in contents.Keys.OrderBy(i => i, StringComparer.Ordinal).ToList())
            {
                if ((room -= contents[id].ClientBytes) >= 0) continue;
                room += contents[id].ClientBytes;
                contents.Remove(id);
                Refuse(id, "with it the plugins' client files are bigger than the " + (ContentCatalog.MaxAll / 8 * 7 >> 20) + " MB of all together");
            }
        }

        private static string NumberRefusal(PluginContent content, PluginLedgerBook book)
        {
            foreach (var kind in new[] { PluginLedgerRow.Object, PluginLedgerRow.Ground })
            {
                int fresh = 0;
                foreach (var d in content.Defs.Where(d => KindOf(d) == kind))
                {
                    var row = book.Find(kind, d.Full);
                    if (row == null) fresh++;
                    else if (row.Item != d.Item) return "\"" + d.Full + "\" was " + (row.Item ? "an item" : "no item") + " before, and players' saves know it so; give it a new name";
                }
                if (fresh > book.Free(kind)) return "it adds " + fresh + " new " + kind + "s, and the plugins' range has " + book.Free(kind) + " numbers left";
            }
            return null;
        }

        private static string KindOf(PluginContent.Def d) { return d.Ground ? PluginLedgerRow.Ground : PluginLedgerRow.Object; }

        private static bool Number(string plugin, PluginContent content, PluginLedgerBook book)
        {
            bool changed = false;
            foreach (var d in content.Defs.OrderBy(d => d.Full, StringComparer.Ordinal))
            {
                var row = book.Find(KindOf(d), d.Full);
                if (row == null)
                {
                    row = new PluginLedgerRow { Kind = KindOf(d), Plugin = plugin, Name = d.Full, Item = d.Item };
                    book.Add(row);
                    changed = true;
                }
                if (row.Class != d.Class || row.SlotType != d.SlotType || row.QuickStack != d.QuickStack || row.DisplayName != d.DisplayName)
                {
                    row.Class = d.Class; row.SlotType = d.SlotType; row.QuickStack = d.QuickStack; row.DisplayName = d.DisplayName;
                    changed = true;
                }
                d.Element.SetAttributeValue("type", "0x" + row.Type.ToString("x4"));
            }
            return changed;
        }

        private void DropOrphans(Dictionary<string, PluginContent> contents)
        {
            while (true)
            {
                var orphan = contents.Keys.FirstOrDefault(id => candidates[id].Manifest.Plugins.Keys.Any(p => !contents.ContainsKey(p)));
                if (orphan == null) return;
                contents.Remove(orphan);
                Refuse(orphan, "a plugin it needs was refused");
            }
        }

        private void Finish(Bound bound, Dictionary<string, PluginContent> contents)
        {
            var text = new StringBuilder();
            foreach (var id in contents.Keys.OrderBy(i => i, StringComparer.Ordinal))
            {
                var content = contents[id];
                Loaded.Add(id + " " + candidates[id].Manifest.Version);
                bound.Roots.AddRange(content.Roots);
                bound.Loot.AddRange(content.Loot);
                content.NumberRecipes();
                bound.Recipes.AddRange(content.Recipes);
                Maps.AddRange(content.Maps);
                foreach (var f in content.Client.Files) Client.Add(f.Key, f.Value);
                foreach (var r in content.ClientRoots) Client.Add(ContentCatalog.Root + id + "/" + r.Key.ToLowerInvariant(), Encoding.UTF8.GetBytes(r.Value.ToString(SaveOptions.DisableFormatting)));
                Worlds.AddRange(content.Worlds);
                Enemies.AddRange(content.Enemies);
                Bosses.AddRange(content.Bosses);
                Client.Effects |= content.UsesEffects;
                Client.Features.UnionWith(content.ClientFeatures);
                text.Append(id).Append(' ').Append(candidates[id].Manifest.Version).Append('\n');
                foreach (var e in content.Roots.Concat(content.Loot).Concat(content.Recipes)) text.Append(e.ToString(SaveOptions.DisableFormatting)).Append('\n');
                foreach (var m in content.Maps) text.Append(m.Name).Append('|').Append(m.World).Append('|').Append(m.Portal).Append('|').Append(m.Capacity).Append('|').Append(m.Lifetime).Append('|').Append(m.Json).Append('\n');
                foreach (var w in content.Worlds)
                    foreach (var part in new[] { w.Name, w.Text }.Concat(w.Bases).Concat(w.Pieces.SelectMany(p => p.Maps))) text.Append(part).Append('\n');
                foreach (var e in content.Enemies.Concat(content.Bosses)) text.Append(e.Name).Append('|').Append(e.Root.ToString(Newtonsoft.Json.Formatting.None)).Append('\n');
            }
            using (var sha = SHA256.Create())
                ContentHash = string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())).Take(8).Select(b => b.ToString("x2")));
            log.InfoFormat("Plugins: {0} loaded{1}, {2} refused, {3} disabled; content {4}", Loaded.Count, Loaded.Count > 0 ? " (" + string.Join(", ", Loaded) + ")" : "",
                Refused.Count, disabled.Count, ContentHash);
            candidates.Clear();
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
