using System;
using System.Collections.Generic;
using System.Xml.Linq;
using log4net;

namespace db
{
    public class LoginReward
    {
        public int Day;
        public ushort Item;
        public int Quantity = 1;
    }

    public class LoginCalendarList
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(LoginCalendarList));
        public readonly List<LoginReward> Days = new List<LoginReward>();

        public static LoginCalendarList Parse(XElement root, IDictionary<string, ushort> ids)
        {
            var list = new LoginCalendarList();
            if (root == null) return list;
            foreach (var e in root.Elements("Day"))
            {
                ushort type;
                int day = (int)e.Attribute("n");
                if (!ids.TryGetValue(e.Value.Trim(), out type))
                {
                    log.WarnFormat("Login calendar day {0} names {1}, which the data lacks, and is left out", day, e.Value.Trim());
                    continue;
                }
                list.Days.Add(new LoginReward { Day = day, Item = type, Quantity = (int?)e.Attribute("count") ?? 1 });
            }
            list.Days.Sort((a, b) => a.Day.CompareTo(b.Day));
            return list;
        }

        public List<LoginReward> For(DateTime month)
        {
            int last = DateTime.DaysInMonth(month.Year, month.Month);
            return Days.FindAll(d => d.Day >= 1 && d.Day <= last);
        }

        public LoginReward Get(int day)
        {
            return Days.Find(d => d.Day == day);
        }

        public static DateTime Today { get { return DateTime.UtcNow.Date; } }
        public static DateTime Month(DateTime day) { return new DateTime(day.Year, day.Month, 1); }

        public static int SecondsToMonthEnd
        {
            get { return (int)Math.Ceiling((Month(Today).AddMonths(1) - DateTime.UtcNow).TotalSeconds); }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
