namespace ExaltedSanctum.Platform.Admin;

public sealed partial class WorldChannel
{
    public async Task<WorldAnswer?> AskOne(string operation, object? arguments, AdminCaller by, CancellationToken cancellation = default)
    {
        foreach (var world in Running().ToList())
            if (await Ask(world, operation, arguments, by, cancellation) is { } answer) return answer;
        return null;
    }

    public async Task<WorldAnswer?> Change(string operation, object? arguments, AdminCaller by)
    {
        var answer = await AskOne(operation, arguments, by);
        if (answer is { Ok: true }) await Ask("calendar.read", null, by);
        return answer;
    }
}

internal static class WorldWork
{
    public const string NoServer = "No world server answers, and this is its to say and do. Overview has why.";

    public static IResult None() => Results.Json(new { message = NoServer }, statusCode: StatusCodes.Status503ServiceUnavailable);

    public static async Task<IResult> Read(WorldChannel world, AdminVisit visit, string operation, object? arguments, CancellationToken cancellation) =>
        await world.AskOne(operation, arguments, visit.By, cancellation) is not { } answer ? None()
            : answer.Ok ? Results.Ok(answer.Data) : Results.BadRequest(new { message = answer.Error });

    public static async Task<IResult> Run(AdminVisit visit, string action, string detail, Func<Task<WorldAnswer?>> work)
    {
        var answer = await visit.Run(action, detail, async () =>
        {
            var given = await work();
            return (given == null ? "not done: no world server answers" : given.Ok ? "ok: " + Done(given) : "error: " + given.Error, given);
        });
        return answer == null ? None() : answer.Ok ? Results.Ok(new { done = Done(answer) }) : Results.BadRequest(new { message = answer.Error });
    }

    private static string Done(WorldAnswer answer) => answer.Data.TryGetProperty("done", out var done) ? done.GetString() ?? "" : "";
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
