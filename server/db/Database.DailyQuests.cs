using System;
using System.Collections.Generic;

namespace db
{
    public class DailyQuestRow
    {
        public int Slot;
        public string QuestId = "";
        public int Completed;
    }

    public partial class Database
    {
        public List<DailyQuestRow> DailyQuests(int accId, DateTime day, IList<string> picked)
        {
            var rows = LoadDailyQuests(accId, day);
            if (rows.Count >= picked.Count) return rows;
            if (rows.Count == 0)
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "DELETE FROM dailyquests WHERE accId=@accId AND day<@day;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    cmd.Parameters.AddWithValue("@day", day.Date);
                    cmd.ExecuteNonQuery();
                }
            for (int i = 0; i < picked.Count; i++)
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "INSERT IGNORE INTO dailyquests(accId, day, slot, questId) VALUES(@accId, @day, @slot, @quest);";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    cmd.Parameters.AddWithValue("@day", day.Date);
                    cmd.Parameters.AddWithValue("@slot", i);
                    cmd.Parameters.AddWithValue("@quest", picked[i]);
                    cmd.ExecuteNonQuery();
                }
            return LoadDailyQuests(accId, day);
        }

        public List<DailyQuestRow> LoadDailyQuests(int accId, DateTime day)
        {
            var rows = new List<DailyQuestRow>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT slot, questId, completed FROM dailyquests WHERE accId=@accId AND day=@day ORDER BY slot;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@day", day.Date);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                        rows.Add(new DailyQuestRow { Slot = rdr.GetInt32("slot"), QuestId = rdr.GetString("questId"), Completed = rdr.GetInt32("completed") });
            }
            return rows;
        }

        public bool CompleteDailyQuest(int accId, DateTime day, string questId, bool repeatable)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE dailyquests SET completed=completed+1 WHERE accId=@accId AND day=@day AND questId=@quest" +
                                  (repeatable ? ";" : " AND completed=0;");
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@day", day.Date);
                cmd.Parameters.AddWithValue("@quest", questId);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        public void UncompleteDailyQuest(int accId, DateTime day, string questId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE dailyquests SET completed=completed-1 WHERE accId=@accId AND day=@day AND questId=@quest AND completed>0;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@day", day.Date);
                cmd.Parameters.AddWithValue("@quest", questId);
                cmd.ExecuteNonQuery();
            }
        }

        public HashSet<string> OnceQuestsDone(int accId)
        {
            var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT questId FROM dailyquestonce WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) done.Add(rdr.GetString("questId"));
            }
            return done;
        }

        public bool CompleteOnceQuest(int accId, string questId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT IGNORE INTO dailyquestonce(accId, questId) VALUES(@accId, @quest);";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@quest", questId);
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        public void UncompleteOnceQuest(int accId, string questId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "DELETE FROM dailyquestonce WHERE accId=@accId AND questId=@quest;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@quest", questId);
                cmd.ExecuteNonQuery();
            }
        }

        public int ResetDailyQuests(int accId, bool once = false)
        {
            int n = 0;
            foreach (var table in once ? new[] { "dailyquests", "dailyquestonce" } : new[] { "dailyquests" })
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "DELETE FROM " + table + " WHERE accId=@accId;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    n += cmd.ExecuteNonQuery();
                }
            return n;
        }

        private const string DailyQuestsTable =
            "CREATE TABLE IF NOT EXISTS dailyquests (accId int(11) NOT NULL, day date NOT NULL, slot tinyint(4) NOT NULL, " +
            "questId varchar(64) NOT NULL, completed int(11) NOT NULL DEFAULT 0, PRIMARY KEY (accId, day, slot), " +
            "KEY quest (accId, day, questId)) ENGINE=InnoDB DEFAULT CHARSET=utf8;";
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
