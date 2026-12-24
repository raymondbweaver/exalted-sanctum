using System.Net;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;

namespace ExaltedSanctum.Platform;

public sealed class LegacyProxy
{
    public static readonly string[] Routes =
    {
        "/account/register", "/account/setName", "/account/purchaseCharSlot",
        "/char/list", "/char/delete", "/char/fame", "/char/stats", "/char/exaltations",
        "/fame/list",
        "/guild/getBoard", "/guild/setBoard", "/guild/listMembers",
        "/friends/getList", "/friends/getRequests", "/friends/requestFriend", "/friends/acceptRequest", "/friends/rejectRequest",
        "/friends/blockRequest", "/friends/setNote", "/friends/removeFriend",
        "/map/list", "/map/get", "/map/save", "/map/delete",
        "/market/list"
    };

    public const long BodyLimit = 8192;
    public const long MapUploadLimit = 3L * 32 * 1024 * 1024 + 4096;

    private readonly HttpClient client;
    private readonly ILogger? log;
    private readonly RateLimits? limits;

    public LegacyProxy(int accountPort, ILogger? log = null, RateLimits? limits = null)
    {
        this.log = log;
        this.limits = limits;
        client = new HttpClient(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, UseCookies = false })
        {
            BaseAddress = new Uri("http://127.0.0.1:" + accountPort + "/"),
            Timeout = Timeout.InfiniteTimeSpan
        };
    }

    public async Task Forward(HttpContext context, AccountSessions sessions)
    {
        var request = context.Request;
        var authorization = request.Headers.Authorization.ToString();
        if (SiteSession.FromAnotherSite(context))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("<Error>Refused: the request came from another site</Error>", context.RequestAborted);
            return;
        }
        long limit = BodyLimit;
        if (request.Path == "/map/save" && authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) &&
            (await sessions.Authenticate(authorization.Substring(7)))?.Rank == 7)
            limit = MapUploadLimit;
        var size = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (size is { IsReadOnly: false }) size.MaxRequestBodySize = limit;
        if (request.ContentLength > limit) { await TooLarge(context); return; }

        using var forwarded = new HttpRequestMessage(new HttpMethod(request.Method), request.Path.Value!.TrimStart('/') + request.QueryString.Value);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        deadline.CancelAfter(limit > BodyLimit ? TimeSpan.FromMinutes(10) : TimeSpan.FromSeconds(30));
        if (limit == BodyLimit && (request.ContentLength > 0 || request.Headers.TransferEncoding.Count > 0))
        {
            using var body = new MemoryStream();
            try { await request.Body.CopyToAsync(body, deadline.Token); }
            catch (Exception error) when (BodyTooLarge(error))
            {
                await TooLarge(context);
                return;
            }
            catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
            {
                context.Response.StatusCode = StatusCodes.Status504GatewayTimeout;
                return;
            }
            catch (Exception error) when (error is IOException or OperationCanceledException or BadHttpRequestException)
            {
                log?.LogWarning("Body of {Method} {Path} not read ({Chain}); answered 503", Loggable(request.Method), Loggable(request.Path.Value), Chain(error));
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
            }
            forwarded.Content = new ByteArrayContent(body.ToArray());
            if (request.ContentType != null) forwarded.Content.Headers.TryAddWithoutValidation("Content-Type", request.ContentType);
        }
        else if (limit > BodyLimit && (request.ContentLength > 0 || request.Headers.TransferEncoding.Count > 0))
        {
            forwarded.Content = new StreamContent(request.Body);
            if (request.ContentLength != null) forwarded.Content.Headers.ContentLength = request.ContentLength;
            if (request.ContentType != null) forwarded.Content.Headers.TryAddWithoutValidation("Content-Type", request.ContentType);
        }
        if (authorization.Length > 0) forwarded.Headers.TryAddWithoutValidation("Authorization", authorization);
        forwarded.Headers.TryAddWithoutValidation("X-Forwarded-For", (limits?.Caller(context) ?? context.Connection.RemoteIpAddress)?.ToString() ?? "?");
        forwarded.Headers.TryAddWithoutValidation("X-Forwarded-Proto", request.IsHttps ? "https" : "http");

        HttpResponseMessage reply;
        try { reply = await client.SendAsync(forwarded, HttpCompletionOption.ResponseHeadersRead, deadline.Token); }
        catch (Exception error) when (BodyTooLarge(error))
        {
            await TooLarge(context);
            return;
        }
        catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = StatusCodes.Status504GatewayTimeout;
            return;
        }
        catch (HttpRequestException error)
        {
            log?.LogWarning("Forward of {Method} {Path} failed ({Chain}); answered 503", Loggable(request.Method), Loggable(request.Path.Value), Chain(error));
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsync("<Error>The account server is not running</Error>", context.RequestAborted);
            return;
        }
        using (reply)
        {
            context.Response.StatusCode = (int)reply.StatusCode;
            if (reply.Content.Headers.ContentType != null) context.Response.ContentType = reply.Content.Headers.ContentType.ToString();
            try { await reply.Content.CopyToAsync(context.Response.Body, deadline.Token); }
            catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
            {
                context.Abort();
            }
        }
    }

    private static string Loggable(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var chars = s.ToCharArray();
        for (int i = 0; i < chars.Length; i++) if (chars[i] < ' ' || chars[i] == '\u007f') chars[i] = '?';
        return new string(chars);
    }

    private static string Chain(Exception? error)
    {
        var parts = new List<string>();
        for (; error != null; error = error.InnerException) parts.Add(error.GetType().Name + ": " + error.Message);
        return string.Join(" <- ", parts);
    }

    private static bool BodyTooLarge(Exception? error)
    {
        for (; error != null; error = error.InnerException)
            if (error is BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge }) return true;
        return false;
    }

    private static async Task TooLarge(HttpContext context)
    {
        if (context.Response.HasStarted) return;
        context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
        await context.Response.WriteAsync("<Error>The request is too large</Error>", context.RequestAborted);
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
