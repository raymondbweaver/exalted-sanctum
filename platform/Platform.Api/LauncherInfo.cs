using System.Text.Json;
using MySqlConnector;

namespace ExaltedSanctum.Platform;

public sealed record LauncherBuild(string Version, string Hash, long Size, string Url);
public sealed record LauncherVersion(string? Version, string? Url);
public sealed record LauncherServer(string Name, string Host);
public sealed record LauncherLink(string Name, string Url);
public sealed record LauncherNews(string Title, string Text, long Date, string Image, string Url);
public sealed record LauncherInit(string ServerVersion, LauncherBuild? Build, LauncherVersion Launcher, LauncherServer[] Servers, LauncherLink[] Links, LauncherNews[] News);

public sealed class LauncherInfo
{
    private readonly string releaseFolder, buildFolder, downloadsFolder;
    private readonly LauncherServer[] servers;
    private readonly LauncherLink[] links;
    private readonly string? launcherUrl;
    private readonly PlatformDatabase database;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public LauncherInfo(string releaseFolder, string siteFolder, string? publicHost, IConfiguration configuration, PlatformDatabase database)
    {
        this.releaseFolder = releaseFolder;
        this.database = database;
        downloadsFolder = Path.Combine(siteFolder, "downloads");
        buildFolder = Path.Combine(downloadsFolder, "build");
        servers = configuration.GetSection("Launcher:Servers").GetChildren()
            .Select(s => new LauncherServer(s["Name"] ?? "", s["Host"] ?? "")).Where(s => s.Name.Length > 0 && s.Host.Length > 0).ToArray();
        if (servers.Length == 0)
            servers = string.IsNullOrWhiteSpace(publicHost) ? [new LauncherServer("Local", "127.0.0.1")] : [new LauncherServer("Production", publicHost.Trim())];
        links = configuration.GetSection("Launcher:Links").GetChildren()
            .Select(s => new LauncherLink(s["Name"] ?? "", s["Url"] ?? "")).Where(l => l.Name.Length > 0 && Uri.TryCreate(l.Url, UriKind.Absolute, out _)).ToArray();
        launcherUrl = configuration["Launcher:DownloadUrl"];
    }

    private sealed record Current(string? Version, string? Hash, long Size);
    private sealed record Published(string? Version);

    private static T? ReadJson<T>(string path) where T : class
    {
        try { return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) : null; }
        catch (Exception error) when (error is IOException or JsonException) { return null; }
    }

    public async Task<LauncherInit> Init()
    {
        string version = "?";
        try { version = File.ReadAllText(Path.Combine(releaseFolder, "VERSION")).Trim(); } catch (IOException) { }
        var current = ReadJson<Current>(Path.Combine(buildFolder, "current.json"));
        LauncherBuild? build = current?.Hash is { Length: 64 } hash && hash.All(Uri.IsHexDigit) && Directory.Exists(Path.Combine(buildFolder, hash))
            ? new LauncherBuild(current.Version ?? "", hash, current.Size, "/downloads/build/" + hash + "/") : null;
        var launcher = ReadJson<Published>(Path.Combine(downloadsFolder, "launcher.json"));
        return new LauncherInit(version, build, new LauncherVersion(launcher?.Version, launcherUrl), servers, links, await News());
    }

    private static readonly TimeSpan NewsFor = TimeSpan.FromSeconds(60);
    private static int newsVersion;
    private sealed record CachedNews(LauncherNews[] News, DateTime At, int Version);
    private CachedNews? cachedNews;

    public static void NewsChanged() => Interlocked.Increment(ref newsVersion);

    private async Task<LauncherNews[]> News()
    {
        var cached = cachedNews;
        int version = Volatile.Read(ref newsVersion);
        if (cached != null && cached.Version == version && DateTime.UtcNow - cached.At < NewsFor) return cached.News;
        var news = await ReadNews();
        if (news != null) cachedNews = new CachedNews(news, DateTime.UtcNow, version);
        return news ?? [];
    }

    private async Task<LauncherNews[]?> ReadNews()
    {
        var news = new List<LauncherNews>();
        try
        {
            await NewsSchema.Ensure(database);
            await using var connection = await database.Open();
            await using var command = new MySqlCommand("SELECT icon,title,text,link,date,image FROM news ORDER BY date DESC LIMIT 7", connection);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var image = reader.GetString(5);
                news.Add(new LauncherNews(reader.GetString(1), reader.GetString(2), new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(4), DateTimeKind.Local)).ToUnixTimeSeconds(),
                    image.Length > 0 ? image : reader.GetString(0), reader.GetString(3)));
            }
        }
        catch (MySqlException) { return null; }
        return news.ToArray();
    }

    public IResult Download(string path)
    {
        var parts = path.Split('/');
        if (parts.Length < 2 || parts[0].Length != 64 || !parts[0].All(Uri.IsHexDigit) || parts.Any(p => p.Length == 0 || p == "." || p == ".." || p.Contains('\\') || p.Contains(':')))
            return Results.NotFound();
        var root = Path.GetFullPath(Path.Combine(buildFolder, parts[0])) + Path.DirectorySeparatorChar;
        var file = Path.GetFullPath(Path.Combine(root, string.Join(Path.DirectorySeparatorChar, parts.Skip(1))));
        if (!file.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(file)) return Results.NotFound();
        return Results.File(file, file.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? "application/json" : "application/octet-stream");
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
