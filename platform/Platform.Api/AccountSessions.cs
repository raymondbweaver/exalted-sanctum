using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MySqlConnector;
using ExaltedSanctum.Authentication;

namespace ExaltedSanctum.Platform;

public sealed record SessionTokens(string AccessToken, string RefreshToken, DateTime AccessExpires, DateTime RefreshExpires);
public sealed record SessionAccount(int AccountId, string Name, bool NameChosen, int Rank, string Username);
public sealed record LoginRequest(string? Username, string? Password);
public sealed record RefreshRequest(string? RefreshToken);
public sealed record ChangePasswordRequest(string? Username, string? CurrentPassword, string? NewPassword);

public sealed class AccountSessions(PlatformDatabase database)
{
    private static readonly IOptions<PasswordHasherOptions> HasherOptions = Options.Create(new PasswordHasherOptions { IterationCount = 210000 });
    private readonly PasswordHasher<string> hasher = new(HasherOptions);
    private readonly string dummyHash = new PasswordHasher<string>(HasherOptions).HashPassword("", "timing-placeholder");

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static string Secret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private static bool ValidToken(string? token) => token is { Length: 64 } && token.All(Uri.IsHexDigit);

    private static MySqlCommand Command(MySqlConnection connection, MySqlTransaction transaction, string sql, params (string, object)[] parameters)
    {
        var command = new MySqlCommand(sql, connection, transaction);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        return command;
    }

    private static async Task<string?> AccountName(MySqlConnection connection, string login)
    {
        MySqlTransaction transaction = null!;
        await using (var byName = Command(connection, transaction, "SELECT uuid FROM accounts WHERE uuid=@login ORDER BY id LIMIT 1", ("@login", login)))
            if (await byName.ExecuteScalarAsync() is string name) return name;
        if (!login.Contains('@')) return null;
        await using var byEmail = Command(connection, transaction, "SELECT uuid FROM accounts WHERE email=@login AND guest=FALSE LIMIT 2", ("@login", login));
        await using var reader = await byEmail.ExecuteReaderAsync();
        string? found = null; int count = 0;
        while (await reader.ReadAsync()) { found = reader.GetString(0); count++; }
        return count == 1 ? found : null;
    }

    public async Task<SessionTokens?> Login(string login, string password)
    {
        string username, storedHash;
        int accountId;
        bool usable;
        await using (var connection = await database.Open())
        {
            username = await AccountName(connection, login) ?? login;
            MySqlTransaction none = null!;
            await using var command = Command(connection, none,
                "SELECT id,password,banned,guest,rank FROM accounts WHERE uuid=@username ORDER BY id LIMIT 1", ("@username", username));
            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                hasher.VerifyHashedPassword("", dummyHash, password);
                return null;
            }
            accountId = reader.GetInt32(0);
            storedHash = reader.GetString(1);
            usable = !reader.GetBoolean(2) && !reader.GetBoolean(3) && reader.GetInt32(4) is >= 0 and <= 7;
        }
        var verdict = Check(storedHash, username, password);
        if (verdict == PasswordVerificationResult.Failed || !usable) return null;
        string? upgraded = verdict == PasswordVerificationResult.SuccessRehashNeeded ? hasher.HashPassword(username, password) : null;

