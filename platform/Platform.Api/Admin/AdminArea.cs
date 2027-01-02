using System.Net;
using System.Reflection;

namespace ExaltedSanctum.Platform.Admin;

public sealed record AdminEntry(string? Password, string? Code);

public sealed class AdminArea
{
    public const string Root = "/control";
    public const string DoorCookie = "es_door", SessionCookie = "es_area";
    public const string BackgroundHeader = "X-Background";
    private const string DoorUse = "door", SessionUse = "session";
    private static readonly string[] DoorFiles = ["", "door.js", "area.css"];

    private readonly int sitePort;
    private readonly bool requireHttps;
    private readonly IPNetwork[] addresses;
    private readonly AdminKey key;
    private readonly AdminAudit audit;
    private readonly AdminSessions sessions;
    private readonly RateLimits rateLimits;
    private readonly LoginThrottle throttle;
    private readonly ILogger log;
    private readonly Dictionary<string, AdminFile> files = AdminFile.All();
    private RequestDelegate inside = null!;

    private AdminArea(IServiceProvider services, AdminKey key, int sitePort, bool requireHttps, IPNetwork[] addresses, ILogger log)
    {
        this.key = key; this.sitePort = sitePort; this.requireHttps = requireHttps; this.addresses = addresses; this.log = log;
        rateLimits = services.GetRequiredService<RateLimits>();
        throttle = services.GetRequiredService<LoginThrottle>();
        audit = new AdminAudit(services.GetRequiredService<PlatformDatabase>());
        sessions = new AdminSessions(services.GetRequiredService<PlatformDatabase>(), key, audit, services.GetRequiredService<AccountSessions>());
    }

    public static AdminArea? Create(WebApplication app, Func<string, string?> setting, string keyPath, int sitePort, bool requireHttps, Action<AdminRoutes> map)
    {
        if (!string.Equals(setting("adminSite"), "true", StringComparison.OrdinalIgnoreCase)) return null;
        var log = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Area");
        try
        {
            var listed = Networks(setting("adminSiteAddresses"));
            var area = new AdminArea(app.Services, AdminKey.Open(keyPath), sitePort, requireHttps, listed, log);
            var branch = ((IApplicationBuilder)app).New();
            branch.UseRouting();
            branch.UseEndpoints(routes => map(new AdminRoutes(routes, area)));
            branch.Run(context => { context.Response.StatusCode = StatusCodes.Status404NotFound; return Task.CompletedTask; });
            area.inside = branch.Build();
            log.LogInformation("The admin area is on{Limit}", listed.Length == 0 ? "" : ", for " + listed.Length + " listed address(es)");
            return area;
        }
        catch (InvalidOperationException error)
        {
            log.LogCritical("The admin area stays off: {Reason}", error.Message);
            return null;
        }
    }

    public static IPNetwork[] Networks(string? text)
    {
        var list = new List<IPNetwork>();
        foreach (var part in (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (IPAddress.TryParse(part, out var one)) list.Add(new IPNetwork(one, one.GetAddressBytes().Length * 8));
            else if (IPNetwork.TryParse(part, out var network)) list.Add(network);
            else throw new InvalidOperationException("adminSiteAddresses in server.cfg: '" + part + "' is no address (203.0.113.7) or network (203.0.113.0/24)");
        }
        return list.ToArray();
    }

    public bool AddressListSet => addresses.Length > 0;
    public AdminSessions Sessions => sessions;
    public AdminAudit Audit => audit;

    private bool Exists(HttpContext context)
    {
        return (sitePort == 0 || context.Connection.LocalPort == sitePort) && Welcome(context);
    }

    private bool Welcome(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote == null || (!context.Request.IsHttps && (requireHttps || !IPAddress.IsLoopback(remote)))) return false;
        if (addresses.Length == 0) return true;
        var caller = rateLimits.Caller(context);
        return caller != null && addresses.Any(network => network.Contains(caller));
    }

    private string Address(HttpContext context) => rateLimits.Caller(context)?.ToString() ?? "?";

    public object[]? Links(HttpContext context, SessionAccount account) =>
        account.Rank == 7 && Welcome(context) ? [new { text = "Admin", href = Root + "/" }] : null;

