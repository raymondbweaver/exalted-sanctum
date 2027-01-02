using MySqlConnector;

namespace ExaltedSanctum.Platform;

public sealed class PlatformDatabase
{
    private readonly string connectionString;

    public string Host { get; }
    public int Port { get; }

    public PlatformDatabase(string configPath)
    {
        var line = Lines(configPath).FirstOrDefault(value => value.StartsWith("conn:", StringComparison.Ordinal));
        if (line == null) throw new InvalidOperationException("The server config has no database connection.");
        var settings = new MySqlConnectionStringBuilder(line.Substring(5).Trim())
        {
            MaximumPoolSize = 20,
            ConnectionTimeout = 5,
            DefaultCommandTimeout = 10
        };
        connectionString = settings.ConnectionString;
        (Host, Port) = (settings.Server, (int)settings.Port);
    }

    public static string? ConfigValue(string configPath, string key)
    {
        var line = Lines(configPath).FirstOrDefault(value => value.StartsWith(key + ":", StringComparison.Ordinal));
        return line?.Substring(key.Length + 1).Trim();
    }

    private static List<string> Lines(string configPath)
    {
        try
        {
            using var reader = new StreamReader(new FileStream(configPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            var lines = new List<string>();
            while (reader.ReadLine() is { } line) lines.Add(line);
            return lines;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException("The server config " + configPath + " cannot be read (" + error.GetType().Name + ": " + error.Message + ").", error);
        }
    }

    public async Task<MySqlConnection> Open(CancellationToken cancellation = default)
    {
        var connection = new MySqlConnection(connectionString);
        try { await connection.OpenAsync(cancellation); return connection; }
        catch { await connection.DisposeAsync(); throw; }
    }

    public async Task Migrate(string schemaPath)
    {
        await using var connection = await Open();
        foreach (var statement in (await File.ReadAllTextAsync(schemaPath)).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            await using var command = new MySqlCommand(statement, connection);
            await command.ExecuteNonQueryAsync();
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
