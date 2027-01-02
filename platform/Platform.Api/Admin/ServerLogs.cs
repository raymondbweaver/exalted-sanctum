using System.Text;
using System.Text.RegularExpressions;

namespace ExaltedSanctum.Platform.Admin;

public sealed record NamedLog(string Name, string Title, string File);

public sealed record LogLine(string Log, string Time, string Level, string Text);

public sealed record LogPart(long Next, bool Began, List<LogLine> Lines);

public sealed partial class ServerLogs(string folder)
{
    public static readonly NamedLog[] All =
    [
        new("world", "World server", "wserver.log"),
        new("world-a", "World server, slot a", "wserver-a.log"),
        new("world-b", "World server, slot b", "wserver-b.log"),
        new("account", "Account server", "server.log"),
        new("platform", "Platform", @"logs\platform.log"),
        new("service", "Windows service", @"logs\service.log"),
        new("platform-errors", "Platform, unhandled", @"logs\platform-error.log"),
        new("world-errors", "World server, unhandled", @"logs\wServer-error.log"),
        new("world-a-errors", "World server, slot a, unhandled", @"logs\wServer-a-error.log"),
        new("world-b-errors", "World server, slot b, unhandled", @"logs\wServer-b-error.log"),
        new("account-errors", "Account server, unhandled", @"logs\server-error.log"),
    ];

    private string PathOf(NamedLog log) => Path.Combine(folder, log.File);

    public IEnumerable<NamedLog> Present() => All.Where(log => File.Exists(PathOf(log)));

