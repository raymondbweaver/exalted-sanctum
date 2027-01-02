using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using ExaltedSanctum.Platform;
using ExaltedSanctum.Platform.Admin;
using ExaltedSanctum.Authentication;
using ExaltedSanctum.Protocol;
using ExaltedSanctum.Transport;

var migrate = args.Contains("--migrate");
var mailTestIndex = Array.IndexOf(args, "--mail-test");
string? mailTest = mailTestIndex >= 0 && mailTestIndex + 1 < args.Length ? args[mailTestIndex + 1] : null;
var enrolIndex = Array.FindIndex(args, arg => arg is "--admin-enrol" or "--admin-remove" or "--admin-list");
string? enrolName = enrolIndex >= 0 && args[enrolIndex] != "--admin-list" && enrolIndex + 1 < args.Length ? args[enrolIndex + 1] : null;
var builder = WebApplication.CreateBuilder(args.Where((arg, index) => arg != "--migrate" && (mailTestIndex < 0 || (index != mailTestIndex && index != mailTestIndex + 1))
    && (enrolIndex < 0 || (index != enrolIndex && (enrolName == null || index != enrolIndex + 1)))).ToArray());
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = LegacyProxy.BodyLimit;
    options.AddServerHeader = false;
});
builder.Logging.AddSimpleConsole(options => { options.SingleLine = true; options.TimestampFormat = "yyyy-MM-dd HH:mm:ss "; });
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
var deployed = File.Exists(Path.GetFullPath("../server.cfg", builder.Environment.ContentRootPath));
var releaseConfig = Path.GetFullPath("../../server/bin/Release/server.cfg", builder.Environment.ContentRootPath);
var serverConfig = Path.GetFullPath(builder.Configuration["Database:ServerConfig"] ?? (deployed ? "../server.cfg" : File.Exists(releaseConfig) ? releaseConfig : "../../server/server/server.cfg"), builder.Environment.ContentRootPath);
builder.Services.AddSingleton(_ => new PlatformDatabase(serverConfig));
string? Cfg(string key) => File.Exists(serverConfig) ? PlatformDatabase.ConfigValue(serverConfig, key) : null;
var rateLimits = new RateLimits(builder.Configuration["RateLimit:TrustedProxy"] ?? Cfg("trustedProxy"));
var connectionLimits = new ConnectionLimits(int.TryParse(builder.Configuration["RateLimit:ConnectionsPerAddress"] ?? Cfg("httpConnectionsPerAddress"), out var perAddress) && perAddress >= 0
    ? perAddress : ConnectionLimits.PerAddress, rateLimits);
