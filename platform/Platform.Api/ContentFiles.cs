using System.Text.Json;

namespace ExaltedSanctum.Platform;

public sealed class ContentFiles
{
    private static readonly byte[] None = """{"format":1,"revision":"","needs":[],"files":[]}"""u8.ToArray();
    private sealed record Loaded(DateTime Written, long Length, byte[] Json, HashSet<string> Hashes);

    private readonly string folder;
    private Loaded? loaded;

    public ContentFiles(string releaseFolder) => folder = Path.Combine(releaseFolder, "plugin-content");

    private Loaded? Current()
    {
        try
        {
            var file = new FileInfo(Path.Combine(folder, "current.json"));
            if (!file.Exists) return null;
            var known = loaded;
            if (known != null && known.Written == file.LastWriteTimeUtc && known.Length == file.Length) return known;
            var json = File.ReadAllBytes(file.FullName);
            using var document = JsonDocument.Parse(json);
            var hashes = document.RootElement.GetProperty("files").EnumerateArray().Select(f => f.GetProperty("sha256").GetString() ?? "").Where(IsHash).ToHashSet(StringComparer.Ordinal);
            return loaded = new Loaded(file.LastWriteTimeUtc, file.Length, json, hashes);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException) { return loaded; }
    }

    private static bool IsHash(string s) => s.Length == 64 && s.All(char.IsAsciiHexDigitLower);

    public IResult Catalog() => Results.Bytes(Current()?.Json ?? None, "application/json");

    public IResult Download(string hash)
    {
        if (!IsHash(hash) || Current()?.Hashes.Contains(hash) != true) return Results.NotFound();
        var path = Path.Combine(folder, "files", hash);
        return File.Exists(path) ? Results.File(path, "application/octet-stream") : Results.NotFound();
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
