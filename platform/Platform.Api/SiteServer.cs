using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.FileProviders;

namespace ExaltedSanctum.Platform;

public sealed partial class SiteServer
{
    private readonly int sitePort, httpPort, accountPort, worldPort;
    private readonly bool https;
    private readonly string folder;
    private readonly string? publicHost;
    private readonly PlayServer play;
    private PlatformDatabase database = null!;
    private ILogger logger = null!;
    private readonly SemaphoreSlim statusLock = new(1, 1);
    private SiteStatus? status;
    private DateTime statusTime;
    private readonly SemaphoreSlim seasonLock = new(1, 1);
    private object? season;
    private DateTime seasonTime;

    public SiteServer(int sitePort, int httpPort, bool https, string folder, string? publicHost, int accountPort, int worldPort, PlayServer play)
    {
        this.play = play;
        this.sitePort = sitePort; this.httpPort = httpPort; this.https = https; this.folder = folder;
        this.publicHost = string.IsNullOrWhiteSpace(publicHost) ? null : publicHost.Trim();
        this.accountPort = accountPort; this.worldPort = worldPort;
    }

    public bool Handles(HttpContext context) =>
        (context.Connection.LocalPort == sitePort && !GameApi(context.Request.Path)) || (httpPort > 0 && context.Connection.LocalPort == httpPort);

    public static bool GameApi(PathString path) =>
        path.StartsWithSegments("/api") || path.StartsWithSegments("/downloads/content") || (path.HasValue && System.Array.IndexOf(LegacyProxy.Routes, path.Value) >= 0);

    public void Listen(Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions options, Action<Microsoft.AspNetCore.Server.Kestrel.Core.ListenOptions> useHttps)
    {
        if (https) options.ListenAnyIP(sitePort, useHttps);
        else options.Listen(IPAddress.Loopback, sitePort);
        if (httpPort > 0)
        {
            if (https) options.ListenAnyIP(httpPort);
            else options.Listen(IPAddress.Loopback, httpPort);
        }
    }

