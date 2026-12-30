using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using MySqlConnector;

namespace db
{
    public sealed class PassProgress
    {
        public long Thousandths;
        public HashSet<int> Claimed { get; } = new HashSet<int>();
    }

    public partial class Database
    {
        public int AddSeasons(SeasonTable data, DateTime utc)
        {
            int added = 0;
            foreach (var s in data.Seasons.Where(s => s.End > utc && s.Start > DateTime.MinValue))
                using (var cmd = CreateQuery())
                {
                    var pass = s.Passes.FirstOrDefault();
                    cmd.CommandText = "INSERT IGNORE INTO " + SeasonsTable + "(id, name, startAt, endAt, pass, passEndAt) VALUES(@id, @name, @start, @end, @pass, @passEnd);";
                    cmd.Parameters.AddWithValue("@id", s.Id);
                    cmd.Parameters.AddWithValue("@name", s.Name);
                    cmd.Parameters.AddWithValue("@start", s.Start);
                    cmd.Parameters.AddWithValue("@end", s.End);
                    cmd.Parameters.AddWithValue("@pass", pass == null ? "" : pass.Id);
                    cmd.Parameters.AddWithValue("@passEnd", pass == null ? (object)DBNull.Value : pass.End);
                    added += cmd.ExecuteNonQuery();
                }
            if (added > 0) SeasonClock.Forget();
            return added;
        }

        public int ExtendSeason(int days, DateTime utc)
        {
            int id = 0;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT id FROM " + SeasonsTable + " WHERE startAt<=@now ORDER BY (endAt>@now) DESC, IF(endAt>@now, startAt, endAt) DESC, id DESC LIMIT 1;";
                cmd.Parameters.AddWithValue("@now", utc);
                var found = cmd.ExecuteScalar();
                if (found == null || found == DBNull.Value) return 0;
                id = Convert.ToInt32(found);
            }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE " + SeasonsTable + " SET passEndAt=IF(pass='', NULL, IF(endAt>@now, GREATEST(COALESCE(passEndAt, endAt), @now), @now) + INTERVAL @days DAY), " +
                                  "endAt=GREATEST(endAt, @now) + INTERVAL @days DAY WHERE id=@id;";
                cmd.Parameters.AddWithValue("@now", utc);
                cmd.Parameters.AddWithValue("@days", days);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            SeasonClock.Forget();
            return id;
        }

        public PassProgress ReadPass(int accId, int season, string pass)
        {
            var p = new PassProgress();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT bxp FROM battlepass WHERE accId=@accId AND season=@season AND pass=@pass;";
                AddPass(cmd, accId, season, pass);
                var bxp = cmd.ExecuteScalar();
                p.Thousandths = bxp == null || bxp == DBNull.Value ? 0 : Convert.ToInt64(bxp);
            }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT milestone FROM battlepass_claims WHERE accId=@accId AND season=@season AND pass=@pass;";
                AddPass(cmd, accId, season, pass);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) p.Claimed.Add(rdr.GetInt32(0));
            }
            return p;
        }

        public void SaveBxp(int accId, int season, string pass, long thousandths)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO battlepass(accId, season, pass, bxp) VALUES(@accId, @season, @pass, @bxp) ON DUPLICATE KEY UPDATE bxp=GREATEST(bxp, @bxp);";
                AddPass(cmd, accId, season, pass);
                cmd.Parameters.AddWithValue("@bxp", thousandths);
                cmd.ExecuteNonQuery();
            }
        }

        public List<int> ClaimPass(StorageOwner owner, int season, string pass, long thousandths, IEnumerable<PassMilestone> milestones,
            IDictionary<string, ushort> ids, string itemData, out int credits)
        {
            var done = new List<int>();
            int accId = owner.AccountId, gifts = 0;
            using (var tx = BeginTransaction())
            {
                using (var cmd = CreateQuery())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = "INSERT INTO battlepass(accId, season, pass, bxp) VALUES(@accId, @season, @pass, @bxp) ON DUPLICATE KEY UPDATE bxp=GREATEST(bxp, @bxp);";
                    AddPass(cmd, accId, season, pass);
                    cmd.Parameters.AddWithValue("@bxp", thousandths);
                    cmd.ExecuteNonQuery();
                }
                int gold = 0;
                foreach (var m in milestones)
                {
                    if (!ClaimRow(tx, accId, season, pass, m.Number)) continue;
                    foreach (var reward in m.Rewards)
                    {
                        gold += reward.Gold;
                        ushort type;
                        if (reward.Item.Length == 0 || !ids.TryGetValue(reward.Item, out type)) continue;
                        for (int n = 0; n < reward.Amount; n++, gifts++) GiftRow(tx, owner, type, itemData);
                    }
                    done.Add(m.Number);
                }
                using (var cmd = CreateQuery())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = "UPDATE stats SET credits=credits+@gold, totalCredits=totalCredits+@gold WHERE accId=@accId; SELECT credits FROM stats WHERE accId=@accId;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    cmd.Parameters.AddWithValue("@gold", gold);
                    credits = Convert.ToInt32(cmd.ExecuteScalar());
                }
                tx.Commit();
            }
            for (; gifts > 0; gifts--) GiftAdded?.Invoke(owner);
            return done;
        }

        private bool ClaimRow(MySqlTransaction tx, int accId, int season, string pass, int milestone)
        {
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT IGNORE INTO battlepass_claims(accId, season, pass, milestone, claimedAt) VALUES(@accId, @season, @pass, @n, @now);";
                AddPass(cmd, accId, season, pass);
                cmd.Parameters.AddWithValue("@n", milestone);
                cmd.Parameters.AddWithValue("@now", DateTime.UtcNow);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        private void GiftRow(MySqlTransaction tx, StorageOwner owner, ushort type, string data)
        {
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO gifts(accId, season, itemType, itemData) VALUES(@accId, @season, @type, @data);";
                owner.AddTo(cmd);
                cmd.Parameters.AddWithValue("@type", (int)type);
                cmd.Parameters.AddWithValue("@data", data);
                cmd.ExecuteNonQuery();
            }
        }

        private static void AddPass(MySqlCommand cmd, int accId, int season, string pass)
        {
            cmd.Parameters.AddWithValue("@accId", accId);
            cmd.Parameters.AddWithValue("@season", season);
            cmd.Parameters.AddWithValue("@pass", pass);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