        await using var locked = await database.Open();
        await using var transaction = await locked.BeginTransactionAsync();
        await using (var command = Command(locked, transaction,
            "SELECT password,banned,guest,rank FROM accounts WHERE id=@account FOR UPDATE", ("@account", accountId)))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync() || reader.GetString(0) != storedHash
                || reader.GetBoolean(1) || reader.GetBoolean(2) || reader.GetInt32(3) is < 0 or > 7)
                return null;
        }
        if (upgraded != null)
        {
            storedHash = upgraded;
            await using var command = Command(locked, transaction,
                "UPDATE accounts SET password=@hash WHERE id=@account", ("@hash", storedHash), ("@account", accountId));
            await command.ExecuteNonQueryAsync();
        }
        var stamp = Hash(storedHash);
        await using (var command = Command(locked, transaction,
            "DELETE FROM platform_credentials WHERE account_id=@account", ("@account", accountId)))
            await command.ExecuteNonQueryAsync();
        var family = Guid.NewGuid().ToString("N");
        await using (var command = Command(locked, transaction,
            "INSERT INTO platform_session_families(id,account_id,credential_stamp,created_at) VALUES(@id,@account,@stamp,UTC_TIMESTAMP(6))",
            ("@id", family), ("@account", accountId), ("@stamp", stamp)))
            await command.ExecuteNonQueryAsync();
        var tokens = await Issue(locked, transaction, family);
        await transaction.CommitAsync();
        return tokens;
    }

    private PasswordVerificationResult Check(string stored, string username, string password)
    {
        return PasswordHash.IsModern(stored) ? hasher.VerifyHashedPassword(username, stored, password) : PasswordVerificationResult.Failed;
    }

    private bool Verify(string stored, string username, string password) => Check(stored, username, password) != PasswordVerificationResult.Failed;

    public async Task<bool> ChangePassword(string login, string currentPassword, string newPassword)
    {
        if (!PasswordHash.Acceptable(newPassword)) return false;
        await using var connection = await database.Open();
        var username = await AccountName(connection, login) ?? login;
        await using var transaction = await connection.BeginTransactionAsync();
        int id;
        await using (var command = Command(connection, transaction,
            "SELECT id,password,banned,guest,rank FROM accounts WHERE uuid=@username ORDER BY id LIMIT 1 FOR UPDATE", ("@username", username)))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync())
            {
                hasher.VerifyHashedPassword("", dummyHash, currentPassword);
                return false;
            }
            id = reader.GetInt32(0);
            bool matches = Verify(reader.GetString(1), username, currentPassword);
            if (reader.GetBoolean(2) || reader.GetBoolean(3) || reader.GetInt32(4) is < 0 or > 7 || !matches) return false;
        }
        await using (var command = Command(connection, transaction,
            "UPDATE accounts SET password=@hash WHERE id=@id", ("@hash", hasher.HashPassword(username, newPassword)), ("@id", id)))
            await command.ExecuteNonQueryAsync();
        await using (var command = Command(connection, transaction,
            "DELETE FROM platform_credentials WHERE account_id=@id", ("@id", id)))
            await command.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
        return true;
    }

    internal static async Task<SessionTokens> Issue(MySqlConnection connection, MySqlTransaction transaction, string family)
    {
        var tokens = new SessionTokens(Secret(), Secret(), DateTime.UtcNow.AddMinutes(10), DateTime.UtcNow.AddDays(7));
        await using var command = Command(connection, transaction,
            "INSERT INTO platform_sessions(id,family_id,access_hash,refresh_hash,access_expires,refresh_expires) VALUES(@id,@family,@access,@refresh,@ae,@re)",
            ("@id", Guid.NewGuid().ToString("N")), ("@family", family), ("@access", Hash(tokens.AccessToken)),
            ("@refresh", Hash(tokens.RefreshToken)), ("@ae", tokens.AccessExpires), ("@re", tokens.RefreshExpires));
        await command.ExecuteNonQueryAsync();
        return tokens;
    }

    public async Task<SessionTokens?> Refresh(string? token)
    {
        if (!ValidToken(token)) return null;
        await using var connection = await database.Open();
        await using var transaction = await connection.BeginTransactionAsync();
        string? family;
        await using (var command = Command(connection, transaction,
            "SELECT family_id FROM platform_sessions WHERE refresh_hash=@hash", ("@hash", Hash(token!))))
            family = (string?)await command.ExecuteScalarAsync();
        if (family == null) return null;

        await using (var command = Command(connection, transaction,
            "SELECT id FROM platform_session_families WHERE id=@family AND revoked=FALSE FOR UPDATE", ("@family", family)))
            if (await command.ExecuteScalarAsync() == null) return null;
        bool consumed;
        bool expired;
        await using (var command = Command(connection, transaction,
            "SELECT consumed,refresh_expires<=UTC_TIMESTAMP(6) FROM platform_sessions WHERE refresh_hash=@hash FOR UPDATE", ("@hash", Hash(token!))))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync()) return null;
            consumed = reader.GetBoolean(0);
            expired = reader.GetBoolean(1);
        }
        if (consumed || expired || !await FamilyAllowed(connection, transaction, family))
        {
            await Revoke(connection, transaction, family);
            await transaction.CommitAsync();
            return null;
        }
        await using (var command = Command(connection, transaction,
            "UPDATE platform_sessions SET consumed=TRUE WHERE refresh_hash=@hash", ("@hash", Hash(token!))))
            await command.ExecuteNonQueryAsync();
        var tokens = await Issue(connection, transaction, family);
        await transaction.CommitAsync();
        return tokens;
    }

    private static async Task<bool> FamilyAllowed(MySqlConnection connection, MySqlTransaction transaction, string family)
    {
        await using var command = Command(connection, transaction,
            "SELECT f.id FROM platform_session_families f JOIN accounts a ON a.id=f.account_id " +
            "WHERE f.id=@family AND f.revoked=FALSE AND a.banned=FALSE AND a.guest=FALSE AND a.rank BETWEEN 0 AND 7 " +
            "AND BINARY f.credential_stamp=BINARY SHA2(a.password,256)", ("@family", family));
        return await command.ExecuteScalarAsync() != null;
    }

    private static async Task Revoke(MySqlConnection connection, MySqlTransaction transaction, string family)
    {
        await using var command = Command(connection, transaction,
            "UPDATE platform_session_families SET revoked=TRUE WHERE id=@family", ("@family", family));
        await command.ExecuteNonQueryAsync();
    }

    public async Task<SessionAccount?> Authenticate(string? token, bool logout = false)
    {
        if (!ValidToken(token)) return null;
        await using var connection = await database.Open();
        await using var transaction = await connection.BeginTransactionAsync();
        SessionAccount account;
        string family;
        await using (var command = Command(connection, transaction,
            "SELECT a.id,a.name,a.namechosen,a.rank,a.uuid,f.id FROM platform_sessions s " +
            "JOIN platform_session_families f ON f.id=s.family_id JOIN accounts a ON a.id=f.account_id " +
            "WHERE s.access_hash=@hash AND s.access_expires>UTC_TIMESTAMP(6) AND s.consumed=FALSE AND f.revoked=FALSE " +
            "AND a.banned=FALSE AND a.guest=FALSE AND a.rank BETWEEN 0 AND 7 AND BINARY f.credential_stamp=BINARY SHA2(a.password,256)", ("@hash", Hash(token!))))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync()) return null;
            account = new SessionAccount(reader.GetInt32(0), reader.GetString(1), reader.GetBoolean(2), reader.GetInt32(3), reader.GetString(4));
            family = reader.GetString(5);
        }
        if (logout) await Revoke(connection, transaction, family);
        await transaction.CommitAsync();
        return account;
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
