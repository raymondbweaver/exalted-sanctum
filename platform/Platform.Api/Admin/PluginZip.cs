using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ExaltedSanctum.Platform.Admin;

public sealed class PluginDeskException(string message) : Exception(message);

public sealed record PluginCard(string Id, string Version, string Name, bool Enabled, string[] Needs);

public static partial class PluginZip
{
    public const long MaxZip = 64L << 20;
    public const long MaxUnpacked = 256L << 20;
    public const long MaxFile = 32L << 20;
    public const int MaxFiles = 2000, MaxRatio = 100, MaxPath = 180;
    private const long RatioFrom = 256 << 10;
    private const int MaxDirectory = 2 << 20, MaxManifest = 64 << 10;

    private enum Kind { Text, Png, Ogg, Wav }
    private static readonly Dictionary<string, Kind> Kinds = new(StringComparer.OrdinalIgnoreCase)
    {
        [".json"] = Kind.Text, [".xml"] = Kind.Text, [".jm"] = Kind.Text, [".md"] = Kind.Text, [".txt"] = Kind.Text, [".png"] = Kind.Png, [".ogg"] = Kind.Ogg, [".wav"] = Kind.Wav,
    };

    [GeneratedRegex(@"^[a-z][a-z0-9-]{2,23}\z", RegexOptions.None, 1000)]
    private static partial Regex IdRule();
    [GeneratedRegex(@"^\d{1,5}\.\d{1,5}\.\d{1,5}\z", RegexOptions.None, 1000)]
    private static partial Regex VersionRule();
    [GeneratedRegex(@"^(?:con|prn|aux|nul|com\d|lpt\d)(?:\..*)?\z", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex DeviceName();

    public static bool IsId(string text) => IdRule().IsMatch(text);

    public static PluginCard Inspect(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        CheckDirectorySize(stream);
        try
        {
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            var files = CheckNames(zip, stream.Length);
            var card = ReadCard(files);
            CheckContents(files);
            return card;
        }
        catch (InvalidDataException) { throw new PluginDeskException("The file is no zip, or a damaged one."); }
        catch (Exception error) when (error is not PluginDeskException) { throw new PluginDeskException("The zip cannot be read (" + error.GetType().Name + ")."); }
    }

    private static void CheckDirectorySize(FileStream stream)
    {
        const int End = 22, Comment = 65535;
        var tail = new byte[Math.Min(stream.Length, End + Comment)];
        stream.Seek(-tail.Length, SeekOrigin.End);
        stream.ReadExactly(tail);
        stream.Seek(0, SeekOrigin.Begin);
        for (int i = tail.Length - End; i >= 0; i--)
        {
            if (tail[i] != 0x50 || tail[i + 1] != 0x4B || tail[i + 2] != 5 || tail[i + 3] != 6) continue;
            uint start = BitConverter.ToUInt32(tail, i + 16);
            if (start == uint.MaxValue || new[] { 4, 6, 8, 10 }.Any(at => BitConverter.ToUInt16(tail, i + at) == ushort.MaxValue)) throw new PluginDeskException("The zip is of the 64-bit kind, which no plugin needs.");
            if (stream.Length - start > MaxDirectory + Comment) throw new PluginDeskException("The zip lists too many files.");
            return;
        }
        throw new PluginDeskException("The file is no zip.");
    }

    private static List<ZipArchiveEntry> CheckNames(ZipArchive zip, long length)
    {
        if (zip.Entries.Count > MaxFiles * 2) throw new PluginDeskException("The zip holds more than " + MaxFiles + " files.");
        var files = new List<ZipArchiveEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long packed = 0, unpacked = 0;
        foreach (var entry in zip.Entries)
        {
            var name = entry.FullName;
            bool folder = name.EndsWith('/');
            CheckPath(folder ? name[..^1] : name);
            int mode = entry.ExternalAttributes >> 16 & 0xF000;
            if ((mode != 0 && mode != (folder ? 0x4000 : 0x8000)) || (entry.ExternalAttributes & 0x440) != 0) throw new PluginDeskException("The zip holds a link, not a file: " + name);
            if (entry.IsEncrypted) throw new PluginDeskException("The zip has a password.");
            packed += entry.CompressedLength;
            if (folder)
            {
                if (entry.Length != 0) throw new PluginDeskException("The zip holds a folder with a content of its own: " + name);
                continue;
            }
            if (!seen.Add(name)) throw new PluginDeskException("The zip holds " + name + " twice.");
            if (files.Count >= MaxFiles) throw new PluginDeskException("The zip holds more than " + MaxFiles + " files.");
            if (!Kinds.ContainsKey(Path.GetExtension(name))) throw new PluginDeskException("A plugin has no file of this kind: " + name + ". Allowed are " + string.Join(", ", Kinds.Keys) + ".");
            if (entry.Length > MaxFile) throw new PluginDeskException(name + " is bigger than " + (MaxFile >> 20) + " MB.");
            unpacked += entry.Length;
            if (unpacked > MaxUnpacked) throw new PluginDeskException("Unpacked it is bigger than " + (MaxUnpacked >> 20) + " MB.");
            if (entry.Length > RatioFrom && entry.Length / MaxRatio > entry.CompressedLength) throw new PluginDeskException(name + " unpacks to more than " + MaxRatio + " times its size.");
            files.Add(entry);
        }
        if (packed > length) throw new PluginDeskException("The zip's files lie over one another.");
        return files;
    }

    private static void CheckPath(string path)
    {
        var shown = AdminAudit.Plain(path, 120);
        if (path.Length is 0 or > MaxPath) throw new PluginDeskException("The zip holds a path that is empty or longer than " + MaxPath + " characters: " + shown);
        if (path.Contains('\\')) throw new PluginDeskException("The zip's paths have a \\ where a zip has a / (Windows PowerShell's Compress-Archive writes them so; zip the folder in the Explorer): " + shown);
        if (path.Any(c => c < ' ' || c > '~' || ":*?\"<>|".Contains(c))) throw new PluginDeskException("The zip holds a path with a character that is not allowed: " + shown);
        foreach (var part in path.Split('/'))
            if (part.Length == 0 || part.EndsWith('.') || part.EndsWith(' ') || part.StartsWith(' ') || DeviceName().IsMatch(part))
                throw new PluginDeskException("The zip holds a path that leads out of its folder or is not allowed: " + shown);
    }

    private static PluginCard ReadCard(List<ZipArchiveEntry> files)
    {
        var entry = files.FirstOrDefault(f => f.FullName == "plugin.json");
        string? around = null;
        if (entry == null && files.Count > 0 && files[0].FullName.IndexOf('/') is > 0 and var cut)
        {
            around = files[0].FullName[..cut];
            entry = files.All(f => f.FullName.StartsWith(around + "/", StringComparison.OrdinalIgnoreCase)) ? files.FirstOrDefault(f => f.FullName == around + "/plugin.json") : null;
        }
        if (entry == null) throw new PluginDeskException("There is no plugin.json at the top of the zip.");
        if (entry.Length > MaxManifest) throw new PluginDeskException("plugin.json is bigger than " + (MaxManifest >> 10) + " KB.");
        using var bytes = new MemoryStream();
        using (var open = entry.Open()) Copy(open, bytes, entry.Length, "plugin.json");
        var card = Card(bytes.ToArray());
        if (around != null && !string.Equals(around, card.Id, StringComparison.OrdinalIgnoreCase)) throw new PluginDeskException("The folder in the zip is not called as the plugin's id.");
        return card;
    }

    public static PluginCard Card(byte[] json)
    {
        try
        {
            using var document = JsonDocument.Parse(json.AsMemory(json is [0xEF, 0xBB, 0xBF, ..] ? 3 : 0), new JsonDocumentOptions { MaxDepth = 16 });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw new PluginDeskException("plugin.json is no object.");
            string? Text(string field) => root.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()!.Trim() : null;
            if (Text("id") is not { } id || !IsId(id)) throw new PluginDeskException("plugin.json has no id of 3 to 24 of a-z, 0-9 and -, starting with a letter.");
            var version = Text("version") is { } said && VersionRule().IsMatch(said) ? said : "";
            var needs = root.TryGetProperty("requires", out var requires) && requires.ValueKind == JsonValueKind.Object && requires.TryGetProperty("plugins", out var plugins) && plugins.ValueKind == JsonValueKind.Object
                ? plugins.EnumerateObject().Select(p => p.Name).Where(IsId).Take(50).ToArray() : [];
            return new PluginCard(id, version, AdminAudit.Plain(Text("name"), 60), !(root.TryGetProperty("enabled", out var enabled) && enabled.ValueKind == JsonValueKind.False), needs);
        }
        catch (JsonException) { throw new PluginDeskException("plugin.json cannot be read as JSON."); }
    }

    private static void CheckContents(List<ZipArchiveEntry> files)
    {
        foreach (var entry in files)
        {
            var kind = Kinds[Path.GetExtension(entry.FullName)];
            using var open = entry.Open();
            Copy(open, null, entry.Length, entry.FullName, kind);
        }
    }

    private static void Copy(Stream from, MemoryStream? to, long length, string name, Kind kind = Kind.Text)
    {
        var buffer = new byte[81920];
        long got = 0;
        int read;
        while ((read = from.ReadAtLeast(buffer, buffer.Length, false)) > 0)
        {
            var part = buffer.AsSpan(0, read);
            if (got == 0 && !Begins(part, kind) || kind == Kind.Text && part.Contains((byte)0)) throw new PluginDeskException(name + " is not what its name says.");
            got += read;
            if (got > length) throw new PluginDeskException(name + " unpacks to more than it says.");
            to?.Write(part);
        }
        if (got != length) throw new PluginDeskException(name + " is not as long as it says.");
    }

    private static bool Begins(ReadOnlySpan<byte> bytes, Kind kind) => kind switch
    {
        Kind.Png => bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        Kind.Ogg => bytes.StartsWith("OggS"u8),
        Kind.Wav => bytes.StartsWith("RIFF"u8) && bytes.Length > 12 && bytes[8..].StartsWith("WAVE"u8),
        _ => !bytes.StartsWith("MZ"u8) && !bytes.StartsWith("#!"u8),
    };
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
