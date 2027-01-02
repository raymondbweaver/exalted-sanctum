using System.Net;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using MySqlConnector;

namespace ExaltedSanctum.Platform.Admin;

public sealed record SecurityFacts(bool RequireHttps, int HttpsPort, DateTime? CertificateEnds, int PlainPort);

public static partial class AdminSecurity
{
    private const int ScanBytes = 24 * 1024 * 1024, PageRows = 100;

    private sealed record Check(string What, string State, string Detail);

    private static readonly (string Title, string[] Logs, string Words)[] Refusals =
    [
        ("Wrong password: game and launcher", ["platform"], " Login failed (wrong name or password)"),
        ("Wrong password: website", ["platform"], " Site login failed"),
        ("Held back after a streak of wrong passwords", ["platform"], "ogin refused for "),
        ("Wrong current password at a password change", ["platform"], " Password change failed"),
        ("Admin sign-in refused", ["platform"], " Admin sign-in refused"),
        ("Registration refused", ["account"], " Registration refused"),
        ("Too many web connections from one address", ["platform"], "(httpConnectionsPerAddress)"),
        ("Too many game connections from one address", ["world", "world-a", "world-b"], "(connectionsPerAddress)"),
        ("Too many TLS handshakes at once", ["world", "world-a", "world-b"], " Refused TLS handshake"),
        ("Game sign-in refused", ["world", "world-a", "world-b"], " Hello rejected"),
        ("Game connection dropped for flooding", ["world", "world-a", "world-b"], ": flooding: "),
    ];

    public static void Map(AdminRoutes routes, SecurityFacts facts)
    {
        routes.Get("security", async (AdminVisit visit, PlatformDatabase database, WorldChannel world, ServerPlace place, HttpContext context) => Results.Ok(new
        {
            checks = await Checklist(facts, routes.Area, visit, database, world, place, context),
            sessions = await Sessions(database, visit),
            enrolled = await Enrolled(database),
        }));
        routes.Get("security/refusals", (ServerLogs logs) => Results.Ok(Counted(logs)));
        routes.Get("security/audit", Trail);
        routes.Post("security/sessions/{id}/end", async (string id, AdminVisit visit, PlatformDatabase database) =>
        {
            if (!SessionId().IsMatch(id)) return Results.NotFound();
            string? whose = null;
            await using (var connection = await database.Open())
            await using (var command = new MySqlCommand("SELECT a.name FROM admin_sessions s JOIN accounts a ON a.id=s.account_id WHERE s.id=@id AND s.ended_at IS NULL", connection))
            {
                command.Parameters.AddWithValue("@id", id);
                whose = (string?)await command.ExecuteScalarAsync();
            }
            if (whose == null || !await routes.Area.Sessions.End(id, "ended on the Security page, " + whose + "'s", visit.By)) return Results.NotFound();
            visit.Recorded();
            return Results.NoContent();
        });
    }

    [GeneratedRegex(@"^[0-9a-f]{32}\z")]
    private static partial Regex SessionId();
    [GeneratedRegex(@"(?:from |\()\[?((?:\d{1,3}\.){3}\d{1,3}|[0-9A-Fa-f]*:[0-9A-Fa-f:.]+?(?:/64)?)\]?(?::\d+)?(?=[\s:,;)]|$)", RegexOptions.None, 1000)]
    private static partial Regex Address();

