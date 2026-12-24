using System;
using log4net;
using wServer.networking.svrPackets;

namespace wServer.realm
{
    public sealed class RestartCountdown
    {
        public const int MaxMinutes = 60;
        private const int DrainSeconds = 10;
        private const byte NoticeFlag = 34;
        private static readonly ILog log = LogManager.GetLogger(typeof(RestartCountdown));

        private readonly RealmManager manager;
        private bool running;
        private DateTime end;
        private double minuteMs;
        private int next;

        public RestartCountdown(RealmManager manager) { this.manager = manager; }

        public string Start(int minutes, int secondsPerMinute, string by)
        {
            if (manager.Drain.Active || manager.Drain.Finished.WaitOne(0)) return "The server is already draining.";
            minuteMs = secondsPerMinute * 1000.0;
            end = DateTime.UtcNow.AddMilliseconds(minutes * minuteMs);
            next = minutes;
            running = true;
            log.InfoFormat("Restart in {0} minutes, asked by {1}", minutes, by);
            return "The server restarts in " + Minutes(minutes) + ". /restart cancel stops it.";
        }

        public string Cancel(string by)
        {
            if (!running) return manager.Drain.Active ? manager.Drain.Cancel(by) : "No restart is counting down.";
            running = false;
            log.InfoFormat("Restart countdown cancelled by {0}", by);
            manager.Chat.Announce("The restart is cancelled.");
            return "Restart cancelled.";
        }

        public void Drop() { running = false; }

        public void Tick()
        {
            if (!running) return;
            if (manager.Drain.Active)
            {
                running = false;
                log.Info("Restart countdown ended: a drain has started");
                return;
            }
            double left = (end - DateTime.UtcNow).TotalMilliseconds;
            if (left <= 0)
            {
                running = false;
                manager.Drain.Start(DrainSeconds, "the restart countdown");
                return;
            }
            if (next < 1 || left > next * minuteMs) return;
            next = (int)Math.Ceiling(left / minuteMs);
            Notice(manager, next);
            next--;
        }

        private static string Minutes(int n) { return n + (n == 1 ? " minute" : " minutes"); }

        public static void Notice(RealmManager manager, int minutes)
        {
            string text = "This server will restart in " + Minutes(minutes) + ", please exit the game accordingly";
            foreach (var c in manager.Clients.Values)
                if (c?.Player?.Owner != null)
                    c.SendPacket(new TypedNotificationPacket { Type = NoticeType.Global, Flag = NoticeFlag, Text = text });
            log.Info("<NOTICE> " + text);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
