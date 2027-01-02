using System.Globalization;
using System.Text.Json;

namespace ExaltedSanctum.Platform.Admin;

public static class AdminConsole
{
    public sealed record Line(string? Text, string? Confirm);
    public sealed record RollOrder(string? Confirm);

    private const string RollRequest = "roll.request", RollResult = "roll.result";
    private const int RollDrainSeconds = 120;

    public static void Map(AdminRoutes routes)
    {
        routes.Get("console", State);
        routes.Post("console/run", Run);
        routes.Post("console/roll", Roll);
    }

    private static async Task<IResult> State(AdminVisit visit, ServerPlace place, WorldChannel world, HttpContext context)
    {
        var worlds = await world.Ask("commands", null, visit.By, context.RequestAborted);
        var first = worlds.FirstOrDefault(w => w.Ok);
        return Results.Ok(new
        {
            servers = worlds.Select(w => new { slot = w.Slot, ok = w.Ok, error = w.Error, draining = w.Ok && w.Data.GetProperty("draining").GetBoolean() }),
            commands = first == null ? null : (object)first.Data.GetProperty("commands"),
            service = AdminOverview.Process("ExaltedSanctumService", place.Folder) != null,
            slots = Slots(place),
            rollAsked = File.Exists(Path.Combine(place.Folder, RollRequest)),
            rollResult = Read(Path.Combine(place.Folder, RollResult)),
        });
    }

    private static bool Slots(ServerPlace place)
    {
        try { return string.Equals(PlatformDatabase.ConfigValue(Path.Combine(place.Folder, "wServer.cfg"), "serviceSlots"), "true", StringComparison.OrdinalIgnoreCase); }
        catch (InvalidOperationException) { return false; }
    }

    private static string? Read(string file)
    {
        try { return File.Exists(file) ? ServerLogs.Redact(AdminAudit.Plain(File.ReadAllText(file).Trim(), 400)) : null; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }

    private static async Task<IResult> Run(Line line, AdminVisit visit, WorldChannel world, HttpContext context)
    {
        var text = (line.Text ?? "").Trim().TrimStart('/');
        if (text.Length is 0 or > 300 || text.Any(char.IsControl)) return Results.BadRequest(new { message = "A command is one line of 1 to 300 characters." });
        var name = text.Split(' ', 2)[0];
        var answers = await visit.Run("command", "/" + text, async () =>
        {
            var lists = await world.Ask("commands", null, visit.By, CancellationToken.None);
            var running = lists.Where(w => w.Ok).ToList();
            var known = running.SelectMany(w => w.Data.GetProperty("commands").EnumerateArray()).FirstOrDefault(c => string.Equals(c.GetProperty("name").GetString(), name, StringComparison.OrdinalIgnoreCase));
            var only = known.ValueKind == JsonValueKind.Object && known.GetProperty("oneServer").GetBoolean()
                ? (running.FirstOrDefault(w => !w.Data.GetProperty("draining").GetBoolean()) ?? running[0]).Slot : null;
            var given = await world.Ask("command", new { line = text, confirm = line.Confirm }, visit.By, CancellationToken.None, only);
            return (Summary(given), given);
        });
        if (answers.Count == 0) return Results.Ok(new { answers = new[] { new { slot = "", ok = false, lines = new[] { "No world server answers." } } } });
        var words = answers.Where(a => a.Ok && a.Data.TryGetProperty("confirm", out _)).Select(a => a.Data.GetProperty("confirm").GetString()).FirstOrDefault();
        if (words != null) return Results.Ok(new { confirm = words });
        return Results.Ok(new
        {
            answers = answers.Select(a => new { slot = a.Slot, ok = a.Ok && a.Data.GetProperty("ok").GetBoolean(), lines = a.Ok ? a.Data.GetProperty("lines").Deserialize<string[]>()! : [a.Error] })
        });
    }

    private static string Summary(List<WorldAnswer> answers)
    {
        if (answers.Count == 0) return "no world server answers";
        return string.Join("; ", answers.Select(a =>
        {
            if (!a.Ok) return "failed: " + a.Error;
            if (a.Data.TryGetProperty("confirm", out _)) return "not run: the confirmation was not typed";
            var lines = a.Data.GetProperty("lines").Deserialize<string[]>()!;
            return (a.Data.GetProperty("ok").GetBoolean() ? "ok: " : "refused: ") + lines.FirstOrDefault() + (lines.Length > 1 ? " (" + lines.Length + " lines)" : "");
        }));
    }

    private static async Task<IResult> Roll(RollOrder order, AdminVisit visit, ServerPlace place)
    {
        if (AdminVisit.Unconfirmed(order.Confirm, "roll") is { } unconfirmed) return unconfirmed;
        var why = AdminOverview.Process("ExaltedSanctumService", place.Folder) == null ? "The Windows service does not run this server, so there is nobody to roll it."
            : !Slots(place) ? "The world server runs without slots. Set serviceSlots:true in wServer.cfg and restart the service once."
            : null;
        var request = Path.Combine(place.Folder, RollRequest);
        if (why == null && File.Exists(request)) why = "A roll is asked for already.";
        if (why != null)
        {
            await visit.Audit("roll", "", "refused: " + why);
            return Results.BadRequest(new { message = why });
        }
        await visit.Run("roll", "drain " + RollDrainSeconds + " s", async () =>
        {
            await File.WriteAllTextAsync(request, RollDrainSeconds.ToString(CultureInfo.InvariantCulture), CancellationToken.None);
            return ("asked of the service", true);
        });
        return Results.NoContent();
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
