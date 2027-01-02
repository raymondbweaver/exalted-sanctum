using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ExaltedSanctum.Security;
using log4net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace wServer.realm
{
    internal sealed partial class AdminChannel
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(AdminChannel));
        private const int MaxRequest = 16 * 1024, ReadMs = 5000, AnswerMs = 10000, WriteMs = 5000, Connections = 4;

        internal sealed class Asker { public string Name; public int AccountId; }

        private sealed class Operation { public Func<JObject, Asker, JToken> Run; public bool OnLogicThread; public Func<JObject, Asker, Task<JToken>> Later; }

        private readonly Dictionary<string, Operation> operations = new Dictionary<string, Operation>(StringComparer.Ordinal);
        private readonly RealmManager manager;
        private readonly string file, pipeName;
        private readonly byte[] key;
        private readonly CancellationTokenSource stopping = new CancellationTokenSource();
        private readonly Task[] listeners = new Task[Connections];
        private long lastRefusal = -60000;

        private AdminChannel(RealmManager manager)
        {
            this.manager = manager;
            file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "channel" + WorldSlot.FileSuffix + ".key");
            pipeName = "exalted-sanctum-" + Hex(16);
            key = Encoding.ASCII.GetBytes(Hex(32));
            Add("commands", false, (args, by) => AdminConsole.List(manager));
            AddLater("command", (args, by) => AdminConsole.Give(manager, args, by));
            Add("moderate", true, (args, by) => AdminConsole.Apply(manager, args, by));
            Add("status", false, (args, by) => AdminStatus.Read(manager));
            AddPanels();
        }

        private static string Hex(int bytes) { return Convert.ToHexString(RandomNumberGenerator.GetBytes(bytes)); }

        private void Add(string name, bool onLogicThread, Func<JObject, Asker, JToken> run)
        {
            operations.Add(name, new Operation { Run = run, OnLogicThread = onLogicThread });
        }

        private void AddLater(string name, Func<JObject, Asker, Task<JToken>> run)
        {
            operations.Add(name, new Operation { Later = run });
        }

        public static AdminChannel Start(RealmManager manager)
        {
            if (!SwitchedOn()) return null;
            try
            {
                var channel = new AdminChannel(manager);
                PrivateFile.Write(channel.file, "pipe=" + channel.pipeName + "\r\nkey=" + Encoding.ASCII.GetString(channel.key) + "\r\npid=" + Environment.ProcessId + "\r\n", true, new[] { PrivateFile.Me });
                for (int i = 0; i < Connections; i++) channel.listeners[i] = Task.Run(channel.Listen, CancellationToken.None);
                log.Info("Admin channel open (server.cfg adminSite:true)");
                return channel;
            }
            catch (Exception ex) { log.Error("The admin channel could not be opened; the website's admin area will not reach this server", ex); return null; }
        }

        private static bool SwitchedOn()
        {
            try
            {
                foreach (var line in File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "server.cfg")))
                    if (line.StartsWith("adminSite:", StringComparison.Ordinal)) return line.Substring(10).Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
            }
            catch (IOException) { }
            return false;
        }

        public void Stop()
        {
            stopping.Cancel();
            try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (Task.WaitAll(listeners, 2000, CancellationToken.None)) stopping.Dispose();
        }

        private async Task Listen()
        {
            while (!stopping.IsCancellationRequested)
            {
                try
                {
                    using (var pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, Connections, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly))
                    {
                        await pipe.WaitForConnectionAsync(stopping.Token);
                        await Serve(pipe);
                    }
                }
                catch (OperationCanceledException) { }
                catch (IOException) { }
                catch (Exception ex)
                {
                    log.Error("Admin channel", ex);
                    await Task.Delay(1000, CancellationToken.None);
                }
            }
        }

        private async Task Serve(NamedPipeServerStream pipe)
        {
            byte[] request;
            using (var limit = CancellationTokenSource.CreateLinkedTokenSource(stopping.Token))
            {
                limit.CancelAfter(ReadMs);
                var length = new byte[4];
                await pipe.ReadExactlyAsync(length, limit.Token);
                int size = BitConverter.ToInt32(length, 0);
                if (size <= 0 || size > MaxRequest) { Refuse("a request of " + size + " bytes"); return; }
                request = new byte[size];
                await pipe.ReadExactlyAsync(request, limit.Token);
            }
            JObject asked;
            string given;
            try { asked = JObject.Parse(Encoding.UTF8.GetString(request)); given = (string)asked["key"] ?? ""; }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException || ex is InvalidCastException) { Refuse("a request that is no JSON"); return; }
            if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), key)) { Refuse("a wrong key"); return; }

            var answer = Encoding.UTF8.GetBytes((await Answer(asked)).ToString(Formatting.None));
            using (var limit = CancellationTokenSource.CreateLinkedTokenSource(stopping.Token))
            {
                limit.CancelAfter(WriteMs);
                await pipe.WriteAsync(BitConverter.GetBytes(answer.Length), limit.Token);
                await pipe.WriteAsync(answer, limit.Token);
                await pipe.FlushAsync(limit.Token);
                if (await pipe.ReadAsync(new byte[1], limit.Token) > 0) Refuse("a second request on one connection");
            }
        }

        private void Refuse(string what)
        {
            long now = Environment.TickCount64, last = Interlocked.Read(ref lastRefusal);
            if (now - last >= 60000 && Interlocked.CompareExchange(ref lastRefusal, now, last) == last) log.Warn("Admin channel: refused " + what);
        }

        private static JObject Failed(string why) { return new JObject { ["ok"] = false, ["error"] = why }; }

        private async Task<JObject> Answer(JObject asked)
        {
            Operation operation;
            string name = asked["op"]?.Type == JTokenType.String ? (string)asked["op"] : "";
            if (!operations.TryGetValue(name, out operation)) return Failed("This world server has no such operation.");
            var args = asked["args"] as JObject ?? new JObject();
            var by = new Asker { Name = asked["by"]?.Type == JTokenType.String ? (string)asked["by"] : "?", AccountId = asked["byId"]?.Type == JTokenType.Integer ? (int)asked["byId"] : 0 };
            if (operation.Later != null) return await AnswerLater(name, operation.Later(args, by));
            var done = new TaskCompletionSource<JObject>(TaskCreationOptions.RunContinuationsAsynchronously);
            int state = 0;
            Action run = () =>
            {
                if (Interlocked.CompareExchange(ref state, 1, 0) != 0) return;
                try { done.TrySetResult(new JObject { ["ok"] = true, ["data"] = operation.Run(args, by) }); }
                catch (ArgumentException ex) { done.TrySetResult(Failed(ex.Message)); }
                catch (Exception ex)
                {
                    log.Error("Admin channel: " + name + " failed", ex);
                    done.TrySetResult(Failed("It failed on the world server: " + ex.GetType().Name + "."));
                }
            };
            if (operation.OnLogicThread) manager.Logic.AddPromptAction(t => run()); else run();
            if (await Task.WhenAny(done.Task, Task.Delay(AnswerMs, stopping.Token)) == done.Task) return await done.Task;
            return Interlocked.CompareExchange(ref state, 2, 0) == 0
                ? Failed("The world server's logic thread was busy for " + AnswerMs / 1000 + " seconds; nothing was done.")
                : Failed("It has begun and is not done after " + AnswerMs / 1000 + " seconds; the log will say how it ends.");
        }

        private async Task<JObject> AnswerLater(string name, Task<JToken> work)
        {
            if (await Task.WhenAny(work, Task.Delay(AnswerMs, stopping.Token)) != work)
                return Failed("It is not done after " + AnswerMs / 1000 + " seconds; the log will say how it ends.");
            try { return new JObject { ["ok"] = true, ["data"] = await work }; }
            catch (ArgumentException ex) { return Failed(ex.Message); }
            catch (Exception ex)
            {
                log.Error("Admin channel: " + name + " failed", ex);
                return Failed("It failed on the world server: " + ex.GetType().Name + ".");
            }
        }
    }

    internal static class AdminStatus
    {
        private const int MostPlayers = 500;
        private static readonly string version = Program.ReleaseVersion();

        public static JToken Read(RealmManager manager)
        {
            var players = new JArray();
            var perWorld = new Dictionary<int, int>();
            int online = 0;
            foreach (var client in manager.Clients.Values)
            {
                var player = client.Player;
                var world = player?.Owner;
                if (world == null || client.Account == null) continue;
                online++;
                int n;
                perWorld.TryGetValue(world.Id, out n);
                perWorld[world.Id] = n + 1;
                if (players.Count < MostPlayers)
                    players.Add(new JObject { ["id"] = client.Account.AccountId, ["name"] = client.Account.Name, ["rank"] = client.Account.Rank, ["world"] = world.Name, ["worldId"] = world.Id });
            }
            var open = new JArray(manager.Worlds.Where(w => w.Key > 0 || perWorld.ContainsKey(w.Key))
                .Where(w => w.Value is worlds.GameWorld || perWorld.ContainsKey(w.Key))
                .Select(w => new JObject { ["id"] = w.Key, ["name"] = w.Value.Name, ["players"] = perWorld.TryGetValue(w.Key, out var n) ? n : 0, ["realm"] = w.Value is worlds.GameWorld }));
            var status = new JObject
            {
                ["version"] = version,
                ["testBuild"] = false,
                ["pid"] = Environment.ProcessId,
                ["startedAt"] = Program.StartTime.ToUniversalTime(),
                ["port"] = Program.Port,
                ["draining"] = manager.Drain.Active,
                ["online"] = online,
                ["maxPlayers"] = manager.MaxClient,
                ["players"] = players,
                ["worlds"] = open,
                ["worldCount"] = manager.Worlds.Count(w => w.Key != 0),
                ["loopAgeMs"] = LogicTicker.ServerMs - LogicTicker.LastLoopAt,
                ["workingSetMb"] = Environment.WorkingSet >> 20,
                ["heapMb"] = GC.GetTotalMemory(false) >> 20,
                ["pcMemoryPercent"] = TickJitter.MemoryLoad(),
            };
            var tick = LogicTicker.LastWindow;
            if (tick != null)
                status["tick"] = new JObject
                {
                    ["at"] = tick.At, ["ticks"] = tick.Ticks, ["budgetMs"] = tick.BudgetMs, ["busyAverageMs"] = Math.Round(tick.BusyAverageMs, 2), ["busy95Ms"] = tick.Busy95Ms,
                    ["busyMaxMs"] = tick.BusyMaxMs, ["overBudget"] = tick.OverBudget, ["late"] = tick.Late,
                };
            return status;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
