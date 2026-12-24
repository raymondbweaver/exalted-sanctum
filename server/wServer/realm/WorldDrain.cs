using System;
using System.IO;
using System.Linq;
using System.Threading;
using log4net;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm
{
    public sealed class WorldDrain
    {
        public const int DefaultSeconds = 120;
        public const string RequestFile = "drain.request";
        private const int TransferGraceMs = 15000;
        private static readonly ILog log = LogManager.GetLogger(typeof(WorldDrain));

        private readonly RealmManager manager;
        private readonly object gate = new object();
        private DateTime started, deadline;
        private bool active, startSaid, halfSaid, lastSaid;
        private int noticeAt;
        private long nextPoll;

        public readonly ManualResetEvent Finished = new ManualResetEvent(false);

        public WorldDrain(RealmManager manager) { this.manager = manager; }

        public bool Active { get { lock (gate) return active; } }

        public static string RequestPath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "drain" + WorldSlot.FileSuffix + ".request"); } }

        public int HandoffPort
        {
            get
            {
                var slot = WorldSlot.Current;
                if (slot == null) return 0;
                bool draining;
                lock (gate) draining = active || Finished.WaitOne(0);
                return draining ? slot.PartnerAdmits : 0;
            }
        }

        public static ReconnectPacket ToPartner(int port)
        {
            return new ReconnectPacket { Host = "", Port = port, GameId = World.NEXUS_ID, Name = "Nexus", Key = Empty<byte>.Array };
        }

        public static void ClearStaleRequest()
        {
            try
            {
                if (!File.Exists(RequestPath)) return;
                File.Delete(RequestPath);
                log.Warn("Deleted a leftover " + RequestFile + " from before this start");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private int SecondsLeft(DateTime now) { return Math.Max(0, (int)Math.Ceiling((deadline - now).TotalSeconds)); }

        public string Start(int seconds, string by)
        {
            seconds = Math.Max(1, seconds);
            var now = DateTime.UtcNow;
            var end = now.AddSeconds(seconds);
            lock (gate)
            {
                if (Finished.WaitOne(0)) return "The server is already stopping.";
                if (active && end >= deadline) return "Already draining: the server stops in " + SecondsLeft(now) + " seconds.";
                if (!active) { started = now; halfSaid = lastSaid = false; }
                active = true;
                deadline = end;
                noticeAt = seconds / 60;
                startSaid = false;
            }
            log.InfoFormat("Drain started by {0}: new logins are refused; the server stops in {1} s, or once the last player has left", by, seconds);
            return "Draining: new logins are refused, and the server stops in " + seconds + " seconds or when the last player has left.";
        }

        public string Cancel(string by)
        {
            lock (gate)
            {
                if (Finished.WaitOne(0)) return "Too late: the server is already stopping.";
                if (!active) return "No drain is running.";
                active = false;
            }
            log.InfoFormat("Drain cancelled by {0}: logins are open again", by);
            manager.Logic.AddPromptAction(t => manager.Chat.Announce("The restart is cancelled. Logins are open again."));
            return "Drain cancelled: logins are open again.";
        }

        public void FromLine(string line)
        {
            var parts = (line ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || !parts[0].Equals("drain", StringComparison.OrdinalIgnoreCase)) return;
            Apply(parts.Length > 1 ? parts[1] : "", "stdin");
        }

        private void Apply(string what, string by)
        {
            int seconds;
            if (what.Equals("cancel", StringComparison.OrdinalIgnoreCase)) Cancel(by);
            else if (what.Length == 0) Start(DefaultSeconds, by);
            else if (int.TryParse(what, out seconds)) Start(seconds, by);
            else log.Warn("Drain request '" + what + "' from " + by + " is neither seconds nor cancel; ignored");
        }

        public string Refuses(int accountId)
        {
            int at;
            bool moving = manager.TransferTimes.TryGetValue(accountId, out at) && unchecked(Environment.TickCount - at) < TransferGraceMs;
            lock (gate)
            {
                if (Finished.WaitOne(0)) return "The server is restarting. Please log in again in a minute.";
                if (!active || moving) return null;
                return "The server is restarting in " + SecondsLeft(DateTime.UtcNow) + " seconds. Please log in again in a minute or two.";
            }
        }

        public void Tick(long tick)
        {
            try
            {
                if (tick >= nextPoll)
                {
                    nextPoll = tick + manager.Logic.TicksFor(1000);
                    ReadRequest();
                    if (Active) { HandOverNexus(); CheckEnd(); }
                }
                if (Active) Announce();
            }
            catch (Exception ex) { log.Error("Drain tick failed", ex); }
        }

        private void ReadRequest()
        {
            string text;
            try
            {
                if (!File.Exists(RequestPath)) return;
                text = File.ReadAllText(RequestPath).Trim();
                File.Delete(RequestPath);
            }
            catch (IOException) { return; }
            catch (UnauthorizedAccessException) { return; }
            Apply(text, Path.GetFileName(RequestPath));
        }

        private void HandOverNexus()
        {
            int port = HandoffPort;
            if (port == 0) return;
            int moved = 0;
            foreach (var c in manager.Clients.Values)
            {
                var p = c.Player;
                if (p == null || !(p.Owner is worlds.Nexus) || c.IsReconnecting || c.Stage != ProtocalStage.Ready) continue;
                c.Reconnect(ToPartner(port));
                moved++;
            }
            if (moved > 0) log.InfoFormat("Drain: sent {0} players from the Nexus to the partner slot (port {1})", moved, port);
        }

        private void Announce()
        {
            string say = null;
            bool cancelTrades = false;
            int minutes = 0;
            var now = DateTime.UtcNow;
            bool handing = HandoffPort > 0;
            lock (gate)
            {
                int left = SecondsLeft(now), whole = (int)Math.Round((deadline - started).TotalSeconds);
                if (!startSaid && !handing && WorldSlot.Current != null && left > 5 && (now - started).TotalSeconds < 3) return;
                if (!startSaid)
                {
                    startSaid = true;
                    halfSaid = whole <= 20;
                    lastSaid = left <= 10;
                    cancelTrades = lastSaid;
                    say = handing
                        ? "The server is updating. Your next trip to the Nexus takes you to the new server, or in " + left + " seconds you are moved there."
                        : "The server is restarting in " + left + " seconds. New logins are closed; your character is saved before it goes down.";
                }
                else if (!lastSaid && left <= 10)
                {
                    lastSaid = halfSaid = true;
                    cancelTrades = true;
                    say = handing ? "You move to the new server in 10 seconds. Open trades are cancelled." : "The server restarts in 10 seconds. Open trades are cancelled.";
                }
                else if (!halfSaid && (now - started).TotalSeconds * 2 >= whole)
                {
                    halfSaid = true;
                    if (handing) say = "You move to the new server in " + left + " seconds.";
                    else if (whole < 60) say = "The server restarts in " + left + " seconds.";
                }
                if (!handing && noticeAt > 0 && left <= noticeAt * 60)
                {
                    minutes = (left + 59) / 60;
                    noticeAt = minutes - 1;
                }
            }
            if (say != null) manager.Chat.Announce(say);
            if (minutes > 0) RestartCountdown.Notice(manager, minutes);
            if (cancelTrades)
                foreach (var c in manager.Clients.Values)
                    c.Player?.CancelTrade();
        }

        private void CheckEnd()
        {
            var now = DateTime.UtcNow;
            bool due, empty;
            lock (gate)
            {
                due = now >= deadline;
                empty = (now - started).TotalSeconds >= 3 && manager.Clients.IsEmpty &&
                    !manager.TransferTimes.Values.Any(at => unchecked(Environment.TickCount - at) < TransferGraceMs);
                if (!due && !empty) return;
                active = false;
                Finished.Set();
            }
            log.Info(due ? "Drain deadline reached: saving and releasing every player, then stopping" : "Drain: the last player has left; stopping");
        }

        public void Release()
        {
            int count = 0, port = HandoffPort;
            var handed = new System.Collections.Generic.List<Client>();
            var told = new System.Collections.Generic.List<Client>();
            var done = new ManualResetEvent(false);
            manager.Logic.AddPromptAction(t =>
            {
                try
                {
                    foreach (var c in manager.Clients.Values.ToArray())
                    {
                        if (port > 0 && c.Player != null && !c.IsReconnecting)
                        {
                            c.Reconnect(ToPartner(port));
                            handed.Add(c);
                            count++;
                            continue;
                        }
                        c.LastFailure = "The server is restarting. Please log in again in a minute.";
                        c.SendPacket(new FailurePacket { Message = c.LastFailure });
                        c.Disconnect("server restarting (drain)");
                        told.Add(c);
                        count++;
                    }
                }
                finally { done.Set(); }
            });
            if (!done.WaitOne(10000)) log.Warn("Drain: the logic thread did not release the players within 10 s");
            if (!Client.WaitForSessions(10000)) log.Warn("Drain: some last saves were not taken within 10 s");
            bool written = DatabaseHandler.WaitForPending(30000);
            var until = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < until && handed.Any(c => c.Stage != ProtocalStage.Disconnected)) Thread.Sleep(50);
            until = DateTime.UtcNow.AddSeconds(3);
            while (DateTime.UtcNow < until && told.Any(c => !c.FailureSent)) Thread.Sleep(20);
            log.InfoFormat("Drain: released {0} players{1}; their saves {2}", count, port > 0 ? " to the partner slot (port " + port + ")" : "",
                written ? "are written" : "were still pending after 30 s");
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
