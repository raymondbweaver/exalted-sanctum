using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace ExaltedSanctum.Platform.Admin;

public sealed record PluginReport(string Verdict, string Text, int Refused, int Closed, int Warnings)
{
    public bool Loads => Verdict is "ok" or "closed";
}

public sealed class PluginChecker(string serverFolder)
{
    private static readonly TimeSpan Longest = TimeSpan.FromMinutes(3);
    private const int MaxOutput = 8 << 20;
    private readonly string program = Path.Combine(serverFolder, "plugin-checker", "PluginHarness.exe");

    public bool There => File.Exists(program);

    public async Task<PluginReport> Check(string zip, IEnumerable<string> beside)
    {
        if (!There) return Unchecked("This server has no plugin checker (plugin-checker\\ beside the servers), so nothing can be installed from here.");
        var start = new ProcessStartInfo(program)
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(program)!, StandardOutputEncoding = Encoding.UTF8,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        start.Environment["DOTNET_GCHeapHardLimit"] = "60000000";
        start.ArgumentList.Add(zip);
        foreach (var other in beside) start.ArgumentList.Add(other);
        start.ArgumentList.Add("--json");
        try
        {
            using var process = Process.Start(start) ?? throw new InvalidOperationException();
            using var limit = new CancellationTokenSource(Longest);
            try
            {
                process.StandardInput.Close();
                try { process.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception error) when (error is Win32Exception or InvalidOperationException) { }
                var errors = Drain(process.StandardError, limit.Token);
                var output = await Drain(process.StandardOutput, limit.Token);
                await errors;
                await process.WaitForExitAsync(limit.Token);
                return Read(output);
            }
            finally { if (!process.HasExited) process.Kill(true); }
        }
        catch (OperationCanceledException) { return Unchecked("The checker was not done after " + Longest.TotalMinutes + " minutes."); }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or IOException) { return Unchecked("The checker could not be run (" + error.GetType().Name + ")."); }
    }

    private static PluginReport Unchecked(string why) => new("unchecked", why, 0, 0, 0);

    private static async Task<string> Drain(StreamReader from, CancellationToken cancellation)
    {
        var text = new StringBuilder();
        var part = new char[16384];
        int read;
        while ((read = await from.ReadAsync(part, cancellation)) > 0) if (text.Length < MaxOutput) text.Append(part, 0, read);
        return text.ToString();
    }

    private static PluginReport Read(string output)
    {
        try
        {
            using var json = JsonDocument.Parse(output);
            var root = json.RootElement;
            int Count(string kind) => root.GetProperty("findings").EnumerateArray().Count(f => f.GetProperty("kind").GetString() == kind);
            return new PluginReport(root.GetProperty("verdict").GetString() ?? "unchecked", root.GetProperty("text").GetString() ?? "", Count("refused"), Count("closed"), Count("warning"));
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException) { return Unchecked("The checker broke off without a report."); }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