    public void Configure(IApplicationBuilder site)
    {
        Directory.CreateDirectory(folder);
        database = site.ApplicationServices.GetRequiredService<PlatformDatabase>();
        logger = site.ApplicationServices.GetRequiredService<ILoggerFactory>().CreateLogger("Site");
        site.Use(async (context, next) =>
        {
            var response = context.Response;
            response.Headers["X-Content-Type-Options"] = "nosniff";
            response.Headers["X-Frame-Options"] = "DENY";
            response.Headers["Referrer-Policy"] = "no-referrer";
            response.Headers["Content-Security-Policy"] = "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
            if (context.Request.IsHttps) response.Headers.StrictTransportSecurity = "max-age=31536000";
            if (HttpMethods.IsOptions(context.Request.Method) && (context.Request.Path.Value == "/status.json" || context.Request.Path.Value == "/realmdex/stats"))
            {
                response.StatusCode = StatusCodes.Status204NoContent;
                response.Headers.AccessControlAllowOrigin = "*";
                response.Headers.AccessControlAllowMethods = "GET";
                response.Headers.AccessControlAllowHeaders = "Content-Type";
                response.Headers.AccessControlMaxAge = "86400";
                return;
            }
            if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
            {
                response.StatusCode = StatusCodes.Status405MethodNotAllowed;
                return;
            }
            var path = context.Request.Path.Value ?? "/";
            if (path.StartsWith("/.well-known/acme-challenge/", StringComparison.Ordinal))
            {
                await Challenge(context, path.Substring("/.well-known/acme-challenge/".Length));
                return;
            }
            if (context.Connection.LocalPort != sitePort)
            {
                var host = publicHost ?? context.Request.Host.Host;
                var target = "https://" + host + (sitePort == 443 ? "" : ":" + sitePort) + context.Request.Path.ToUriComponent() + context.Request.QueryString.Value;
                response.StatusCode = StatusCodes.Status301MovedPermanently;
                response.Headers.Location = target;
                return;
            }
            if (path.Contains("/.", StringComparison.Ordinal)) { response.StatusCode = StatusCodes.Status404NotFound; return; }
            if (path == "/status.json")
            {
                response.Headers.AccessControlAllowOrigin = "*";
                response.Headers.CacheControl = "no-store";
                await response.WriteAsJsonAsync((await Status()).Json);
                return;
            }
            if (path == "/realmdex/stats")
            {
                response.Headers.AccessControlAllowOrigin = "*";
                response.Headers.CacheControl = "no-store";
                var now = await Status();
                if (!now.Online) { response.StatusCode = StatusCodes.Status503ServiceUnavailable; return; }
                response.ContentType = "text/plain; charset=utf-8";
                await response.WriteAsync((now.PlayersOnline ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture), context.RequestAborted);
                return;
            }
            if (path == "/site.json")
            {
                response.Headers.CacheControl = "no-store";
                var launcher = new FileInfo(Path.Combine(folder, "downloads", "ExaltedSanctum-launcher.zip"));
                await response.WriteAsJsonAsync(new { version = PublishedVersion(), play = play.Published, launcherBytes = launcher.Exists ? launcher.Length : 0 });
                return;
            }
            if (path == "/season.json")
            {
                response.Headers.CacheControl = "no-store";
                await response.WriteAsJsonAsync(await Season());
                return;
            }

            response.Headers.CacheControl = "no-cache";
            await next(context);
        });
        play.MapFiles(site);
        site.UseResponseCompression();
        var files = new PhysicalFileProvider(folder);
        site.Use(async (context, next) => { if (!await Page(context, files)) await next(context); });
        site.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
        site.UseStaticFiles(new StaticFileOptions { FileProvider = files });
        site.Run(context => { context.Response.StatusCode = StatusCodes.Status404NotFound; return Task.CompletedTask; });
    }

    [GeneratedRegex("^<meta (?:property=\"og:|name=\"twitter:)[^\n]*\n", RegexOptions.Multiline)]
    private static partial Regex PreviewTags();