    private static object Counted(ServerLogs logs)
    {
        var since = DateTime.Now.AddDays(-1);
        var day = since.ToString("yyyy-MM-dd HH:mm:ss");
        var counts = Refusals.Select(_ => (Count: 0, Last: "", Since: "", From: new Dictionary<string, int>())).ToArray();
        foreach (var log in ServerLogs.All)
        {
            var kinds = Enumerable.Range(0, Refusals.Length).Where(i => Refusals[i].Logs.Contains(log.Name)).ToArray();
            if (kinds.Length == 0 || logs.Named(log.Name) == null) continue;
            var oldest = logs.Scan(log, since, ScanBytes, line =>
            {
                foreach (var i in kinds)
                {
                    if (!line.Contains(Refusals[i].Words, StringComparison.Ordinal)) continue;
                    counts[i].Count++;
                    if (string.CompareOrdinal(line, 0, counts[i].Last, 0, 19) > 0) counts[i].Last = line[..19];
                    var address = Address().Match(line);
                    if (address.Success) counts[i].From[address.Groups[1].Value] = counts[i].From.GetValueOrDefault(address.Groups[1].Value) + 1;
                }
            }, kinds.Select(i => Refusals[i].Words).ToArray());
            foreach (var i in kinds)
                if (oldest != null && (counts[i].Since.Length == 0 || string.CompareOrdinal(oldest, counts[i].Since) < 0)) counts[i].Since = oldest;
        }
        return new
        {
            kinds = Refusals.Select((kind, i) => new
            {
                title = kind.Title, count = counts[i].Count, last = counts[i].Last, since = string.CompareOrdinal(counts[i].Since, day) > 0 ? counts[i].Since : day,
                addresses = counts[i].From.Count,
                most = counts[i].From.OrderByDescending(pair => pair.Value).Take(5).Select(pair => new { address = pair.Key, count = pair.Value }),
            }),
        };
    }

    private static async Task<object> Sessions(PlatformDatabase database, AdminVisit visit)
    {
        var list = new List<object>();
        await using var connection = await database.Open();
        await using var command = new MySqlCommand(
            "SELECT s.id,a.name,s.address,s.agent,s.created_at,s.last_seen FROM admin_sessions s JOIN accounts a ON a.id=s.account_id " +
            "WHERE s.ended_at IS NULL AND s.created_at>UTC_TIMESTAMP(6) - INTERVAL 8 HOUR AND s.last_seen>UTC_TIMESTAMP(6) - INTERVAL 15 MINUTE ORDER BY s.created_at DESC", connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            list.Add(new { id = reader.GetString(0), name = reader.GetString(1), address = reader.GetString(2), agent = reader.GetString(3), created = reader.GetDateTime(4), lastSeen = reader.GetDateTime(5), mine = reader.GetString(0) == visit.Session.Id });
        return list;
    }

    private static async Task<object> Enrolled(PlatformDatabase database)
    {
        var list = new List<object>();
        await using var connection = await database.Open();
        await using var command = new MySqlCommand("SELECT a.id,a.name,a.rank,a.banned,t.enrolled_at FROM accounts a LEFT JOIN admin_totp t ON t.account_id=a.id WHERE a.rank>=6 ORDER BY t.account_id IS NULL,a.rank DESC,a.name LIMIT 200", connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            list.Add(new { id = reader.GetInt32(0), name = reader.GetString(1), rank = reader.GetInt32(2), banned = reader.GetBoolean(3), enrolled = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4) });
        return list;
    }

    private static async Task<IResult> Trail(long? before, string? find, PlatformDatabase database)
    {
        find = (find ?? "").Trim();
        if (find.Length > 100) return Results.BadRequest(new { message = "Search for at most 100 characters." });
        var rows = new List<object>();
        long last = 0;
        await using var connection = await database.Open();
        await using var command = new MySqlCommand(
            "SELECT a.id,a.at,a.admin_name,a.address,a.action,a.detail,COALESCE(r.result,a.result) FROM admin_audit a LEFT JOIN admin_audit r ON r.about_id=a.id " +
            "WHERE a.about_id IS NULL AND a.id<@before AND (@find='' OR a.admin_name LIKE @part ESCAPE '|' OR a.action LIKE @part ESCAPE '|' OR a.detail LIKE @part ESCAPE '|' OR a.address LIKE @part ESCAPE '|' OR COALESCE(r.result,a.result) LIKE @part ESCAPE '|') " +
            "ORDER BY a.id DESC LIMIT " + PageRows, connection);
        command.Parameters.AddWithValue("@before", before ?? long.MaxValue);
        command.Parameters.AddWithValue("@find", find);
        command.Parameters.AddWithValue("@part", "%" + find.Replace("|", "||").Replace("%", "|%").Replace("_", "|_") + "%");
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            last = reader.GetInt64(0);
            rows.Add(new { id = last, at = reader.GetDateTime(1), name = reader.GetString(2), address = reader.GetString(3), action = reader.GetString(4), detail = reader.GetString(5), result = reader.GetString(6) });
        }
        return Results.Ok(new { rows, next = rows.Count == PageRows ? last : (long?)null });
    }

