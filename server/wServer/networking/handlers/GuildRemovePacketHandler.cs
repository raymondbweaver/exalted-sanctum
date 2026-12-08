using System;
using db;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class GuildRemovePacketHandler : PacketHandlerBase<GuildRemovePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.GuildRemove; }
        }

        protected override void HandlePacket(Client client, GuildRemovePacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client, packet));
        }

        void Handle(Client client, GuildRemovePacket packet)
        {
            Player me = client.Player;
            if (me == null) return;
            if (me.GuildMemberBusy) { Result(client, "Your last guild change is still being saved."); return; }
            int myRank;
            string guildName;
            Player p;
            try
            {
                myRank = me.Guild[me.AccountId].Rank;
                guildName = me.Guild.Name;
                p = client.Manager.FindPlayer(packet.Name);
            }
            catch (Exception e)
            {
                Result(client, e.Message);
                return;
            }
            var gameData = client.Manager.GameData;
            if (p != null && p.Guild == me.Guild && p.NameChosen)
            {
                if (p != me && !Player.CanRemoveFromGuild(myRank, p.Guild[p.AccountId].Rank))
                {
                    Result(client, "You cannot remove that member.");
                    return;
                }
                var pAcc = p.Client.Account;
                var guild = me.Guild;
                long guildId = pAcc.Guild.Id;
                int rank = p.Guild[p.AccountId].Rank, fame = pAcc.Guild.Fame;
                me.GuildMemberStep(db => db.ChangeGuild(pAcc, guildId, rank, fame, true), (g, error) =>
                {
                    if (error != null) { Result(client, error.Message); return; }
                    pAcc.Guild = g;
                    if (p.Guild == guild) guild.RemoveFromGuild(me, p);
                    Result(client, "");
                });
                return;
            }
            me.GuildMemberStep(db =>
            {
                Account acc = db.GetAccountByName(packet.Name, gameData);
                if (acc == null || !acc.NameChosen || acc.Guild.Name != guildName)
                    return Tuple.Create("You can only remove a player in your guild.", "", (Guild)null);
                if (!Player.CanRemoveFromGuild(myRank, acc.Guild.Rank))
                    return Tuple.Create("You cannot remove that member.", "", (Guild)null);
                var g = db.ChangeGuild(acc, acc.Guild.Id, acc.Guild.Rank, acc.Guild.Fame, true);
                return Tuple.Create("", acc.Name, g);
            }, (r, error) =>
            {
                string message = error != null ? error.Message : r.Item1;
                if (message == "")
                {
                    me.Guild.Chat(me, me.Name + " removed " + r.Item2 + " from " + guildName);
                    foreach (var c in client.Manager.Clients.Values)
                        if (c != null && c.Account != null && c.Account.Name == r.Item2)
                        {
                            c.Account.Guild = r.Item3;
                            if (c.Player != null && c.Player.Guild == me.Guild) me.Guild.RemoveFromGuild(me, c.Player);
                        }
                }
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
