using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;

namespace db
{
    public static class PluginIds
    {
        public const int FirstObject = 0xEA80, LastObject = 0xF07F, FirstGround = 0xE700, LastGround = 0xFCFF;

        public static bool IsObject(int type) { return type >= FirstObject && type <= LastObject; }
        public static bool IsGround(int type) { return type >= FirstGround && type <= LastGround; }
    }

    public sealed class PluginLedgerRow
    {
        public const string Object = "object", Ground = "ground";

        [JsonProperty("kind")] public string Kind;
        [JsonProperty("plugin")] public string Plugin;
        [JsonProperty("name")] public string Name;
        [JsonProperty("type")] public int Type;
        [JsonProperty("class")] public string Class;
        [JsonProperty("item")] public bool Item;
        [JsonProperty("slotType")] public int SlotType;
        [JsonProperty("quickStack")] public int QuickStack;
        [JsonProperty("displayName")] public string DisplayName;
    }

    public sealed class PluginLedgerException : Exception
    {
        public PluginLedgerException(string message, Exception inner = null) : base(message, inner) { }
    }

    public sealed class PluginLedgerBook
    {
        [JsonProperty("format")] public int Format = 1;
        [JsonProperty("nextObject")] public int NextObject = PluginIds.FirstObject;
        [JsonProperty("nextGround")] public int NextGround = PluginIds.FirstGround;
        [JsonProperty("rows")] public List<PluginLedgerRow> Rows = new List<PluginLedgerRow>();

        public PluginLedgerRow Find(string kind, string name)
        {
            return Rows.FirstOrDefault(r => r.Kind == kind && string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        public int Free(string kind) { return kind == PluginLedgerRow.Ground ? PluginIds.LastGround + 1 - NextGround : PluginIds.LastObject + 1 - NextObject; }

        public void Add(PluginLedgerRow row)
        {
            row.Type = row.Kind == PluginLedgerRow.Ground ? NextGround++ : NextObject++;
            Rows.Add(row);
        }

        internal string Problem()
        {
            if (Format != 1) return "format " + Format + " is not one this server reads";
            if (Rows == null) return "it has no rows";
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var types = new HashSet<string>();
            foreach (var r in Rows)
            {
                if (r == null || string.IsNullOrEmpty(r.Name) || string.IsNullOrEmpty(r.Plugin)) return "a row has no name";
                bool ground = r.Kind == PluginLedgerRow.Ground;
                if (!ground && r.Kind != PluginLedgerRow.Object) return r.Name + " has the kind " + r.Kind;
                if (ground ? !PluginIds.IsGround(r.Type) : !PluginIds.IsObject(r.Type)) return r.Name + " has the number " + r.Type + ", outside the plugins' range";
                if (!names.Add(r.Kind + "|" + r.Name)) return r.Name + " is there twice";
                if (!types.Add(r.Kind + "|" + r.Type)) return "the number " + r.Type + " is given twice";
                if (ground) NextGround = Math.Max(NextGround, r.Type + 1);
                else NextObject = Math.Max(NextObject, r.Type + 1);
            }
            return NextObject < PluginIds.FirstObject || NextGround < PluginIds.FirstGround ? "its next number is below the plugins' range" : null;
        }
    }

    public interface IPluginLedger
    {
        void Update(Func<PluginLedgerBook, bool> extend);
    }

    public sealed class PluginLedgerFile : IPluginLedger
    {
        private const int LockMs = 30000;
        private readonly string path;

        public PluginLedgerFile(string path) { this.path = path; }

        public void Update(Func<PluginLedgerBook, bool> extend)
        {
            try
            {
                using (Lock())
                {
                    var book = File.Exists(path) ? JsonConvert.DeserializeObject<PluginLedgerBook>(File.ReadAllText(path)) : new PluginLedgerBook();
                    string problem = book == null ? "it is empty" : book.Problem();
                    if (problem != null) throw new PluginLedgerException(path + ": " + problem);
                    if (!extend(book)) return;
                    string temp = path + ".tmp";
                    File.WriteAllText(temp, JsonConvert.SerializeObject(book, Formatting.Indented));
                    File.Move(temp, path, true);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is JsonException)
            {
                throw new PluginLedgerException(path + " could not be read or written: " + e.Message, e);
            }
        }

        private FileStream Lock()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                try { return new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); }
                catch (Exception e) when ((e is IOException || e is UnauthorizedAccessException) && watch.ElapsedMilliseconds < LockMs)
                {
                    Thread.Sleep(50);
                }
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
