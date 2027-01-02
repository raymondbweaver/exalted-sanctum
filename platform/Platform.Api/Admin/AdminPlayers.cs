using MySqlConnector;

namespace ExaltedSanctum.Platform.Admin;

public static class AdminPlayers
{
    public sealed record Act(string? Reason, string? Confirm);
    public sealed record Player(int Id, string Name, int Rank, DateTime? LastSeen, DateTime? Since, bool Online, bool Banned, bool Muted);

    private const int MostFound = 50, MostListed = 500, MostHistory = 100, StaffRank = 6;
    private static readonly string[] Acts = ["ban", "unban", "mute", "unmute", "kick"];
    private const string Fields = "a.id,a.name,a.rank,a.lastSeen,a.regTime,a.accountInUse=1 AND a.lastSeen>UTC_TIMESTAMP() - INTERVAL 3 MINUTE,a.banned,a.muted";

    public static void Map(AdminRoutes routes)
    {
        routes.Get("players", async (string? name, PlatformDatabase database) => Results.Ok(await Search(database, name ?? "")));
        routes.Get("players/restricted", async (PlatformDatabase database) => Results.Ok(await Restricted(database)));
        routes.Get("players/{id:int}", One);
        foreach (var act in Acts)
            routes.Post("players/{id:int}/" + act, (int id, Act order, AdminVisit visit, PlatformDatabase database, WorldChannel world) => Do(id, act, order, visit, database, world));
    }

    private static Player Read(MySqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetInt32(2), Date(row, 3), Date(row, 4), row.GetBoolean(5), row.GetBoolean(6), row.GetBoolean(7));

    private static DateTime? Date(MySqlDataReader row, int column) => row.IsDBNull(column) || row.GetDateTime(column).Year < 2000 ? null : row.GetDateTime(column);

