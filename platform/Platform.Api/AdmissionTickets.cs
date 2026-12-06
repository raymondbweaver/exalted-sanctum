using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace ExaltedSanctum.Platform;

public sealed record TicketRequest(string? ProtocolVersion, int GameId = -2);
public sealed record RedeemLaunchRequest(string? Ticket, string? ProtocolVersion);
public sealed record AdmissionTicket(string Ticket, DateTime ExpiresAt);

public sealed class AdmissionTickets(PlatformDatabase database)
{
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    private static bool Valid(string? token) => token is { Length: 64 } && token.All(Uri.IsHexDigit);

    public async Task<AdmissionTicket?> Issue(string? accessToken, string purpose, string protocol, int world)
    {
        if (!Valid(accessToken) || purpose is not ("world" or "launch")) return null;
        await using var connection = await database.Open();
        await using var transaction = await connection.BeginTransactionAsync();
        string? session;
        await using (var command = new MySqlCommand(
            "SELECT s.id FROM platform_sessions s JOIN platform_session_families f ON f.id=s.family_id JOIN accounts a ON a.id=f.account_id " +
            "WHERE s.access_hash=@hash AND s.access_expires>UTC_TIMESTAMP(6) AND s.consumed=FALSE AND f.revoked=FALSE " +
            "AND a.banned=FALSE AND a.guest=FALSE AND a.rank BETWEEN 0 AND 7 AND BINARY f.credential_stamp=BINARY SHA2(a.password,256) FOR UPDATE", connection, transaction))
        {
            command.Parameters.AddWithValue("@hash", Hash(accessToken!));
            session = (string?)await command.ExecuteScalarAsync();
        }
        if (session == null) return null;
        var ticket = new AdmissionTicket(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), DateTime.UtcNow.AddSeconds(30));
        await using (var command = new MySqlCommand(
            "INSERT INTO platform_admission_tickets(token_hash,session_id,purpose,protocol_version,world_id,expires_at) VALUES(@hash,@session,@purpose,@protocol,@world,@expires)", connection, transaction))
        {
            command.Parameters.AddWithValue("@hash", Hash(ticket.Ticket));
            command.Parameters.AddWithValue("@session", session);
            command.Parameters.AddWithValue("@purpose", purpose);
            command.Parameters.AddWithValue("@protocol", protocol);
            command.Parameters.AddWithValue("@world", world);
            command.Parameters.AddWithValue("@expires", ticket.ExpiresAt);
            await command.ExecuteNonQueryAsync();
        }
        await transaction.CommitAsync();
        return ticket;
    }

    public async Task<SessionTokens?> RedeemLaunch(string? ticket, string protocol)
    {
        if (!Valid(ticket)) return null;
        await using var connection = await database.Open();
        await using var transaction = await connection.BeginTransactionAsync();
        string? family;
        await using (var command = new MySqlCommand(
            "SELECT f.id FROM platform_admission_tickets t JOIN platform_sessions s ON s.id=t.session_id " +
            "JOIN platform_session_families f ON f.id=s.family_id JOIN accounts a ON a.id=f.account_id " +
            "WHERE t.token_hash=@hash AND t.purpose='launch' AND t.protocol_version=@protocol AND t.consumed=FALSE AND t.expires_at>UTC_TIMESTAMP(6) " +
            "AND s.consumed=FALSE AND s.access_expires>UTC_TIMESTAMP(6) AND f.revoked=FALSE " +
            "AND a.banned=FALSE AND a.guest=FALSE AND a.rank BETWEEN 0 AND 7 AND BINARY f.credential_stamp=BINARY SHA2(a.password,256) FOR UPDATE", connection, transaction))
        {
            command.Parameters.AddWithValue("@hash", Hash(ticket!));
            command.Parameters.AddWithValue("@protocol", protocol);
            family = (string?)await command.ExecuteScalarAsync();
        }
        if (family == null) return null;
        await using (var command = new MySqlCommand("UPDATE platform_admission_tickets SET consumed=TRUE WHERE token_hash=@hash", connection, transaction))
        {
            command.Parameters.AddWithValue("@hash", Hash(ticket!));
            await command.ExecuteNonQueryAsync();
        }
        var tokens = await AccountSessions.Issue(connection, transaction, family);
        await transaction.CommitAsync();
        return tokens;
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
