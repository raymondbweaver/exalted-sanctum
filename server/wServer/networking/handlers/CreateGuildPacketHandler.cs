using System;
using System.Text.RegularExpressions;
using db;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm;

namespace wServer.networking.handlers
{
    internal class CreateGuildPacketHandler : PacketHandlerBase<CreateGuildPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.CreateGuild; }
        }

        protected override void HandlePacket(Client client, CreateGuildPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client, packet));
        }

        void Handle(Client client, CreateGuildPacket packet)
        {
            Player player = client.Player;
            if (player == null) return;
            var name = packet.Name.ToString();
            string refusal = null;
            if (client.Account.Stats.Fame < 1000)
                refusal = "Not enough Fame.";
            else if (!Regex.IsMatch(name, "^[A-Za-z ]{0,20}$", RegexOptions.None, TimeSpan.FromSeconds(1)) || (name != "" && name.Trim() != name) || WordFilter.Offensive(name, client.Manager.GameData.FilterList))
                refusal = "Guild names use letters and spaces, 20 at most.";
            else if (name == "")
                refusal = "Guild name cannot be blank.";
            else if (client.Account.Guild.Name != "" || player.GuildWorkPending)
                refusal = "You cannot create a guild as a guild member.";
            if (refusal != null)
            {
                Result(client, false, refusal);
                return;
            }
            var acc = client.Account;
            player.GuildWorkPending = true;
            client.DatabaseThen(db =>
            {
                if (db.GetGuild(name) != null) return Tuple.Create((Guild)null, 0);
                Guild g;
                try { g = db.CreateGuild(acc, name); }
                catch (Exception e) when (Database.IsDuplicateKey(e)) { return Tuple.Create((Guild)null, 0); }
                return Tuple.Create(g, db.UpdateFame(acc, -1000));
            }, (made, error) =>
            {
                player.GuildWorkPending = false;
                if (error != null) { Result(client, false, "Error " + error.Message); return; }
                if (made.Item1 == null) { Result(client, false, "Guild already exists."); return; }
                acc.Guild = made.Item1;
                acc.Stats.Fame = made.Item2;
                if (client.Player != player || player.Owner == null) return;
                player.Guild.Remove(player);
                player.Guild = GuildManager.Add(player, made.Item1);
                Result(client, true, "Success!");
                player.CurrentFame = made.Item2;
                player.UpdateCount++;
            });
        }

        private static void Result(Client client, bool success, string message)
        {
            client.SendPacket(new CreateGuildResultPacket { Success = success, ResultMessage = message });
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
