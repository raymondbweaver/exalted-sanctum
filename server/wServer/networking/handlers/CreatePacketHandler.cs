using System;
using db;
using Char = db.Char;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class CreatePacketHandler : PacketHandlerBase<CreatePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.Create; }
        }

        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(CreatePacketHandler));

        private sealed class Created
        {
            public string Failure, Reason;
            public Char Character;
            public PlayerPreload Preload;
            public static Created Refused(string failure, string reason) { return new Created { Failure = failure, Reason = reason }; }
        }

        protected override void HandlePacket(Client client, CreatePacket packet)
        {
            if (LoadPacketHandler.OutOfOrder(client, "Create")) return;
            var acc = client.Account;
            var data = client.Manager.GameData;
            client.LoginThen(db => Create(db, data, acc, packet, client), (made, error) =>
            {
                if (error != null) made = Created.Refused("Failed to create character.", "create failed: " + error.GetType().Name + ": " + error.Message);
                if (made.Failure != null)
                {
                    SendFailure(client, made.Failure);
                    client.Disconnect(made.Reason);
                    return;
                }
                client.Character = made.Character;
                client.Preload = made.Preload;
                log.InfoFormat("Character created: {0} class {1}{2}", client.Describe(), ClassName(client, packet.ObjectType), packet.Upgrades ? " with Upgrades (claimed " + acc.AccountLevel + "): " + made.Character._Equipment : "");
                client.EnterWorldThenReady(client.EntryWorld());
            });
        }

        private static Created Create(Database db, XmlData data, Account acc, CreatePacket packet, Client client)
        {
            if (!db.IsClassAvailable(data, acc, packet.ObjectType))
                return Created.Refused("This class is not available for your account.", "create refused: class 0x" + packet.ObjectType.ToString("x4") + " not unlocked");
            int skin = -1;
            if (packet.SkinType != 0)
            {
                SkinDesc desc;
                db.ReadOwnedSkins(acc);
                if (!data.Skins.TryGetValue(packet.SkinType, out desc) || desc.PlayerClassType != packet.ObjectType || desc.SetSkin
                    || (!acc.OwnedSkins.Contains(packet.SkinType) && !ExaltedSanctum.Protocol.SkinRules.Free(packet.SkinType, desc.UnlockLevel)))
                    return Created.Refused("You do not own this skin.", "create refused: skin 0x" + packet.SkinType.ToString("x4") + " not owned for class 0x" + packet.ObjectType.ToString("x4"));
                skin = packet.SkinType;
            }
            int nextCharId = db.GetNextCharID(acc);
            using (var reserve = db.CreateQuery())
            {
                reserve.CommandText = "UPDATE accounts SET accountInUse=1,activeCharacterId=@charId,lastSeen=UTC_TIMESTAMP() WHERE id=@id";
                reserve.Parameters.AddWithValue("@id", acc.AccountId);
                reserve.Parameters.AddWithValue("@charId", nextCharId);
                reserve.ExecuteNonQuery();
                if (!client.MarkCharacterReserved())
                {
                    db.UnlockAccount(acc);
                    return Created.Refused("Failed to create character.", "create stopped: the client closed the connection");
                }
            }
            db.CountLoginDay(acc.AccountId, LoginCalendarList.Today);

            var chr = Database.CreateCharacter(data, packet.ObjectType, nextCharId);
            chr.Skin = skin;
            if (packet.Upgrades) chr._Equipment = AccountStartWith.Apply(data, packet.ObjectType, chr._Equipment, data.AccountLevels.StartWith(acc.AccountLevel));

            int[] stats =
            {
                chr.MaxHitPoints,
                chr.MaxMagicPoints,
                chr.Attack,
                chr.Defense,
                chr.Speed,
                chr.HpRegen,
                chr.MpRegen,
                chr.Dexterity            };

            using (var tx = db.BeginTransaction())
            using (var cmd = db.CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT maxCharSlot FROM accounts WHERE id=@accId FOR UPDATE;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                var maxChar = Convert.ToInt32(cmd.ExecuteScalar());
                cmd.CommandText = "SELECT COUNT(id) FROM characters WHERE accId=@accId AND dead = FALSE;";
                var currChar = Convert.ToInt32(cmd.ExecuteScalar());
                if (currChar >= maxChar)
                {
                    tx.Rollback();
                    return Created.Refused("Not enough character slots.", "create refused: " + currChar + " of " + maxChar + " slots used");
                }
                cmd.Parameters.Clear();

                cmd.CommandText =
                    @"INSERT INTO characters(accId, charId, charType, level, exp, fame, items, itemDatas, hp, mp, stats, dead, skin, activePet)
VALUES(@accId, @charId, @charType, 1, 0, 0, @items, @itemDatas, 100, 100, @stats, FALSE, @skin,
IFNULL((SELECT p.id FROM pets p JOIN accounts a ON a.favoritePet = p.id WHERE a.id = @accId AND p.accId = @accId), 0));";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@charId", nextCharId);
                cmd.Parameters.AddWithValue("@charType", packet.ObjectType);
                cmd.Parameters.AddWithValue("@items", chr._Equipment);
                cmd.Parameters.AddWithValue("@itemDatas", chr._EquipData);
                cmd.Parameters.AddWithValue("@stats", Utils.GetCommaSepString(stats));
                cmd.Parameters.AddWithValue("@skin", skin);
                if (cmd.ExecuteNonQuery() <= 0)
                {
                    tx.Rollback();
                    return Created.Refused("Failed to create character.", "create failed: character insert wrote no row");
                }
                tx.Commit();
            }
            return new Created { Character = chr, Preload = PlayerPreload.Read(db, acc, packet.ObjectType, data.ForgeSettings, chr.CharacterId) };
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