    private static MySqlCommand Command(MySqlConnection connection, MySqlTransaction? transaction, string sql, params (string, object)[] values)
    {
        var command = new MySqlCommand(sql, connection, transaction);
        foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value);
        return command;
    }

    private static async Task<List<Player>> Search(PlatformDatabase database, string name)
    {
        name = name.Trim();
        if (name.Length is 0 or > 64) return [];
        var players = new List<Player>();
        await using var connection = await database.Open();
        await using var command = Command(connection, null,
            "SELECT " + Fields + " FROM accounts a WHERE a.guest=FALSE AND a.name LIKE @part ESCAPE '|' ORDER BY a.name=@name DESC, a.name LIMIT " + MostFound,
            ("@part", "%" + name.Replace("|", "||").Replace("%", "|%").Replace("_", "|_") + "%"), ("@name", name));
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) players.Add(Read(reader));
        return players;
    }

    private static async Task<object> Restricted(PlatformDatabase database)
    {
        var list = new List<object>();
        await using var connection = await database.Open();
        await using var command = Command(connection, null,
            "SELECT " + Fields + ",m.at,m.action,m.reason,m.by_name FROM accounts a LEFT JOIN moderation m ON m.id=(SELECT MAX(n.id) FROM moderation n WHERE n.account_id=a.id AND n.action IN ('ban','mute')) " +
            "WHERE (a.banned=TRUE OR a.muted=TRUE) AND a.guest=FALSE ORDER BY m.id DESC, a.name LIMIT " + MostListed);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            list.Add(new
            {
                player = Read(reader),
                at = Date(reader, 8), act = reader.IsDBNull(9) ? null : reader.GetString(9), reason = reader.IsDBNull(10) ? null : reader.GetString(10), by = reader.IsDBNull(11) ? null : reader.GetString(11),
            });
        return new { players = list, all = list.Count < MostListed };
    }

    private static async Task<IResult> One(int id, AdminVisit visit, PlatformDatabase database, WorldChannel world)
    {
        Player player;
        var history = new List<object>();
        await using (var connection = await database.Open())
        {
            await using (var command = Command(connection, null, "SELECT " + Fields + " FROM accounts a WHERE a.id=@id AND a.guest=FALSE", ("@id", id)))
            await using (var reader = await command.ExecuteReaderAsync())
            {
                if (!await reader.ReadAsync()) return Results.NotFound();
                player = Read(reader);
            }
            await using (var command = Command(connection, null, "SELECT at,action,reason,by_name,source FROM moderation WHERE account_id=@id ORDER BY id DESC LIMIT " + MostHistory, ("@id", id)))
            await using (var reader = await command.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    history.Add(new { at = reader.GetDateTime(0), act = reader.GetString(1), reason = reader.GetString(2), by = reader.GetString(3), source = reader.GetString(4) });
        }
        string? where = null;
        foreach (var answer in player.Online ? await world.Ask("status", null, visit.By) : [])
            if (answer.Ok)
                foreach (var on in answer.Data.GetProperty("players").EnumerateArray())
                    if (on.GetProperty("id").GetInt32() == id) where = on.GetProperty("world").GetString();
        return Results.Ok(new { player, where, history, reach = player.Rank < StaffRank });
    }

    private static async Task<IResult> Do(int id, string act, Act order, AdminVisit visit, PlatformDatabase database, WorldChannel world)
    {
        var reason = AdminAudit.Plain(order.Reason, 200).Trim();
        if (reason.Length < 3) return Results.BadRequest(new { message = "Give a reason of 3 to 200 characters. It is kept with the account." });
        string? name;
        await using (var connection = await database.Open())
        await using (var command = Command(connection, null, "SELECT name FROM accounts WHERE id=@id AND guest=FALSE", ("@id", id)))
            name = (string?)await command.ExecuteScalarAsync();
        if (name == null) return Results.NotFound();
        if (act == "ban" && AdminVisit.Unconfirmed(order.Confirm, name) is { } unconfirmed) return unconfirmed;

        var (changed, here, reached) = await visit.Run("player " + act, name + " (" + id + "): " + reason, async () =>
        {
            bool done = await Change(database, id, act, reason, visit.By);
            if (!done) return ("refused: staff and admins are out of reach from the website", (false, false, true));
            var told = act == "unban" ? [] : await world.Ask("moderate", new { id, act }, visit.By);
            bool playing = told.Any(a => a.Ok && a.Data.GetProperty("here").GetBoolean()), all = told.All(a => a.Ok) && (told.Count > 0 || act == "unban");
            return ("ok" + (playing ? ", in the game now" : "") + (all ? "" : ", but the world server did not answer"), (true, playing, all));
        });
        if (!changed) return Results.BadRequest(new { message = name + " is staff or an admin: nothing was changed." });
        return Results.Ok(new { here, reached });
    }

    private static async Task<bool> Change(PlatformDatabase database, int id, string act, string reason, AdminCaller by)
    {
        await using var connection = await database.Open();
        await using var transaction = await connection.BeginTransactionAsync();
        await using (var command = Command(connection, transaction, act switch
        {
            "ban" => "UPDATE accounts SET banned=TRUE WHERE id=@id AND rank<@staff",
            "unban" => "UPDATE accounts SET banned=FALSE WHERE id=@id AND rank<@staff",
            "mute" => "UPDATE accounts SET muted=TRUE WHERE id=@id AND rank<@staff",
            "unmute" => "UPDATE accounts SET muted=FALSE WHERE id=@id AND rank<@staff",
            _ => "SELECT COUNT(*) FROM accounts WHERE id=@id AND rank<@staff",
        }, ("@id", id), ("@staff", StaffRank)))
        {
            var matched = act == "kick" ? Convert.ToInt32(await command.ExecuteScalarAsync()) : await command.ExecuteNonQueryAsync();
            if (matched == 0) return false;
        }
        await using (var command = Command(connection, transaction,
            "INSERT INTO moderation(at,account_id,action,reason,by_id,by_name,source) VALUES(UTC_TIMESTAMP(6),@id,@act,@reason,@by,@name,'site')",
            ("@id", id), ("@act", act), ("@reason", reason), ("@by", by.Id ?? 0), ("@name", AdminAudit.Plain(by.Name, 64))))
            await command.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
        return true;
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
