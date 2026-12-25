using System.Security.Cryptography;
using MySqlConnector;

namespace ExaltedSanctum.Platform;

public sealed record NewsItem(int Id, string Icon, string Title, string Text, string Link, string Image, DateTime Date);
public sealed record NewsEdit(string? Icon, string? Title, string? Text, string? Link, DateTime? Date);

public static class NewsAdmin
{
    public const int MaxText = 4000;
    public const int MaxImageBytes = 3 * 1024 * 1024;

    private static string? Invalid(NewsEdit e)
    {
        if (string.IsNullOrWhiteSpace(e.Title) || e.Title.Trim().Length > 128) return "The title needs 1 to 128 characters.";
        if ((e.Text ?? "").Trim().Length > MaxText) return "The text can have at most " + MaxText + " characters.";
        if ((e.Icon ?? "").Trim().Length > 16) return "The icon can have at most 16 characters.";
        var link = (e.Link ?? "").Trim();
        if (link.Length > 256) return "The link can have at most 256 characters.";
        if (link.Length > 0 && !(Uri.TryCreate(link, UriKind.Absolute, out var uri) && (uri.Scheme == "https" || uri.Scheme == "http")))
            return "The link must be empty or a web address (https://...).";
        if (e.Date is { Year: < 2000 or > 2100 }) return "The date must be between 2000 and 2100.";
        return null;
    }

    private static async Task<SessionAccount?> Staff(HttpContext context, AccountSessions sessions)
    {
        var header = context.Request.Headers.Authorization.ToString();
        var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header.Substring(7) : null;
        if (token != null) return await sessions.Authenticate(token);
        if (!HttpMethods.IsGet(context.Request.Method) && !SiteSession.SameSite(context)) return null;
        return await SiteSession.Account(context, sessions);
    }

    private static IResult? Refuse(SessionAccount? account) =>
        account == null ? Results.Unauthorized() : account.Rank < 7 ? Results.Json(new { code = "forbidden", message = "Only rank 7 accounts can edit the news." }, statusCode: 403) : null;

