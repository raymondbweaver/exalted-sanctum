using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace ExaltedSanctum.Platform;

public sealed class ConnectionLimits(int perAddress, RateLimits limits)
{
    public const int PerAddress = 100;

    private readonly ConcurrentDictionary<string, int> open = new();
    private long lastLogged;
    public ILogger? Log;

    private string? KeyOf(EndPoint? remote)
    {
        if (perAddress == 0 || remote is not IPEndPoint { Address: var address }) return null;
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (address.Equals(IPAddress.Loopback) || address.Equals(IPAddress.IPv6Loopback) || limits.IsTrustedProxy(address)) return null;
        return RateLimits.KeyOf(address);
    }

    public void Apply(ListenOptions listen) => listen.Use(next => async connection =>
    {
        var key = KeyOf(connection.RemoteEndPoint);
        if (key == null) { await next(connection); return; }
        try
        {
            if (open.AddOrUpdate(key, 1, (_, n) => n + 1) > perAddress)
            {
                long now = Environment.TickCount64, last = Interlocked.Read(ref lastLogged);
                if (now - last >= 1000 && Interlocked.CompareExchange(ref lastLogged, now, last) == last)
                    Log?.LogWarning("Connection from {Caller} closed: it has {Limit} open (httpConnectionsPerAddress)", key, perAddress);
                connection.Abort();
                return;
            }
            await next(connection);
        }
        finally
        {
            if (open.AddOrUpdate(key, 0, (_, n) => n - 1) <= 0) open.TryRemove(new KeyValuePair<string, int>(key, 0));
        }
    });
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