builder.WebHost.ConfigureKestrel(options => options.ConfigureEndpointDefaults(connectionLimits.Apply));
var lanText = Cfg("platformHost");
IPAddress? lanAddress = null;
if (!string.IsNullOrEmpty(lanText))
{
    if (!IPAddress.TryParse(lanText, out lanAddress) || lanAddress.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork ||
        IPAddress.IsLoopback(lanAddress) || !PrivateNetwork.IsPrivate(lanAddress))
        throw new InvalidOperationException("platformHost must be this PC's private IPv4 address (10.x, 172.16-31.x or 192.168.x).");
}
int httpsPort = int.TryParse(Cfg("httpsPort"), out var parsedHttps) ? parsedHttps : 0;
bool requireHttps = string.Equals(Cfg("requireHttps"), "true", StringComparison.OrdinalIgnoreCase);
int accountPort = int.TryParse(builder.Configuration["Account:Port"] ?? Cfg("port"), out var parsedAccount) ? parsedAccount : 8080;
string? publicHost = Cfg("publicHost");
ServerCertificate? serverCertificate = null;
if (httpsPort > 0)
{
    serverCertificate = ServerCertificate.Load(Path.GetDirectoryName(serverConfig), Cfg("certificate"), Cfg("certificateKey"), Cfg("certificatePassword"))
        ?? throw new InvalidOperationException("httpsPort is set but server.cfg names no certificate.");
}
int sitePort = int.TryParse(Cfg("sitePort"), out var parsedSite) ? parsedSite : 0;
int siteHttpPort = int.TryParse(Cfg("siteHttpPort"), out var parsedSiteHttp) && sitePort > 0 ? parsedSiteHttp : 0;
int worldPort = int.TryParse(Cfg("svr0Port"), out var parsedWorld) ? parsedWorld : 2050;
var siteFolder = Path.GetFullPath(builder.Configuration["Site:Folder"] ?? Path.Combine(Path.GetDirectoryName(serverConfig)!, "site"), builder.Environment.ContentRootPath);
var play = new PlayServer(siteFolder, builder.Configuration, publicHost);
SiteServer? site = null;
if (sitePort > 0)
{
    site = new SiteServer(sitePort, siteHttpPort, serverCertificate != null, siteFolder, publicHost, accountPort, worldPort, play);
}
if (lanAddress != null || serverCertificate != null || site != null)
{
    var port = new Uri((builder.Configuration["Urls"] ?? "http://127.0.0.1:8090").Split(';')[0]).Port;
    var lan = lanAddress;
    var cert = serverCertificate;
    void UseCertificate(Microsoft.AspNetCore.Server.Kestrel.Core.ListenOptions listen) => listen.UseHttps(https =>
    {
        https.ServerCertificate = cert!.Certificate;
        https.ServerCertificateChain = cert.Chain;
        https.SslProtocols = System.Security.Authentication.SslProtocols.Tls12 | System.Security.Authentication.SslProtocols.Tls13;
    });
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.Listen(IPAddress.Loopback, port);
        if (lan != null) options.Listen(lan, port);
        if (cert != null) options.ListenAnyIP(httpsPort, UseCertificate);
        site?.Listen(options, UseCertificate);
    });
}
var actionUrl = builder.Configuration["Mail:ActionUrl"] ?? "http://127.0.0.1:8090/account-action.html";
if (Uri.TryCreate(actionUrl, UriKind.Absolute, out var parsedAction) && parsedAction.IsLoopback)
{
    if (serverCertificate != null && !string.IsNullOrWhiteSpace(publicHost))
        actionUrl = new UriBuilder(parsedAction) { Scheme = "https", Host = publicHost.Trim(), Port = httpsPort }.Uri.AbsoluteUri;
    else if (lanAddress != null)
        actionUrl = new UriBuilder(parsedAction) { Host = lanAddress.ToString() }.Uri.AbsoluteUri;
}
builder.Services.AddSingleton<AccountSessions>();
builder.Services.AddSingleton<AdmissionTickets>();
builder.Services.AddSingleton<ReadyCheck>();
builder.Services.AddHostedService<PlatformRetention>();
string? Mail(string key, string cfgKey) { var value = builder.Configuration["Mail:" + key] ?? Cfg(cfgKey); return string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
var mailMode = Mail("Mode", "mailMode") ?? "LocalOutbox";
builder.Services.AddSingleton<IAccountMail>(services =>
{
    if (mailMode == "Smtp")
    {
        var smtp = new SmtpSettings(Mail("SmtpHost", "smtpHost") ?? "", int.TryParse(Mail("SmtpPort", "smtpPort"), out var smtpPort) ? smtpPort : 587,
            Mail("SmtpUser", "smtpUser") ?? "", Mail("SmtpPassword", "smtpPassword") ?? "", Mail("From", "mailFrom") ?? "",
            Mail("FromName", "mailFromName") ?? "Exalted Sanctum", Mail("SmtpCertificateSha256", "smtpCertificateSha256"));
        return new SmtpAccountMail(smtp, actionUrl, services.GetRequiredService<ILoggerFactory>().CreateLogger("Mail"));
    }
    if (mailMode != "LocalOutbox")
        throw new InvalidOperationException("mailMode must be LocalOutbox or Smtp.");
    var localRoot = Path.GetFullPath(deployed ? "../" : "../../_local/", builder.Environment.ContentRootPath);
    var outbox = Path.GetFullPath(builder.Configuration["Mail:OutboxPath"] ?? (deployed ? "../outbox" : "../../_local/platform/outbox"), builder.Environment.ContentRootPath);
    if (!outbox.StartsWith(localRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("The local outbox " + outbox + " must stay under " + localRoot + ".");
    return new LocalAccountMail(outbox, actionUrl);
});
builder.Services.AddSingleton<AccountRecovery>();
builder.Services.AddSingleton(new ContentFiles(Path.GetDirectoryName(serverConfig)!));
builder.Services.AddSingleton(services => new LauncherInfo(Path.GetDirectoryName(serverConfig)!, siteFolder, publicHost, builder.Configuration, services.GetRequiredService<PlatformDatabase>()));
builder.Services.AddSingleton(rateLimits);
builder.Services.AddSingleton<LoginThrottle>();
var serverFolder = Path.GetFullPath(builder.Configuration["Admin:ServerFolder"] ?? Path.GetDirectoryName(serverConfig)!);
builder.Services.AddSingleton(new ServerPlace(serverFolder, accountPort, worldPort));
builder.Services.AddSingleton(new ServerLogs(serverFolder));
builder.Services.AddSingleton(services => new WorldChannel(serverFolder, services.GetRequiredService<ILogger<WorldChannel>>()));
builder.Services.AddRateLimiter(rateLimits.Configure);
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ["application/json", "text/css", "text/javascript", "application/javascript", "text/html"];
});
var protocol = builder.Configuration["Compatibility:ProtocolVersion"];
var minimumLauncher = builder.Configuration["Compatibility:MinimumLauncherVersion"];
if (string.IsNullOrWhiteSpace(protocol) || !Version.TryParse(minimumLauncher, out var minimumVersion))
    throw new InvalidOperationException("Compatibility configuration is invalid.");

var app = builder.Build();
connectionLimits.Log = app.Logger;
try { app.Services.GetRequiredService<PlatformDatabase>(); }
catch (Exception error)
{
    app.Logger.LogCritical("Start-up failed: {Message}", error.Message);
    throw;
}
if (mailTest != null)
{
    try
    {
        if (app.Services.GetRequiredService<IAccountMail>() is not SmtpAccountMail smtp)
            throw new InvalidOperationException("mailMode is " + mailMode + "; --mail-test needs mailMode:Smtp in " + serverConfig + ".");
        var reply = await smtp.Send(mailTest, "verify", Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)), DateTime.UtcNow.AddHours(24), "mail-test");
        Console.WriteLine("Test mail accepted: " + reply);
    }
    catch (Exception error)
    {
        Console.Error.WriteLine("Test mail failed: " + error.GetType().Name + ": " + error.Message);
        Environment.ExitCode = 1;
    }
    return;
}
if (migrate)
{
    try
    {
        await app.Services.GetRequiredService<PlatformDatabase>().Migrate(Path.Combine(AppContext.BaseDirectory, "AuthSchema.sql"));
        Console.WriteLine("Platform account/session schema is ready.");
    }
    catch (Exception error)
    {
        Console.Error.WriteLine("Platform schema migration failed: " + error.GetType().Name);
        Environment.ExitCode = 1;
    }
    return;
}

