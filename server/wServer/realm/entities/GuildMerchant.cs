#region

using db;
using wServer.networking.svrPackets;

#endregion

namespace wServer.realm.entities
{
    public class GuildMerchant : SellableObject
    {
        public const int UP1 = 0x0736;
        public const int UP1C = 10000;
        public const int UP2 = 0x0737;
        public const int UP2C = 100000;
        public const int UP3 = 0x0738;
        public const int UP3C = 250000;

        private readonly int step;

        public GuildMerchant(RealmManager manager, ushort objType)
            : base(manager, objType)
        {
            RankReq = 0;
            Currency = CurrencyType.GuildFame;
            switch (objType)
            {
                case UP1:
                    Price = UP1C;
                    break;
                case UP2:
                    Price = UP2C;
                    step = 1;
                    break;
                case UP3:
                    Price = UP3C;
                    step = 2;
                    break;
            }
        }

        public override void Buy(Player player)
        {
            if (!player.Guild.IsDefault)
            {
                if (player.Guild[player.AccountId].Rank >= 30)
                {
                    string member = player.Guild[player.AccountId].Name, guildName = player.Guild.Name;
                    int price = Price;
                    var guild = player.Guild;
                    player.DatabaseStep(db =>
                    {
                        if (db.GetGuild(db.GetGuildId(member)).GuildFame < price) return -1;
                        using (var cmd = db.CreateQuery())
                        {
                            cmd.CommandText = "UPDATE guilds SET level=level+1, guildFame=guildFame-@price WHERE name=@guildName AND level=@step AND guildFame>=@price";
                            cmd.Parameters.AddWithValue("@guildName", guildName);
                            cmd.Parameters.AddWithValue("@price", price);
                            cmd.Parameters.AddWithValue("@step", step);
                            return cmd.ExecuteNonQuery();
                        }
                    }, (rows, error) =>
                    {
                        if (error != null)
                            player.Client.SendPacket(new BuyResultPacket { Message = "The Guild Merchant is busy, try again.", Result = 1 });
                        else if (rows < 0)
                            player.Client.SendPacket(new BuyResultPacket
                            {
                                Message = "Not enough Fame!",
                                Result = 9
                            });
                        else if (rows == 0)
                            player.Client.SendPacket(new BuyResultPacket { Message = "The Guild Hall is already upgraded.", Result = 1 });
                        else
                        {
                            player.Client.SendPacket(new BuyResultPacket
                            {
                                Message = "Success!",
                                Result = 0
                            });
                            player.SendInfo("Please leave the Guild Hall, we need some minutes to update the Guild Hall.");
                            guild.UpdateGuildHall();
                        }
                    });
                }
                else
                {
                    player.Client.SendPacket(new BuyResultPacket
                    {
                        Message = "Founder or Leader rank required.",
                        Result = 1
                    });
                }
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