    private static MySqlCommand Command(MySqlConnection connection, string sql, params (string, object)[] values)
    {
        var command = new MySqlCommand(sql, connection);
        foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value);
        return command;
    }

    private static (string, object)[] Values(NewsEdit e) => new (string, object)[]
    {
        ("@icon", (e.Icon ?? "").Trim()), ("@title", e.Title!.Trim()), ("@text", (e.Text ?? "").Trim()), ("@link", (e.Link ?? "").Trim())
    };

    public static string? PictureKind(byte[] data)
    {
        if (data.Length > 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47 && data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A) return "png";
        if (data.Length > 4 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) return "jpg";
        return null;
    }

    public static bool ImageName(string name) => System.Text.RegularExpressions.Regex.IsMatch(name, @"^[0-9]{1,9}-[0-9a-f]{16}\.(png|jpg)\z",
        System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));

    private static string ImagesFolder(string siteFolder) => Path.Combine(siteFolder, "news", "images");

    private static string? ImageFile(string siteFolder, string? image)
    {
        const string prefix = "/news-images/";
        if (image == null || !image.StartsWith(prefix, StringComparison.Ordinal)) return null;
        var name = image.Substring(prefix.Length);
        return ImageName(name) ? Path.Combine(ImagesFolder(siteFolder), name) : null;
    }

    private static void RemoveFile(string? file, ILogger log)
    {
        if (file == null) return;
        try { File.Delete(file); } catch (IOException error) { log.LogWarning("News picture {File} not removed: {Error}", Path.GetFileName(file), error.GetType().Name); }
    }

    public static void Map(WebApplication app, string siteFolder)
    {
        var news = app.MapGroup("/api/v1/admin/news").RequireRateLimiting("auth");
        news.MapGet("", async (HttpContext context, AccountSessions sessions, PlatformDatabase database) =>
        {
            var refused = Refuse(await Staff(context, sessions));
            if (refused != null) return refused;
            await NewsSchema.Ensure(database);
            var items = new List<NewsItem>();
            await using var connection = await database.Open();
            await using var command = Command(connection, "SELECT id,icon,title,text,link,image,date FROM news ORDER BY date DESC, id DESC");
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                items.Add(new NewsItem(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetDateTime(6)));
            return Results.Ok(items);
        });
        news.MapPost("", async (NewsEdit edit, HttpContext context, AccountSessions sessions, PlatformDatabase database) =>
        {
            var account = await Staff(context, sessions);
            var refused = Refuse(account);
            if (refused != null) return refused;
            var invalid = Invalid(edit);
            if (invalid != null) return Results.BadRequest(new { code = "invalid_news", message = invalid });
            await NewsSchema.Ensure(database);
            await using var connection = await database.Open();
            await using var command = Command(connection, "INSERT INTO news(icon,title,text,link,date) VALUES(@icon,@title,@text,@link,COALESCE(@date,NOW())); SELECT LAST_INSERT_ID();",
                Values(edit).Append(("@date", (object?)edit.Date ?? DBNull.Value)).ToArray()!);
            var id = Convert.ToInt32(await command.ExecuteScalarAsync());
            LauncherInfo.NewsChanged();
            app.Logger.LogInformation("News {Id} added by {Account}", id, account!.Username);
            return Results.Ok(new { id });
        });
        news.MapPut("/{id:int}", async (int id, NewsEdit edit, HttpContext context, AccountSessions sessions, PlatformDatabase database) =>
        {
            var account = await Staff(context, sessions);
            var refused = Refuse(account);
            if (refused != null) return refused;
            var invalid = Invalid(edit);
            if (invalid != null) return Results.BadRequest(new { code = "invalid_news", message = invalid });
            await NewsSchema.Ensure(database);
            await using var connection = await database.Open();
            await using var command = Command(connection, "UPDATE news SET icon=@icon,title=@title,text=@text,link=@link,date=COALESCE(@date,date) WHERE id=@id",
                Values(edit).Append(("@date", (object?)edit.Date ?? DBNull.Value)).Append(("@id", id)).ToArray()!);
            if (await command.ExecuteNonQueryAsync() == 0) return Results.NotFound();
            LauncherInfo.NewsChanged();
            app.Logger.LogInformation("News {Id} edited by {Account}", id, account!.Username);
            return Results.NoContent();
        });
        news.MapDelete("/{id:int}", async (int id, HttpContext context, AccountSessions sessions, PlatformDatabase database) =>
        {
            var account = await Staff(context, sessions);
            var refused = Refuse(account);
            if (refused != null) return refused;
            await NewsSchema.Ensure(database);
            await using var connection = await database.Open();
            string? image;
            await using (var read = Command(connection, "SELECT image FROM news WHERE id=@id", ("@id", id)))
                image = (await read.ExecuteScalarAsync()) as string;
            await using var command = Command(connection, "DELETE FROM news WHERE id=@id", ("@id", id));
            if (await command.ExecuteNonQueryAsync() == 0) return Results.NotFound();
            RemoveFile(ImageFile(siteFolder, image), app.Logger);
            LauncherInfo.NewsChanged();
            app.Logger.LogInformation("News {Id} removed by {Account}", id, account!.Username);
            return Results.NoContent();
        });
        news.MapPost("/{id:int}/image", async (int id, HttpContext context, AccountSessions sessions, PlatformDatabase database) =>
        {
            var account = await Staff(context, sessions);
            var refused = Refuse(account);
            if (refused != null) return refused;
            var limit = context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
            if (limit != null && !limit.IsReadOnly) limit.MaxRequestBodySize = MaxImageBytes + 1;
            var declared = context.Request.ContentLength;
            if (declared != null && declared > MaxImageBytes) return TooBig();
            using var body = new MemoryStream();
            var buffer = new byte[81920];
            int read;
            while ((read = await context.Request.Body.ReadAsync(buffer)) > 0)
            {
                body.Write(buffer, 0, read);
                if (body.Length > MaxImageBytes) return TooBig();
            }
            var data = body.ToArray();
            var kind = PictureKind(data);
            if (kind == null) return Results.BadRequest(new { code = "invalid_image", message = "The picture must be a PNG or a JPEG." });
            await NewsSchema.Ensure(database);
            await using var connection = await database.Open();
            string? old;
            await using (var read2 = Command(connection, "SELECT image FROM news WHERE id=@id", ("@id", id)))
            {
                var found = await read2.ExecuteScalarAsync();
                if (found == null) return Results.NotFound();
                old = found as string;
            }
            var name = id + "-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant() + "." + kind;
            Directory.CreateDirectory(ImagesFolder(siteFolder));
            await File.WriteAllBytesAsync(Path.Combine(ImagesFolder(siteFolder), name), data);
            await using (var update = Command(connection, "UPDATE news SET image=@image WHERE id=@id", ("@image", "/news-images/" + name), ("@id", id)))
                await update.ExecuteNonQueryAsync();
            RemoveFile(ImageFile(siteFolder, old), app.Logger);
            LauncherInfo.NewsChanged();
            app.Logger.LogInformation("News {Id} picture set by {Account} ({Bytes} bytes)", id, account!.Username, data.Length);
            return Results.Ok(new { image = "/news-images/" + name });
        });
        news.MapDelete("/{id:int}/image", async (int id, HttpContext context, AccountSessions sessions, PlatformDatabase database) =>
        {
            var account = await Staff(context, sessions);
            var refused = Refuse(account);
            if (refused != null) return refused;
            await NewsSchema.Ensure(database);
            await using var connection = await database.Open();
            string? old;
            await using (var read = Command(connection, "SELECT image FROM news WHERE id=@id", ("@id", id)))
            {
                var found = await read.ExecuteScalarAsync();
                if (found == null) return Results.NotFound();
                old = found as string;
            }
            await using (var update = Command(connection, "UPDATE news SET image='' WHERE id=@id", ("@id", id)))
                await update.ExecuteNonQueryAsync();
            RemoveFile(ImageFile(siteFolder, old), app.Logger);
            LauncherInfo.NewsChanged();
            app.Logger.LogInformation("News {Id} picture removed by {Account}", id, account!.Username);
            return Results.NoContent();
        });
        app.MapMethods("/news-images/{name}", new[] { "GET", "HEAD" }, (string name) =>
        {
            var file = ImageName(name) ? Path.Combine(ImagesFolder(siteFolder), name) : null;
            if (file == null || !File.Exists(file)) return Results.NotFound();
            return Results.File(file, name.EndsWith(".png", StringComparison.Ordinal) ? "image/png" : "image/jpeg");
        }).RequireRateLimiting("downloads");
    }

    private static IResult TooBig() =>
        Results.Json(new { code = "image_too_big", message = "The picture can be at most " + MaxImageBytes / (1024 * 1024) + " MB." }, statusCode: 413);
}

