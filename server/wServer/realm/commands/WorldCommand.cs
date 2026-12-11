using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using wServer.networking;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.realm.commands
{
    internal class FindCommand : Command
    {
        public FindCommand() : base("find", 6) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            foreach (Client x in player.Manager.Clients.Values)
            {
                if (x != null && x.Player != null && x.Player.Owner != null && x.Account.Name == args)
                {
                    player.SendInfo("Found player!");
                    player.SendInfo("World: " + x.Player.Owner.Name);
                    player.SendInfo("Level: " + x.Player.Level);
                    player.SendInfo("Fame: " + x.Player.Fame);
                    player.SendInfo("Gold: " + x.Player.Credits);
                    player.SendInfo("AccountID: " + x.Player.AccountId);
                    return true;
                }
            }
            player.SendInfo("Player not online!");
            return false;
        }
    }

    internal abstract class AccountListCommand : Command
    {
        private readonly int listId;
        private readonly bool add;

        protected AccountListCommand(string name, int listId, bool add) : base(name)
        {
            this.listId = listId;
            this.add = add;
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            args = args.Trim();
            if (args.Length == 0)
            {
                player.SendHelp("Usage: /" + CommandName + " <playername>");
                return false;
            }
            Client target = player.Manager.Clients.Values.FirstOrDefault(_ => _.Account.Name.EqualsIgnoreCase(args));
            if (target == null)
            {
                player.SendError("Unable to find player: " + args);
                return false;
            }
            if (target.Account.AccountId == player.AccountId)
            {
                player.SendInfo("You can't " + CommandName + " yourself.");
                return false;
            }
            bool listed = (listId == Client.LOCKED_LIST_ID ? player.Locked : player.Ignored).Contains(target.Account.AccountId);
            if (listed == add)
            {
                player.SendInfo(target.Account.Name + (add ? " is already on that list." : " is not on that list."));
                return false;
            }
            player.EditAccountList(listId, add, target.Account.AccountId);
            player.SendInfo("Done: " + CommandName + " " + target.Account.Name + ".");
            return true;
        }
    }

    internal class LockCommand : AccountListCommand
    {
        public LockCommand() : base("lock", Client.LOCKED_LIST_ID, true) { }
    }

    internal class UnlockCommand : AccountListCommand
    {
        public UnlockCommand() : base("unlock", Client.LOCKED_LIST_ID, false) { }
    }

    internal class IgnoreCommand : AccountListCommand
    {
        public IgnoreCommand() : base("ignore", Client.IGNORED_LIST_ID, true) { }
    }

    internal class UnignoreCommand : AccountListCommand
    {
        public UnignoreCommand() : base("unignore", Client.IGNORED_LIST_ID, false) { }
    }

    internal class TutorialCommand : Command
    {
        public TutorialCommand() : base("tutorial") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.connecting_Paused == 1) return false;
            player.connecting_Paused = 1;
            player.Client.Save();
            player.Owner.Timers.Add(new WorldTimer(Player.TransferDelayMS, (world, RealmTime) =>
            {
                player.Client.Save();
                player.Client.Reconnect(new ReconnectPacket
                {
                    Host = "",
                    Port = Program.Port,
                    GameId = World.TUT_ID,
                    Name = "Tutorial",
                    Key = Empty<byte>.Array,
                });
            }));
            return true;
        }
    }

    internal class TestMapCommand : Command
    {
        public TestMapCommand() : base("testmap", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (string.IsNullOrWhiteSpace(args))
            {
                player.SendInfo("Maps: " + string.Join(", ", MapStore.Names()));
                player.SendHelp("Usage: /testmap <map name> [fill]   fill: a dungeon's floor-fill sight (World.FloorFillSight)");
                return false;
            }
            var manager = player.Manager;
            var client = player.Client;
            var words = args.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string name = words[0];
            bool fill = words.Length > 1 && words[1] == "fill";
            player.SendInfo("Loading " + name + "...");
            Task.Run(() =>
            {
                string error;
                byte[] wmap = MapStore.Prepare(manager, name, out error);
                if (wmap == null)
                {
                    manager.Logic.AddPendingAction(t => { if (client.Player == player) player.SendError(error ?? name + " could not be opened."); });
                    return;
                }
                manager.AddWorldAsync(new wServer.realm.worlds.Test(wmap), world =>
                {
                    if (client.Player != player || player.Owner == null) return;
                    if (world == null)
                    {
                        player.SendError(name + " could not be opened.");
                        return;
                    }
                    world.FloorFillSight = fill;
                    client.Reconnect(new ReconnectPacket
                    {
                        Host = "",
                        Port = Program.Port,
                        GameId = world.Id,
                        Name = world.Name,
                        Key = Empty<byte>.Array,
                    });
                });
            });
            return true;
        }
    }