    private static async Task<List<Check>> Checklist(SecurityFacts facts, AdminArea area, AdminVisit visit, PlatformDatabase database, WorldChannel world, ServerPlace place, HttpContext context)
    {
        var checks = new List<Check>
        {
            context.Request.IsHttps ? new("This page came over HTTPS", "good", context.Request.Protocol) : new("This page came over HTTPS", "warn", "Plain HTTP, on this machine only."),
            facts.HttpsPort > 0 ? new("The platform listens for HTTPS", "good", "Port " + facts.HttpsPort + ".") : new("The platform listens for HTTPS", "warn", "httpsPort is 0: plain HTTP on this machine and the home network only."),
            facts.RequireHttps ? new("Plain HTTP is refused for passwords and tokens", "good", "requireHttps:true.") : new("Plain HTTP is refused for passwords and tokens", "warn", "requireHttps:false: this machine and the home network may still use it."),
        };
        if (facts.CertificateEnds is { } ends)
        {
            int days = (int)Math.Floor((ends - DateTime.Now).TotalDays);
            checks.Add(new("The certificate in use is valid", days < 0 ? "bad" : days < 14 ? "warn" : "good", "Its last day is " + ends.ToString("yyyy-MM-dd") + (days < 0 ? ": it has run out." : ", in " + days + " days. A renewed one is used from the platform's next start.")));
        }
        var listeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
        checks.Add(Bound("The database listens on this machine only", listeners, database.Port, "Set bind-address=127.0.0.1 in MariaDB's my.ini.",
            IsHere(database.Host) ? null : "It is on another machine, " + database.Host + ": not looked at."));
        checks.Add(Bound("The account server listens on this machine only", listeners, place.AccountPort, "Set bindHost:127.0.0.1 in server.cfg.", null));
        checks.Add(Bound("The platform's plain port listens on this machine only", listeners, facts.PlainPort, "platformHost in server.cfg opens it to the home network.", null));

        var worlds = await world.Ask("status", null, visit.By, context.RequestAborted);
        if (!worlds.Any(w => w.Ok)) checks.Add(new("The world server is a normal build", "unknown", "It did not answer."));
        foreach (var w in worlds.Where(w => w.Ok))
            checks.Add(w.Data.GetProperty("testBuild").GetBoolean()
                ? new("The world server is a normal build" + (w.Slot.Length > 0 ? " (slot " + w.Slot + ")" : ""), "bad", "It is a test build: its test commands work for rank 7. Deploy a normal one.")
                : new("The world server is a normal build" + (w.Slot.Length > 0 ? " (slot " + w.Slot + ")" : ""), "good", "v" + w.Data.GetProperty("version").GetString() + "."));
        checks.Add(area.AddressListSet ? new("The admin area is for listed addresses only", "good", "adminSiteAddresses is set.") : new("The admin area is for listed addresses only", "warn", "adminSiteAddresses is empty: any address reaches the sign-in."));
        return checks;
    }

    private static bool IsHere(string host) => host is "localhost" or "." || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));

    private static Check Bound(string what, IPEndPoint[] listeners, int port, string cure, string? unknown)
    {
        if (unknown != null) return new Check(what, "unknown", unknown);
        var on = listeners.Where(listener => listener.Port == port).Select(listener => listener.Address).Distinct().ToList();
        if (on.Count == 0) return new Check(what, "unknown", "Nothing listens on port " + port + " as Windows lists it.");
        var open = on.Where(address => !IPAddress.IsLoopback(address)).ToList();
        return open.Count == 0
            ? new Check(what, "good", "Port " + port + " on " + string.Join(", ", on) + ".")
            : new Check(what, "warn", "Port " + port + " listens on " + string.Join(", ", open) + (open.Any(a => a.Equals(IPAddress.Any) || a.Equals(IPAddress.IPv6Any)) ? " (every address)" : "") + ". " + cure);
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