    public void GiveDoor(HttpContext context, SessionAccount account, string family, DateTimeOffset expires)
    {
        if (account.Rank != 7 || !Welcome(context)) return;
        context.Response.Cookies.Append(DoorCookie, key.Sign(DoorUse, family), Cookie(context, expires));
    }

    public static void ClearCookies(HttpContext context)
    {
        context.Response.Cookies.Delete(DoorCookie, Cookie(context, null));
        context.Response.Cookies.Delete(SessionCookie, Cookie(context, null));
    }

    private static CookieOptions Cookie(HttpContext context, DateTimeOffset? expires) => new()
    {
        HttpOnly = true, Secure = context.Request.IsHttps, SameSite = SameSiteMode.Strict, Path = Root, Expires = expires, IsEssential = true,
    };

    public async Task Gate(HttpContext context, RequestDelegate next)
    {
        if (!context.Request.Path.StartsWithSegments(Root, StringComparison.Ordinal, out var rest) || !Exists(context)) { await next(context); return; }
        var sessionToken = key.Signed(SessionUse, context.Request.Cookies[SessionCookie]);
        var family = key.Signed(DoorUse, context.Request.Cookies[DoorCookie]);
        if (sessionToken == null && family == null) { await next(context); return; }

        AdminSession? session = null;
        DoorAccount? door = null;
        try
        {
            if (sessionToken != null) session = await sessions.Find(sessionToken, !context.Request.Headers.ContainsKey(BackgroundHeader), Address(context));
            if (session == null && family != null) door = await sessions.Door(family);
        }
        catch (MySqlConnector.MySqlException error)
        {
            log.LogError("The admin area could not check a session ({ErrorType}); answered as a missing page", error.GetType().Name);
        }
        if (session == null && door == null) { await next(context); return; }

        var by = new AdminCaller(session?.AccountId ?? door!.AccountId, session?.Name ?? door!.Name, Address(context));
        var write = !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method);
        var where = context.Request.Method + " " + rest.Value;
        if (write && !SiteSession.SameSite(context))
        {
            await audit.WriteAtMostOnceAMinute(by, "cross-site request", where + ", origin " + context.Request.Headers.Origin, "refused");
            await next(context);
            return;
        }
        if (session == null)
        {
            if (!write && rest.Value is "" or null) { Dress(context); context.Response.Redirect(Root + "/"); return; }
            if (write && rest.Value == "/api/enter") { Dress(context); await Guarded(context, () => Enter(context, door!, by)); return; }
            if (!write && DoorFiles.Contains(rest.Value![1..])) { Dress(context); await Send(context, rest.Value == "/" ? "door.html" : rest.Value[1..]); return; }
            if (write) await audit.WriteAtMostOnceAMinute(by, "request without the second step", where, "refused");
            await next(context);
            return;
        }

