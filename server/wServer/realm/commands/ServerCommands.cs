using System;
using System.Collections.Generic;
using System.Text;
using db;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using System.Linq;

namespace wServer.realm.commands
{
    internal class AllOnlineCommand : Command
    {
        public AllOnlineCommand() : base("online", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var sb = new StringBuilder("Users online: \r\n");
            foreach (Client i in player.Manager.Clients.Values)
            {
                if (i.Stage == ProtocalStage.Disconnected || i.Player == null || i.Player.Owner == null) continue;
                sb.AppendFormat("{0}#{1}@{2}\r\n",
                    i.Account.Name,
                    i.Player.Owner.Name,
                    i.Socket.RemoteEndPoint);
            }

            player.SendInfo(sb.ToString());
            return true;
        }
    }

    internal class OryxSayCommand : Command
    {
        public OryxSayCommand() : base("oryxSay", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.Manager.Chat.Oryx(player.Owner, args);
            return true;
        }
    }

    internal class AnnounceCommand : Command
    {
        public AnnounceCommand() : base("announce", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.Manager.Chat.Announce(args);
            return true;
        }
    }

    internal class SaveCommand : Command
    {
        public SaveCommand() : base("save", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            foreach (Client i in player.Manager.Clients.Values)
                if (i?.Player?.Owner != null)
                    i.Save();

            player.SendInfo("Saved all clients!");
            return true;
        }
    }

    internal class RestartCommand : Command
    {
        public RestartCommand() : base("restart", 7) { }

        private static int started;

        protected override bool Process(Player player, RealmTime time, string args)
        {
            args = (args ?? "").Trim();
            if (args.Length > 0 && System.Threading.Volatile.Read(ref started) == 0) return Countdown(player, args);
            if (System.Threading.Interlocked.Exchange(ref started, 1) == 1)
            {
                player.SendError("The server is already restarting.");
                return false;
            }
            player.Manager.Restart.Drop();
            var timer = new System.Timers.Timer(10000) { AutoReset = false };
            timer.Elapsed += Program.AutoRestartc;

            foreach (Client i in player.Manager.Clients.Values)
            {
                if (i?.Player?.Owner != null)
                {
                    i.Save();
                    i.Player.SendError("The server restarts in 10 seconds.");
                }
            }
            timer.Start();
            
            return true;
        }

        private static bool Countdown(Player player, string args)
        {
            var countdown = player.Manager.Restart;
            if (args.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            {
                player.SendInfo(countdown.Cancel(player.Name));
                return true;
            }
            var parts = args.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int minutes, secondsPerMinute = 60, most = 1;
            if (parts.Length > most || !int.TryParse(parts[0], out minutes) || minutes < 1 || minutes > RestartCountdown.MaxMinutes)
            {
                player.SendHelp("Usage: /restart, /restart [minutes, 1 to " + RestartCountdown.MaxMinutes + "] or /restart cancel");
                return false;
            }
            player.SendInfo(countdown.Start(minutes, secondsPerMinute, player.Name));
            return true;
        }
    }

    internal class CleanMRCommand : Command
    {
        public CleanMRCommand() : base("cleanMR", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced);
            GC.WaitForPendingFinalizers();
            return true;
        }
    }

    internal class UptimeCommand : Command
    {
        public UptimeCommand() : base("uptime", 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var uptime = DateTime.Now - Program.StartTime;
            player.SendInfo("Server Uptime: " + uptime.ToString());
            return true;
        }
    }

    internal class DevChatCommand : Command
    {
        public DevChatCommand() : base("d", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            foreach (Client client in player.Manager.Clients.Values)
                if (client.Account.Rank > 5 && client.Player != null)
                    client.Player.SendText("@[DEV] - " + player.Name + "", args);
            return true;
        }
    }

    internal class UpdateCommand : Command
    {
        public UpdateCommand() : base("update", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var users = player.Owner.Players.Values.ToList();
            player.DatabaseStep(db => users.Select(u => new KeyValuePair<Player, Account>(u, db.GetAccount(u.AccountId))).ToList(), (read, error) =>
            {
                if (error != null) { player.SendError("The users could not be updated: the database failed."); return; }
                foreach (var pair in read)
                {
                    Player usr = pair.Key;
                    Account x = pair.Value;
                    usr.Name = x.Name;
                    usr.Client.Account.Rank = x.Rank;
                    usr.Client.Account.Tag = x.Tag;
                    usr.Client.Account.Guild.Id = x.Guild.Id;
                    usr.Client.Account.Guild.Fame = x.Guild.Fame;
                    usr.Client.Account.Guild.Rank = x.Guild.Rank;

                    usr.UpdateCount++;
                }
                player.SendInfo("Users Updated.");
            });
            return true;
        }
    }

    internal class CommandCommand : Command
    {
        public CommandCommand() : base("cmd", permLevel: 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.Client.SendPacket(new GetTextInputPacket
            {
                Action = "sendCommand",
                Name = "Type the command"
            });
            return true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
