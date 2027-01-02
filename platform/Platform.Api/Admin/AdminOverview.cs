using System.Diagnostics;

namespace ExaltedSanctum.Platform.Admin;

public sealed record ServerPlace(string Folder, int AccountPort, int WorldPort);

public static class AdminOverview
{
    public static void Map(AdminRoutes routes) => routes.Get("overview", Read);

    private static async Task<IResult> Read(AdminVisit visit, ServerPlace place, WorldChannel world, ServerLogs logs, PlatformDatabase database, HttpContext context)
    {
        var asked = world.Ask("status", null, visit.By, context.RequestAborted);
        var data = Database(database, context.RequestAborted);
        var listening = Listeners();
        var worlds = await asked;
        return Results.Ok(new
        {
            at = DateTime.UtcNow,
            deployed = Version(place.Folder),
            world = new
            {
                listening = listening.Contains(place.WorldPort),
                port = place.WorldPort,
                servers = worlds.Select(w => new { slot = w.Slot, ok = w.Ok, error = w.Error, status = w.Ok ? (object)w.Data : null }),
            },
            account = new { listening = listening.Contains(place.AccountPort), port = place.AccountPort, process = Process("server", place.Folder) },
            platform = new { process = Own() },
            service = Process("ExaltedSanctumService", place.Folder),
            database = await data,
            disk = Disk(place.Folder),
            errors = logs.LastErrors(12),
        });
    }

    private static string? Version(string folder)
    {
        try { return File.ReadAllText(Path.Combine(folder, "VERSION")).Trim(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }

    private static HashSet<int> Listeners() =>
        System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Select(listener => listener.Port).ToHashSet();

    private static object Own()
    {
        using var me = System.Diagnostics.Process.GetCurrentProcess();
        return new { pid = me.Id, startedAt = me.StartTime.ToUniversalTime(), workingSetMb = Environment.WorkingSet >> 20 };
    }

    internal static object? Process(string name, string folder)
    {
        object? found = null;
        foreach (var process in System.Diagnostics.Process.GetProcessesByName(name))
            using (process)
                try
                {
                    if (found == null && string.Equals(Path.GetDirectoryName(process.MainModule?.FileName), folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                        found = new { pid = process.Id, startedAt = process.StartTime.ToUniversalTime(), workingSetMb = process.WorkingSet64 >> 20 };
                }
                catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException) { }
        return found;
    }

    private static async Task<object> Database(PlatformDatabase database, CancellationToken cancellation)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            await using var connection = await database.Open(cancellation);
            await using var command = new MySqlConnector.MySqlCommand("SELECT VERSION()", connection);
            var version = (string?)await command.ExecuteScalarAsync(cancellation);
            return new { ok = true, version, ms = watch.ElapsedMilliseconds };
        }
        catch (MySqlConnector.MySqlException error) { return new { ok = false, version = error.ErrorCode.ToString(), ms = watch.ElapsedMilliseconds }; }
    }

    private static object? Disk(string folder)
    {
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(folder)!);
            return new { name = drive.Name, freeGb = Math.Round(drive.AvailableFreeSpace / 1e9, 1), totalGb = Math.Round(drive.TotalSize / 1e9, 1) };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
