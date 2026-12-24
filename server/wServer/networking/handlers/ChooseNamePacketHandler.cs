using System;
using System.Text.RegularExpressions;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.networking.handlers
{
    internal class ChooseNamePacketHandler : PacketHandlerBase<ChooseNamePacket>
    {
        private const int RenameCredits = 1000;

        public override PacketID ID
        {
            get { return PacketID.ChooseName; }
        }

        protected override void HandlePacket(Client client, ChooseNamePacket packet)
        {
            if (string.IsNullOrEmpty(packet.Name) || !Regex.IsMatch(packet.Name, @"^[A-Za-z]{3,10}\z", RegexOptions.None, TimeSpan.FromSeconds(1)) || packet.Name.NameIsServerEligible() || WordFilter.Offensive(packet.Name, client.Manager.GameData.FilterList))
            {
                Result(client, false, "Invalid name");
                return;
            }
            var acc = client.Account;
            string name = packet.Name;
            if (acc == null || !client.BeginDbRequest(Client.DbRequest.Name)) return;
            client.DatabaseThen(db =>
            {
                using (var cmd = db.CreateQuery())
                {
                    cmd.CommandText = "SELECT COUNT(name) FROM accounts WHERE name=@name;";
                    cmd.Parameters.AddWithValue("@name", name);
                    if ((int)(long)cmd.ExecuteScalar() > 0)
                        return "Duplicated name";
                    db.ReadStats(acc);
                    bool renaming = acc.NameChosen;
                    if (renaming && acc.Credits < RenameCredits)
                        return "Not enough credits";
                    cmd.CommandText = "UPDATE accounts SET name=@name, namechosen=TRUE WHERE id=@accId;";
                    cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                    try
                    {
                        if (cmd.ExecuteNonQuery() <= 0)
                            return "Internal Error";
                    }
                    catch (System.Exception e) when (global::db.Database.IsDuplicateKey(e)) { return "Duplicated name"; }
                    if (renaming)
                        acc.Credits = db.UpdateCredit(acc, -RenameCredits);
                    acc.Name = name;
                    acc.NameChosen = true;
                    return null;
                }
            }, (failure, error) =>
            {
                client.EndDbRequest(Client.DbRequest.Name);
                if (error != null) failure = "Internal Error";
                if (failure != null)
                {
                    Result(client, false, failure);
                    return;
                }
                if (client.Player != null) Handle(client.Player);
                Result(client, true, "");
            });
        }

        private static void Result(Client client, bool success, string message)
        {
            client.SendPacket(new NameResultPacket
            {
                Success = success,
                Message = message
            });
        }

        private void Handle(Player player)
        {
            player.Credits = player.Client.Account.Credits;
            player.Name = player.Client.Account.Name;
            player.NameChosen = true;
            player.UpdateCount++;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