var adminKeyPath = builder.Configuration["Admin:KeyFile"] ?? AdminKey.DefaultPath;
if (enrolIndex >= 0)
{
    Environment.ExitCode = await AdminEnrol.Run(args[enrolIndex], enrolName, app.Services.GetRequiredService<PlatformDatabase>(), adminKeyPath);
    return;
}

if (rateLimits.TrustedProxyCount > 0)
    app.Logger.LogInformation("X-Forwarded-For honoured from {Count} trusted proxy address(es)", rateLimits.TrustedProxyCount);
if (serverCertificate != null)
    app.Logger.LogInformation("HTTPS on port {Port} with {Certificate}; requireHttps {Require}", httpsPort, serverCertificate.Describe(), requireHttps);
var requestLog = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("requests");
app.Use(async (context, next) =>
{
    var started = System.Diagnostics.Stopwatch.GetTimestamp();
    try { await next(context); }
    finally
    {
        var status = context.Response.StatusCode;
        var caller = rateLimits.Caller(context)?.ToString() ?? "-";
        var level = status >= 500 ? LogLevel.Warning : LogLevel.Information;
        requestLog.Log(level, "{Caller} {Method} {Path} {Status} {Ms} ms{Host}", caller, context.Request.Method, Clean(context.Request.Path.Value, 200), status,
            (long)System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds, status is 404 or 421 or 301 ? " host " + Clean(context.Request.Host.Host, 80) : "");
    }
});
var publicName = string.IsNullOrWhiteSpace(publicHost) ? null : publicHost.Trim();
if (publicName != null)
{
    app.Use(async (context, next) =>
    {
        var remote = context.Connection.RemoteIpAddress;
        var host = context.Request.Host.Host;
        var byAddress = IPAddress.TryParse(host.Trim('[', ']'), out _) || host.Equals("localhost", StringComparison.OrdinalIgnoreCase);
        var local = byAddress && remote != null && (IPAddress.IsLoopback(remote) || (!context.Request.IsHttps && PrivateNetwork.IsPrivate(remote)));
        if (local || host.Equals(publicName, StringComparison.OrdinalIgnoreCase)) { await next(context); return; }
        if (host.Equals("www." + publicName, StringComparison.OrdinalIgnoreCase))
        {
            var secure = context.Request.IsHttps;
            var port = context.Connection.LocalPort;
            context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
            context.Response.Headers.Location = (secure ? "https://" : "http://") + publicName + (port == (secure ? 443 : 80) ? "" : ":" + port) + context.Request.Path + context.Request.QueryString;
            return;
        }
        context.Response.StatusCode = StatusCodes.Status421MisdirectedRequest;
    });
}
var area = AdminArea.Create(app, name => builder.Configuration["Admin:" + name] ?? Cfg(name), adminKeyPath, sitePort, requireHttps, routes =>
{
    routes.Area.Map(routes);
    AdminOverview.Map(routes);
    AdminSeasons.Map(routes);
    AdminMissions.Map(routes);
    AdminPlugins.Map(routes, serverFolder);
    NewsAdmin.Map(routes, siteFolder);
    AdminConsole.Map(routes);
    AdminLogs.Map(routes);
    AdminPlayers.Map(routes);
    AdminSecurity.Map(routes, new SecurityFacts(requireHttps, httpsPort, serverCertificate?.Certificate.NotAfter, new Uri((builder.Configuration["Urls"] ?? "http://127.0.0.1:8090").Split(';')[0]).Port));
});
if (area != null) app.Use(area.Gate);
if (site != null)
{
    app.Logger.LogInformation("Website on port {Port} ({Scheme}), http redirect port {HttpPort}, from {Folder}", sitePort, serverCertificate != null ? "https" : "plain, loopback only", siteHttpPort, siteFolder);
    app.MapWhen(site.Handles, site.Configure);
}
app.Use(async (context, next) =>
{
    var remote = context.Connection.RemoteIpAddress;
    if (!context.Request.IsHttps)
    {
        if (requireHttps && !context.Request.Path.StartsWithSegments("/health"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { code = "https_required" });
            return;
        }
        if (remote == null || !(lanAddress == null ? IPAddress.IsLoopback(remote) : PrivateNetwork.IsPrivate(remote)))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }
    else context.Response.Headers.StrictTransportSecurity = "max-age=31536000";
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; script-src 'self'; style-src 'self'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
    try { await next(context); }
    catch (BadHttpRequestException)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new { code = "invalid_request" });
    }
    catch (Exception error)
    {
        if (error is IOException or UnauthorizedAccessException)
            app.Logger.LogError("Request {RequestId} failed ({ErrorType}): {Message}", context.TraceIdentifier, error.GetType().Name, error.Message);
        else
            app.Logger.LogError("Request {RequestId} failed ({ErrorType})", context.TraceIdentifier, error.GetType().Name);
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await context.Response.WriteAsJsonAsync(new { code = "service_unavailable", requestId = context.TraceIdentifier });
    }
});
app.UseRateLimiter();
app.Use(rateLimits.Slow);
app.UseStaticFiles();
play.MapFiles(app);
app.MapGet("/api/v1/play/config", (HttpContext context) => Results.Ok(play.Config(context))).RequireRateLimiting("tickets");

