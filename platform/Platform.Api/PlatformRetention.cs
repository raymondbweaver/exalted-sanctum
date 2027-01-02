using MySqlConnector;

namespace ExaltedSanctum.Platform;

public sealed class PlatformRetention(PlatformDatabase database, ILogger<PlatformRetention> logger) : BackgroundService
{
    public static readonly TimeSpan Keep = TimeSpan.FromDays(1), KeepAdminSessions = TimeSpan.FromDays(90);
    private static readonly TimeSpan Every = TimeSpan.FromHours(1);
    private const int Batch = 1000;
    private const int MaxBatches = 100;

    public sealed record Deleted(int Tickets, int Sessions, int Families, int Actions);

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        try { await Task.Delay(TimeSpan.FromMinutes(1), stopping); } catch (OperationCanceledException) { return; }
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                var deleted = await RunOnce(DateTime.UtcNow, stopping);
                if (deleted.Tickets + deleted.Sessions + deleted.Families + deleted.Actions > 0)
                    logger.LogInformation("Retention: deleted {Tickets} tickets, {Sessions} sessions, {Families} session families, {Actions} mail tokens", deleted.Tickets, deleted.Sessions, deleted.Families, deleted.Actions);
            }
            catch (OperationCanceledException) { return; }
            catch (Exception error) { logger.LogWarning("Retention run failed ({ErrorType})", error.GetType().Name); }
            try { await Task.Delay(Every, stopping); } catch (OperationCanceledException) { return; }
        }
    }

    public async Task<Deleted> RunOnce(DateTime now, CancellationToken cancellation = default)
    {
        var cut = now - Keep;
        await using var connection = await database.Open(cancellation);
        var tickets = await Sweep(connection, "DELETE FROM platform_admission_tickets WHERE expires_at<@cut LIMIT " + Batch, cut, cancellation);
        var sessions = await Sweep(connection,
            "DELETE FROM platform_sessions WHERE refresh_expires<@cut AND NOT EXISTS (SELECT 1 FROM platform_admission_tickets t WHERE t.session_id=platform_sessions.id) LIMIT " + Batch, cut, cancellation);
        var families = await Sweep(connection,
            "DELETE FROM platform_session_families WHERE created_at<@cut AND NOT EXISTS (SELECT 1 FROM platform_sessions s WHERE s.family_id=platform_session_families.id) LIMIT " + Batch, cut, cancellation);
        var actions = await Sweep(connection, "DELETE FROM platform_account_actions WHERE expires_at<@cut LIMIT " + Batch, cut, cancellation);
        await Sweep(connection, "DELETE FROM admin_sessions WHERE created_at<@cut LIMIT " + Batch, now - KeepAdminSessions, cancellation);
        return new Deleted(tickets, sessions, families, actions);
    }

    private static async Task<int> Sweep(MySqlConnection connection, string sql, DateTime cut, CancellationToken cancellation)
    {
        int total = 0;
        for (int batch = 0; batch < MaxBatches; batch++)
        {
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@cut", cut);
            int deleted = await command.ExecuteNonQueryAsync(cancellation);
            total += deleted;
            if (deleted < Batch) break;
        }
        return total;
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