    public List<LogLine> Tail(NamedLog log, int bytes)
    {
        var lines = new List<LogLine>();
        try
        {
            using var stream = new FileStream(PathOf(log), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            bool cut = stream.Length > bytes;
            if (cut) stream.Seek(-bytes, SeekOrigin.End);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            if (cut) reader.ReadLine();
            while (reader.ReadLine() is { } text) lines.Add(Parse(log.Name, text, lines.Count > 0 ? lines[^1] : null));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return lines;
    }

    public List<LogLine> LastErrors(int count) => Present()
        .SelectMany(log => Tail(log, 512 * 1024).Where(line => line.Time.Length > 0 && line.Level is "ERROR" or "FATAL"))
        .OrderByDescending(line => line.Time, StringComparer.Ordinal).Take(count).ToList();

    public NamedLog? Named(string? name) => Present().FirstOrDefault(log => log.Name == name);

    public IEnumerable<object> Listing() => Present().Select(log =>
    {
        var file = new FileInfo(PathOf(log));
        return new { name = log.Name, title = log.Title, bytes = file.Length, written = file.LastWriteTimeUtc };
    });

    private const int FirstPart = 256 * 1024, LongestPart = 512 * 1024;

    public LogPart Follow(NamedLog log, long? from)
    {
        try
        {
            using var stream = new FileStream(PathOf(log), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            long length = stream.Length;
            bool began = from is < 0 || from > length;
            long start = from == null || began ? Math.Max(0, length - FirstPart) : from.Value;
            bool skipped = (from == null || began) && start > 0;
            if (length - start > LongestPart) { start = length - LongestPart; skipped = true; }
            stream.Seek(start, SeekOrigin.Begin);
            var bytes = new byte[length - start];
            int read = stream.ReadAtLeast(bytes, bytes.Length, false);
            int first = skipped ? Array.IndexOf(bytes, (byte)'\n', 0, read) + 1 : 0;
            int last = read == 0 ? -1 : Array.LastIndexOf(bytes, (byte)'\n', read - 1);
            var lines = new List<LogLine>();
            if (last >= first)
                foreach (var text in Encoding.UTF8.GetString(bytes, first, last - first).Split('\n'))
                    lines.Add(Parse(log.Name, text.TrimEnd('\r').TrimStart('\uFEFF'), lines.Count > 0 ? lines[^1] : null));
            return new LogPart(last < 0 ? start : start + last + 1, began, lines);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return new LogPart(from ?? 0, false, []); }
    }

    private IEnumerable<string> Files(NamedLog log)
    {
        var file = PathOf(log);
        return Enumerable.Range(1, 5).Reverse().Select(n => file + "." + n).Append(Path.ChangeExtension(file, ".old.log")).Append(file).Where(File.Exists);
    }

    public async Task<long> Copy(NamedLog log, DateTime from, DateTime to, TextWriter target, CancellationToken cancellation)
    {
        string first = from.ToString("yyyy-MM-dd HH:mm:ss"), last = to.ToString("yyyy-MM-dd HH:mm:ss");
        long count = 0;
        bool inside = false, timed = false;
        foreach (var file in Files(log))
        {
            using var reader = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8);
            while (await reader.ReadLineAsync(cancellation) is { } text)
            {
                if (text.Length >= 19 && Start().IsMatch(text))
                {
                    timed = true;
                    inside = string.CompareOrdinal(text, 0, first, 0, 19) >= 0 && string.CompareOrdinal(text, 0, last, 0, 19) <= 0;
                }
                else if (!timed) inside = log.Name.EndsWith("-errors", StringComparison.Ordinal);
                if (!inside) continue;
                await target.WriteLineAsync(Redact(text).AsMemory(), cancellation);
                count++;
            }
        }
        return count;
    }

    public string? Scan(NamedLog log, DateTime since, int bytes, Action<string> found, params string[] texts)
    {
        string first = since.ToString("yyyy-MM-dd HH:mm:ss");
        string? oldest = null;
        try
        {
            using var stream = new FileStream(PathOf(log), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            bool cut = stream.Length > bytes;
            if (cut) stream.Seek(-bytes, SeekOrigin.End);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            if (cut) reader.ReadLine();
            while (reader.ReadLine() is { } text)
            {
                if (text.Length < 19 || !char.IsAsciiDigit(text[0])) continue;
                oldest ??= text[..19];
                if (string.CompareOrdinal(text, 0, first, 0, 19) < 0) continue;
                foreach (var wanted in texts)
                    if (text.Contains(wanted, StringComparison.Ordinal)) { found(text); break; }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return oldest;
    }

    [GeneratedRegex(@"^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)(?:,\d{3})?\s+(?:(DEBUG|INFO|WARN|ERROR|FATAL)\s+|(trce|dbug|info|warn|fail|crit):\s*)?", RegexOptions.None, 1000)]
    private static partial Regex Start();

    private static LogLine Parse(string log, string text, LogLine? before)
    {
        var start = Start().Match(text);
        if (!start.Success) return new LogLine(log, "", before?.Level ?? "", Redact(text));
        var level = start.Groups[2].Success ? start.Groups[2].Value : start.Groups[3].Value switch
        {
            "trce" or "dbug" => "DEBUG", "info" => "INFO", "warn" => "WARN", "fail" => "ERROR", "crit" => "FATAL", _ => "",
        };
        return new LogLine(log, start.Groups[1].Value, level, Redact(text[start.Length..]));
    }

    [GeneratedRegex(@"\b(?:server|host|data source)\s*=[^;\r\n]*;[^\r\n]*?\b(?:password|pwd|uid|user id)\s*=[^;\r\n]*;?", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex ConnectionString();
    [GeneratedRegex(@"\bBearer\s+[^\s""',;]+", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex Bearer();
    [GeneratedRegex(@"(\b[\w-]*(?:password|passwd|pwd|secret|token|ticket|apikey|api-key|authorization|cookie|uid|user id)""?\s*[:=]\s*)(""[^""]*""|'[^']*'|[^\s;,&""']+)", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex NamedSecret();
    [GeneratedRegex(@"[^\s@<>""'(),;:=]+@[^\s@<>""'(),;:]+\.[A-Za-z]{2,}", RegexOptions.None, 1000)]
    private static partial Regex Email();
    [GeneratedRegex(@"(?<![A-Za-z0-9])(?:[0-9A-Fa-f]{32,}|[A-Za-z0-9+_-]{40,}={0,2})(?![A-Za-z0-9])", RegexOptions.None, 1000)]
    private static partial Regex LooksSecret();

    public static string Redact(string text)
    {
        if (text.Length > 4000) text = text[..Math.Max(0, text.LastIndexOf(' ', 4000))] + " ...";
        try
        {
            text = ConnectionString().Replace(text, "[connection string]");
            text = Bearer().Replace(text, "Bearer [removed]");
            text = NamedSecret().Replace(text, "$1[removed]");
            text = Email().Replace(text, "[email]");
            return LooksSecret().Replace(text, "[removed]");
        }
        catch (RegexMatchTimeoutException) { return "[a line that could not be checked]"; }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