var legacy = new LegacyProxy(accountPort, app.Logger, rateLimits);
foreach (var route in LegacyProxy.Routes)
    app.MapMethods(route, new[] { "GET", "POST" }, (HttpContext context, AccountSessions sessions) => legacy.Forward(context, sessions))
        .RequireRateLimiting(route == "/account/register" ? "auth" : "tickets");

app.MapGet("/health/live", () => Results.Ok(new { status = "ok" }));
app.MapGet("/health/ready", async (HttpContext context, ReadyCheck check) =>
{
    if (!ReadyCheck.Admits(context.Connection.RemoteIpAddress)) return Results.NotFound();
    var answer = await check.Ready();
    return answer.Ready ? Results.Ok(new { status = "ready" }) : Results.Json(new { status = answer.Status, detail = answer.Detail }, statusCode: 503);
});

static string Clean(string? text, int max)
{
    if (string.IsNullOrEmpty(text)) return "/";
    var clean = new string(text.Select(c => char.IsControl(c) ? '?' : c).ToArray());
    return clean.Length > max ? clean.Substring(0, max) + "..." : clean;
}

static string? Bearer(HttpContext context)
{
    var header = context.Request.Headers.Authorization.ToString();
    return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header.Substring(7) : null;
}

var auth = app.MapGroup("/api/v1/auth").RequireRateLimiting("auth");
IResult Throttled(HttpContext context, TimeSpan wait)
{
    var seconds = (int)Math.Ceiling(wait.TotalSeconds);
    app.Logger.LogInformation("Login refused for {Seconds} s after a wrong-password streak ({Caller})", seconds, rateLimits.Caller(context));
    context.Response.Headers.RetryAfter = seconds.ToString();
    return Results.Json(new { code = "too_many_attempts" }, statusCode: 429);
}
auth.MapPost("/login", async (LoginRequest request, HttpContext context, AccountSessions sessions, LoginThrottle throttle) =>
{
    if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Length > 254 ||
        string.IsNullOrEmpty(request.Password) || request.Password.Length > 256)
        return Results.BadRequest(new { code = "invalid_request" });
    var key = AccountSessions.ThrottleKey(request.Username);
    var wait = throttle.Begin(key);
    if (wait > TimeSpan.Zero) return Throttled(context, wait);
    SessionTokens? tokens;
    try { tokens = await sessions.Login(request.Username, request.Password); }
    catch { throttle.Cancel(key); throw; }
    if (tokens == null)
    {
        app.Logger.LogWarning("Login failed (wrong name or password) from {Caller}", rateLimits.Caller(context));
    }
    else throttle.Success(key);
    return tokens == null ? Results.Json(new { code = "invalid_credentials" }, statusCode: 401) : Results.Ok(tokens);
});
auth.MapPost("/change-password", async (ChangePasswordRequest request, HttpContext context, AccountSessions sessions, LoginThrottle throttle) =>
{
    if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Length > 254 ||
        string.IsNullOrEmpty(request.CurrentPassword) || request.CurrentPassword.Length > 256 || !PasswordHash.Acceptable(request.NewPassword!))
        return Results.BadRequest(new { code = "invalid_request", message = "New passwords must contain 8 to 128 characters." });
    var key = AccountSessions.ThrottleKey(request.Username);
    var wait = throttle.Begin(key);
    if (wait > TimeSpan.Zero) return Throttled(context, wait);
    bool changed;
    try { changed = await sessions.ChangePassword(request.Username, request.CurrentPassword, request.NewPassword!); }
    catch { throttle.Cancel(key); throw; }
    if (!changed)
    {
        app.Logger.LogWarning("Password change failed (wrong current password) from {Caller}", rateLimits.Caller(context));
    }
    else throttle.Success(key);
    return changed ? Results.NoContent() : Results.Json(new { code = "invalid_credentials" }, statusCode: 401);
});
auth.MapPost("/refresh", async (RefreshRequest request, AccountSessions sessions) =>
{
    var tokens = await sessions.Refresh(request.RefreshToken);
    return tokens == null ? Results.Json(new { code = "invalid_session" }, statusCode: 401) : Results.Ok(tokens);
});
auth.MapGet("/me", async (HttpContext context, AccountSessions sessions) =>
{
    var account = await sessions.Authenticate(Bearer(context));
    return account == null ? Results.Unauthorized() : Results.Ok(account);
});
auth.MapPost("/logout", async (HttpContext context, AccountSessions sessions) =>
{
    var account = await sessions.Authenticate(Bearer(context), logout: true);
    return account == null ? Results.Unauthorized() : Results.NoContent();
});

