namespace ExaltedSanctum.Platform;

public sealed record SiteLogin(string? Username, string? Password);

public static class SiteSession
{
    public const string AccessCookie = "es_access";
    public const string RefreshCookie = "es_refresh";
    public const string RequestHeader = "X-Site-Request";
    public const string HintCookie = "es_signed";

    public static Task<SessionAccount?> Account(HttpContext context, AccountSessions sessions, bool logout = false) =>
        sessions.Authenticate(context.Request.Cookies[AccessCookie], logout);

    public static bool SameSite(HttpContext context)
    {
        if (!context.Request.Headers.ContainsKey(RequestHeader)) return false;
        var origin = context.Request.Headers.Origin.ToString();
        if (origin.Length == 0) return true;
        return OwnOrigin(context, origin);
    }

    private static bool OwnOrigin(HttpContext context, string origin)
    {
        return Uri.TryCreate(origin, UriKind.Absolute, out var from)
            && string.Equals(from.Scheme, context.Request.Scheme, StringComparison.OrdinalIgnoreCase)
            && string.Equals(from.Authority, context.Request.Host.Value, StringComparison.OrdinalIgnoreCase);
    }

    public static bool FromAnotherSite(HttpContext context)
    {
        var origin = context.Request.Headers.Origin.ToString();
        return origin.Length > 0 && !(Uri.TryCreate(origin, UriKind.Absolute, out var from)
            && string.Equals(from.Authority, context.Request.Host.Value, StringComparison.OrdinalIgnoreCase));
    }

    private static CookieOptions Options(HttpContext context, string path, DateTimeOffset? expires, bool httpOnly = true) => new()
    {
        HttpOnly = httpOnly,
        Secure = context.Request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = path,
        Expires = expires,
        IsEssential = true,
    };

    private static void Set(HttpContext context, SessionTokens tokens)
    {
        context.Response.Cookies.Append(AccessCookie, tokens.AccessToken, Options(context, "/api/v1", tokens.AccessExpires));
        context.Response.Cookies.Append(RefreshCookie, tokens.RefreshToken, Options(context, "/api/v1/site", tokens.RefreshExpires));
        context.Response.Cookies.Append(HintCookie, "1", Options(context, "/", tokens.RefreshExpires, httpOnly: false));
    }

    private static void Clear(HttpContext context)
    {
        context.Response.Cookies.Delete(AccessCookie, Options(context, "/api/v1", null));
        context.Response.Cookies.Delete(RefreshCookie, Options(context, "/api/v1/site", null));
        context.Response.Cookies.Delete(HintCookie, Options(context, "/", null, httpOnly: false));
    }

    private static object Me(SessionAccount account) => new { name = account.Name, rank = account.Rank, admin = account.Rank >= 7 };

    private static IResult CrossSite() => Results.Json(new { code = "cross_site", message = "Refused: the request did not come from this site's page." }, statusCode: 403);

    public static void Map(WebApplication app, RateLimits rateLimits)
    {
        var site = app.MapGroup("/api/v1/site").RequireRateLimiting("auth");
        site.MapPost("/login", async (SiteLogin request, HttpContext context, AccountSessions sessions, LoginThrottle throttle) =>
        {
            if (!SameSite(context)) return CrossSite();
            if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Length > 254 ||
                string.IsNullOrEmpty(request.Password) || request.Password.Length > 256)
                return Results.BadRequest(new { code = "invalid_request" });
            var key = AccountSessions.ThrottleKey(request.Username);
            var wait = throttle.Begin(key);
            if (wait > TimeSpan.Zero)
            {
                context.Response.Headers.RetryAfter = ((int)Math.Ceiling(wait.TotalSeconds)).ToString();
                return Results.Json(new { code = "too_many_attempts" }, statusCode: 429);
            }
            SessionTokens? tokens;
            try { tokens = await sessions.Login(request.Username, request.Password); }
            catch { throttle.Cancel(key); throw; }
            if (tokens == null)
            {
                app.Logger.LogWarning("Site login failed (wrong name or password) from {Caller}", rateLimits.Caller(context));
                return Results.Json(new { code = "invalid_credentials" }, statusCode: 401);
            }
            throttle.Success(key);
            Set(context, tokens);
            var account = await sessions.Authenticate(tokens.AccessToken);
            return account == null ? Results.Json(new { code = "invalid_credentials" }, statusCode: 401) : Results.Ok(Me(account));
        });
        site.MapPost("/refresh", async (HttpContext context, AccountSessions sessions) =>
        {
            if (!SameSite(context)) return CrossSite();
            var tokens = await sessions.Refresh(context.Request.Cookies[RefreshCookie]);
            if (tokens == null) { Clear(context); return Results.Json(new { code = "invalid_session" }, statusCode: 401); }
            Set(context, tokens);
            var account = await sessions.Authenticate(tokens.AccessToken);
            return account == null ? Results.Json(new { code = "invalid_session" }, statusCode: 401) : Results.Ok(Me(account));
        });
        site.MapGet("/me", async (HttpContext context, AccountSessions sessions) =>
        {
            var account = await Account(context, sessions);
            return account == null ? Results.Json(new { code = "signed_out" }, statusCode: 401) : Results.Ok(Me(account));
        });
        site.MapPost("/logout", async (HttpContext context, AccountSessions sessions) =>
        {
            if (!SameSite(context)) return CrossSite();
            await Account(context, sessions, logout: true);
            Clear(context);
            return Results.NoContent();
        });
        site.MapGet("/account", async (HttpContext context, AccountSessions sessions, PlatformDatabase database) =>
        {
            var account = await Account(context, sessions);
            if (account == null) return Results.Json(new { code = "signed_out" }, statusCode: 401);
            return Results.Ok(await SiteAccountData.Read(database, account));
        });
        app.MapGet("/api/v1/site/news", async (int? page, PlatformDatabase database) => Results.Ok(await SiteNews.Read(database, page ?? 1)))
            .RequireRateLimiting("tickets");
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
