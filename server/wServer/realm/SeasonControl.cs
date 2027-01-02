using System;
using db;
using ExaltedSanctum.Protocol;

namespace wServer.realm
{
    internal static class SeasonControl
    {
        internal const int MostDays = 366, MostName = 64;
        private static readonly object changing = new object();

        internal sealed class Started
        {
            public int Id;
            public string Name;
            public bool Pass;
        }

        internal static Started Start(Database db, SeasonTable data, int days, string name)
        {
            var listed = data.ByName(name);
            if (listed != null) name = listed.Name;
            if (name.Length > MostName) name = name.Substring(0, MostName);
            string pass = listed == null || listed.Passes.Count == 0 ? "" : listed.Passes[0].Id;
            lock (changing)
            {
                SeasonClock.Forget();
                int id = SeasonClock.Current(db) != null ? 0 : db.StartSeason(name, days, pass);
                Refresh(db, data);
                return new Started { Id = id, Name = name, Pass = pass.Length > 0 };
            }
        }

        internal static int Stop(Database db, SeasonTable data)
        {
            lock (changing)
            {
                int ended = db.StopSeason();
                Refresh(db, data);
                return ended;
            }
        }

        internal static int Extend(Database db, SeasonTable data, int days)
        {
            lock (changing)
            {
                int id = db.ExtendSeason(days, DateTime.UtcNow);
                Refresh(db, data);
                return id;
            }
        }

        internal static void Refresh(Database db, SeasonTable data)
        {
            SeasonClock.Forget();
            SeasonCalendar.Read(db, data);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
