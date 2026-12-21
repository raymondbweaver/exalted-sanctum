using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using db;
using log4net;
using log4net.Config;
using wServer.networking;
using wServer.realm;
using System.Timers;

namespace wServer
{
    internal static class Program
    {
        internal static SimpleSettings Settings;

        private static readonly ILog log = LogManager.GetLogger("Server");
        public static readonly DateTime StartTime = DateTime.Now;
        public static RealmManager manager = new RealmManager(0, 0);

        public static int serverTPS = 5;
        public static int serverMaxClients = 100;
        public static int Port = 2050;
        public static string serverDatabaseConnString = "Server=127.0.0.1;Database=;uid=;password=;max pool size=30"; 

        [System.Runtime.InteropServices.DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint uMilliseconds);

        public static string ReleaseVersion()
        {
            try { return File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VERSION")).Trim(); }
            catch (Exception) { return "?"; }
        }

        private static void Main(string[] args)
        {
            char? slotLetter = WorldSlot.LetterFrom(args);
            GlobalContext.Properties["LogName"] = "wserver" + WorldSlot.Suffix(slotLetter);
            GlobalContext.Properties["PerfName"] = "perf" + WorldSlot.Suffix(slotLetter);
            XmlConfigurator.ConfigureAndWatch(new FileInfo("log4net.config"));

            System.Runtime.ExceptionServices.ExceptionHandling.SetUnhandledExceptionHandler(ex =>
            {
                log.Fatal("Unhandled exception:", ex);
                return true;
            });
            AppDomain.CurrentDomain.UnhandledException += (s, e) => log.Fatal("Unhandled exception:", e.ExceptionObject as Exception);
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                log.Error("Unobserved task exception:", e.Exception);
                e.SetObserved();
            };

            try { timeBeginPeriod(1); } catch { }
            wServer.realm.TickJitter.KeepTimerResolution();

            System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
            wServer.realm.TickProfile.Start();
            System.Threading.Tasks.Task.Run(() => wServer.realm.Sight.Warm());

            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Thread.CurrentThread.Name = "Entry";

            using (Settings = new SimpleSettings("wServer"))
            {
                string perfText;
                Settings.TryGetValue("perfLog", out perfText);
                PerfLog.Mode = PerfLog.Parse(perfText);
                WorldSlot slot = null;
                if (slotLetter != null)
                {
                    Settings.WriteBack = false;
                    slot = WorldSlot.Create(slotLetter.Value, Settings, Settings.GetValue<int>("port", "2050"));
                }
                serverDatabaseConnString = Settings.GetValue("conn");
                realm.KeyStars.Read(Settings);
                int tickMs = Math.Max(50, Settings.GetValue<int>("tickMs", "100"));
                serverTPS = Math.Max(1, 1000 / tickMs);
                string oldTps;
                if (Settings.TryGetValue("tps", out oldTps))
                    log.WarnFormat("wServer.cfg: 'tps:{0}' is no longer read; the tick is tickMs ({1} ms)", oldTps, 1000 / serverTPS);
                serverMaxClients = Settings.GetValue<int>("maxClient", "100");
                wServer.realm.worlds.OryxCastle.InfestedOn = Settings.GetValue<bool>("infestedCastle", "true");
                wServer.realm.ParallelNewTick.On = Settings.GetValue<bool>("parallelNewTick", "true");
                wServer.realm.World.ActivateToView = Settings.GetValue<bool>("activationToView", "true");
                wServer.realm.LogicTicker.FineWait = Settings.GetValue<bool>("fineTickWait", "true");
                if (!Database.MigrateAtStart(serverDatabaseConnString, Settings.GetValue<bool>("schemaAhead", "false"), ReleaseVersion()))
                {
                    LogManager.Shutdown();
                    Environment.Exit(1);
                }
                try { using (var db = new Database(serverDatabaseConnString)) { db.EnsureSchema(); db.DeleteExpiredGifts(); } }
                catch (Exception ex) { log.Error("The schema check failed (the columns and defaults Database.EnsureSchema keeps may be missing)", ex); }

                wServer.realm.worlds.RealmMap.LogChoice();
                manager = new RealmManager(serverMaxClients, serverTPS);
                if (slot != null) manager.SetWorldIdBase(slot.WorldIdBase);

                manager.Initialize();
                try { using (var db = new Database(serverDatabaseConnString)) db.MigrateGraveSet(manager.GameData.Wardrobe.SoldStones()); }
                catch (Exception ex) { log.Error("The gravestone set could not be moved to ownedGraves", ex); }
                try
                {
                    bool migrated;
                    var classes = manager.GameData.ObjectDescs.Values.Where(d => d.Player).Select(d => d.ObjectType).ToList();
                    int off;
                    using (var db = new Database(serverDatabaseConnString)) off = db.CharactersOffClasses(classes, out migrated);
                    if (off > 0 || !migrated)
                        log.Warn(off + " living characters are on no class number of the data" + (migrated ? "" : ", and the class move of #710 is not recorded") +
                            ": stop the servers and run tools/typeids/migrate-db.ps1 -Database <this database> -Apply");
                }
                catch (Exception ex) { log.Error("The class number check failed", ex); }
                if (Settings.GetValue<bool>("warmup", "true"))
                    try { Warmup.Run(); } catch (Exception ex) { log.Error("Warm-up failed", ex); }
                WorldDrain.ClearStaleRequest();
                manager.Run();

                Port = slot != null ? slot.OwnPort : Settings.GetValue<int>("port", "2050");
                Database.LockOwner = Environment.MachineName + ":" + Port + ":" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                TlsFront.Configure(Settings);
                var server = new Server(manager, Port);
                WebSocketFront.Configure(Settings, Port);
                int wsOwn = WebSocketFront.Port > 0 ? (slot != null ? slot.OwnPort + 1000 : WebSocketFront.Port) : 0;
                var wsServer = wsOwn > 0 ? new Server(manager, wsOwn, true) : null;

                Console.CancelKeyPress += (sender, e) => e.Cancel = true;

                server.Start();
                slot?.Start(manager);
                wsServer?.Start();
                log.Info("Exalted Sanctum v" + ReleaseVersion() + ": server initialized.");
                string oldRestart;
                if (Settings.TryGetValue("restartMinutes", out oldRestart))
                    log.WarnFormat("wServer.cfg: 'restartMinutes:{0}' is no longer read; the world server does not restart by itself", oldRestart);

                var stopped = new ManualResetEvent(false);
                new Thread(() => { db.StopSignal.Wait(manager.Drain.FromLine); stopped.Set(); }) { IsBackground = true, Name = "Stop signal" }.Start();
                WaitHandle.WaitAny(new WaitHandle[] { stopped, manager.Drain.Finished });
                if (manager.Drain.Finished.WaitOne(0)) manager.Drain.Release();

                log.Info("Terminating...");
                slot?.Stop();
                server.Stop();
                wsServer?.Stop();
                manager.Stop();
                db_Flush();
                log.Info("Server terminated.");
            }
        }

        private static void db_Flush()
        {
            if (!DatabaseHandler.WaitForPending(15000))
                log.Warn("Some database writes were still pending after 15 s.");
        }

        private static void SaveEveryoneAndExit()
        {
            var accounts = new System.Collections.Generic.List<Account>();
            try
            {
                foreach (var c in manager.Clients.Values)
                {
                    if (c.Account != null) accounts.Add(c.Account);
                    c.Save(true);
                }
                log.InfoFormat("Restarting: saved and released {0} accounts", accounts.Count);
                db_Flush();
                using (var conn = new Database(serverDatabaseConnString))
                    foreach (var acc in accounts) conn.UnlockAccount(acc);
            }
            catch (Exception ex) { log.Error("Save before restart failed:", ex); }
            Environment.Exit(-1);
        }

        internal static void AutoRestartc(object sender, ElapsedEventArgs e)
        {
            SaveEveryoneAndExit();
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
