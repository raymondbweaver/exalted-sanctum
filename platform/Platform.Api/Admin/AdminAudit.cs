using MySqlConnector;

namespace ExaltedSanctum.Platform.Admin;

public sealed record AdminCaller(int? Id, string Name, string Address);

public sealed class AdminAudit(PlatformDatabase database)
{
    public const int MaxDetail = 1000, MaxResult = 500;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> lastWritten = new();

    public async Task<long> Write(AdminCaller by, string action, string detail, string result, long? about = null)
    {
        await using var connection = await database.Open();
        await using var command = new MySqlCommand(
            "INSERT INTO admin_audit(at,admin_id,admin_name,address,action,detail,result,about_id) VALUES(UTC_TIMESTAMP(6),@id,@name,@address,@action,@detail,@result,@about)", connection);
        command.Parameters.AddWithValue("@id", (object?)by.Id ?? DBNull.Value);
        command.Parameters.AddWithValue("@name", Plain(by.Name, 64));
        command.Parameters.AddWithValue("@address", Plain(by.Address, 64));
        command.Parameters.AddWithValue("@action", Plain(action, 48));
        command.Parameters.AddWithValue("@detail", Plain(detail, MaxDetail));
        command.Parameters.AddWithValue("@result", Plain(result, MaxResult));
        command.Parameters.AddWithValue("@about", (object?)about ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
        return command.LastInsertedId;
    }

    public async Task WriteAtMostOnceAMinute(AdminCaller by, string action, string detail, string result)
    {
        var key = by.Id + "|" + by.Address + "|" + action + "|" + result;
        long now = Environment.TickCount64;
        if (lastWritten.TryGetValue(key, out var last) && now - last < 60000) return;
        if (lastWritten.Count > 1000) lastWritten.Clear();
        lastWritten[key] = now;
        await Write(by, action, detail, result);
    }

    public static string Plain(string? text, int max)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var clean = new string(text.Select(c => char.IsControl(c) || c is '\u2028' or '\u2029' ? ' ' : c).ToArray());
        if (clean.Length <= max) return clean;
        int cut = max - 3;
        if (char.IsHighSurrogate(clean[cut - 1])) cut--;
        return clean[..cut] + "...";
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