        Dress(context);
        if (!write && string.IsNullOrEmpty(rest.Value)) { context.Response.Redirect(Root + "/"); return; }
        if (!write && !rest.Value!.StartsWith("/api/", StringComparison.Ordinal)) { await Send(context, rest.Value == "/" ? "index.html" : rest.Value[1..]); return; }
        var visit = new AdminVisit(session, by, audit);
        context.Items[typeof(AdminVisit)] = visit;
        await Guarded(context, () => inside(context));
        if (write && visit.Rows == 0 && context.Response.StatusCode < 400)
            await audit.Write(by, "unnamed change", where, "status " + context.Response.StatusCode);
    }

    private static void Dress(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.CacheControl = "no-store";
        headers["Referrer-Policy"] = "no-referrer";
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        headers["Cross-Origin-Resource-Policy"] = "same-origin";
        headers["Content-Security-Policy"] = "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
        if (context.Request.IsHttps) headers.StrictTransportSecurity = "max-age=31536000";
    }

    private async Task Guarded(HttpContext context, Func<Task> work)
    {
        try { await work(); }
        catch (BadHttpRequestException error) when (!context.Response.HasStarted)
        {
            context.Response.StatusCode = error.StatusCode;
            await context.Response.WriteAsJsonAsync(new { message = "The request could not be read." }, context.RequestAborted);
        }
        catch (Exception error) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
        {
            log.LogError("Request {RequestId} in the admin area failed ({ErrorType}: {Message})", context.TraceIdentifier, error.GetType().Name, ServerLogs.Redact(AdminAudit.Plain(error.Message, 300)));
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new { message = "That failed on the server: " + error.GetType().Name + ". platform.log has the line, request " + context.TraceIdentifier + "." }, context.RequestAborted);
        }
    }

    private async Task Send(HttpContext context, string name)
    {
        if (!files.TryGetValue(name, out var file)) { context.Response.StatusCode = StatusCodes.Status404NotFound; return; }
        context.Response.ContentType = file.Type;
        context.Response.ContentLength = file.Bytes.Length;
        if (HttpMethods.IsGet(context.Request.Method)) await context.Response.Body.WriteAsync(file.Bytes, context.RequestAborted);
    }

    private async Task Enter(HttpContext context, DoorAccount door, AdminCaller by)
    {
        AdminEntry? typed = null;
        if (context.Request.HasJsonContentType())
            try { typed = await context.Request.ReadFromJsonAsync<AdminEntry>(context.RequestAborted); }
            catch (System.Text.Json.JsonException) { }
        if (typed == null || string.IsNullOrEmpty(typed.Password) || typed.Password.Length > 256)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { message = "Type your password and the code." }, context.RequestAborted);
            return;
        }
        var streak = "area " + door.AccountId;
        var wait = throttle.Begin(streak);
        if (wait > TimeSpan.Zero)
        {
            await audit.WriteAtMostOnceAMinute(by, "sign-in", "", "throttled for " + (int)Math.Ceiling(wait.TotalSeconds) + " s");
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers.RetryAfter = ((int)Math.Ceiling(wait.TotalSeconds)).ToString();
            await context.Response.WriteAsJsonAsync(new { message = "Too many wrong tries. Wait " + (int)Math.Ceiling(wait.TotalSeconds) + " seconds." }, context.RequestAborted);
            return;
        }
        (AdminSessions.Entry Result, string Why, string? Token) entry;
        try { entry = await sessions.Enter(door, typed.Password, typed.Code, by.Address, context.Request.Headers.UserAgent.ToString()); }
        catch { throttle.Cancel(streak); throw; }
        if (entry.Token == null)
        {
            await audit.Write(by, "sign-in", "", "refused: " + entry.Why);
            log.LogWarning("Admin sign-in refused from {Caller}", by.Address);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { message = "That password or code is not right. A code works once: after a wrong try, wait for the next one." }, context.RequestAborted);
            return;
        }
        await audit.Write(by, "sign-in", AdminAudit.Plain(context.Request.Headers.UserAgent.ToString(), 200), "ok");
        throttle.Success(streak);
        context.Response.Cookies.Append(SessionCookie, key.Sign(SessionUse, entry.Token), Cookie(context, DateTimeOffset.UtcNow + AdminSessions.Longest));
        context.Response.StatusCode = StatusCodes.Status204NoContent;
    }

    public void Map(AdminRoutes routes)
    {
        routes.Get("me", (AdminVisit visit) => Results.Ok(new
        {
            name = visit.Session.Name,
            endsAt = visit.Session.Created + AdminSessions.Longest,
            idleMinutes = (int)AdminSessions.Idle.TotalMinutes,
        }));
        routes.Post("leave", async (AdminVisit visit, HttpContext context) =>
        {
            await sessions.End(visit.Session.Id, "left", visit.By);
            visit.Recorded();
            context.Response.Cookies.Delete(SessionCookie, Cookie(context, null));
            return Results.NoContent();
        });
    }
}

public sealed record AdminFile(byte[] Bytes, string Type)
{
    private const string Prefix = "area/";

    public static Dictionary<string, AdminFile> All()
    {
        var files = new Dictionary<string, AdminFile>(StringComparer.Ordinal);
        var assembly = Assembly.GetExecutingAssembly();
        foreach (var resource in assembly.GetManifestResourceNames().Where(name => name.StartsWith(Prefix, StringComparison.Ordinal)))
        {
            var name = resource[Prefix.Length..].Replace('\\', '/');
            var type = Path.GetExtension(name) switch
            {
                ".html" => "text/html; charset=utf-8",
                ".js" => "text/javascript; charset=utf-8",
                ".css" => "text/css; charset=utf-8",
                _ => throw new InvalidOperationException("The admin area has no type for " + name),
            };
            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            files[name] = new AdminFile(bytes.ToArray(), type);
        }
        return files;
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
