using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using log4net;

namespace wServer.realm
{
    public static class LogicWatchdog
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(LogicWatchdog));

        public const int StallMs = 5000;
        private const int CheckMs = 1000;
        private static Thread thread;

        public static void Start(RealmManager manager)
        {
            if (thread != null) return;
            thread = new Thread(() => Watch(manager)) { Name = "LogicWatchdog", IsBackground = true };
            thread.Start();
        }

        private static void Watch(RealmManager manager)
        {
            long stalledSince = -1;
            while (!manager.Terminating)
            {
                Thread.Sleep(CheckMs);
                long last = LogicTicker.LastLoopAt;
                if (last < 0) continue;
                long gap = LogicTicker.ServerMs - last;
                if (gap < StallMs)
                {
                    if (stalledSince >= 0)
                        log.InfoFormat("Logic loop running again after {0} ms", LogicTicker.ServerMs - stalledSince);
                    stalledSince = -1;
                    continue;
                }
                if (stalledSince == last) continue;
                stalledSince = last;
                var world = LogicTicker.TickingWorld;
                log.WarnFormat("Logic loop has not begun a pass for {0} ms (logic thread {1}): {2}{3}{4}", gap, LogicTicker.LogicThreadId,
                    LogicTicker.Phase, world == null ? "" : " in " + world.Name + "(" + world.Id + ")",
                    LogicTicker.WaitingFor == null ? "" : ", waiting for " + LogicTicker.WaitingFor);
                Dump();
            }
        }

        private static void Dump()
        {
            try
            {
                string exe = FindStackDump();
                if (exe == null) { log.Info(@"No stack dump: tools\StackDump\bin\Release\net10.0\StackDump.exe is not built"); return; }
                Directory.CreateDirectory("logs");
                string file = Path.GetFullPath(Path.Combine("logs", "stall-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt"));
                var p = Process.Start(new ProcessStartInfo(exe, Process.GetCurrentProcess().Id + " \"" + file + "\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                if (p != null && p.WaitForExit(30000))
                    log.WarnFormat("Stack dump of every thread written to {0}", file);
                else
                    log.Warn("The stack dump did not finish within 30 s");
            }
            catch (Exception ex)
            {
                log.Warn("Stack dump failed", ex);
            }
        }

        private static string FindStackDump()
        {
            string cfg;
            if (Program.Settings.TryGetValue("stackDump", out cfg) && !string.IsNullOrWhiteSpace(cfg))
                return File.Exists(cfg) ? cfg : null;
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            for (int i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
            {
                string exe = Path.Combine(dir.FullName, "tools", "StackDump", "bin", "Release", "net10.0", "StackDump.exe");
                if (File.Exists(exe)) return exe;
            }
            return null;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
