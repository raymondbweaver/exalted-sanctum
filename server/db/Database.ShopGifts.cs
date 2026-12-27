using System;
using System.Linq;
using ExaltedSanctum.Protocol;

namespace db
{
    public partial class Database
    {
        public sealed class SkinGift
        {
            public int Left = -1;
            public int Recipient;
            public string Refusal;
        }

        public SkinGift GiftSkin(Account giver, string recipientName, int skin, int price)
        {
            var result = new SkinGift { Recipient = FriendAccountId(recipientName) };
            if (result.Recipient == 0) { result.Refusal = ShopRules.GiftNoPlayer; return result; }
            using (var tx = BeginTransaction())
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.Parameters.AddWithValue("@to", result.Recipient);
                cmd.CommandText = "SELECT ownedSkins FROM accounts WHERE id=@to FOR UPDATE;";
                var owned = (cmd.ExecuteScalar() as string ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                if (owned.Contains(skin.ToString())) { tx.Rollback(); result.Refusal = ShopRules.OwnsSkin; return result; }
                cmd.Parameters.AddWithValue("@from", giver.AccountId);
                cmd.Parameters.AddWithValue("@price", price);
                cmd.CommandText = "UPDATE stats SET credits = credits - @price WHERE accId=@from AND credits >= @price;";
                if (cmd.ExecuteNonQuery() == 0) { tx.Rollback(); result.Refusal = ShopRules.NoGold; return result; }
                owned.Add(skin.ToString());
                cmd.Parameters.AddWithValue("@skins", string.Join(",", owned));
                cmd.CommandText = "UPDATE accounts SET ownedSkins=@skins WHERE id=@to;";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "SELECT credits FROM stats WHERE accId=@from;";
                result.Left = Convert.ToInt32(cmd.ExecuteScalar());
                tx.Commit();
            }
            return result;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
