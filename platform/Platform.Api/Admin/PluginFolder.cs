using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ExaltedSanctum.Platform.Admin;

public sealed record PluginEntry(string File, string Id, string Ref, bool Zip, bool On, bool OffInside, string Version, string Name, string[] Needs, long Bytes, int Files, string? Problem);

public sealed record PluginKept(string File, string Ref, DateTime? At, long Bytes);

public sealed partial class PluginFolder(string serverFolder)
{
    private const string Removed = "_removed", Upload = "_upload";
    private const int MostCounted = 5000;
    private readonly string folder = Path.Combine(serverFolder, "plugins");
    private readonly SemaphoreSlim changing = new(1, 1);

    [GeneratedRegex(@"^(\d{8}-\d{6})-(.+)\z", RegexOptions.None, 1000)]
    private static partial Regex KeptName();

    public static string Ref(string id) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id)))[..8].ToLowerInvariant();

    private static string IdOf(string file) => Path.GetFileName(file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? file[..^4] : file).TrimStart('_').ToLowerInvariant();

    public List<PluginEntry> Entries()
    {
        var entries = new List<PluginEntry>();
        if (!Directory.Exists(folder)) return entries;
        foreach (var item in new DirectoryInfo(folder).EnumerateFileSystemInfos().OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase))
        {
            bool zip = item is FileInfo;
            if (item.Name.StartsWith('.') || item.Name is Removed or Upload || item.Name.StartsWith("ids.json", StringComparison.OrdinalIgnoreCase)) continue;
            if (zip && !item.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
            bool off = item.Name.StartsWith('_');
            if (off && !zip && !File.Exists(Path.Combine(item.FullName, "plugin.json"))) continue;
            entries.Add(Look(item, zip, off));
        }
        return entries;
    }

    private static PluginEntry Look(FileSystemInfo item, bool zip, bool off)
    {
        var id = IdOf(item.Name);
        long bytes = 0;
        int files = 0;
        PluginCard? card = null;
        string? problem = null;
        try
        {
            if ((item.Attributes & FileAttributes.ReparsePoint) != 0) throw new PluginDeskException("It is a link, which the servers refuse.");
            if (zip) bytes = ((FileInfo)item).Length;
            else
                foreach (var file in new DirectoryInfo(item.FullName).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }).Take(MostCounted)) { bytes += file.Length; files++; }
            card = PluginZip.Card(zip ? CardOfZip(item.FullName, ref files) : ReadSmall(Path.Combine(item.FullName, "plugin.json")));
            if (card.Id != id) problem = "Its id is not its " + (zip ? "zip" : "folder") + "'s name.";
        }
        catch (PluginDeskException error) { problem = error.Message; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException) { problem = "It cannot be read (" + error.GetType().Name + ")."; }
        return new PluginEntry(item.Name, id, Ref(id), zip, !off && card is not { Enabled: false }, card is { Enabled: false }, card?.Version ?? "", card?.Name ?? "", card?.Needs ?? [], bytes, files, problem);
    }

    private static byte[] ReadSmall(string file)
    {
        var info = new FileInfo(file);
        if (!info.Exists) throw new PluginDeskException("It has no plugin.json.");
        if (info.Length > 64 << 10) throw new PluginDeskException("Its plugin.json is bigger than 64 KB.");
        return File.ReadAllBytes(file);
    }

    private static ZipArchiveEntry? CardEntry(ZipArchive zip, string id) =>
        zip.Entries.FirstOrDefault(e => e.FullName == "plugin.json") ?? zip.Entries.FirstOrDefault(e => string.Equals(e.FullName, id + "/plugin.json", StringComparison.OrdinalIgnoreCase));

    private static byte[] CardOfZip(string file, ref int files)
    {
        using var zip = ZipFile.OpenRead(file);
        files = zip.Entries.Count(e => !e.FullName.EndsWith('/'));
        var entry = CardEntry(zip, IdOf(file)) ?? throw new PluginDeskException("It has no plugin.json.");
        return ReadEntry(entry);
    }

    private static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        if (entry.Length > 64 << 10) throw new PluginDeskException("Its plugin.json is bigger than 64 KB.");
        var bytes = new byte[entry.Length];
        using var open = entry.Open();
        open.ReadExactly(bytes);
        return bytes;
    }

    public List<PluginKept> Kept()
    {
        var kept = new List<PluginKept>();
        var from = new DirectoryInfo(Path.Combine(folder, Removed));
        if (!from.Exists) return kept;
        foreach (var item in from.EnumerateFileSystemInfos().OrderByDescending(i => i.Name, StringComparer.Ordinal).Take(100))
        {
            var match = KeptName().Match(item.Name);
            DateTime? at = match.Success && DateTime.TryParseExact(match.Groups[1].Value, "yyyyMMdd-HHmmss", null, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var time) ? time : null;
            kept.Add(new PluginKept(item.Name, Ref(IdOf(match.Success ? match.Groups[2].Value : item.Name)), at, (item as FileInfo)?.Length ?? 0));
        }
        return kept;
    }

    public async Task<T> Change<T>(Func<T> work)
    {
        await changing.WaitAsync();
        try { return work(); }
        catch (Exception error) when (error is JsonException or ArgumentException or InvalidOperationException) { throw new PluginDeskException("Its plugin.json cannot be read or changed from here."); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new PluginDeskException("The disk refused it (" + error.GetType().Name + "). Nothing was changed, or the list shows what was.");
        }
        finally { changing.Release(); }
    }

    public PluginEntry Find(string? file) => Entries().FirstOrDefault(e => string.Equals(e.File, file, StringComparison.Ordinal)) ?? throw new PluginDeskException("There is no such plugin in the folder. The list is new now.");

    private string At(PluginEntry entry) => Path.Combine(folder, entry.File);
    private static bool Taken(string path) => File.Exists(path) || Directory.Exists(path);

    private static void Move(string from, string to)
    {
        if (File.Exists(from)) File.Move(from, to); else Directory.Move(from, to);
    }

    public void SwitchOff(PluginEntry entry)
    {
        if (!entry.On) throw new PluginDeskException("It is off already.");
        var to = Path.Combine(folder, "_" + entry.File);
        if (Taken(to)) throw new PluginDeskException("Another copy of it is there, switched off. Remove that one first.");
        Move(At(entry), to);
    }

    public void SwitchOn(PluginEntry entry)
    {
        if (entry.On) throw new PluginDeskException("It is on already.");
        if (Entries().Any(e => e.On && e.Id == entry.Id)) throw new PluginDeskException("Another copy of it is on. The servers refuse a plugin that is there twice.");
        if (entry.OffInside) TakeOutEnabled(entry);
        var name = entry.File.TrimStart('_');
        if (name == entry.File) return;
        if (Taken(Path.Combine(folder, name))) throw new PluginDeskException("Another copy of it is there. Remove that one first.");
        Move(At(entry), Path.Combine(folder, name));
    }

    private void TakeOutEnabled(PluginEntry entry)
    {
        static byte[] Without(byte[] json)
        {
            var root = JsonNode.Parse(json.AsSpan(json is [0xEF, 0xBB, 0xBF, ..] ? 3 : 0))!.AsObject();
            root.Remove("enabled");
            return Encoding.UTF8.GetBytes(root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        var copy = Path.Combine(Fresh(Upload), Guid.NewGuid().ToString("N") + ".new");
        if (!entry.Zip)
        {
            var card = Path.Combine(At(entry), "plugin.json");
            File.WriteAllBytes(copy, Without(ReadSmall(card)));
            File.Move(copy, card, true);
            return;
        }
        File.Copy(At(entry), copy);
        try
        {
            using (var zip = ZipFile.Open(copy, ZipArchiveMode.Update))
            {
                var old = CardEntry(zip, entry.Id) ?? throw new PluginDeskException("It has no plugin.json.");
                var name = old.FullName;
                var json = Without(ReadEntry(old));
                old.Delete();
                using var open = zip.CreateEntry(name).Open();
                open.Write(json);
            }
            File.Move(copy, At(entry), true);
        }
        finally { File.Delete(copy); }
    }

    private string Fresh(string name) => Directory.CreateDirectory(Path.Combine(folder, name)).FullName;

    public string Remove(PluginEntry entry)
    {
        var to = Path.Combine(Fresh(Removed), DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + entry.File);
        if (Taken(to)) throw new PluginDeskException("Wait a second, and try again.");
        Move(At(entry), to);
        return to;
    }

    public string NewUpload()
    {
        var place = new DirectoryInfo(Path.Combine(folder, Upload));
        if (place.Exists)
        {
            if ((place.Attributes & FileAttributes.ReparsePoint) != 0) throw new PluginDeskException("The upload folder is a link.");
            place.Delete(true);
        }
        return Directory.CreateDirectory(Path.Combine(place.FullName, Guid.NewGuid().ToString("N"))).FullName;
    }

    public void DropUpload()
    {
        var place = new DirectoryInfo(Path.Combine(folder, Upload));
        if (place.Exists && (place.Attributes & FileAttributes.ReparsePoint) == 0) place.Delete(true);
    }

    public List<string> Beside(PluginCard card)
    {
        var all = Entries().Where(e => e.On && e.Problem == null).ToList();
        var found = new Dictionary<string, PluginEntry>();
        var open = new Queue<string>(card.Needs);
        while (open.TryDequeue(out var id))
        {
            if (id == card.Id || found.ContainsKey(id) || all.FirstOrDefault(e => e.Id == id) is not { } entry) continue;
            found[id] = entry;
            foreach (var need in entry.Needs) open.Enqueue(need);
        }
        return found.Values.Select(At).ToList();
    }

    public int Install(string zip, string id)
    {
        var to = Path.Combine(folder, id + ".zip");
        var moved = new List<(string From, string To)>();
        try
        {
            foreach (var old in Entries().Where(e => e.Id == id)) moved.Add((At(old), Remove(old)));
            File.Move(zip, to);
            return moved.Count;
        }
        catch
        {
            foreach (var (from, kept) in moved) if (!Taken(from)) Move(kept, from);
            throw;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
