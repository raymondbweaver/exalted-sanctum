using System.Collections.Generic;
using System.Linq;

namespace db
{
    public partial class Database
    {
        public List<int> UnlockTitles(int accId, IEnumerable<int> types)
        {
            var owned = ReadWardrobeTabs(accId).Owned;
            var added = types.Where(t => t > 0 && owned.Add(t)).ToList();
            if (added.Count == 0) return added;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET ownedTitles=@titles WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@titles", ExaltedSanctum.Protocol.WardrobeTabRules.Pack(owned));
                cmd.ExecuteNonQuery();
            }
            return added;
        }

        public bool UnlockEntrance(int accId, int type)
        {
            if (ReadOwnedEntrances(accId).Contains(type)) return false;
            AddOwnedEntrance(accId, type);
            return true;
        }

        public bool UnlockStyle(int accId, int type)
        {
            if (ReadOwnedDyes(accId).Contains(type)) return false;
            AddOwnedDyes(accId, new[] { type });
            return true;
        }

        public HashSet<int> ReadOwnedPetStyles(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT ownedPetStyles FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                return ExaltedSanctum.Protocol.WardrobeTabRules.ParseOwned(cmd.ExecuteScalar() as string);
            }
        }

        public bool UnlockPetStyle(int accId, int type)
        {
            var owned = ReadOwnedPetStyles(accId);
            if (!owned.Add(type)) return false;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET ownedPetStyles=@list WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@list", ExaltedSanctum.Protocol.WardrobeTabRules.Pack(owned));
                cmd.ExecuteNonQuery();
            }
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
