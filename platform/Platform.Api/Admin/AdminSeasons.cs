namespace ExaltedSanctum.Platform.Admin;

public static class AdminSeasons
{
    public const string StartWords = "start season", ExtendWords = "extend season", StopWords = "stop season", EndWords = "end season";

    public sealed record Edit(string? Name, int? Days, string? Confirm);

    public static void Map(AdminRoutes routes)
    {
        routes.Get("seasons", (AdminVisit visit, WorldChannel world, HttpContext context) => WorldWork.Read(world, visit, "seasons", null, context.RequestAborted));
        routes.Post("seasons/start", async (Edit edit, AdminVisit visit, WorldChannel world) =>
            AdminVisit.Unconfirmed(edit.Confirm, StartWords) ?? await WorldWork.Run(visit, "season started", edit.Days + " days, \"" + edit.Name + "\"",
                () => world.Change("seasons.start", new { days = edit.Days, name = edit.Name }, visit.By)));
        routes.Post("seasons/extend", async (Edit edit, AdminVisit visit, WorldChannel world) =>
            AdminVisit.Unconfirmed(edit.Confirm, ExtendWords) ?? await WorldWork.Run(visit, "season extended", edit.Days + " days",
                () => world.Change("seasons.extend", new { days = edit.Days }, visit.By)));
        routes.Post("seasons/stop", async (Edit edit, AdminVisit visit, WorldChannel world) =>
            AdminVisit.Unconfirmed(edit.Confirm, StopWords) ?? await WorldWork.Run(visit, "season stopped", "for everybody", () => world.Change("seasons.stop", null, visit.By)));
        routes.Post("seasons/end", async (Edit edit, AdminVisit visit, WorldChannel world) =>
            AdminVisit.Unconfirmed(edit.Confirm, EndWords) ?? await WorldWork.Run(visit, "season ended for a player", "\"" + edit.Name + "\"", async () =>
            {
                var answers = await world.Ask("seasons.end", new { name = edit.Name }, visit.By);
                return answers.FirstOrDefault(a => !a.Ok) ?? answers.FirstOrDefault();
            }));
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
