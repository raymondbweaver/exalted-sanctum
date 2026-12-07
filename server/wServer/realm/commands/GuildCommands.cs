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
            return Say(player, args, CommandName);
        }

        internal static bool Say(Player player, string args, string name)
        {
            if (player.Guild.IsDefault)
            {
                player.SendInfo("You need to be in a guild to use guild chat!");
                return false;
            }
            if (string.IsNullOrWhiteSpace(args))
            {
                player.SendHelp("Usage: /" + name + " <text>");
                return false;
            }
            player.Manager.Chat.SayGuild(player, args.ToSafeText());
            return true;
        }
    }

    internal class GChatCommand : Command
    {
        public GChatCommand() : base("g")
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            return GuildChatCommand.Say(player, args, CommandName);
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
// Last modified by raymond at 9:47 PM EST December 6th, 2026
