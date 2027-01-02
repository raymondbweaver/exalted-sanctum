namespace ExaltedSanctum.Platform.Admin;

public sealed class AdminRoutes(IEndpointRouteBuilder routes, AdminArea area)
{
    private const string Api = AdminArea.Root + "/api/";

    public AdminArea Area => area;

    public RouteHandlerBuilder Get(string path, Delegate handler) => routes.MapGet(Api + path, handler);

    public RouteHandlerBuilder Post(string path, Delegate handler) => routes.MapPost(Api + path, handler);
    public RouteHandlerBuilder Put(string path, Delegate handler) => routes.MapPut(Api + path, handler);
    public RouteHandlerBuilder Delete(string path, Delegate handler) => routes.MapDelete(Api + path, handler);
}

public sealed class AdminVisit(AdminSession session, AdminCaller by, AdminAudit audit)
{
    public AdminSession Session => session;
    public AdminCaller By => by;
    public int Rows { get; private set; }

    public static ValueTask<AdminVisit?> BindAsync(HttpContext context) => ValueTask.FromResult(context.Items[typeof(AdminVisit)] as AdminVisit);

    public void Recorded() => Rows++;

    public async Task Audit(string action, string detail, string result)
    {
        await audit.Write(by, action, detail, result);
        Rows++;
    }

    public async Task<T> Run<T>(string action, string detail, Func<Task<(string Result, T Value)>> work)
    {
        var asked = await audit.Write(by, action, detail, "asked");
        Rows++;
        try
        {
            var (result, value) = await work();
            await audit.Write(by, action, detail, result, asked);
            return value;
        }
        catch (Exception error)
        {
            await audit.Write(by, action, detail, "failed: " + error.GetType().Name, asked);
            throw;
        }
    }

    public static IResult? Unconfirmed(string? typed, string words) =>
        string.Equals(typed?.Trim(), words, StringComparison.OrdinalIgnoreCase) ? null
            : Results.BadRequest(new { message = "Type \"" + words + "\" to confirm." });
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
