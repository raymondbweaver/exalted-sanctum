using System.Security.Cryptography;
using MySqlConnector;

namespace ExaltedSanctum.Platform.Admin;

public static class AdminEnrol
{
    private static readonly AdminCaller Console_ = new(null, "server console", "this PC");

    public static async Task<int> Run(string verb, string? name, PlatformDatabase database, string keyPath)
    {
        try
        {
            if (verb == "--admin-list") return await List(database);
            if (string.IsNullOrWhiteSpace(name)) { Console.Error.WriteLine("Name the account: " + verb + " <account name>"); return 1; }
            var found = await Find(database, name.Trim());
            if (found == null) return 1;
            var (id, account, rank) = found.Value;
            var audit = new AdminAudit(database);
            if (verb == "--admin-remove")
            {
                await Execute(database, "DELETE FROM admin_totp WHERE account_id=@id", ("@id", id));
                await EndSessions(database, id, "the authenticator was removed");
                await audit.Write(Console_, "authenticator removed", account, "ok");
                Console.WriteLine("The authenticator of " + account + " is removed; it cannot open the admin area until it is enrolled again.");
                return 0;
            }
            if (rank != 7)
            {
                Console.Error.WriteLine(account + " is rank " + rank + ". Only a rank 7 account can be enrolled.");
                await audit.Write(Console_, "authenticator enrolled", account, "refused: rank " + rank);
                return 1;
            }
            var key = AdminKey.Open(keyPath);
            var secret = RandomNumberGenerator.GetBytes(Totp.SecretBytes);
            var text = Totp.Base32(secret);
            Console.WriteLine();
            Console.WriteLine("Authenticator secret for " + account + ". It is shown this once: add it to your authenticator app now.");
            Console.WriteLine();
            Console.WriteLine("  Key (type it in, time-based): " + string.Join(" ", text.Chunk(4).Select(part => new string(part))));
            Console.WriteLine("  Or as an address for a QR code: " + Totp.Address(account, secret));
            Console.WriteLine();
            for (int attempt = 0; attempt < 3; attempt++)
            {
                Console.Write("The six digits the app shows now: ");
                var typed = Console.ReadLine();
                if (typed == null) break;
                var step = Totp.Match(secret, Totp.Typed(typed) ?? "", DateTime.UtcNow);
                if (step == null)
                {
                    Console.WriteLine("That code does not fit. This PC's clock says " + DateTime.UtcNow.ToString("HH:mm:ss") + " UTC; the phone's must be within half a minute of it.");
                    continue;
                }
                await Execute(database, "INSERT INTO admin_totp(account_id,secret,last_step,enrolled_at) VALUES(@id,@secret,@step,UTC_TIMESTAMP(6)) " +
                    "ON DUPLICATE KEY UPDATE secret=@secret,last_step=@step,enrolled_at=UTC_TIMESTAMP(6)", ("@id", id), ("@secret", key.Seal(secret, id)), ("@step", step.Value));
                await EndSessions(database, id, "enrolled again");
                await audit.Write(Console_, "authenticator enrolled", account, "ok");
                Console.WriteLine();
                Console.WriteLine(account + " is enrolled. Close this window: the secret is on it. A lost phone is replaced by running this again.");
                return 0;
            }
            Console.Error.WriteLine("Nothing was changed. Remove the entry from the app and run this again.");
            await audit.Write(Console_, "authenticator enrolled", account, "refused: no code that fits");
            return 1;
        }
        catch (Exception error) when (error is MySqlException or InvalidOperationException)
        {
            Console.Error.WriteLine("Failed: " + error.Message);
            if (error is MySqlException { ErrorCode: MySqlErrorCode.NoSuchTable }) Console.Error.WriteLine("The database is older than this build: start the servers once, which brings it up to date, and run this again.");
            return 1;
        }
    }

    private static async Task<int> List(PlatformDatabase database)
    {
        await using var connection = await database.Open();
        await using var command = new MySqlCommand("SELECT a.name,a.rank,t.enrolled_at FROM admin_totp t JOIN accounts a ON a.id=t.account_id ORDER BY a.name", connection);
        await using var reader = await command.ExecuteReaderAsync();
        int count = 0;
        for (; await reader.ReadAsync(); count++)
            Console.WriteLine(reader.GetString(0) + ", rank " + reader.GetInt32(1) + ", enrolled " + reader.GetDateTime(2).ToString("yyyy-MM-dd HH:mm") + " UTC");
        if (count == 0) Console.WriteLine("Nobody is enrolled.");
        return 0;
    }

    private static async Task<(int Id, string Account, int Rank)?> Find(PlatformDatabase database, string name)
    {
        await using var connection = await database.Open();
        await using var command = new MySqlCommand("SELECT id,uuid,rank FROM accounts WHERE (uuid=@name OR name=@name) AND guest=FALSE LIMIT 2", connection);
        command.Parameters.AddWithValue("@name", name);
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) { Console.Error.WriteLine("No account is named " + name + "."); return null; }
        var found = (reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2));
        if (await reader.ReadAsync()) { Console.Error.WriteLine("Two accounts match " + name + ": use the sign-in name of the one you mean."); return null; }
        return found;
    }

    private static Task EndSessions(PlatformDatabase database, int id, string why) =>
        Execute(database, "UPDATE admin_sessions SET ended_at=UTC_TIMESTAMP(6),end_reason=@why WHERE account_id=@id AND ended_at IS NULL", ("@id", id), ("@why", why));

    private static async Task Execute(PlatformDatabase database, string sql, params (string, object)[] values)
    {
        await using var connection = await database.Open();
        await using var command = new MySqlCommand(sql, connection);
        foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
