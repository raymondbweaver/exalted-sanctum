using System;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public string InvitedGuild { get; set; }
        internal bool GuildWorkPending;
        internal bool GuildMemberBusy { get; private set; }

        internal void GuildMemberStep<T>(Func<db.Database, T> work, Action<T, Exception> apply)
        {
            GuildMemberBusy = true;
            Client.DatabaseThen(work, (result, error) => { GuildMemberBusy = false; apply(result, error); });
        }

        public string ResolveGuildChatName()
        {
            return Name;
        }

        public string ResolveRankName(int rank)
        {
            string name;
            switch (rank)
            {
                case 0:
                    name = "Initiate";
                    break;
                case 10:
                    name = "Member";
                    break;
                case 20:
                    name = "Officer";
                    break;
                case 30:
                    name = "Leader";
                    break;
                case 40:
                    name = "Founder";
                    break;
                default:
                    name = "";
                    break;
            }
            return name;
        }

        public static bool CanSetGuildRank(int myRank, int rank, int newRank)
        {
            if (rank == newRank) return false;
            if (newRank != 0 && newRank != 10 && newRank != 20 && newRank != 30 && newRank != 40) return false;
            if (myRank == 40) return rank < 40 && newRank < 40;
            if (myRank == 30) return rank < 30 && newRank <= 30;
            if (myRank == 20) return rank < 20 && newRank < 20;
            return false;
        }

        public static bool CanRemoveFromGuild(int myRank, int rank)
        {
            return myRank >= 20 && rank < myRank;
        }

        public void InviteToGuild(string name)
        {
            if (Guild.IsDefault)
            {
                SendInfo("You are not in a guild.");
                return;
            }
            if (Guild[AccountId].Rank < 20)
            {
                SendInfo("Members and initiates cannot invite!");
                return;
            }
            Player target = Manager.FindPlayer(name);
            if (target == null || !target.NameChosen)
            {
                SendError("Cannot find " + name + ", player must have a unique name and be nearby to invite");
                return;
            }
            if (!target.Guild.IsDefault)
            {
                SendError(target.Name + " is already a member of a guild");
                return;
            }
            if (!ChatLimits.TakeRequest(this, target.Name)) return;
            if (target.Ignored.Contains(AccountId))
                return;
            target.Invited = true;
            target.InvitedGuild = Guild.Name;
            target.Client.SendPacket(new InvitedToGuildPacket
            {
                Name = Name,
                GuildName = Guild.Name
            });
            SendInfo(target.Name + " has been invited to join " + Guild.Name);
        }

        public void JoinInvitedGuild(string guildName)
        {
            if (!Invited || !string.Equals(InvitedGuild, guildName, StringComparison.OrdinalIgnoreCase))
            {
                SendError("You were not invited to join " + guildName);
                return;
            }
            if (!Guild.IsDefault || GuildWorkPending)
            {
                SendError("You are already in a guild!");
                return;
            }
            string guild = InvitedGuild;
            Invited = false;
            InvitedGuild = null;
            var acc = Client.Account;
            var client = Client;
            GuildWorkPending = true;
            client.DatabaseThen(db =>
            {
                var gStruct = db.GetGuild(guild);
                return gStruct == null ? null : db.ChangeGuild(acc, gStruct.Id, 0, 0, false);
            }, (g, error) =>
            {
                GuildWorkPending = false;
                if (error != null) { SendError("Could not join " + guild + ": " + error.Message); return; }
                if (g == null) { SendError("Guild does not exist."); return; }
                acc.Guild = g;
                if (client.Player != this || Owner == null) return;
                GuildManager mgr;
                if (GuildManager.CurrentManagers.TryGetValue(guild, out mgr)) mgr.JoinGuild(this);
                else { Guild.Remove(this); Guild = GuildManager.Add(this, g); }
            });
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