    private async Task<bool> Page(HttpContext context, PhysicalFileProvider files)
    {
        var path = context.Request.Path.Value ?? "/";
        if (path.EndsWith('/')) path += "index.html";
        if (!path.EndsWith("/index.html", StringComparison.Ordinal)) return false;
        var file = files.GetFileInfo(path);
        if (!file.Exists) return false;
        string html;
        using (var reader = new StreamReader(file.CreateReadStream())) html = await reader.ReadToEndAsync(context.RequestAborted);
        if (!html.Contains("{site}", StringComparison.Ordinal)) return false;
        html = publicHost == null
            ? PreviewTags().Replace(html, "")
            : html.Replace("{site}", WebUtility.HtmlEncode("https://" + publicHost + (sitePort == 443 ? "" : ":" + sitePort))).Replace("{preview}", Winter() ? "preview-winter.jpg" : "preview.jpg");
        var response = context.Response;
        var tag = "\"" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(html)), 0, 8) + "\"";
        response.Headers.ETag = tag;
        if (context.Request.Headers.IfNoneMatch.ToString().Contains(tag, StringComparison.Ordinal)) { response.StatusCode = StatusCodes.Status304NotModified; return true; }
        response.ContentType = "text/html; charset=utf-8";
        if (!HttpMethods.IsHead(context.Request.Method)) await response.WriteAsync(html, context.RequestAborted);
        return true;
    }

    private bool Winter()
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "game", "nexus.json")));
            var snow = doc.RootElement.GetProperty("snow");
            int Day(string name) => snow.GetProperty(name)[0].GetInt32() * 100 + snow.GetProperty(name)[1].GetInt32();
            int from = Day("from"), to = Day("to"), today = DateTime.UtcNow.Month * 100 + DateTime.UtcNow.Day;
            return from > to ? today >= from || today <= to : today >= from && today <= to;
        }
        catch (Exception e) when (e is IOException or System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException) { return false; }
    }

    [GeneratedRegex(@"^[A-Za-z0-9_-]{1,256}\z")]
    private static partial Regex ChallengeToken();

    private async Task Challenge(HttpContext context, string token)
    {
        var file = Path.Combine(folder, ".well-known", "acme-challenge", token);
        if (!ChallengeToken().IsMatch(token) || !File.Exists(file)) { context.Response.StatusCode = StatusCodes.Status404NotFound; return; }
        context.Response.ContentType = "text/plain";
        context.Response.Headers.CacheControl = "no-store";
        await context.Response.SendFileAsync(file, context.RequestAborted);
    }

    private string? PublishedVersion()
    {
        try
        {
            var file = Path.Combine(folder, "downloads", "build", "current.json");
            if (!File.Exists(file)) return null;
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(file));
            return doc.RootElement.TryGetProperty("version", out var v) ? v.GetString() : null;
        }
        catch (Exception e) { logger.LogWarning(e, "current.json could not be read for the site"); return null; }
    }

    private async Task<object?> Season()
    {
        await seasonLock.WaitAsync();
        try
        {
            if (DateTime.UtcNow - seasonTime < TimeSpan.FromMinutes(1)) return season;
            season = null;
            try
            {
                await using var connection = await database.Open();
                await using var command = new MySqlConnector.MySqlCommand(
                    "SELECT name,startAt,endAt,pass,passEndAt FROM seasons WHERE startAt<=UTC_TIMESTAMP() AND endAt>UTC_TIMESTAMP() ORDER BY startAt DESC, id DESC LIMIT 1", connection);
                await using var reader = await command.ExecuteReaderAsync();
                DateTime? Utc(int column) => reader.IsDBNull(column) ? null : DateTime.SpecifyKind(reader.GetDateTime(column), DateTimeKind.Utc);
                season = await reader.ReadAsync()
                    ? new { name = (string?)reader.GetString(0), start = Utc(1), end = Utc(2), pass = (string?)reader.GetString(3), passEnd = Utc(4) }
                    : new { name = (string?)null, start = (DateTime?)null, end = (DateTime?)null, pass = (string?)null, passEnd = (DateTime?)null };
            }
            catch (Exception error) { logger.LogWarning("Site season: the seasons table was not read ({ErrorType})", error.GetType().Name); }
            seasonTime = DateTime.UtcNow;
            return season;
        }
        finally { seasonLock.Release(); }
    }

    private sealed record SiteStatus(bool Online, bool World, bool Account, int? PlayersOnline, DateTime CheckedAt)
    {
        public object Json => new { online = Online, world = World, account = Account, playersOnline = PlayersOnline, checkedAt = CheckedAt };
    }

    private async Task<SiteStatus> Status()
    {
        await statusLock.WaitAsync();
        try
        {
            if (status != null && DateTime.UtcNow - statusTime < TimeSpan.FromSeconds(15)) return status;
            var world = Listening(worldPort);
            var account = Listening(accountPort);
            int? players = null;
            try
            {
                await using var connection = await database.Open();
                await using var command = new MySqlConnector.MySqlCommand(
                    "SELECT COUNT(*) FROM accounts WHERE accountInUse=1 AND lastSeen > UTC_TIMESTAMP() - INTERVAL 3 MINUTE", connection);
                players = Convert.ToInt32(await command.ExecuteScalarAsync());
            }
            catch (Exception error) { logger.LogWarning("Site status: the player count failed ({ErrorType})", error.GetType().Name); }
            var up = world && account;
            status = new SiteStatus(up, world, account, up ? players : 0, DateTime.UtcNow);
            statusTime = DateTime.UtcNow;
            return status;
        }
        finally { statusLock.Release(); }
    }

    private static bool Listening(int port) =>
        System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(listener => listener.Port == port);
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
