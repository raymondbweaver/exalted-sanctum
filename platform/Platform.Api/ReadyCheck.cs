namespace ExaltedSanctum.Platform;

public sealed class ReadyCheck(PlatformDatabase database, IServiceProvider services, ILogger<ReadyCheck> log)
{
    public sealed record Answer(bool Ready, string Status, string? Detail);

    private static readonly TimeSpan Keep = TimeSpan.FromSeconds(3);
    private readonly SemaphoreSlim gate = new(1, 1);
    private (Answer Answer, DateTime At)? last;
    private string? logged;

    public static bool Admits(System.Net.IPAddress? caller) => caller != null && ExaltedSanctum.Protocol.PrivateNetwork.IsPrivate(caller);

    public async Task<Answer> Ready()
    {
        await gate.WaitAsync();
        try
        {
            if (last is { } kept && DateTime.UtcNow - kept.At < Keep) return kept.Answer;
            var answer = await Check();
            last = (answer, DateTime.UtcNow);
            var said = answer.Status + " " + answer.Detail;
            if (said != logged)
            {
                if (answer.Ready) { if (logged != null) log.LogInformation("Ready again"); }
                else log.LogError("Not ready ({Status}): {Detail}", answer.Status, answer.Detail);
                logged = said;
            }
            return answer;
        }
        finally { gate.Release(); }
    }

    private async Task<Answer> Check()
    {
        try { services.GetRequiredService<IAccountMail>(); }
        catch (Exception error) { return new Answer(false, "mail_unavailable", Describe(error)); }
        try { return await Query() ? new Answer(true, "ready", null) : new Answer(false, "migration_required", "the platform's tables or triggers are missing"); }
        catch (Exception error) { return new Answer(false, "database_unavailable", Describe(error)); }
    }

    private static string Describe(Exception error) =>
        error is IOException or UnauthorizedAccessException or InvalidOperationException ? error.GetType().Name + ": " + error.Message : error.GetType().Name;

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
// Last modified by raymond at 11:41 AM EST December 8th, 2026
