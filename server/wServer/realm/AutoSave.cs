using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using log4net;

namespace wServer.realm
{
    public class AutoSave
    {
        public RealmManager Manager { get; private set; }

        public static RealmTime CurrentTime;
        private readonly ConcurrentQueue<Action<RealmTime>>[] pendings;
        private static readonly ILog log = LogManager.GetLogger(typeof(AutoSave));
        private bool Saved = true;

        public AutoSave(RealmManager manager)
        {
            Manager = manager;
            pendings = new ConcurrentQueue<Action<RealmTime>>[5];
            for (var i = 0; i < 5; i++)
                pendings[i] = new ConcurrentQueue<Action<RealmTime>>();
        }

        public void TickLoop()
        {
            log.Info("AutoSave started.");
            const int saveIntervalMS = 115000;
            var watch = Stopwatch.StartNew();
            long nextSave = saveIntervalMS;
            while (!Manager.Terminating)
            {
                System.Threading.Thread.Sleep(500);
                if (watch.ElapsedMilliseconds < nextSave) continue;
                nextSave = watch.ElapsedMilliseconds + saveIntervalMS;

                int saved = 0;
                foreach (var i in Manager.Clients.Values)
                {
                    try
                    {
                        if (i.Player == null || i.Player.Owner == null) continue;
                        i.Save();
                        saved++;
                    }
                    catch (Exception ex)
                    {
                        log.Error("AutoSave failed for " + i.Describe(), ex);
                    }
                }
                if (saved > 0) log.InfoFormat("AutoSave queued {0} character saves.", saved);
            }
            log.Info("AutoSave stopped.");
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