var accounts = app.MapGroup("/api/v1/account").RequireRateLimiting("auth");
accounts.MapGet("/profile", async (HttpContext context, AccountRecovery recovery) =>
{
    var profile = await recovery.Profile(Bearer(context));
    return profile == null ? Results.Unauthorized() : Results.Ok(profile);
});
accounts.MapPost("/request-verification", async (VerificationRequest request, HttpContext context, AccountRecovery recovery) =>
{
    return await recovery.RequestVerification(Bearer(context), request.Email, request.CurrentPassword) switch
    {
        VerificationResult.Accepted => Results.Accepted(value: new { message = "Check your email for verification instructions." }),
        VerificationResult.Unauthorized => Results.Unauthorized(),
        VerificationResult.TooManyAttempts => Results.Json(new { code = "too_many_attempts", message = "Too many wrong passwords. Wait a few minutes and try again." }, statusCode: 429),
        VerificationResult.CurrentPasswordRequired => Results.BadRequest(new { code = "current_password_required", message = "Enter your current password to change your email address." }),
        _ => Results.BadRequest(new { code = "invalid_email", message = "Enter a valid email address." })
    };
});
var recoveryEndpoints = app.MapGroup("/api/v1/recovery").RequireRateLimiting("recovery");
recoveryEndpoints.MapPost("/request", async (RecoveryRequest request, AccountRecovery recovery, HttpContext context) =>
{
    var started = System.Diagnostics.Stopwatch.StartNew();
    try { await recovery.RequestReset(request.Username, request.Email); }
    catch (Exception error) { app.Logger.LogWarning("Recovery request {RequestId} failed ({ErrorType})", context.TraceIdentifier, error.GetType().Name); }
    var remaining = 250 - (int)started.ElapsedMilliseconds;
    if (remaining > 0) await Task.Delay(remaining);
    return Results.Accepted(value: new { message = "If the account has that verified email address, recovery instructions will be sent." });
});
recoveryEndpoints.MapPost("/reset-password", async (ResetRequest request, AccountRecovery recovery) =>
    await recovery.Reset(request.Token, request.NewPassword) ? Results.NoContent() : Results.BadRequest(new { code = "invalid_action", message = "The code is invalid or expired, or the new password must have 8 to 128 characters." }));