public static class NewsSchema
{
    private static readonly SemaphoreSlim Lock = new(1, 1);
    private static bool done;

    public static async Task Ensure(PlatformDatabase database)
    {
        if (done) return;
        await Lock.WaitAsync();
        try
        {
            if (done) return;
            await using var connection = await database.Open();
            long? textLength = null; bool hasImage = false;
            await using (var command = new MySqlCommand("SELECT COLUMN_NAME, CHARACTER_MAXIMUM_LENGTH FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='news' AND COLUMN_NAME IN ('text','image')", connection))
            await using (var reader = await command.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                {
                    if (reader.GetString(0) == "text") textLength = reader.IsDBNull(1) ? null : reader.GetInt64(1);
                    else hasImage = true;
                }
            if (textLength != null && textLength < NewsAdmin.MaxText)
                await using (var alter = new MySqlCommand("ALTER TABLE news MODIFY `text` varchar(" + NewsAdmin.MaxText + ") NOT NULL", connection)) await alter.ExecuteNonQueryAsync();
            if (!hasImage)
                await using (var alter = new MySqlCommand("ALTER TABLE news ADD COLUMN IF NOT EXISTS `image` varchar(256) NOT NULL DEFAULT ''", connection)) await alter.ExecuteNonQueryAsync();
            done = true;
        }
        finally { Lock.Release(); }
    }
}
// Last modified by raymond at 1:47 PM EST December 25th, 2026
