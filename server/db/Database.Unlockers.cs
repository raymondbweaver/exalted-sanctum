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
            WriteList(accId, "ownedTitles", owned);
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
            return ExaltedSanctum.Protocol.WardrobeTabRules.ParseOwned(ReadColumn(accId, "ownedPetStyles") as string);
        }

        public bool UnlockPetStyle(int accId, int type)
        {
            var owned = ReadOwnedPetStyles(accId);
            if (!owned.Add(type)) return false;
            WriteList(accId, "ownedPetStyles", owned);
            return true;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
