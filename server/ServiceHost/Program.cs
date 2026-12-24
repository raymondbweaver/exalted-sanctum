using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Threading;
using System.Threading.Tasks;

namespace ExaltedSanctum.Service
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            var supervisor = new Supervisor(AppDomain.CurrentDomain.BaseDirectory, args);
            if (args.Length > 0 && args[0] == "run")
            {
                Console.CancelKeyPress += (s, e) => { e.Cancel = true; supervisor.Stop(true); };
                supervisor.Start();
                Console.WriteLine("Running; press Enter or Ctrl+C to stop.");
                var input = new Thread(() => { Console.ReadLine(); supervisor.Stop(true); }) { IsBackground = true };
                input.Start();
                supervisor.Stopped.WaitOne();
                return 0;
            }
            ServiceBase.Run(new DeployService(supervisor));
            return 0;
        }
    }

    internal sealed class DeployService : ServiceBase
    {
        private readonly Supervisor supervisor;

        public DeployService(Supervisor supervisor)
        {
            this.supervisor = supervisor;
            ServiceName = "ExaltedSanctum";
            CanStop = true;
            CanShutdown = true;
        }

        protected override void OnStart(string[] args) => supervisor.Start();

        protected override void OnStop()
        {
            RequestAdditionalTime(Supervisor.StopBudgetMs);
            supervisor.Stop(true);
        }

        protected override void OnShutdown() => supervisor.Stop(false);

        protected override void OnCustomCommand(int command)
        {
            if (command == Supervisor.RollCommand) supervisor.RequestRoll(Supervisor.DefaultRollDrain);
        }
    }

    internal sealed class Supervisor
    {
        public const int DrainSeconds = 60;
        public const int StopBudgetMs = (DrainSeconds + 70) * 1000;

        public const int RollCommand = 128, DefaultRollDrain = 120;
        private const string RollRequestFile = "roll.request", RollResultFile = "roll.result", SlotFile = "service.slot";

        private sealed class Child
        {
            public string Name, File, Arguments, StdoutLog, ErrorLog;
            public bool StopsOnStdin, Drains;
            public int StopWaitMs;
            public Process Process;
            public DateTime Started, NextStart;
            public int QuickExits;
            public string LastError;
            public char Slot;
            public bool Retiring;
            public bool Restarting;
        }

        private readonly string folder;
        private readonly int platformPort = 8090;
        private readonly string platformArguments = "";
        private readonly List<Child> children = new List<Child>();
        private readonly ManualResetEvent stopping = new ManualResetEvent(false);
        public readonly ManualResetEvent Stopped = new ManualResetEvent(false);
        private readonly object logLock = new object();
        private readonly string logs;
        private Thread loop, rollThread;
        private IntPtr job = IntPtr.Zero;
        private bool slots;

        public Supervisor(string folder, string[] args)
        {
            this.folder = folder.TrimEnd('\\');
            logs = Path.Combine(this.folder, "logs");
            int i = Array.IndexOf(args, "--platform-port");
            if (i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out var port))
            {
                platformPort = port;
                platformArguments = $" --urls http://127.0.0.1:{port} --Mail:ActionUrl=http://127.0.0.1:{port}/account-action.html";
            }
        }

        private void Log(string text)
        {
            lock (logLock)
            {
                Directory.CreateDirectory(logs);
                var file = Path.Combine(logs, "service.log");
                Roll(file);
                System.IO.File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + Environment.NewLine);
            }
        }

        private const long RollBytes = 20L << 20;
        private readonly Dictionary<string, int> writes = new Dictionary<string, int>();
        private void Roll(string file)
        {
            int n;
            lock (writes) { writes.TryGetValue(file, out n); writes[file] = n + 1; }
            if (n % 100 != 0) return;
            try
            {
                if (!System.IO.File.Exists(file) || new FileInfo(file).Length < RollBytes) return;
                var old = Path.ChangeExtension(file, ".old.log");
                System.IO.File.Delete(old);
                System.IO.File.Move(file, old);
            }
            catch (IOException) { }
        }

        private static string Dotnet()
        {
            var installed = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "dotnet.exe");
            return System.IO.File.Exists(installed) ? installed : "dotnet";
        }

        public void Start()
        {
            Directory.CreateDirectory(logs);
            job = Job.Create();
            var assembly = Path.Combine(folder, "platform", "Platform.Api.dll");
            var contentRoot = Path.Combine(folder, "platform");
            children.Add(new Child
            {
                Name = "platform", File = Dotnet(), StopWaitMs = 0, StdoutLog = Path.Combine(logs, "platform.log"),
                Arguments = $"\"{assembly}\" --contentRoot \"{contentRoot}\"{platformArguments}",
            });
            children.Add(new Child { Name = "server.exe", File = Path.Combine(folder, "server.exe"), Arguments = "", StopsOnStdin = true, StopWaitMs = 15000 });
            slots = CfgFlag(Path.Combine(folder, "wServer.cfg"), "serviceSlots");
            children.Add(WorldChild(slots ? RememberedSlot() : '\0'));
            loop = new Thread(Run) { Name = "Supervisor", IsBackground = true };
            loop.Start();
        }

        private Child WorldChild(char slot)
        {
            return new Child
            {
                Name = slot == '\0' ? "wServer.exe" : "wServer.exe slot " + slot, File = Path.Combine(folder, "wServer.exe"),
                Arguments = slot == '\0' ? "" : "--slot " + slot, StopsOnStdin = true, Drains = true, StopWaitMs = 60000, Slot = slot,
                ErrorLog = Path.Combine(logs, slot == '\0' ? "wServer-error.log" : "wServer-" + slot + "-error.log"),
            };
        }

        private static bool CfgFlag(string file, string key)
        {
            try
            {
                foreach (var line in System.IO.File.ReadAllLines(file))
                    if (line.StartsWith(key + ":", StringComparison.Ordinal)) return line.Substring(key.Length + 1).Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
            }
            catch (IOException) { }
            return false;
        }

        private char RememberedSlot()
        {
            try { var s = System.IO.File.ReadAllText(Path.Combine(folder, SlotFile)).Trim(); if (s == "b") return 'b'; } catch (IOException) { }
            return 'a';
        }

        private void Run()
        {
            try
            {
                Log("Service starting in " + folder + (slots ? ", the world server as slot " + children[2].Slot + " (serviceSlots:true)" : ""));
                foreach (var stale in new[] { "drain.request", "drain-a.request", "drain-b.request", RollRequestFile })
                    try { if (System.IO.File.Exists(Path.Combine(folder, stale))) { System.IO.File.Delete(Path.Combine(folder, stale)); Log("Deleted " + stale + " left from before this start"); } } catch (IOException) { }
                RunMigrations();
                StartChild(children[0]);
                WaitReady();
                if (stopping.WaitOne(0)) return;
                StartChild(children[1]);
                if (stopping.WaitOne(5000)) return;
                StartChild(children[2]);
                while (!stopping.WaitOne(500))
                {
                    lock (children) Supervise();
                    PollRollRequest();
                }
            }
            catch (Exception error) { Log("Supervisor failed: " + error); }
        }

        private bool RunMigrations()
        {
            var schema = Launch(children[1].File, "--migrate", null, false, "schema-migrate");
            bool ok = true;
            if (!schema.WaitForExit(300000) || schema.ExitCode != 0) { ok = false; Log("Schema migration failed (exit " + (schema.HasExited ? schema.ExitCode.ToString() : "timeout") + "); see server.log"); }
            var migrate = Launch(children[0].File, children[0].Arguments + " --migrate", null, false);
            if (!migrate.WaitForExit(120000) || migrate.ExitCode != 0) { ok = false; Log("Platform migration failed (exit " + (migrate.HasExited ? migrate.ExitCode.ToString() : "timeout") + ")"); }
            return ok;
        }

        private void Supervise()
        {
            foreach (var child in children.ToArray())
            {
                if (child.Restarting) continue;
                if (child.Retiring)
                {
                    if (child.Process == null || child.Process.HasExited)
                    {
                        Log($"{child.Name} is gone" + (child.Process != null ? $" (exit {child.Process.ExitCode})" : "") + "; not started again (a roll)");
                        children.Remove(child);
                    }
                    continue;
                }
                if (child.Process != null && child.Process.HasExited)
                {
                    var lived = DateTime.Now - child.Started;
                    child.QuickExits = lived < TimeSpan.FromSeconds(30) ? child.QuickExits + 1 : 0;
                    var wait = TimeSpan.FromSeconds(Math.Min(60, 3 << Math.Min(child.QuickExits, 5)));
                    if (child.QuickExits == 0) wait = TimeSpan.FromSeconds(3);
                    Log($"{child.Name} exited with code {child.Process.ExitCode} after {lived:hh\\:mm\\:ss}" + (child.LastError != null ? "; its last error line: " + child.LastError : "") + $"; starting it again in {wait.TotalSeconds:0} s");
                    child.Process.Dispose();
                    child.Process = null;
                    child.NextStart = DateTime.Now + wait;
                }
                if (child.Process == null && DateTime.Now >= child.NextStart) StartChild(child);
            }
        }

        private void WaitReady()
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            for (int attempt = 0; attempt < 120 && !stopping.WaitOne(0); attempt++)
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, $"http://127.0.0.1:{platformPort}/health/ready");
                    using var reply = http.Send(request);
                    if (reply.StatusCode == HttpStatusCode.OK) { Log("Platform ready on port " + platformPort); return; }
                }
                catch (HttpRequestException) { }
                catch (TaskCanceledException) { }
                if (stopping.WaitOne(500)) return;
            }
            Log("Platform not ready after 60 s; starting the game servers anyway (see logs\\platform-error.log)");
        }

        private Process Launch(string file, string arguments, Child child, bool stdin, string label = "platform-migrate")
        {
            var info = new ProcessStartInfo(file, arguments)
            {
                WorkingDirectory = child != null && child.Name == "platform" ? Path.Combine(folder, "platform") : folder,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = stdin,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            var process = Process.Start(info);
            Job.Add(job, process);
            var name = child != null ? child.Name : label;
            var outLog = child?.StdoutLog;
            var errLog = child?.ErrorLog ?? Path.Combine(logs, (child != null && child.Name == "platform" ? "platform" : Path.GetFileNameWithoutExtension(name)) + "-error.log");
            process.OutputDataReceived += (s, e) => { if (e.Data != null && outLog != null) Append(outLog, e.Data); };
            process.ErrorDataReceived += (s, e) => { if (e.Data != null) { Append(errLog, e.Data); if (child != null && e.Data.Trim().Length > 0) child.LastError = e.Data.Trim(); } };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process;
        }

        private readonly object appendLock = new object();
        private void Append(string file, string line)
        {
            lock (appendLock)
            {
                try { Roll(file); System.IO.File.AppendAllText(file, line + Environment.NewLine); } catch (IOException) { }
            }
        }

        private void StartChild(Child child)
        {
            try
            {
                if (child.StdoutLog != null && System.IO.File.Exists(child.StdoutLog) && new FileInfo(child.StdoutLog).Length > 50L << 20)
                {
                    var old = Path.ChangeExtension(child.StdoutLog, ".old.log");
                    System.IO.File.Delete(old);
                    System.IO.File.Move(child.StdoutLog, old);
                }
                child.LastError = null;
                child.Process = Launch(child.File, child.Arguments, child, child.StopsOnStdin);
                child.Started = DateTime.Now;
                Log($"Started {child.Name} (pid {child.Process.Id})");
            }
            catch (Exception error)
            {
                Log($"Could not start {child.Name}: {error.Message}; trying again in 30 s");
                child.Process = null;
                child.NextStart = DateTime.Now.AddSeconds(30);
            }
        }

        public void RequestRoll(int drain)
        {
            try { System.IO.File.WriteAllText(Path.Combine(folder, RollRequestFile), drain.ToString()); }
            catch (Exception error) { Log("Could not write " + RollRequestFile + ": " + error.Message); }
        }

        private void PollRollRequest()
        {
            var request = Path.Combine(folder, RollRequestFile);
            if (!System.IO.File.Exists(request)) return;
            int drain = DefaultRollDrain;
            try
            {
                var text = System.IO.File.ReadAllText(request).Trim();
                if (int.TryParse(text, out var n) && n >= 1 && n <= 3600) drain = n;
                System.IO.File.Delete(request);
            }
            catch (IOException) { return; }
            if (rollThread != null && rollThread.IsAlive) { Result("refused: a roll is under way"); return; }
            rollThread = new Thread(() => Roll(drain)) { Name = "Roll", IsBackground = true };
            rollThread.Start();
        }

        private void Result(string text)
        {
            Log("Roll: " + text);
            try
            {
                var file = Path.Combine(folder, RollResultFile);
                System.IO.File.WriteAllText(file + ".tmp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + Environment.NewLine);
                System.IO.File.Move(file + ".tmp", file, true);
            }
            catch (IOException) { }
        }

        private Dictionary<string, string> ReadState(char slot)
        {
            var state = new Dictionary<string, string>();
            try
            {
                foreach (var line in System.IO.File.ReadAllLines(Path.Combine(folder, "slot-" + slot + ".state")))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) state[line.Substring(0, i)] = line.Substring(i + 1);
                }
            }
            catch (IOException) { }
            return state;
        }

        private static bool Says(Dictionary<string, string> state, string key) => state.TryGetValue(key, out var v) && v == "1";

        private bool Alive(Child child)
        {
            lock (children) return child.Process != null && !child.Process.HasExited;
        }

        private static void Tell(Process process, string line)
        {
            try { process.StandardInput.WriteLine(line); process.StandardInput.Flush(); } catch (Exception) { }
        }

        private void Restart(Child child)
        {
            Process process;
            lock (children) { child.Restarting = true; process = child.Process; }
            try
            {
                if (process != null && !process.HasExited)
                {
                    if (child.StopsOnStdin) { Tell(process, "stop"); try { process.StandardInput.Close(); } catch (Exception) { } }
                    if (!child.StopsOnStdin || !process.WaitForExit(child.StopWaitMs)) { process.Kill(); process.WaitForExit(5000); }
                }
            }
            catch (Exception error) { Log($"Restarting {child.Name}: {error.Message}"); }
            lock (children)
            {
                child.Process?.Dispose();
                child.Process = null;
                child.QuickExits = 0;
                child.NextStart = DateTime.Now;
                child.Restarting = false;
            }
            Log($"Roll: {child.Name} stopped; the loop starts the new one");
        }

        private void Roll(int drain)
        {
            try
            {
                if (!slots) { Result("refused: the world server runs without a slot. Switch once (players are let go): serviceSlots:true in wServer.cfg, then Restart-Service ExaltedSanctum"); return; }
                Child old;
                lock (children)
                {
                    if (children.Exists(c => c.Retiring && c.Process != null && !c.Process.HasExited)) { Result("refused: the last roll's old slot is still draining"); return; }
                    old = children.Find(c => c.Drains && !c.Retiring);
                }
                if (old == null || !Alive(old)) { Result("refused: no world server runs to roll from (it may be starting again; try in a minute)"); return; }
                char next = old.Slot == 'a' ? 'b' : 'a';
                Log($"Roll requested: slot {old.Slot} runs; restarting the account server and the platform on the files in the folder, then slot {next}, then slot {old.Slot}'s drain of up to {drain} s");
                if (!RunMigrations()) { Result($"failed: a migration failed (server.log, logs\\platform-error.log); slot {old.Slot} keeps running"); return; }
                Restart(children[0]);
                Restart(children[1]);
                WaitReady();
                if (stopping.WaitOne(0)) return;

                try { System.IO.File.Delete(Path.Combine(folder, "slot-" + next + ".state")); } catch (IOException) { }
                var fresh = WorldChild(next);
                lock (children) { children.Add(fresh); StartChild(fresh); }
                var until = DateTime.Now.AddSeconds(180);
                bool admits = false;
                while (!admits && DateTime.Now < until && !stopping.WaitOne(500) && Alive(fresh)) admits = Says(ReadState(next), "admits");
                if (stopping.WaitOne(0)) return;
                if (!admits)
                {
                    Process failed;
                    lock (children) { fresh.Retiring = true; failed = fresh.Process; }
                    if (failed != null) { Tell(failed, "stop"); try { if (!failed.WaitForExit(30000)) failed.Kill(); } catch (Exception) { } }
                    Result($"failed: slot {next} did not admit within 180 s (wserver-{next}.log); slot {old.Slot} keeps running");
                    return;
                }

                Process leaving;
                lock (children) { old.Retiring = true; leaving = old.Process; }
                Log($"Roll: slot {next} admits on port {(ReadState(next).TryGetValue("port", out var port) ? port : "?")}; slot {old.Slot} drains for up to {drain} s and hands its players over");
                if (leaving != null)
                {
                    Tell(leaving, "drain " + drain);
                    var deadline = DateTime.Now.AddSeconds(drain + 60);
                    while (!leaving.HasExited && DateTime.Now < deadline && !stopping.WaitOne(500)) { }
                    if (stopping.WaitOne(0)) return;
                    if (!leaving.HasExited)
                    {
                        Log($"Roll: slot {old.Slot} did not finish its drain; stopping it");
                        Tell(leaving, "stop");
                        try { if (!leaving.WaitForExit(30000)) leaving.Kill(); } catch (Exception) { }
                    }
                }
                until = DateTime.Now.AddSeconds(10);
                bool front = false;
                while (!front && DateTime.Now < until && !stopping.WaitOne(250)) front = Says(ReadState(next), "front");
                try { System.IO.File.WriteAllText(Path.Combine(folder, SlotFile), next.ToString()); } catch (IOException) { }
                Result(front ? $"rolled: slot {next} holds the front and admits; slot {old.Slot} is gone"
                             : $"rolled: slot {old.Slot} is gone, but slot {next} does not hold the front yet (wserver-{next}.log)");
            }
            catch (Exception error) { Result("failed: " + error.Message); Log("Roll failed: " + error); }
        }

        public void Stop(bool drain)
        {
            if (stopping.WaitOne(0)) return;
            stopping.Set();
            loop?.Join(10000);
            rollThread?.Join(20000);
            Log("Service stopping");
            var drained = new HashSet<Child>();
            if (drain)
            {
                foreach (var child in children)
                {
                    if (!child.StopsOnStdin || !child.Drains || child.Process == null || child.Process.HasExited) continue;
                    Log($"{child.Name}: draining, up to {DrainSeconds} s");
                    Tell(child.Process, "drain " + DrainSeconds);
                    drained.Add(child);
                }
            }
            var drainEnd = DateTime.Now.AddMilliseconds(DrainSeconds * 1000 + 45000);
            for (int i = children.Count - 1; i >= 0; i--)
            {
                var child = children[i];
                var process = child.Process;
                if (process == null || process.HasExited) continue;
                try
                {
                    if (drained.Contains(child))
                    {
                        var left = (int)Math.Max(0, (drainEnd - DateTime.Now).TotalMilliseconds);
                        if (process.WaitForExit(left)) { Log($"{child.Name} drained and stopped (exit {process.ExitCode})"); continue; }
                        Log($"{child.Name} did not finish its drain; stopping it");
                    }
                    if (child.StopsOnStdin)
                    {
                        process.StandardInput.WriteLine("stop");
                        process.StandardInput.Close();
                        if (process.WaitForExit(child.StopWaitMs)) { Log($"{child.Name} stopped"); continue; }
                        Log($"{child.Name} did not stop within {child.StopWaitMs / 1000} s; ending it");
                    }
                    process.Kill();
                    process.WaitForExit(5000);
                    if (!child.StopsOnStdin) Log($"{child.Name} stopped");
                }
                catch (Exception error) { Log($"Stopping {child.Name}: {error.Message}"); }
            }
            Log("Service stopped");
            Stopped.Set();
        }
    }

    internal static class Job
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr CreateJobObject(IntPtr attributes, string name);
        [DllImport("kernel32.dll")] private static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref ExtendedLimits info, int length);
        [DllImport("kernel32.dll")] private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

        [StructLayout(LayoutKind.Sequential)]
        private struct BasicLimits
        {
            public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass, SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ExtendedLimits
        {
            public BasicLimits Basic;
            public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
            public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
        }

        public static IntPtr Create()
        {
            var job = CreateJobObject(IntPtr.Zero, null);
            var info = new ExtendedLimits { Basic = new BasicLimits { LimitFlags = 0x2000 } };
            SetInformationJobObject(job, 9, ref info, Marshal.SizeOf(typeof(ExtendedLimits)));
            return job;
        }

        public static void Add(IntPtr job, Process process)
        {
            if (job != IntPtr.Zero) AssignProcessToJobObject(job, process.Handle);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
