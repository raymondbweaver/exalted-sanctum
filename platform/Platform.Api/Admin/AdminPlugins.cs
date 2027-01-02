using System.Security.Cryptography;
using Microsoft.AspNetCore.Http.Features;

namespace ExaltedSanctum.Platform.Admin;

public static class AdminPlugins
{
    public const string RemoveWords = "remove plugin", InstallWords = "install plugin";
    private static readonly TimeSpan Waits = TimeSpan.FromHours(1);

    public sealed record Edit(string? File, string? Upload, string? Confirm);

    private sealed record Pending(string Token, string File, string Sha256, long Bytes, PluginCard Card, PluginReport Report, DateTime At, string By);

    private sealed class Desk
    {
        public readonly PluginFolder Folder;
        public readonly PluginChecker Checker;
        public readonly SemaphoreSlim Uploading = new(1, 1);
        public volatile Pending? Waiting;
        private readonly Timer clearing;

        public Desk(string serverFolder)
        {
            Folder = new PluginFolder(serverFolder);
            Checker = new PluginChecker(serverFolder);
            clearing = new Timer(async _ => await Clear(), null, TimeSpan.Zero, TimeSpan.FromMinutes(5));
        }

        public Pending? Fresh() => Waiting is { } p && DateTime.UtcNow - p.At < Waits ? p : null;

        private async Task Clear()
        {
            if (Fresh() != null || !await Uploading.WaitAsync(0, CancellationToken.None)) return;
            try
            {
                if (Fresh() != null) return;
                Waiting = null;
                await Folder.Change(() => { Folder.DropUpload(); return true; });
            }
            catch (PluginDeskException) { }
            finally { Uploading.Release(); }
        }
    }

    public static void Map(AdminRoutes routes, string serverFolder)
    {
        var desk = new Desk(serverFolder);
        routes.Get("plugins", (AdminVisit visit, WorldChannel world, HttpContext context) => Read(desk, visit, world, context.RequestAborted));
        routes.Post("plugins/on", (Edit edit, AdminVisit visit) => Change(desk, visit, "plugin switched on", edit.File, desk.Folder.SwitchOn));
        routes.Post("plugins/off", (Edit edit, AdminVisit visit) => Change(desk, visit, "plugin switched off", edit.File, desk.Folder.SwitchOff));
        routes.Post("plugins/remove", async (Edit edit, AdminVisit visit) =>
            AdminVisit.Unconfirmed(edit.Confirm, RemoveWords) ?? await Change(desk, visit, "plugin removed", edit.File, entry => desk.Folder.Remove(entry)));
        routes.Post("plugins/upload", (HttpContext context, AdminVisit visit) => Upload(desk, context, visit));
        routes.Post("plugins/install", async (Edit edit, AdminVisit visit) => AdminVisit.Unconfirmed(edit.Confirm, InstallWords) ?? await Install(desk, edit.Upload, visit));
        routes.Post("plugins/discard", async (Edit edit, AdminVisit visit) =>
        {
            await desk.Uploading.WaitAsync();
            try
            {
                if (desk.Waiting is { } waiting && waiting.Token == edit.Upload)
                {
                    desk.Waiting = null;
                    await desk.Folder.Change(() => { desk.Folder.DropUpload(); return true; });
                    await visit.Audit("plugin upload discarded", "plugin " + PluginFolder.Ref(waiting.Card.Id), "ok");
                }
                else await visit.Audit("plugin upload discarded", "", "not done: it is not waiting any more");
            }
            catch (PluginDeskException error) { return Results.BadRequest(new { message = error.Message }); }
            finally { desk.Uploading.Release(); }
            return Results.NoContent();
        });
    }

    private static async Task<IResult> Read(Desk desk, AdminVisit visit, WorldChannel world, CancellationToken cancellation)
    {
        var worlds = await world.Ask("plugins", null, visit.By, cancellation);
        try
        {
            var waiting = desk.Fresh();
            return Results.Ok(new
            {
                checker = desk.Checker.There,
                maxMb = PluginZip.MaxZip >> 20,
                worlds = worlds.Select(w => new { slot = w.Slot, ok = w.Ok, error = w.Error, set = w.Ok ? (object)w.Data : null }),
                folder = desk.Folder.Entries(),
                kept = desk.Folder.Kept(),
                waiting = waiting == null ? null : Shown(waiting),
            });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return Results.BadRequest(new { message = "The plugins folder cannot be read (" + error.GetType().Name + ")." });
        }
    }

    private static object Shown(Pending p) => new
    {
        upload = p.Token, id = p.Card.Id, @ref = PluginFolder.Ref(p.Card.Id), version = p.Card.Version, name = p.Card.Name, enabled = p.Card.Enabled, bytes = p.Bytes, sha256 = p.Sha256, at = p.At, by = p.By,
        verdict = p.Report.Verdict, loads = p.Report.Loads, report = p.Report.Text, refused = p.Report.Refused, closed = p.Report.Closed, warnings = p.Report.Warnings,
    };

    private static string Version(string version) => version.Length > 0 ? ", version " + version : "";

