using MySqlConnector;
using ExaltedSanctum.Authentication;

namespace ExaltedSanctum.Platform;

public sealed class CredentialMigration(PlatformDatabase database)
{
    public async Task<(int Upgraded, int Remaining)> PromoteKnownHashes(int? accountId = null)
    {
        await using var connection = await database.Open();
        await using var transaction = await connection.BeginTransactionAsync();
        var candidates = new List<(int Id, string Hash)>();
        await using (var command = new MySqlCommand(
            "SELECT a.id,a.password,c.password_hash FROM accounts a JOIN platform_credentials c ON c.account_id=a.id " +
            "WHERE BINARY c.credential_stamp=BINARY SHA2(a.password,256) AND (@id IS NULL OR a.id=@id) FOR UPDATE", connection, transaction))
        {
            command.Parameters.AddWithValue("@id", (object?)accountId ?? DBNull.Value);
            await using (var reader = await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                    if (PasswordHash.IsLegacy(reader.GetString(1)) && PasswordHash.IsModern(reader.GetString(2)))
                        candidates.Add((reader.GetInt32(0), reader.GetString(2)));
            }
        }
        foreach (var candidate in candidates)
        {
            await using var command = new MySqlCommand("UPDATE accounts SET password=@hash WHERE id=@id", connection, transaction);
            command.Parameters.AddWithValue("@hash", candidate.Hash);
            command.Parameters.AddWithValue("@id", candidate.Id);
            await command.ExecuteNonQueryAsync();
        }
        await using (var command = new MySqlCommand(
            "DELETE c FROM platform_credentials c JOIN accounts a ON a.id=c.account_id WHERE BINARY a.password=BINARY c.password_hash AND (@id IS NULL OR a.id=@id)", connection, transaction))
        {
            command.Parameters.AddWithValue("@id", (object?)accountId ?? DBNull.Value);
            await command.ExecuteNonQueryAsync();
        }
        int remaining;
        await using (var command = new MySqlCommand("SELECT COUNT(*) FROM accounts WHERE password REGEXP '^[0-9a-fA-F]{40}$'", connection, transaction))
            remaining = Convert.ToInt32(await command.ExecuteScalarAsync());
        await transaction.CommitAsync();
        return (candidates.Count, remaining);
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
