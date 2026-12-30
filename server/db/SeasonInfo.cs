using System;

namespace db
{
    public sealed class SeasonInfo
    {
        public int Id;
        public string Name;
        public DateTime Start, End;
        public string Pass = "";
        public DateTime? PassEnd;

        public bool RunsAt(DateTime utc) => utc >= Start && utc < End;
    }

    public static class SeasonClock
    {
        private static readonly object sync = new object();
        private static readonly TimeSpan keep = TimeSpan.FromSeconds(5);
        private static SeasonInfo cached;
        private static DateTime readAt = DateTime.MinValue;

        public static SeasonInfo Current(Database db)
        {
            var now = DateTime.UtcNow;
            lock (sync)
                if (now >= readAt && now - readAt < keep) return cached != null && cached.RunsAt(now) ? cached : null;
            var read = db.ReadRunningSeason(now);
            lock (sync)
            {
                cached = read;
                readAt = now;
            }
            return read;
        }

        public static void Forget()
        {
            lock (sync) readAt = DateTime.MinValue;
        }
    }

    public partial class Database
    {
        public static string SeasonsTable = "seasons";

        public SeasonInfo ReadRunningSeason(DateTime utc)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT id, name, startAt, endAt, pass, passEndAt FROM " + SeasonsTable + " WHERE startAt<=@now AND endAt>@now ORDER BY startAt DESC, id DESC LIMIT 1;";
                cmd.Parameters.AddWithValue("@now", utc);
                using (var rdr = cmd.ExecuteReader())
                    return rdr.Read() ? ReadSeason(rdr) : null;
            }
        }

        private static SeasonInfo ReadSeason(MySqlConnector.MySqlDataReader rdr)
        {
            return new SeasonInfo
            {
                Id = rdr.GetInt32("id"),
                Name = rdr.GetString("name"),
                Start = DateTime.SpecifyKind(rdr.GetDateTime("startAt"), DateTimeKind.Utc),
                End = DateTime.SpecifyKind(rdr.GetDateTime("endAt"), DateTimeKind.Utc),
                Pass = rdr.GetString("pass"),
                PassEnd = rdr.IsDBNull(rdr.GetOrdinal("passEndAt")) ? (DateTime?)null : DateTime.SpecifyKind(rdr.GetDateTime("passEndAt"), DateTimeKind.Utc)
            };
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