    private static async Task<IResult> Change(Desk desk, AdminVisit visit, string action, string? file, Action<PluginEntry> change)
    {
        try
        {
            var entry = await desk.Folder.Change(() => desk.Folder.Find(file));
            var refused = await visit.Run(action, "plugin " + PluginFolder.Ref(entry.Id) + Version(entry.Version), async () =>
            {
                try { await desk.Folder.Change(() => { change(desk.Folder.Find(entry.File)); return true; }); return ("ok, from the next start", (string?)null); }
                catch (PluginDeskException error) { return ("not done: " + error.Message, error.Message); }
            });
            return refused == null ? Results.NoContent() : Results.BadRequest(new { message = refused });
        }
        catch (PluginDeskException error)
        {
            if (visit.Rows == 0) await visit.Audit(action, "", "not done: no such plugin");
            return Results.BadRequest(new { message = error.Message });
        }
    }

    private static async Task<IResult> Upload(Desk desk, HttpContext context, AdminVisit visit)
    {
        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) limit.MaxRequestBodySize = PluginZip.MaxZip + 1;
        if (!await desk.Uploading.WaitAsync(0, CancellationToken.None))
        {
            await visit.Audit("plugin uploaded", "", "not done: another upload is being checked");
            return Results.Conflict(new { message = "Another upload is being checked. Wait until it is done." });
        }
        try
        {
            string? why = null;
            var waiting = await visit.Run("plugin uploaded", "a file of " + (context.Request.ContentLength?.ToString() ?? "unknown") + " bytes", async () =>
            {
                desk.Waiting = null;
                try
                {
                    var pending = await Take(desk, context, visit);
                    desk.Waiting = pending;
                    return ("plugin " + PluginFolder.Ref(pending.Card.Id) + Version(pending.Card.Version) + ", sha-256 " + pending.Sha256 + ", the checker says " + pending.Report.Verdict, pending);
                }
                catch (Exception error) when (error is PluginDeskException or IOException or UnauthorizedAccessException)
                {
                    why = error is PluginDeskException ? error.Message : "The upload could not be kept (" + error.GetType().Name + ").";
                    try { await desk.Folder.Change(() => { desk.Folder.DropUpload(); return true; }); }
                    catch (PluginDeskException) { }
                    return ("refused before the checker", (Pending?)null);
                }
            });
            return waiting == null ? Results.BadRequest(new { message = why }) : Results.Ok(Shown(waiting));
        }
        finally { desk.Uploading.Release(); }
    }

    private static async Task<Pending> Take(Desk desk, HttpContext context, AdminVisit visit)
    {
        if (context.Request.ContentLength > PluginZip.MaxZip) throw new PluginDeskException("The zip is bigger than " + (PluginZip.MaxZip >> 20) + " MB.");
        var place = await desk.Folder.Change(desk.Folder.NewUpload);
        var raw = Path.Combine(place, "upload.part");
        long bytes = 0;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using (var to = new FileStream(raw, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            var buffer = new byte[81920];
            int read;
            while ((read = await context.Request.Body.ReadAsync(buffer, context.RequestAborted)) > 0)
            {
                bytes += read;
                if (bytes > PluginZip.MaxZip) throw new PluginDeskException("The zip is bigger than " + (PluginZip.MaxZip >> 20) + " MB.");
                hash.AppendData(buffer.AsSpan(0, read));
                await to.WriteAsync(buffer.AsMemory(0, read), context.RequestAborted);
            }
        }
        var card = await Task.Run(() => PluginZip.Inspect(raw), CancellationToken.None);
        var zip = Path.Combine(place, card.Id + ".zip");
        File.Move(raw, zip);
        var report = await desk.Checker.Check(zip, desk.Folder.Beside(card));
        return new Pending(Guid.NewGuid().ToString("N"), zip, Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(), bytes, card, report, DateTime.UtcNow, visit.By.Name);
    }

    private static async Task<IResult> Install(Desk desk, string? upload, AdminVisit visit)
    {
        await desk.Uploading.WaitAsync();
        try
        {
            if (desk.Fresh() is not { } waiting || waiting.Token != upload)
            {
                await visit.Audit("plugin installed", "", "not done: the upload is not waiting any more");
                return Results.BadRequest(new { message = "This upload is not waiting any more. Upload it again." });
            }
            var refused = await visit.Run("plugin installed", "plugin " + PluginFolder.Ref(waiting.Card.Id) + Version(waiting.Card.Version) + ", sha-256 " + waiting.Sha256, async () =>
            {
                if (!waiting.Report.Loads) return ("not done: the checker says " + waiting.Report.Verdict, (string?)"The checker does not pass it, so the servers would leave it out. It is not installed.");
                try
                {
                    int replaced = await desk.Folder.Change(() =>
                    {
                        using (var file = File.OpenRead(waiting.File))
                            if (Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant() != waiting.Sha256) throw new PluginDeskException("The waiting file is not the one that was checked. Upload it again.");
                        int before = desk.Folder.Install(waiting.File, waiting.Card.Id);
                        desk.Folder.DropUpload();
                        return before;
                    });
                    desk.Waiting = null;
                    return ("ok, from the next start" + (replaced > 0 ? "; the copy that was there is kept" : ""), null);
                }
                catch (PluginDeskException error) { return ("not done: " + error.Message, error.Message); }
            });
            return refused == null ? Results.NoContent() : Results.BadRequest(new { message = refused });
        }
        finally { desk.Uploading.Release(); }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
