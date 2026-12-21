using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MySqlConnector;
using ExaltedSanctum.Authentication;

namespace ExaltedSanctum.Platform;

public sealed record RecoveryRequest(string? Username, string? Email);
public sealed record VerificationRequest(string? Email, string? CurrentPassword);
public sealed record ResetRequest(string? Token, string? NewPassword);
public sealed record ActionTokenRequest(string? Token);
public sealed record AccountProfile(string Username, string Email, bool EmailVerified, string? PendingEmail, int VerificationRetryAfterSeconds);
public enum VerificationResult { Accepted, Unauthorized, InvalidEmail, CurrentPasswordRequired, TooManyAttempts }

public sealed class AccountRecovery(PlatformDatabase database, IAccountMail mail, ILogger<AccountRecovery>? log = null, LoginThrottle? throttle = null)
{
    private const int AddressCooldownSeconds = 600;
    private const int AddressHourlyCap = 6;
    private readonly PasswordHasher<string> hasher = new(Options.Create(new PasswordHasherOptions { IterationCount = PasswordHash.Iterations }));
    private readonly AccountSessions sessions = new(database);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static bool TokenValid(string? token) => token is { Length: 64 } && token.All(Uri.IsHexDigit);
    private static string? Email(string? input)
    {
        if (string.IsNullOrWhiteSpace(input) || input.Trim().Length > 128) return null;
        try
        {
            var parsed = new MailAddress(input.Trim());
            return parsed.Address == input.Trim() && parsed.Host.Contains('.') ? parsed.Address.ToLowerInvariant() : null;
        }
        catch (FormatException) { return null; }
    }

    private static MySqlCommand Command(MySqlConnection connection, MySqlTransaction transaction, string sql, params (string, object)[] parameters)
    {
        var command = new MySqlCommand(sql, connection, transaction);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        return command;
    }

    public async Task<AccountProfile?> Profile(string? accessToken)
    {
        var account = await sessions.Authenticate(accessToken);
        if (account == null) return null;
        await using var connection = await database.Open();
        await using var command = new MySqlCommand("SELECT a.uuid,a.email,a.verified, IF(t.consumed=FALSE AND t.expires_at>UTC_TIMESTAMP(6),t.email_target,NULL), GREATEST(0," + AddressCooldownSeconds + "-TIMESTAMPDIFF(SECOND,t.created_at,UTC_TIMESTAMP(6))) FROM accounts a LEFT JOIN platform_account_actions t ON t.token_hash=(SELECT token_hash FROM platform_account_actions WHERE account_id=a.id AND purpose='verify' ORDER BY created_at DESC LIMIT 1) WHERE a.id=@id", connection);
        command.Parameters.AddWithValue("@id", account.AccountId);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? new AccountProfile(reader.GetString(0), reader.GetString(1), reader.GetBoolean(2), reader.IsDBNull(3) ? null : reader.GetString(3), reader.IsDBNull(4) ? 0 : reader.GetInt32(4)) : null;
    }

    public async Task RequestReset(string? username, string? email)
    {
        var work = IssueReset(username, email);
        if (await Task.WhenAny(work, Task.Delay(200)) == work) { await work; return; }
        _ = work.ContinueWith(failed => log?.LogWarning("Late recovery mail failed ({ErrorType})", failed.Exception!.GetBaseException().GetType().Name),
            TaskContinuationOptions.OnlyOnFaulted);
    }