recoveryEndpoints.MapPost("/verify-email", async (ActionTokenRequest request, AccountRecovery recovery) =>
    await recovery.VerifyEmail(request.Token) ? Results.NoContent() : Results.BadRequest(new { code = "invalid_action", message = "The code is invalid or expired. Request a new verification email." }));

var tickets = app.MapGroup("/api/v1/tickets").RequireRateLimiting("tickets");
foreach (var purpose in new[] { "world", "launch" })
{
    tickets.MapPost("/" + purpose, async (TicketRequest request, HttpContext context, AdmissionTickets service) =>
    {
        if (purpose == "world" && !string.Equals(request.ProtocolVersion, protocol, StringComparison.Ordinal))
            return Results.BadRequest(new { code = "client_update_required", message = ClientUpdateMessage });
        var ticket = await service.Issue(Bearer(context), purpose, protocol, request.GameId);
        return ticket == null ? Results.Unauthorized() : Results.Ok(ticket);
    });
}
tickets.MapPost("/redeem-launch", async (RedeemLaunchRequest request, AdmissionTickets service) =>
{
    if (!string.Equals(request.ProtocolVersion, protocol, StringComparison.Ordinal))
        return Results.BadRequest(new { code = "client_update_required", message = ClientUpdateMessage });
    var tokens = await service.RedeemLaunch(request.Ticket, protocol);
    return tokens == null ? Results.Unauthorized() : Results.Ok(tokens);
});
NewsAdmin.MapPictures(app, siteFolder);
SiteSession.Map(app, rateLimits, area);
app.MapGet("/api/v1/launcher/init", async (LauncherInfo launcher) => Results.Ok(await launcher.Init())).RequireRateLimiting("tickets");
app.MapMethods("/downloads/build/{**path}", new[] { "GET", "HEAD" }, (string path, LauncherInfo launcher) => launcher.Download(path)).RequireRateLimiting("downloads");
app.MapGet("/api/v1/content", (ContentFiles content) => content.Catalog()).RequireRateLimiting("downloads");
app.MapMethods("/downloads/content/{hash}", new[] { "GET", "HEAD" }, (string hash, ContentFiles content) => content.Download(hash)).RequireRateLimiting("downloads");
app.MapGet("/api/v1/compatibility", (string? protocolVersion, string? launcherVersion) =>
{
    if (string.IsNullOrWhiteSpace(protocolVersion) || !Version.TryParse(launcherVersion, out var launcher))
        return Results.BadRequest(new { code = "invalid_version", message = "Supply protocolVersion and a numeric launcherVersion." });

    var reason = launcher < minimumVersion ? "launcher_update_required"
        : !string.Equals(protocolVersion, protocol, StringComparison.Ordinal) ? "client_update_required"
        : "compatible";
    return Results.Ok(new
    {
        compatible = reason == "compatible",
        reason,
        protocolVersion = protocol,
        minimumLauncherVersion = minimumVersion.ToString(),
        distributionAvailable = false
    });
});

app.Run();

partial class Program
{
    const string ClientUpdateMessage = "This client is out of date. You need to use the launcher to update (exaltedsanctum.com).";
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
