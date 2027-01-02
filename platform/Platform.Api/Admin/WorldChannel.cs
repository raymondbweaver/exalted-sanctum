using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text.Json;

namespace ExaltedSanctum.Platform.Admin;

public sealed record WorldAnswer(string Slot, bool Ok, string Error, JsonElement Data);

public sealed partial class WorldChannel(string folder, ILogger<WorldChannel> log)
{
    private const int MaxAnswer = 4 * 1024 * 1024;
    private static readonly string[] Slots = ["", "a", "b"];
    private static readonly TimeSpan Connect = TimeSpan.FromMilliseconds(700), Answer = TimeSpan.FromSeconds(12);

    private sealed record Address(string Slot, string Pipe, string Key);

    private IEnumerable<Address> Running()
    {
        foreach (var slot in Slots)
        {
            var file = Path.Combine(folder, slot.Length == 0 ? "channel.key" : "channel-" + slot + ".key");
            string[] lines;
            try { if (!File.Exists(file)) continue; lines = File.ReadAllLines(file); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                log.LogWarning("The world server's channel file {File} cannot be read ({ErrorType})", Path.GetFileName(file), error.GetType().Name);
                continue;
            }
            string? Value(string name) => lines.FirstOrDefault(line => line.StartsWith(name + "=", StringComparison.Ordinal))?[(name.Length + 1)..];
            if (Value("pipe") is { Length: > 0 } pipe && Value("key") is { Length: > 0 } key && Alive(Value("pid"))) yield return new Address(slot, pipe, key);
        }
    }

    private static bool Alive(string? pid)
    {
        if (!int.TryParse(pid, out var id)) return false;
        try { using var process = System.Diagnostics.Process.GetProcessById(id); return true; }
        catch (ArgumentException) { return false; }
    }

    public async Task<List<WorldAnswer>> Ask(string operation, object? arguments, AdminCaller by, CancellationToken cancellation = default, string? only = null)
    {
        var answers = await Task.WhenAll(Running().Where(world => only == null || world.Slot == only).ToList().Select(world => Ask(world, operation, arguments, by, cancellation)));
        return answers.Where(answer => answer != null).ToList()!;
    }

    private async Task<WorldAnswer?> Ask(Address world, string operation, object? arguments, AdminCaller by, CancellationToken cancellation)
    {
        await using var pipe = new NamedPipeClientStream(".", world.Pipe, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        try { await pipe.ConnectAsync(Connect, cancellation); }
        catch (Exception error) when (error is TimeoutException or IOException) { return null; }
        catch (UnauthorizedAccessException) { return Failed(world, "The world server runs under another Windows account than the platform."); }
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            limit.CancelAfter(Answer);
            var request = JsonSerializer.SerializeToUtf8Bytes(new { key = world.Key, op = operation, args = arguments, by = by.Name, byId = by.Id });
            var length = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(length, request.Length);
            await pipe.WriteAsync(length, limit.Token);
            await pipe.WriteAsync(request, limit.Token);
            await pipe.ReadExactlyAsync(length, limit.Token);
            int size = BinaryPrimitives.ReadInt32LittleEndian(length);
            if (size is <= 0 or > MaxAnswer) return Failed(world, "The world server's answer had a length of " + size + ".");
            var answer = new byte[size];
            await pipe.ReadExactlyAsync(answer, limit.Token);
            using var json = JsonDocument.Parse(answer);
            var root = json.RootElement;
            bool ok = root.GetProperty("ok").GetBoolean();
            return new WorldAnswer(world.Slot, ok, ok ? "" : root.GetProperty("error").GetString() ?? "", ok ? root.GetProperty("data").Clone() : default);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { return Failed(world, "The world server did not answer in " + Answer.TotalSeconds + " seconds."); }
        catch (Exception error) when (error is IOException or JsonException or KeyNotFoundException) { return Failed(world, "The world server closed the channel without an answer."); }
    }

    private static WorldAnswer Failed(Address world, string why) => new(world.Slot, false, why, default);
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
