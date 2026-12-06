using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Threading;

namespace ExaltedSanctum.Service
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            var supervisor = new Supervisor(AppDomain.CurrentDomain.BaseDirectory, args);
            if (args.Length > 0 && args[0] == "run")
            {
                Console.CancelKeyPress += (s, e) => { e.Cancel = true; supervisor.Stop(); };
                supervisor.Start();
                Console.WriteLine("Running; press Enter or Ctrl+C to stop.");
                var input = new Thread(() => { Console.ReadLine(); supervisor.Stop(); }) { IsBackground = true };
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
            supervisor.Stop();
        }

        protected override void OnShutdown() => OnStop();
    }

    internal sealed class Supervisor
    {
        public const int StopBudgetMs = 90000;

        private sealed class Child
        {
            public string Name, File, Arguments, StdoutLog;
            public bool StopsOnStdin;
            public int StopWaitMs;
            public Process Process;
            public DateTime Started, NextStart;
            public int QuickExits;
            public string LastError;
        }

        private readonly string folder;
        private readonly int platformPort = 8090;
        private readonly string platformArguments = "";
        private readonly List<Child> children = new List<Child>();
        private readonly ManualResetEvent stopping = new ManualResetEvent(false);
        public readonly ManualResetEvent Stopped = new ManualResetEvent(false);
        private readonly object logLock = new object();
        private readonly string logs;
        private Thread loop;
        private IntPtr job = IntPtr.Zero;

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
            children.Add(new Child { Name = "wServer.exe", File = Path.Combine(folder, "wServer.exe"), Arguments = "", StopsOnStdin = true, StopWaitMs = 60000 });
            loop = new Thread(Run) { Name = "Supervisor", IsBackground = true };
            loop.Start();
        }

        private void Run()
        {
            try
            {
                Log("Service starting in " + folder);
                var migrate = Launch(children[0].File, children[0].Arguments + " --migrate", null, false);
                if (!migrate.WaitForExit(120000) || migrate.ExitCode != 0) Log("Platform migration failed (exit " + (migrate.HasExited ? migrate.ExitCode.ToString() : "timeout") + ")");
                StartChild(children[0]);
                WaitReady();
                if (stopping.WaitOne(0)) return;
                StartChild(children[1]);
                if (stopping.WaitOne(5000)) return;
                StartChild(children[2]);
                while (!stopping.WaitOne(500))
                {
                    foreach (var child in children)
                    {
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
            }
            catch (Exception error) { Log("Supervisor failed: " + error); }
        }

        private void WaitReady()
        {
            for (int attempt = 0; attempt < 120 && !stopping.WaitOne(0); attempt++)
            {
                try
                {
                    var request = (HttpWebRequest)WebRequest.Create($"http://127.0.0.1:{platformPort}/health/ready");
                    request.Timeout = 2000;
                    using (var reply = (HttpWebResponse)request.GetResponse())
                        if (reply.StatusCode == HttpStatusCode.OK) { Log("Platform ready on port " + platformPort); return; }
                }
                catch (WebException) { }
                if (stopping.WaitOne(500)) return;
            }
            Log("Platform not ready after 60 s; starting the game servers anyway (see logs\\platform-error.log)");
        }

        private Process Launch(string file, string arguments, Child child, bool stdin)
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
            var name = child != null ? child.Name : "platform-migrate";
            var outLog = child?.StdoutLog;
            var errLog = Path.Combine(logs, (child != null && child.Name == "platform" ? "platform" : Path.GetFileNameWithoutExtension(name)) + "-error.log");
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

        public void Stop()
        {
            if (stopping.WaitOne(0)) return;
            stopping.Set();
            loop?.Join(10000);
            Log("Service stopping");
            for (int i = children.Count - 1; i >= 0; i--)
            {
                var child = children[i];
                var process = child.Process;
                if (process == null || process.HasExited) continue;
                try
                {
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
// Last modified by raymond at 12:52 AM EST December 6th, 2026