#if EXALTEDSANCTUM_TEST
    internal class NexusCommand : Command
    {
        public NexusCommand() : base("nexus") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.connecting_Paused == 1) return false;
            player.connecting_Paused = 1;
            player.Client.Save();
            player.Owner.Timers.Add(new WorldTimer(Player.TransferDelayMS, (world, RealmTime) =>
            {
                player.Client.Save();
                player.Client.Reconnect(new ReconnectPacket
                {
                    Host = "",
                    Port = Program.Port,
                    GameId = World.NEXUS_ID,
                    Name = "Nexus",
                    Key = Empty<byte>.Array,
                });
            }));
            return true;
        }
    }

    internal class VaultCommand : Command
    {
    public VaultCommand() : base("vault") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.connecting_Paused == 1) return false;
            player.connecting_Paused = 1;
            player.Client.Save();
            player.Owner.Timers.Add(new WorldTimer(Player.TransferDelayMS, (world, RealmTime) =>
            {
                player.Client.Save();
                player.Client.Reconnect(new ReconnectPacket
                {
                   Host = "",
                   Port = Program.Port,
                   GameId = World.VAULT_ID,
                   Name = "Vault",
                   Key = Empty<byte>.Array,
                });
            }));
            return true;
        }
    }

    internal class RealmCommand : Command
    {
        public RealmCommand() : base("realm") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.connecting_Paused == 1) return false;
            player.connecting_Paused = 1;
            player.Client.Save();
            player.Owner.Timers.Add(new WorldTimer(Player.TransferDelayMS, (world, RealmTime) =>
            {
                player.Client.Save();
                var realm = player.Manager.Monitor.GetRandomRealm();
                player.Client.Reconnect(new ReconnectPacket
                {
                    Host = "",
                    Port = Program.Port,
                    GameId = realm.Id,
                    Name = realm.Name,
                    Key = Empty<byte>.Array,
                });
            }));
            return true;
        }
    } 
