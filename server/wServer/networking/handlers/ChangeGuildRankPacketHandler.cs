using System;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class ChangeGuildRankPacketHandler : PacketHandlerBase<ChangeGuildRankPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ChangeGuildRank; }
        }

        protected override void HandlePacket(Client client, ChangeGuildRankPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client, packet));
        }

        void Handle(Client client, ChangeGuildRankPacket packet)
        {
            Player me = client.Player;
            if (me == null) return;
            if (me.GuildMemberBusy) { Result(client, "Your last guild change is still being saved."); return; }
            int myRank;
            string guildName;
            Player other;
            try
            {
                myRank = me.Guild[me.AccountId].Rank;
                guildName = me.Guild.Name;
                other = client.Manager.FindPlayer(packet.Name);
            }
            catch (Exception e)
            {
                Result(client, e.Message);
                return;
            }
            int newRank = packet.GuildRank;
            var gameData = client.Manager.GameData;
            if (other != null && other.Guild.Name == guildName)
            {
                if (!Player.CanSetGuildRank(myRank, other.Guild[other.AccountId].Rank, newRank))
                {
                    Result(client, "You cannot give that rank.");
                    return;
                }
                var otherAcc = other.Client.Account;
                long guildId = otherAcc.Guild.Id;
                int fame = otherAcc.Guild.Fame;
                me.GuildMemberStep(db => db.ChangeGuild(otherAcc, guildId, newRank, fame, false), (g, error) =>
                {
                    if (error != null) { Result(client, error.Message); return; }
                    otherAcc.Guild.Rank = newRank;
                    if (other.Owner != null && other.Guild.Contains(other.AccountId.ToString()))
                    {
                        other.Guild[other.AccountId].Rank = newRank;
                        other.UpdateCount++;
                    }
                    foreach (Player p in me.Guild)
                        p.SendInfo(other.Name + " has become a " + me.ResolveRankName(newRank));
                    Result(client, "");
                });
                return;
            }
            me.GuildMemberStep(db =>
            {
                var acc = db.GetAccountByName(packet.Name, gameData);
                if (acc == null || acc.Guild.Name != guildName)
                    return Tuple.Create("You can only change a player in your guild.", "");
                if (!Player.CanSetGuildRank(myRank, acc.Guild.Rank, newRank))
                    return Tuple.Create("You cannot give that rank.", "");
                db.ChangeGuild(acc, acc.Guild.Id, newRank, acc.Guild.Fame, false);
                return Tuple.Create("", acc.Name);
            }, (r, error) =>
            {
                string message = error != null ? error.Message : r.Item1;
                if (message == "")
                    foreach (Player p in me.Guild)
                        p.SendInfo(r.Item2 + " has become a " + me.ResolveRankName(newRank));
                Result(client, message);
            });
        }

        private static void Result(Client client, string error)
        {
            client.SendPacket(new CreateGuildResultPacket { Success = error == "", ResultMessage = error });
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
