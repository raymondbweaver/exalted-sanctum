using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;

namespace db
{
    public partial class Database
    {
        public sealed class ShopCounts
        {
            public Dictionary<string, int> Bought { get; } = new Dictionary<string, int>(StringComparer.Ordinal);
            public Dictionary<string, int> SinceLegendary { get; } = new Dictionary<string, int>(StringComparer.Ordinal);
        }

        public sealed class ShopPurchase
        {
            public int Left = -1;
            public string Refusal;
            public List<ushort> Items { get; } = new List<ushort>();
            public ShopCounts Counts;
        }

        public ShopCounts ReadShopCounts(int accId)
        {
            var c = new ShopCounts();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT offer, bought, sinceLegendary FROM shopPurchases WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                    {
                        c.Bought[rdr.GetString(0)] = rdr.GetInt32(1);
                        c.SinceLegendary[rdr.GetString(0)] = rdr.GetInt32(2);
                    }
            }
            return c;
        }

        public ShopPurchase BuyShopOffer(Account acc, ShopOffer offer, int quantity, bool toGift, Func<string, ushort> typeOf, Func<double> pick)
        {
            var result = new ShopPurchase();
            bool fame = offer.Fame > 0;
            int price = (fame ? offer.Fame : offer.Gold) * quantity;
            string column = fame ? "fame" : "credits";
            using (var tx = BeginTransaction())
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@offer", offer.Id);
                cmd.CommandText = "INSERT IGNORE INTO shopPurchases(accId, offer) VALUES(@accId, @offer);";
                cmd.ExecuteNonQuery();
                int bought = 0, since = 0;
                cmd.CommandText = "SELECT bought, sinceLegendary FROM shopPurchases WHERE accId=@accId AND offer=@offer FOR UPDATE;";
                using (var rdr = cmd.ExecuteReader())
                    if (rdr.Read()) { bought = rdr.GetInt32(0); since = rdr.GetInt32(1); }
                if (offer.Limit > 0 && bought + quantity > offer.Limit)
                {
                    tx.Rollback();
                    int left = Math.Max(0, offer.Limit - bought);
                    result.Refusal = left == 0 ? ShopRules.MaxPurchase : string.Format(ShopRules.MaxPurchaseLeft, left);
                    result.Counts = ReadShopCounts(acc.AccountId);
                    return result;
                }
                cmd.Parameters.AddWithValue("@price", price);
                cmd.CommandText = "UPDATE stats SET " + column + " = " + column + " - @price WHERE accId=@accId AND " + column + " >= @price;";
                if (cmd.ExecuteNonQuery() == 0)
                {
                    tx.Rollback();
                    result.Refusal = fame ? ShopRules.NoFame : ShopRules.NoGold;
                    result.Counts = ReadShopCounts(acc.AccountId);
                    return result;
                }
                for (int q = 0; q < quantity; q++)
                {
                    if (offer.Kind != ShopKind.Box) { foreach (var i in offer.Items) for (int c = 0; c < i.Count; c++) result.Items.Add(typeOf(i.Name)); continue; }
                    since++;
                    var won = ShopCatalogue.Roll(offer, offer.Guarantee > 0 && since >= offer.Guarantee, pick);
                    if (won.Any(r => r.Pool == 0 && r.Tier == "Legendary")) since = 0;
                    foreach (var r in won) foreach (var i in r.Items) for (int c = 0; c < i.Count; c++) result.Items.Add(typeOf(i.Name));
                }
                if (toGift)
                {
                    cmd.CommandText = "INSERT INTO gifts(accId, season, itemType, itemData) VALUES(@accId, @season, @type, '{}');";
                    cmd.Parameters.AddWithValue("@season", acc.CharacterSeason);
                    var type = cmd.Parameters.AddWithValue("@type", 0);
                    foreach (var t in result.Items) { type.Value = (int)t; cmd.ExecuteNonQuery(); }
                }
                cmd.Parameters.AddWithValue("@quantity", quantity);
                cmd.Parameters.AddWithValue("@since", since);
                cmd.CommandText = "UPDATE shopPurchases SET bought = bought + @quantity, sinceLegendary = @since WHERE accId=@accId AND offer=@offer;";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "SELECT " + column + " FROM stats WHERE accId=@accId;";
                result.Left = Convert.ToInt32(cmd.ExecuteScalar());
                tx.Commit();
            }
            if (toGift) foreach (var t in result.Items) GiftAdded?.Invoke(acc.Storage);
            result.Counts = ReadShopCounts(acc.AccountId);
            return result;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