#endif

    internal class TradeCommand : Command
    {
        public TradeCommand() : base("trade") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (args.Length == 0)
            {
                player.SendHelp("Usage: /trade <username>");
                return true;
            }

            Player plr = player.Manager.FindPlayer(args);
            if (plr != null && plr.Owner == player.Owner)
            {
                player.RequestTrade(time, new RequestTradePacket() { Name = plr.Name });
                return true;
            }
            return false;
        }
    }

    internal class WhoCommand : Command
    {
        public WhoCommand() : base("who") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var sb = new StringBuilder("Players online: ");

            var visiblePlayers = new List<string>();
            var vanishedPlayers = new List<string>();

            Player[] copy = player.Owner.Players.Values.ToArray();
            if (copy.Length == 0)
                player.SendInfo("Nobody else is online");
            else
            {
                for (int v = 0; v < copy.Length; v++)
                    if (!copy[v].isNotVisible)
                        visiblePlayers.Add(copy[v].Name);
                    else
                        vanishedPlayers.Add(copy[v].Name);
                if (visiblePlayers.Count > 0)
                    player.SendInfo("Players online: " + string.Join(", ", visiblePlayers.ToArray()));
                else
                    player.SendInfo("Nobody else is online");
            }
            return true;
        }
    }

    internal class ServerCommand : Command
    {
        public ServerCommand() : base("server") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.SendInfo(player.Owner.Name); 
            return true;
        }
    }
    
    internal class PauseCommand : Command
    {
        public PauseCommand() : base("pause") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.connecting_Paused == 1)
                return false;

            if (player.Paused)
            {
                player.Paused = false;
                player.SendInfo("Game Resumed");
                return true;
            }
            if (player.Owner.EnemiesCollision.HitTest(player.X, player.Y, 8).OfType<Enemy>().Any(e => player.Dist(e) <= 8))
            {
                player.SendError("Not safe enough to pause!");
                return false;
            }
            player.Paused = true;
            player.SendInfo("Game Paused");
            return true;
        }
    }

    internal class TeleportCommand : Command
    {
        public TeleportCommand() : base("teleport") { }
        protected TeleportCommand(string name) : base(name) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.Name.EqualsIgnoreCase(args))
            {
                player.SendInfo("You are already at yourself and always will be.");
                return false;
            }
            if (player.Owner.AllowTeleport == false)
            {
                player.SendError("You are not allowed to teleport in this area!");
                return false;
            }

            foreach (var i in player.Owner.Players)
            {
                if (i.Value.Name.EqualsIgnoreCase(args))
                {
                    if (i.Value.isNotVisible)
                    {
                        player.SendInfo(string.Format("Unable to find player: {0}", args));
                        return false;
                    }
                    if (i.Value.HasConditionEffect(ConditionEffects.Invisible))
                    {
                        player.SendError("Can not teleport to " + args + " while they are invisible");
                        return false;
                    }
                    player.Teleport(time, i.Value.Id);
                    return true;
                }
            }
            player.SendInfo(string.Format("Unable to find player: {0}", args));
            return false;
        }
    }

    internal class TellCommand : Command
    {
        public TellCommand() : base("tell") { }
        protected TellCommand(string name) : base(name) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            args = (args ?? "").Trim();
            int index = args.IndexOf(' ');
            if (index <= 0)
            {
                player.SendError("Usage: /tell <player name> <text>");
                return false;
            }
            string playername = args.Substring(0, index);
            string msg = args.Substring(index + 1);

            if (player.Client.Account.Muted) return false;

            if (!player.NameChosen)
            {
                player.SendError("Choose a name!");
                return false;
            }
            if (String.Equals(player.Name.ToLower(), playername.ToLower()))
            {
                player.SendInfo("You cannot tell yourself!");
                return false;
            }

            foreach (var i in player.Manager.Clients.Values)
            {
                if (i.Account.NameChosen && i.Account.Name.EqualsIgnoreCase(playername))
                {
                    if (i.Account.Ignored.Contains(player.Client.Account.AccountId)) return false;
                    if (i.Player == null || i.Player.Owner == null)
                        continue;

                    player.Client.SendPacket(new TextPacket()
                    {
                        ObjectId = player.Id,
                        BubbleTime = 10,
                        Stars = player.Stars,
                        Name = player.Name,
                        Recipient = i.Account.Name,
                        Text = msg.ToSafeText(),
                        CleanText = WordFilter.Mask(msg.ToSafeText(), player.Manager.GameData.FilterList)
                    });

                    var to = i;
                    player.IfFriendsAllow(i.Player, i.Player.WhisperFriendsOnly, () =>
                    {
                        if (to.Player == null || to.Player.Owner == null || player.Owner == null) return;
                        bool same = player.Owner.Id == to.Player.Owner.Id;
                        to.SendPacket(new TextPacket()
                        {
                            ObjectId = same ? player.Id : 0,
                            BubbleTime = (byte)(same ? 10 : 0),
                            Stars = player.Stars,
                            Name = player.Name,
                            Recipient = to.Account.Name,
                            Text = msg.ToSafeText(),
                            CleanText = WordFilter.Mask(msg.ToSafeText(), player.Manager.GameData.FilterList)
                        });
                    });
                    return true;
                }
            }
            player.SendError(string.Format("{0} not found.", playername));
            return false;
        }
    }

    internal class HelpCommand : Command
    {
        public const string ExaltHelp = "Help:\n[/who]: list players online\n[/tutorial]: enter the tutorial\n[/yell <message>]: send message to all players in Nexus\n" +
            "[/tell <player name> <message>]: send a private message to a player\n[/guild <message>]: send a message to your guild\n" +
            "[/ignore <player name>]: don't show chat messages from player\n[/unignore <player name>]: stop ignoring a player\n" +
            "[/teleport <player name>]: teleport to a player\n[/trade <player name>]: request a trade with a player\n" +
            "[/invite <player name>]: invite a player to your guild\n[/join <guild name>]: join a guild (invite necessary)\n" +
            "[/lock <player name>]: lock a player to the player grid\n[/unlock <player name>]: unlock a player from the player grid\n" +
            "[/pinvite <player name>]: invite a player to your party\n[/pkick <player name>]: remove player from your party\n[/pleave]: leave party\n" +
            "[/pwho]: list players in your party\n[/ptransfer <player name>]: promote player to party leader\n[/p <message>]: send a message to your party\n" +
            "[/help]: this message";

        public HelpCommand() : base("help") { }
        protected HelpCommand(string name) : base(name) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.SendHelp(ExaltHelp);
            var staff = player.Manager.Commands.Commands.Values.Where(x => x.PermissionLevel > 0 && x.HasPermission(player))
                .Select(x => x.CommandName).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();
            if (staff.Length > 0) player.SendHelp("Staff commands: " + string.Join(", ", staff));
            return true;
        }
    }

    internal class PartyChatCommand : Command
    {
        public const string NotInParty = "You are not currently in a party";

        public PartyChatCommand() : base("p") { }
        protected PartyChatCommand(string name) : base(name) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.Party == null)
            {
                player.SendInfo(NotInParty);
                return false;
            }
            if (args.Trim() == string.Empty)
            {
                player.SendInfo("Usage: /p <message>");
                return false;
            }
            player.Manager.Chat.SayParty(player, args.ToSafeText());
            return true;
        }
    }

    internal class PartyCommand : PartyChatCommand
    {
        public PartyCommand() : base("party") { }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
