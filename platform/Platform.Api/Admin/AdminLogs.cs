using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace ExaltedSanctum.Platform.Admin;

public static class AdminLogs
{
    private static readonly SemaphoreSlim Exporting = new(1, 1);

    public static void Map(AdminRoutes routes)
    {
        routes.Get("logs", (ServerLogs logs) => Results.Ok(new { now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), zone = TimeZoneInfo.Local.DisplayName, logs = logs.Listing() }));
        routes.Get("logs/tail", (string? log, long? from, ServerLogs logs) => logs.Named(log) is { } named ? Results.Ok(logs.Follow(named, from)) : Results.NotFound());
        routes.Get("logs/export", Export);
    }

    private static async Task<IResult> Export(string? log, string? from, string? to, AdminVisit visit, ServerLogs logs, HttpContext context)
    {
        if (logs.Named(log) is not { } named) return Results.NotFound();
        if (Time(from) is not { } start || Time(to) is not { } end || end < start) return Results.BadRequest(new { message = "Give two times of the server, the first one first." });
        if (!await Exporting.WaitAsync(0, context.RequestAborted)) return Results.Json(new { message = "An export is being made already. Try again in a minute." }, statusCode: 409);
        try
        {
            var range = start.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " to " + end.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            var zip = new FileStream(Path.Combine(Path.GetTempPath(), "es-" + Guid.NewGuid().ToString("N") + ".zip"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536, FileOptions.DeleteOnClose | FileOptions.Asynchronous);
            try
            {
                await visit.Run("log exported", named.Name + ", " + range, async () =>
                {
                    long lines;
                    await using (var archive = await ZipArchive.CreateAsync(zip, ZipArchiveMode.Create, true, Encoding.UTF8, context.RequestAborted))
                    await using (var entry = await archive.CreateEntry(named.Name + ".log", CompressionLevel.Fastest).OpenAsync(context.RequestAborted))
                    await using (var writer = new StreamWriter(entry, new UTF8Encoding(false)))
                        lines = await logs.Copy(named, start, end, writer, context.RequestAborted);
                    return (lines + " lines, " + zip.Length + " bytes", true);
                });
                zip.Position = 0;
                return Results.File(zip, "application/zip", named.Name + "-" + start.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".zip");
            }
            catch { await zip.DisposeAsync(); throw; }
        }
        finally { Exporting.Release(); }
    }

    private static DateTime? Time(string? text) =>
        DateTime.TryParseExact(text, ["yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : null;
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
