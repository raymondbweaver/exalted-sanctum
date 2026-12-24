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

        private static List<TitleRule> allTitleRules;

        private void LoadTitleStats(PlayerPreload pre)
        {
            if (pre.AccountCounters != null) accountCounters = pre.AccountCounters;
            if (allTitleRules == null) allTitleRules = ReadTitleRules(Manager.GameData);
            var owned = pre.WardrobeTabs != null ? pre.WardrobeTabs.Owned : new HashSet<int>();
            titleRules.Clear();
            foreach (var r in allTitleRules)
                if (!owned.Contains(r.Title.Type)) titleRules.Add(r);
            titleCheckElapsed = TitleCheckMs - 1000;
        }

        private static List<TitleRule> ReadTitleRules(XmlData data)
        {
            var rules = new List<TitleRule>();
            var counterIndex = data.PlayerStats.GroupBy(s => s.Id).ToDictionary(g => g.Key, g => g.First().Index);
            foreach (var t in data.Wardrobe.Titles.Values)
            {
                var needs = new List<KeyValuePair<int, long>>();
                foreach (var r in t.Requirements())
                {
                    int index;
                    if (counterIndex.TryGetValue(r.Key, out index)) needs.Add(new KeyValuePair<int, long>(index, r.Value));
                    else { needs = null; break; }
                }
                if (needs != null && needs.Count > 0) rules.Add(new TitleRule { Title = t, Needs = needs });
            }
            return rules;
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
            List<WardrobeTitle> reached = null;
            foreach (var r in titleRules)
                if (Reached(r)) (reached ?? (reached = new List<WardrobeTitle>())).Add(r.Title);
            if (reached == null) return;
            UnlockStatTitles(reached);
        }

        private bool Reached(TitleRule rule)
        {
            foreach (var n in rule.Needs)
                if (AccountCounter(n.Key) < n.Value) return false;
            return true;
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
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
