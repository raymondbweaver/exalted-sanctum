using System;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class GuildChatCommand : Command
    {
        public GuildChatCommand() : base("guild")
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.Guild.IsDefault)
                try
                {
                    string saytext = string.Join(" ", args);
                    foreach (var w in player.Manager.Worlds)
                    {
                        World world = w.Value;
                        if (w.Key != 0)
                            foreach (var i in world.Players)
                                if (i.Value.Guild == player.Guild)
                                    if (saytext.Equals(" ") || saytext == string.Empty || saytext == null)
                                    {
                                        player.SendHelp("Usage: /guild <text>");
                                        return false;
                                    }
                                    else
                                    {
                                        player.Manager.Chat.SayGuild(player, saytext.ToSafeText());
                                        return true;
                                    }
                    }
                }
                catch(Exception e)
                {
                    player.SendError(e.ToString());
                    player.SendInfo("Cannot guild chat!");
                    return false;
                }
            else
                player.SendInfo("You need to be in a guild to use guild chat!");
            return false;
        }
    }

    internal class GChatCommand : Command
    {
        public GChatCommand() : base("g")
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.Guild.IsDefault)
                try
                {
                    string saytext = string.Join(" ", args);
                    foreach (var w in player.Manager.Worlds)
                    {
                        World world = w.Value;
                        if (w.Key != 0)
                            foreach (var i in world.Players)
                                if (i.Value.Guild == player.Guild)
                                    if (saytext.Equals(" ") || saytext == string.Empty || saytext == null)
                                    {
                                        player.SendHelp("Usage: /g <text>");
                                        return false;
                                    }
                                    else
                                    {
                                        player.Manager.Chat.SayGuild(player, saytext.ToSafeText());
                                        return true;
                                    }
                    }
                }
                catch (Exception e)
                {
                    player.SendError(e.ToString());
                    player.SendInfo("Cannot guild chat!");
                    return false;
                }
            else
                player.SendInfo("You need to be in a guild to use guild chat!");
            return false;
        }
    }

    internal class GuildInviteCommand : Command
    {
        public GuildInviteCommand() : base("invite")
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (String.IsNullOrWhiteSpace(args))
            {
                player.SendInfo("Usage: /invite <player name>");
                return false;
            }
            player.InviteToGuild(args);
            return true;
        }
    }
    class GuildJoinCommand : Command
    {
        public GuildJoinCommand() : base("join") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (String.IsNullOrWhiteSpace(args))
            {
                player.SendInfo("Usage: /join <guild name>");
                return false;
            }
            player.JoinInvitedGuild(args);
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
