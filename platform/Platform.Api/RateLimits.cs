using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ExaltedSanctum.Platform;

public sealed class RateLimits
{
    private sealed record Bucket(int PerAddress, int Ceiling);

    private static readonly Dictionary<string, Bucket> Buckets = new()
    {
        ["auth"] = new(30, 600),
        ["tickets"] = new(300, 6000),
        ["recovery"] = new(10, 60),
        ["downloads"] = new(3000, 30000),
    };

    public static readonly TimeSpan SlowDelay = TimeSpan.FromSeconds(1);

    private readonly HashSet<IPAddress> trustedProxies;
    private readonly Dictionary<string, FixedWindowRateLimiter> ceilings = Buckets.ToDictionary(b => b.Key, b =>
        new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions { PermitLimit = b.Value.Ceiling, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

    public long Slowed => Interlocked.Read(ref slowed);
    private long slowed;

    public RateLimits(string? trustedProxy)
    {
        trustedProxies = new HashSet<IPAddress>();
        foreach (var text in (trustedProxy ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!IPAddress.TryParse(text, out var address)) throw new InvalidOperationException("trustedProxy must list IP addresses.");
            trustedProxies.Add(Normal(address));
        }
    }

    public int TrustedProxyCount => trustedProxies.Count;

    private static IPAddress Normal(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    public IPAddress? Caller(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote == null) return null;
        remote = Normal(remote);
        if (!trustedProxies.Contains(remote)) return remote;
        var hops = context.Request.Headers["X-Forwarded-For"].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (var i = hops.Length - 1; i >= 0; i--)
        {
            if (!IPAddress.TryParse(hops[i], out var hop)) return remote;
            hop = Normal(hop);
            if (!trustedProxies.Contains(hop)) return hop;
        }
        return remote;
    }

    private string CallerKey(HttpContext context)
    {
        var caller = Caller(context);
        return caller == null ? "unknown" : KeyOf(caller);
    }

    public bool IsTrustedProxy(IPAddress address) => trustedProxies.Contains(Normal(address));

    public static string KeyOf(IPAddress caller)
    {
        caller = Normal(caller);
        if (caller.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6) return caller.ToString();
        var bytes = caller.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes) + "/64";
    }

    private static string? BucketOf(HttpContext context) => context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

    private static RateLimitPartition<string> Window(string key, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });

    public void Configure(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        foreach (var name in Buckets.Keys)
            options.AddPolicy(name, _ => RateLimitPartition.GetNoLimiter(""));
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            BucketOf(context) is { } name && Buckets.TryGetValue(name, out var bucket) ? Window(name + " " + CallerKey(context), bucket.PerAddress) : RateLimitPartition.GetNoLimiter(""));
    }

    public async Task Slow(HttpContext context, Func<Task> next)
    {
        if (BucketOf(context) is { } name && ceilings.TryGetValue(name, out var ceiling))
        {
            using var lease = ceiling.AttemptAcquire();
            if (!lease.IsAcquired)
            {
                Interlocked.Increment(ref slowed);
                try { await Task.Delay(SlowDelay, context.RequestAborted); }
                catch (OperationCanceledException) { return; }
            }
        }
        await next();
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
