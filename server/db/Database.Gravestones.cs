using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;

namespace db
{
    public partial class Database
    {
        public int BuyGrave(Account acc, int stone, int price)
        {
            using (var tx = BeginTransaction())
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@price", price);
                cmd.CommandText = "SELECT ownedGraves FROM accounts WHERE id=@accId FOR UPDATE;";
                var owned = WardrobeTabRules.ParseOwned(cmd.ExecuteScalar() as string);
                if (!owned.Add(stone)) { tx.Rollback(); return -2; }
                cmd.CommandText = "UPDATE stats SET credits = credits - @price WHERE accId=@accId AND credits >= @price;";
                if (cmd.ExecuteNonQuery() == 0) { tx.Rollback(); return -1; }
                cmd.CommandText = "UPDATE accounts SET ownedGraves=@graves WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@graves", WardrobeTabRules.Pack(owned));
                cmd.ExecuteNonQuery();
                cmd.CommandText = "SELECT credits FROM stats WHERE accId=@accId;";
                int left = Convert.ToInt32(cmd.ExecuteScalar());
                tx.Commit();
                return left;
            }
        }

        public bool UnlockGrave(int accId, int stone)
        {
            var owned = ReadWardrobeTabs(accId).Graves;
            if (!owned.Add(stone)) return false;
            WriteList(accId, "ownedGraves", owned);
            return true;
        }

        public HashSet<int> SetFavouriteTitle(int accId, int title, bool on)
        {
            var favs = ReadWardrobeTabs(accId).Favourites;
            if (on ? favs.Add(title) : favs.Remove(title)) WriteList(accId, "favouriteTitles", favs);
            return favs;
        }

        private void WriteList(int accId, string column, IEnumerable<int> types)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET " + column + "=@list WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@list", WardrobeTabRules.Pack(types));
                cmd.ExecuteNonQuery();
            }
        }

        public int MigrateGraveSet(IEnumerable<int> stones)
        {
            var all = stones.ToList();
            var ids = new List<int>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT id FROM accounts WHERE graveSet = 1;";
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) ids.Add(rdr.GetInt32(0));
            }
            foreach (int id in ids)
            {
                var owned = ReadWardrobeTabs(id).Graves;
                owned.UnionWith(all);
                WriteList(id, "ownedGraves", owned);
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "UPDATE accounts SET graveSet = 2 WHERE id=@accId;";
                    cmd.Parameters.AddWithValue("@accId", id);
                    cmd.ExecuteNonQuery();
                }
            }
            return ids.Count;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
