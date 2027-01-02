namespace ExaltedSanctum.Platform.Admin;

public static class AdminMissions
{
    public const string ResetWords = "reset mission", CompleteWords = "complete mission";

    public sealed record Setting(int? Season, int? Mission, bool? Off, DateTimeOffset? Start, DateTimeOffset? End);
    public sealed record OfPlayer(int? Account, int? Season, int? Mission, string? Confirm);

    public static void Map(AdminRoutes routes)
    {
        routes.Get("missions", (AdminVisit visit, WorldChannel world, HttpContext context) => WorldWork.Read(world, visit, "missions", null, context.RequestAborted));
        routes.Post("missions/set", (Setting set, AdminVisit visit, WorldChannel world) => WorldWork.Run(visit, set.Off == true ? "mission switched off" : "mission window set", Which(set.Season, set.Mission),
            () => world.Change("missions.set", new { season = set.Season, mission = set.Mission, off = set.Off == true, start = set.Start?.UtcDateTime, end = set.End?.UtcDateTime }, visit.By)));
        routes.Post("missions/clear", (Setting set, AdminVisit visit, WorldChannel world) => WorldWork.Run(visit, "mission setting removed", Which(set.Season, set.Mission),
            () => world.Change("missions.clear", new { season = set.Season, mission = set.Mission }, visit.By)));
        routes.Get("missions/player", (string? name, AdminVisit visit, WorldChannel world, HttpContext context) => WorldWork.Read(world, visit, "missions.player", new { name }, context.RequestAborted));
        routes.Post("missions/player/reset", async (OfPlayer edit, AdminVisit visit, WorldChannel world) =>
            AdminVisit.Unconfirmed(edit.Confirm, ResetWords) ?? await ForPlayer(edit, false, "mission reset", visit, world));
        routes.Post("missions/player/complete", async (OfPlayer edit, AdminVisit visit, WorldChannel world) =>
            AdminVisit.Unconfirmed(edit.Confirm, CompleteWords) ?? await ForPlayer(edit, true, "mission completed", visit, world));
    }

    private static string Which(int? season, int? mission) => mission == 0 ? "tree " + season : "mission " + season + "," + mission;

    private static Task<IResult> ForPlayer(OfPlayer edit, bool complete, string action, AdminVisit visit, WorldChannel world) =>
        WorldWork.Run(visit, action, Which(edit.Season, edit.Mission) + " of account " + edit.Account, async () =>
        {
            object Asked(bool offline) => new { account = edit.Account, season = edit.Season, mission = edit.Mission, complete, offline };
            var answers = await world.Ask("missions.player.set", Asked(false), visit.By);
            if (answers.Count == 0) return null;
            return answers.FirstOrDefault(a => a.Ok && a.Data.GetProperty("here").GetBoolean()) ?? answers.FirstOrDefault(a => !a.Ok)
                ?? await world.AskOne("missions.player.set", Asked(true), visit.By);
        });
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
