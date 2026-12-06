namespace ExaltedSanctum.Platform;

public sealed class ReadyCheck(PlatformDatabase database)
{
    private static readonly TimeSpan Keep = TimeSpan.FromSeconds(3);
    private readonly SemaphoreSlim gate = new(1, 1);
    private (bool Ready, DateTime At)? last;

    public static bool Admits(System.Net.IPAddress? caller) => caller != null && ExaltedSanctum.Protocol.PrivateNetwork.IsPrivate(caller);

    public async Task<bool> Ready()
    {
        await gate.WaitAsync();
        try
        {
            if (last is { } kept && DateTime.UtcNow - kept.At < Keep) return kept.Ready;
            last = (await Query(), DateTime.UtcNow);
            return last.Value.Ready;
        }
        finally { gate.Release(); }
    }

    private async Task<bool> Query()
    {
        await using var connection = await database.Open();
        await using var command = new MySqlConnector.MySqlCommand(
            "SELECT c.account_id,f.id,s.id,t.token_hash,r.token_hash,d.character_id FROM platform_credentials c,platform_session_families f,platform_sessions s,platform_admission_tickets t,platform_account_actions r,character_deletions d LIMIT 0", connection);
        await command.ExecuteScalarAsync();
        command.CommandText = "SELECT activeCharacterId FROM accounts LIMIT 0";
        await command.ExecuteScalarAsync();
        command.CommandText = "SELECT COUNT(*) FROM information_schema.triggers WHERE trigger_schema=DATABASE() AND trigger_name IN ('platform_revoke_credentials','platform_revoke_account_actions')";
        return Convert.ToInt32(await command.ExecuteScalarAsync()) == 2;
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
