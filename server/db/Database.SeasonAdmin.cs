using System;
using System.Collections.Generic;

namespace db
{
    public sealed class SeasonPeople
    {
        public int Characters, Accounts, Storages;
    }

    public sealed class PassTotals
    {
        public List<long> Bxp { get; } = new List<long>();
        public Dictionary<int, int> Claims { get; } = new Dictionary<int, int>();
    }

    public partial class Database
    {
        public List<SeasonInfo> ReadSeasons()
        {
            var rows = new List<SeasonInfo>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT id, name, startAt, endAt, pass, passEndAt FROM " + SeasonsTable + " ORDER BY startAt DESC, id DESC;";
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) rows.Add(ReadSeason(rdr));
            }
            return rows;
        }

        public Dictionary<int, SeasonPeople> ReadSeasonPeople()
        {
            var seasons = new Dictionary<int, SeasonPeople>();
            SeasonPeople Of(int season)
            {
                SeasonPeople p;
                if (!seasons.TryGetValue(season, out p)) seasons[season] = p = new SeasonPeople();
                return p;
            }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT season, COUNT(*), COUNT(DISTINCT accId) FROM characters WHERE season<>0 AND dead=0 GROUP BY season;";
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) { var p = Of(rdr.GetInt32(0)); p.Characters = rdr.GetInt32(1); p.Accounts = rdr.GetInt32(2); }
            }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT season, COUNT(*) FROM accounts WHERE season<>0 GROUP BY season;";
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) Of(rdr.GetInt32(0)).Storages = rdr.GetInt32(1);
            }
            return seasons;
        }

        public int StoredSeasonOf(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT season FROM accounts WHERE id=@id;";
                cmd.Parameters.AddWithValue("@id", accId);
                return Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
            }
        }

        public PassTotals ReadPassTotals(int season, string pass)
        {
            var totals = new PassTotals();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT bxp FROM battlepass WHERE season=@season AND pass=@pass AND bxp>0;";
                cmd.Parameters.AddWithValue("@season", season);
                cmd.Parameters.AddWithValue("@pass", pass);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) totals.Bxp.Add(rdr.GetInt64(0));
            }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT milestone, COUNT(*) FROM battlepass_claims WHERE season=@season AND pass=@pass GROUP BY milestone;";
                cmd.Parameters.AddWithValue("@season", season);
                cmd.Parameters.AddWithValue("@pass", pass);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) totals.Claims[rdr.GetInt32(0)] = rdr.GetInt32(1);
            }
            return totals;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
