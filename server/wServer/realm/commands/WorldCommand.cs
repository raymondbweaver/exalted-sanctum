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
    internal class MarketCommand : Command
    {
        public MarketCommand() : base("market") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            return true;
        }
    }

    internal class MscaleCommand : Command
    {
        public MscaleCommand() : base("mscale") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            return true;
        }
    }

    internal class FindCommand : Command
    {
        public FindCommand() : base("find") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            foreach (Client x in player.Manager.Clients.Values)
            {
                if (x.Account.Name == args && x != null)
                    if (player.IsServerHighStaff())
                    {
                        player.SendInfo("Found player!");
                        player.SendInfo("World: " + x.Player.Owner.Name);
                        player.SendInfo("Level: " + x.Player.Level);
                        player.SendInfo("Fame: " + x.Player.Fame);
                        player.SendInfo("Gold: " + x.Player.Credits);
                        player.SendInfo("AccountID: " + x.Player.AccountId);
                        return true;
                    }
                    else
                    {
                        player.SendInfo("Found player!");
                        player.SendInfo("World: " + x.Player.Owner.Name);
                        player.SendInfo("Level: " + x.Player.Level);
                        return true;
                    }
            }
            player.SendInfo("Player not online!");
            return false;
        }
    }

    internal class SetCommand : Command
    {
        public SetCommand() : base("set") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.SendError("This command is currently disabled.");
            return true;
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

    internal class PlayersCommand : Command
    {
        public PlayersCommand() : base("players") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int a = 0;
            foreach (Client i in player.Manager.Clients.Values)
                a++;
            player.SendInfo("Total Players Online: " + a);
            return true;
        }
    }

    internal class GOnlineCommand : Command
    {
        public GOnlineCommand() : base("gmates") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            foreach (Client i in player.Manager.Clients.Values)
                if (i.Player.Guild == player.Guild && player.Guild != null)
                {
                    player.SendInfo(i.Player.Name);
                    return true;
                }
            player.SendError("You don't have a Guild!");
            return false;
        }
    }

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

    internal class UpdatesCommand : Command
    {
        public UpdatesCommand() : base("updates") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.Client.SendPacket(new TextBoxPacket
            {
                Title = "Updates",
                Message = "No news.",
                Button1 = "Exit",
                Type = "Exit"
            });
            return true;
        }
    }

    internal class ShopCommand : Command
    {
    public ShopCommand() : base("shop") { }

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
                    GameId = World.MARKET_ID,
                    Name = "Cloth Bazaar",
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
    
    internal class CFameCommand : Command
    {
        public CFameCommand() : base("myfame") { }
        

        protected override bool Process(Player player, RealmTime time, string args)
        {
        	int Fame = player.Client.Character.CurrentFame;
            player.SendInfo("You currently have " + Fame + " Fame.");
            return true;
        }
    }
    
    internal class ServerChatCommand : Command
    {
        public ServerChatCommand() : base("sc") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int x = 0;
            Regex rgx = new Regex("[^a-zA-Z0-9 -,.]");
            args = rgx.Replace(args, "");

            if (player.Client.Account.Muted)
                return false;

            if (args == string.Empty)
            {
                player.SendInfo("Usage: /sc <Your text>");
                return false;
            }

            foreach (var i in player.Manager.Clients.Values)
            {
                if (i.Player != null && i != null && i.Player.Owner != null && args != "" && !i.Player.Ignored.Contains(player.Client.Account.AccountId))
                  if (x < 4)
                    i.Player.SendHelp("[Server Chat] " + player.Name + ": " + args);
            }
            x++;
            player.Owner.Timers.Add(new WorldTimer(Player.TransferDelayMS, (world, RealmTime) => x--));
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

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string saytext = string.Join(" ", args);
            int index = args.IndexOf(' ');
            string playername = args.Substring(0, index);
            string msg = args.Substring(index + 1);

            if (player.Client.Account.Muted) return false;

            if (!player.NameChosen)
            {
                player.SendError("Choose a name!");
                return false;
            }
            if (saytext.Equals("") || saytext == null || msg.Equals("") || msg == null || msg.Length < 0 || playername.Length < 0)
            {
                player.SendError("Usage: /tell <player name> <text>");
                return false;
            }
            
            if (msg.Trim() == string.Empty)
                return false;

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
        public HelpCommand() : base("help") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            StringBuilder sb = new StringBuilder("Available commands: ");
            var cmds = player.Manager.Commands.Commands.Values
                .Where(x => x.HasPermission(player))
                .ToArray();
            for (int i = 0; i < cmds.Length; i++)
            {
                if (i != 0) sb.Append(", ");
                sb.Append(cmds[i].CommandName);
            }

            player.SendInfo(sb.ToString());
            return true;
        }
    }

    internal class PartyCommand : Command
    {
        public PartyCommand() : base("party") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (args.Trim() != "")
            {
                string cmd = args.Split(' ')[0];
                string left = args.Split(' ').Length > 1 ? string.Join(" ", args.Split(' ').Skip(1)) : "";
                bool inParty = player.Party != null;
                bool leader = inParty && player.Party.Leader == player;
                switch (cmd)
                {
                    case "join":
                        if (left == string.Empty)
                        {
                            player.SendInfo("Usage: /party join <username>");
                            return false;
                        }
                        Player target = player.Owner.GetUniqueNamedPlayer(left);
                        if(target == null)
                        {
                            player.SendInfo("Unable to find player: " + left);
                            return false;
                        }
                        if(target.Party == null)
                        {
                            player.SendInfo("Player is not in a party.");
                            return false;
                        }
                        if(target.Party.Leader != target)
                        {
                            player.SendInfo("You can only join the leader of the party.");
                            return false;
                        }
                        if(!target.Party.Invitations.Contains(player.AccountId))
                        {
                            player.SendInfo("You must be invited to join a party.");
                            return false;
                        }
                        if (player.Party != null)
                            player.Party.Leave(player);
                        string whyNot = target.Party.CheckJoin(player);
                        if (whyNot != null)
                        {
                            player.SendError(whyNot);
                            return false;
                        }
                        target.Party.AddMember(player);
                        break;
                    case "invite":
                        if (left == string.Empty)
                        {
                            player.SendInfo("Usage: /party invite <username>");
                            return false;
                        }
                        if(inParty && !leader)
                        {
                            player.SendInfo("You must be the leader of a party to invite others.");
                            return false;
                        }
                        if(!inParty)
                        {
                            player.Party = new Party(player);
                            player.UpdateCount++;
                            inParty = true;
                        }
                        Player target2 = player.Owner.GetUniqueNamedPlayer(left);
                        if (target2 == null)
                        {
                            player.SendInfo("Unable to find player: " + left);
                            return false;
                        }
                        if (target2.Client == null)
                        {
                            player.SendError("Player no longer exists!");
                            return false;
                        }
                        if(target2.Party == player.Party)
                        {
                            player.SendInfo("Player is already in your party.");
                            return false;
                        }
                        player.Party.Invite(player, target2);
                        break;
                    case "kick":
                        if(left == string.Empty)
                        {
                            player.SendInfo("Usage: /party kick <username>");
                            return false;
                        }
                        if(!inParty || !leader)
                        {
                            player.SendInfo("You must be the leader of a party to kick others.");
                            return false;
                        }
                        Player target3 = player.Owner.GetUniqueNamedPlayer(left);
                        if (target3 == null)
                        {
                            player.SendInfo("Unable to find player: " + left);
                            return false;
                        }
                        if (target3.Party != player.Party)
                        {
                            player.SendInfo("Player must be in your party.");
                            return false;
                        }
                        player.Party.Kick(target3);
                        break;
                    case "disband":
                    case "leave":
                        if(!inParty)
                        {
                            player.SendInfo("You are not in a party.");
                            return false;
                        }
                        player.Party.Leave(player);
                        break;
                    case "chat":
                        if(left.Trim() == string.Empty)
                        {
                            player.SendInfo("Usage: /party chat <message> or /p <message>");
                            return false;
                        }
                        if(!inParty)
                        {
                            player.SendInfo("You are not in a party.");
                            return false;
                        }
                        player.Manager.Chat.SayParty(player, left.ToSafeText());
                        break;
                    case "help":
                        player.SendHelp("Party commands:\n[/party join <username>]: accept a party invite\n[/party invite <username>]: invite a player to your party (leader only)\n[/party kick <username>]: kick a user from your party (leader only)\n[/party leave]: leave your current party\n[/party chat <message>]: send a message to your party");
                        break;
                    default:
                        player.SendInfo("Invalid command!");
                        player.SendInfo("Type \"/party help\" for commands.");
                        break;
                }
            }
            else
            {
                if(player.Party == null)
                {
                    player.SendInfo("You are not in a party!");
                    player.SendInfo("Type \"/party help\" for commands.");
                    return false;
                }
                player.SendInfo("Party Leader:\n " + player.Party.Leader.Name);
                List<string> members = new List<string>();;
                foreach(var i in player.Party.Members)
                    members.Add(i.Name);
                player.SendInfo("Party Members:\n " + (members.Count > 0 ? string.Join(", ", members.ToArray()) : "None"));
                player.SendInfo("Type \"/party help\" for commands.");
            }
            return true;
        }
    }

    internal class PartyChatCommand : Command
    {
        public PartyChatCommand() : base("p") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (args.Trim() == string.Empty)
            {
                player.SendInfo("Usage: /party chat <message> or /p <message>");
                return false;
            }
            if (player.Party == null)
            {
                player.SendInfo("You are not in a party.");
                return false;
            }
            player.Manager.Chat.SayParty(player, args.ToSafeText());
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
