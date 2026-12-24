using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using log4net;

namespace db
{
    public class DailyQuest
    {
        public const int Events = 7;
        public string Id = "", Name = "", Description = "";
        public string Expiration = "";
        public int Category, Weight;
        public bool Repeatable, ItemOfChoice;
        public bool OncePerAccount;
        public ushort[] Needs = new ushort[0];
        public ushort[] Rewards = new ushort[0];

        public ushort[] Pool;
        public int PoolSize, PoolAt, PoolDays = 7;
        public DateTime PoolFrom;

        private int Week(DateTime utc) { return (int)Math.Floor((utc - PoolFrom).TotalDays / PoolDays); }

        public ushort[] RewardsAt(DateTime utc)
        {
            if (Pool == null || Pool.Length == 0) return Rewards;
            int n = Math.Min(PoolSize, Pool.Length);
            long start = ((PoolAt + (long)Week(utc) * n) % Pool.Length + Pool.Length) % Pool.Length;
            var ret = new ushort[n];
            for (int i = 0; i < n; i++) ret[i] = Pool[(start + i) % Pool.Length];
            return ret;
        }

        public string ExpirationAt(DateTime utc)
        {
            if (Pool == null || Pool.Length == 0) return Expiration;
            var end = PoolFrom.AddDays((Week(utc) + 1) * (double)PoolDays);
            return ((long)(end - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture) + ".0";
        }
    }

    public class DailyQuestList
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(DailyQuestList));
        public List<DailyQuest> Quests { get; } = new List<DailyQuest>();
        public List<KeyValuePair<int, int>> Day { get; } = new List<KeyValuePair<int, int>>();
        private readonly Dictionary<string, DailyQuest> byId = new Dictionary<string, DailyQuest>(StringComparer.OrdinalIgnoreCase);

        public static DailyQuestList Parse(XElement root, IDictionary<string, ushort> ids)
        {
            var list = new DailyQuestList();
            if (root == null) return list;
            foreach (var d in root.Elements("Day"))
                list.Day.Add(new KeyValuePair<int, int>((int)d.Attribute("category"), (int)d.Attribute("count")));
            foreach (var e in root.Elements("Quest"))
            {
                var q = new DailyQuest
                {
                    Id = (string)e.Attribute("id"), Name = (string)e.Attribute("name"), Description = (string)e.Attribute("description") ?? "",
                    Category = (int)e.Attribute("category"), Repeatable = (bool?)e.Attribute("repeatable") ?? false,
                    Weight = (int?)e.Attribute("weight") ?? 0, Expiration = (string)e.Attribute("expiration") ?? "",
                    ItemOfChoice = (bool?)e.Attribute("itemOfChoice") ?? false,
                    OncePerAccount = (string)e.Attribute("once") == "account"
                };
                List<ushort> needs = Items(e.Elements("Needs"), ids), rewards = Items(e.Elements("Reward"), ids);
                var rot = e.Element("Rotation");
                if (rot != null)
                {
                    var pool = Items(rot.Elements("Reward"), ids);
                    if (pool == null) rewards = null;
                    else
                    {
                        q.Pool = pool.ToArray();
                        q.PoolSize = (int)rot.Attribute("size");
                        q.PoolAt = (int?)rot.Attribute("at") ?? 0;
                        q.PoolDays = (int?)rot.Attribute("days") ?? 7;
                        q.PoolFrom = DateTime.Parse((string)rot.Attribute("from"), System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
                    }
                }
                if (needs == null || rewards == null)
                {
                    log.WarnFormat("Daily quest {0} names an item the data lacks and is left out", q.Id);
                    continue;
                }
                q.Needs = needs.ToArray();
                q.Rewards = rewards.ToArray();
                list.Quests.Add(q);
                list.byId[q.Id] = q;
            }
            return list;
        }

        private static List<ushort> Items(IEnumerable<XElement> entries, IDictionary<string, ushort> ids)
        {
            var ret = new List<ushort>();
            foreach (var e in entries)
            {
                ushort type;
                if (!ids.TryGetValue(e.Value.Trim(), out type)) return null;
                int count = (int?)e.Attribute("count") ?? 1;
                for (int i = 0; i < count; i++) ret.Add(type);
            }
            return ret;
        }

        public DailyQuest Get(string id)
        {
            DailyQuest q;
            return id != null && byId.TryGetValue(id, out q) ? q : null;
        }

        public List<DailyQuest> Pick(int accId, DateTime day)
        {
#pragma warning disable S2245
            var rnd = new Random(unchecked(accId * 1000003 + day.Year * 10000 + day.Month * 100 + day.Day));
#pragma warning restore S2245
            var picked = new List<DailyQuest>();
            foreach (var slot in Day)
            {
                var pool = Quests.Where(q => q.Category == slot.Key && !picked.Contains(q)).ToList();
                for (int i = 0; i < slot.Value && pool.Count > 0; i++)
                {
                    int k = rnd.Next(pool.Count);
                    picked.Add(pool[k]);
                    pool.RemoveAt(k);
                }
            }
            picked.AddRange(Quests.Where(q => q.Category == DailyQuest.Events).OrderByDescending(q => q.Weight));
            return picked;
        }

        public static DateTime Today { get { return DateTime.UtcNow.Date; } }

        public static int SecondsToReset { get { return (int)Math.Ceiling((Today.AddDays(1) - DateTime.UtcNow).TotalSeconds); } }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
