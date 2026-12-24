using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using log4net;

namespace wServer.realm
{
    public class AutoSave
    {
        public RealmManager Manager { get; private set; }

        private static readonly ILog log = LogManager.GetLogger(typeof(AutoSave));

        public AutoSave(RealmManager manager)
        {
            Manager = manager;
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

                int saved = SaveAll();
                if (saved > 0) log.InfoFormat("AutoSave queued {0} character saves.", saved);
            }
            log.Info("AutoSave stopped.");
        }

        internal int SaveAll()
        {
            int saved = 0;
            foreach (var i in Manager.Clients.Values)
            {
                try
                {
                    if (i.Player == null || i.Player.Owner == null) continue;
                    var client = i;
                    Manager.Logic.AddPendingAction(t => client.Save());
                    saved++;
                }
                catch (Exception ex)
                {
                    log.Error("AutoSave failed for " + i.Describe(), ex);
                }
            }
            return saved;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
