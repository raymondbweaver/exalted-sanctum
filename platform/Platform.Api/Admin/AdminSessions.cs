using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace ExaltedSanctum.Platform.Admin;

public sealed record DoorAccount(int AccountId, string Name, string Username, string Family);
public sealed record AdminSession(string Id, int AccountId, string Name, DateTime Created, DateTime LastSeen);

public sealed class AdminSessions(PlatformDatabase database, AdminKey key, AdminAudit audit, AccountSessions accounts)
{
    public static readonly TimeSpan Idle = TimeSpan.FromMinutes(15), Longest = TimeSpan.FromHours(8);

    public enum Entry { Entered, Refused, NotEnrolled }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    private static MySqlCommand Command(MySqlConnection connection, MySqlTransaction? transaction, string sql, params (string, object)[] values)
    {
        var command = new MySqlCommand(sql, connection, transaction);
        foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value);
        return command;
    }

    public async Task<DoorAccount?> Door(string family)
    {
        await using var connection = await database.Open();
        await using var command = Command(connection, null,
            "SELECT a.id,a.name,a.uuid FROM platform_session_families f JOIN accounts a ON a.id=f.account_id " +
            "WHERE f.id=@family AND f.revoked=FALSE AND a.banned=FALSE AND a.guest=FALSE AND a.rank=7 AND BINARY f.credential_stamp=BINARY SHA2(a.password,256) " +
            "AND EXISTS (SELECT 1 FROM platform_sessions s WHERE s.family_id=f.id AND s.consumed=FALSE AND s.refresh_expires>UTC_TIMESTAMP(6))", ("@family", family));
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? new DoorAccount(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), family) : null;
    }

    public async Task<(Entry Result, string Why, string? Token)> Enter(DoorAccount door, string password, string? code, string address, string agent)
    {
        bool right = await accounts.PasswordFits(door.AccountId, password);
        await using var connection = await database.Open();
        string? stored = null;
        await using (var command = Command(connection, null, "SELECT secret FROM admin_totp WHERE account_id=@id", ("@id", door.AccountId)))
            stored = (string?)await command.ExecuteScalarAsync();
        var secret = stored == null ? null : key.Unseal(stored, door.AccountId);
        long? step = Totp.Match(secret ?? new byte[Totp.SecretBytes], Totp.Typed(code) ?? "", DateTime.UtcNow);
        if (stored == null) return (Entry.NotEnrolled, "no authenticator enrolled", null);
        if (secret == null) return (Entry.NotEnrolled, "the enrolment was made with another key file: enrol again", null);
        if (!right) return (Entry.Refused, step == null ? "wrong password and code" : "wrong password", null);
        if (step == null) return (Entry.Refused, "wrong code", null);

        await using var transaction = await connection.BeginTransactionAsync();
        await using (var use = Command(connection, transaction, "UPDATE admin_totp SET last_step=@step WHERE account_id=@id AND last_step<@step",
            ("@step", step.Value), ("@id", door.AccountId)))
            if (await use.ExecuteNonQueryAsync() == 0) return (Entry.Refused, "code already used", null);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await using (var insert = Command(connection, transaction,
            "INSERT INTO admin_sessions(id,token_hash,account_id,family_id,credential_stamp,address,agent,created_at,last_seen) " +
            "SELECT @session,@hash,a.id,@family,SHA2(a.password,256),@address,@agent,UTC_TIMESTAMP(6),UTC_TIMESTAMP(6) FROM accounts a WHERE a.id=@id AND a.rank=7 AND a.banned=FALSE",
            ("@session", Guid.NewGuid().ToString("N")), ("@hash", Hash(token)), ("@family", door.Family), ("@id", door.AccountId),
            ("@address", AdminAudit.Plain(address, 64)), ("@agent", AdminAudit.Plain(agent, 200))))
            if (await insert.ExecuteNonQueryAsync() == 0) return (Entry.Refused, "no longer an admin", null);
        await transaction.CommitAsync();
        return (Entry.Entered, "ok", token);
    }

    public async Task<AdminSession?> Find(string token, bool touch, string address)
    {
        await using var connection = await database.Open();
        AdminSession session;
        string? broken;
        await using (var command = Command(connection, null,
            "SELECT s.id,s.account_id,a.name,s.created_at,s.last_seen,UTC_TIMESTAMP(6),a.banned,a.guest,a.rank,BINARY s.credential_stamp=BINARY SHA2(a.password,256)," +
            "f.id IS NOT NULL AND f.revoked=FALSE AND f.account_id=s.account_id,t.account_id IS NOT NULL " +
            "FROM admin_sessions s JOIN accounts a ON a.id=s.account_id LEFT JOIN platform_session_families f ON f.id=s.family_id LEFT JOIN admin_totp t ON t.account_id=s.account_id " +
            "WHERE s.token_hash=@hash AND s.ended_at IS NULL", ("@hash", Hash(token))))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync()) return null;
            session = new AdminSession(reader.GetString(0), reader.GetInt32(1), reader.GetString(2), reader.GetDateTime(3), reader.GetDateTime(4));
            var now = reader.GetDateTime(5);
            broken = reader.GetBoolean(6) || reader.GetBoolean(7) ? "the account is banned"
                : reader.GetInt32(8) != 7 ? "the account is no longer rank 7"
                : !reader.GetBoolean(9) ? "the password changed"
                : !reader.GetBoolean(10) ? "signed out on the site"
                : !reader.GetBoolean(11) ? "the authenticator was removed"
                : now - session.Created > Longest ? "open for 8 hours"
                : now - session.LastSeen > Idle ? "15 minutes without use"
                : null;
        }
        if (broken != null)
        {
            await End(connection, session.Id, broken, new AdminCaller(session.AccountId, session.Name, address));
            return null;
        }
        if (touch)
            await using (var command = Command(connection, null, "UPDATE admin_sessions SET last_seen=UTC_TIMESTAMP(6) WHERE id=@id AND last_seen<UTC_TIMESTAMP(6) - INTERVAL 15 SECOND", ("@id", session.Id)))
                await command.ExecuteNonQueryAsync();
        return session;
    }

    public async Task<bool> End(string id, string why, AdminCaller by)
    {
        await using var connection = await database.Open();
        return await End(connection, id, why, by);
    }

    private async Task<bool> End(MySqlConnection connection, string id, string why, AdminCaller by)
    {
        await using (var command = Command(connection, null, "UPDATE admin_sessions SET ended_at=UTC_TIMESTAMP(6),end_reason=@why WHERE id=@id AND ended_at IS NULL",
            ("@why", AdminAudit.Plain(why, 64)), ("@id", id)))
            if (await command.ExecuteNonQueryAsync() == 0) return false;
        await audit.Write(by, "session ended", "session " + id[..8], why);
        return true;
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
