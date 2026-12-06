using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private sealed class TitleRule { public WardrobeTitle Title; public List<KeyValuePair<int, long>> Needs; }

        private const int TitleCheckMs = 5000;
        private Dictionary<int, long> accountCounters = new Dictionary<int, long>();
        private List<TitleRule> titleRules = new List<TitleRule>();
        private int titleCheckElapsed;
        private bool titleUnlocking;

        private static Dictionary<string, int> counterIndex;

        private void LoadTitleStats(PlayerPreload pre)
        {
            if (pre.AccountCounters != null) accountCounters = pre.AccountCounters;
            if (counterIndex == null)
                counterIndex = Manager.GameData.PlayerStats.GroupBy(s => s.Id).ToDictionary(g => g.Key, g => g.First().Index);
            var owned = pre.WardrobeTabs != null ? pre.WardrobeTabs.Owned : new HashSet<int>();
            titleRules.Clear();
            foreach (var t in Manager.GameData.Wardrobe.Titles.Values)
            {
                if (owned.Contains(t.Type)) continue;
                var needs = new List<KeyValuePair<int, long>>();
                foreach (var r in t.Requirements())
                {
                    int index;
                    if (counterIndex.TryGetValue(r.Key, out index)) needs.Add(new KeyValuePair<int, long>(index, r.Value));
                    else { needs = null; break; }
                }
                if (needs != null && needs.Count > 0) titleRules.Add(new TitleRule { Title = t, Needs = needs });
            }
            titleCheckElapsed = TitleCheckMs - 1000;
        }

        public long AccountCounter(int index)
        {
            long others;
            accountCounters.TryGetValue(index, out others);
            return others + client.Character.FameStats.Get(index);
        }

        private void TitleStatsTick(RealmTime time)
        {
            if (titleRules.Count == 0 || titleUnlocking) return;
            titleCheckElapsed += time.thisTickTimes;
            if (titleCheckElapsed < TitleCheckMs) return;
            titleCheckElapsed = 0;
            var reached = titleRules.Where(r => r.Needs.All(n => AccountCounter(n.Key) >= n.Value)).Select(r => r.Title).ToList();
            if (reached.Count == 0) return;
            UnlockStatTitles(reached);
        }

        private void UnlockStatTitles(List<WardrobeTitle> reached)
        {
            var types = reached.Select(t => t.Type).ToList();
            int accId = AccountId;
            titleUnlocking = true;
            DatabaseStep(db => db.UnlockTitles(accId, types), (added, error) =>
            {
                titleUnlocking = false;
                if (error != null) return;
                titleRules.RemoveAll(r => types.Contains(r.Title.Type));
                foreach (int t in added)
                {
                    var title = Manager.GameData.Wardrobe.Title(t);
                    if (title != null) SendInfo("You unlocked a new title: " + title.Name);
                }
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