    private async Task IssueReset(string? username, string? email)
    {
        var address = Email(email);
        if (string.IsNullOrWhiteSpace(username) || username.Length > 21 || address == null) return;
        await using var connection = await database.Open();
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        int id;
        string current, password;
        await using (var command = Command(connection, transaction,
            "SELECT id,email,password FROM accounts WHERE uuid=@username AND email=@email AND verified=TRUE AND banned=FALSE AND guest=FALSE AND rank BETWEEN 0 AND 7 ORDER BY id LIMIT 1 FOR UPDATE",
            ("@username", username), ("@email", address)))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync()) return;
            id = reader.GetInt32(0); current = reader.GetString(1); password = reader.GetString(2);
        }
        await Issue(connection, transaction, id, "reset", current, current, password);
        await transaction.CommitAsync();
    }

    public async Task<VerificationResult> RequestVerification(string? accessToken, string? email, string? currentPassword)
    {
        var target = Email(email);
        if (target == null) return VerificationResult.InvalidEmail;
        if (!TokenValid(accessToken)) return VerificationResult.Unauthorized;
        await using var connection = await database.Open();
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        int id;
        string current, password, username;
        bool verified;
        await using (var command = Command(connection, transaction,
            "SELECT a.id,a.email,a.password,a.verified,a.uuid FROM platform_sessions s JOIN platform_session_families f ON f.id=s.family_id JOIN accounts a ON a.id=f.account_id " +
            "WHERE s.access_hash=@hash AND s.consumed=FALSE AND s.access_expires>UTC_TIMESTAMP(6) AND f.revoked=FALSE " +
            "AND a.banned=FALSE AND a.guest=FALSE AND a.rank BETWEEN 0 AND 7 AND BINARY f.credential_stamp=BINARY SHA2(a.password,256) FOR UPDATE", ("@hash", Hash(accessToken!))))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync()) return VerificationResult.Unauthorized;
            id = reader.GetInt32(0); current = reader.GetString(1); password = reader.GetString(2); verified = reader.GetBoolean(3); username = reader.GetString(4);
        }
        var changing = !string.Equals(current, target, StringComparison.OrdinalIgnoreCase);
        if (changing)
        {
            var key = AccountSessions.ThrottleKey(username);
            if (throttle != null && throttle.Wait(key) > TimeSpan.Zero) return VerificationResult.TooManyAttempts;
            if (string.IsNullOrEmpty(currentPassword)) return VerificationResult.CurrentPasswordRequired;
            if (!PasswordHash.Verify(password, currentPassword))
            {
                throttle?.Miss(key);
                return VerificationResult.CurrentPasswordRequired;
            }
            throttle?.Success(key);
        }
        if (!changing && verified) return VerificationResult.Accepted;
        await Issue(connection, transaction, id, "verify", current, target, password);
        await transaction.CommitAsync();
        return VerificationResult.Accepted;
    }

    private async Task Issue(MySqlConnection connection, MySqlTransaction transaction, int account, string purpose, string current, string target, string password)
    {
        await using (var cooldown = Command(connection, transaction,
            "SELECT token_hash FROM platform_account_actions WHERE account_id=@id AND purpose=@purpose AND created_at>UTC_TIMESTAMP(6)-INTERVAL 60 SECOND LIMIT 1",
            ("@id", account), ("@purpose", purpose)))
            if (await cooldown.ExecuteScalarAsync() != null) return;
        await using (var flood = Command(connection, transaction,
            "SELECT token_hash FROM platform_account_actions WHERE account_id=@id AND email_target=@target AND BINARY email_target=BINARY @target AND purpose=@purpose AND created_at>UTC_TIMESTAMP(6)-INTERVAL " + AddressCooldownSeconds + " SECOND LIMIT 1",
            ("@id", account), ("@target", target), ("@purpose", purpose)))
            if (await flood.ExecuteScalarAsync() != null) return;
        int mailed;
        await using (var hourly = Command(connection, transaction,
            "SELECT COUNT(*) FROM platform_account_actions WHERE email_target=@target AND BINARY email_target=BINARY @target AND purpose=@purpose AND created_at>UTC_TIMESTAMP(6)-INTERVAL 1 HOUR",
            ("@target", target), ("@purpose", purpose)))
            mailed = Convert.ToInt32(await hourly.ExecuteScalarAsync());
        if (mailed >= AddressHourlyCap)
        {
            await using var oldest = Command(connection, transaction,
                "SELECT id FROM accounts WHERE emailKey=@target AND email<>'' AND guest=FALSE ORDER BY id LIMIT 1", ("@target", target.ToLowerInvariant()));
            if (!Equals(await oldest.ExecuteScalarAsync(), account)) return;
        }
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expires = purpose == "reset" ? DateTime.UtcNow.AddMinutes(15) : DateTime.UtcNow.AddHours(24);
        await using (var consume = Command(connection, transaction,
            "UPDATE platform_account_actions SET consumed=TRUE WHERE account_id=@id AND purpose=@purpose", ("@id", account), ("@purpose", purpose)))
            await consume.ExecuteNonQueryAsync();
        await using (var insert = Command(connection, transaction,
            "INSERT INTO platform_account_actions(token_hash,account_id,purpose,email_current,email_target,credential_stamp,created_at,expires_at) " +
            "VALUES(@hash,@id,@purpose,@current,@target,@stamp,UTC_TIMESTAMP(6),@expires)",
            ("@hash", Hash(token)), ("@id", account), ("@purpose", purpose), ("@current", current), ("@target", target), ("@stamp", Hash(password)), ("@expires", expires)))
            await insert.ExecuteNonQueryAsync();
        string username;
        await using (var owner = Command(connection, transaction,"SELECT uuid FROM accounts WHERE id=@id",("@id",account)))
            username = (string)(await owner.ExecuteScalarAsync())!;
        await mail.Deliver(target, purpose, token, expires, username);
    }

    public Task<bool> Reset(string? token, string? password) => Redeem(token, "reset", password);
    public Task<bool> VerifyEmail(string? token) => Redeem(token, "verify", null);

    private async Task<bool> Redeem(string? token, string purpose, string? password)
    {
        if (!TokenValid(token) || (purpose == "reset" && !PasswordHash.Acceptable(password!))) return false;
        for (int attempt = 0; ; attempt++)
        {
            try { return await RedeemOnce(token!, purpose, password); }
            catch (MySqlException error) when (attempt < 2 && (error.Number == 1020 || error.Number == 1213))
            {
                await Task.Delay(20 * (attempt + 1));
            }
        }
    }

    private async Task<bool> RedeemOnce(string token, string purpose, string? password)
    {
        await using var connection = await database.Open();
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        int id;
        string target;
        await using (var find = Command(connection, transaction, "SELECT account_id FROM platform_account_actions WHERE token_hash=@hash", ("@hash", Hash(token!))))
        {
            var found = await find.ExecuteScalarAsync();
            if (found == null) return false;
            id = Convert.ToInt32(found);
        }
        await using (var owner = Command(connection, transaction, "SELECT id FROM accounts WHERE id=@id FOR UPDATE", ("@id", id)))
            if (await owner.ExecuteScalarAsync() == null) return false;
        await using (var command = Command(connection, transaction,
            "SELECT a.id,t.email_target FROM platform_account_actions t JOIN accounts a ON a.id=t.account_id " +
            "WHERE t.token_hash=@hash AND t.purpose=@purpose AND t.consumed=FALSE AND t.expires_at>UTC_TIMESTAMP(6) " +
            "AND a.banned=FALSE AND a.guest=FALSE AND a.rank BETWEEN 0 AND 7 " +
            "AND BINARY t.credential_stamp=BINARY SHA2(a.password,256) AND BINARY a.email=BINARY t.email_current " +
            "AND (@purpose<>'reset' OR a.verified=TRUE) FOR UPDATE", ("@hash", Hash(token!)), ("@purpose", purpose)))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync()) return false;
            id = reader.GetInt32(0); target = reader.GetString(1);
        }
        if (purpose == "reset")
        {
            await using var update = Command(connection, transaction, "UPDATE accounts SET password=@hash WHERE id=@id", ("@hash", hasher.HashPassword("", password!)), ("@id", id));
            await update.ExecuteNonQueryAsync();
            await using var clear = Command(connection, transaction, "DELETE FROM platform_credentials WHERE account_id=@id", ("@id", id));
            await clear.ExecuteNonQueryAsync();
        }
        else
        {
            await using var update = Command(connection, transaction, "UPDATE accounts SET email=@email,verified=TRUE WHERE id=@id", ("@email", target), ("@id", id));
            await update.ExecuteNonQueryAsync();
            await using var revoke = Command(connection, transaction, "UPDATE platform_session_families SET revoked=TRUE WHERE account_id=@id", ("@id", id));
            await revoke.ExecuteNonQueryAsync();
            await using var supersede = Command(connection, transaction,
                "UPDATE accounts SET email='' WHERE emailKey=@email AND verified=FALSE AND id<>@id", ("@email", target), ("@id", id));
            await supersede.ExecuteNonQueryAsync();
            await using var others = Command(connection, transaction,
                "UPDATE platform_account_actions SET consumed=TRUE WHERE email_target=@email AND BINARY email_target=BINARY @email AND purpose='verify' AND account_id<>@id AND consumed=FALSE",
                ("@email", target), ("@id", id));
            await others.ExecuteNonQueryAsync();
        }
        await using (var consume = Command(connection, transaction, "UPDATE platform_account_actions SET consumed=TRUE WHERE account_id=@id", ("@id", id)))
            await consume.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
        return true;
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
