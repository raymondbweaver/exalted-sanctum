using System;
using System.Collections.Generic;
using System.Linq;
using MySql.Data.MySqlClient;
using ExaltedSanctum.Protocol;

namespace db
{
    public class ExaltationProgress
    {
        public readonly int[] Level = new int[Exaltation.StatCount];
        public readonly int[] Completions = new int[Exaltation.StatCount];
        public readonly Dictionary<string, int>[] Bosses = Enumerable.Range(0, Exaltation.StatCount)
            .Select(_ => new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)).ToArray();

        public string BossText(int stat)
        {
            return string.Join(",", Bosses[stat].Select(kv => kv.Key + ":" + kv.Value));
        }

        public void ReadBossText(int stat, string text)
        {
            Bosses[stat].Clear();
            foreach (var part in (text ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int at = part.LastIndexOf(':'), n;
                if (at > 0 && int.TryParse(part.Substring(at + 1), out n)) Bosses[stat][part.Substring(0, at)] = n;
            }
        }
    }

    partial class Database
    {
        public const string ExaltationsTable =
            "CREATE TABLE IF NOT EXISTS exaltations (accId int(11) NOT NULL, classType int(11) NOT NULL, stat tinyint(4) NOT NULL, " +
            "level tinyint(4) NOT NULL DEFAULT 0, completions int(11) NOT NULL DEFAULT 0, bosses text NULL, " +
            "PRIMARY KEY (accId, classType, stat)) ENGINE=InnoDB DEFAULT CHARSET=utf8;";

        public ExaltationProgress ReadExaltations(int accId, int classType)
        {
            var p = new ExaltationProgress();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT stat, level, completions, bosses FROM exaltations WHERE accId=@accId AND classType=@cls;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@cls", classType);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                    {
                        int stat = rdr.GetInt32("stat");
                        if (stat < 0 || stat >= Exaltation.StatCount) continue;
                        p.Level[stat] = rdr.GetInt32("level");
                        p.Completions[stat] = rdr.GetInt32("completions");
                        p.ReadBossText(stat, rdr.IsDBNull(rdr.GetOrdinal("bosses")) ? "" : rdr.GetString("bosses"));
                    }
            }
            return p;
        }

        public int ReadExaltationTotal(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT COALESCE(SUM(level), 0) FROM exaltations WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public Dictionary<int, int[]> ReadExaltationLevels(int accId)
        {
            var levels = new Dictionary<int, int[]>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT classType, stat, level FROM exaltations WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                    {
                        int cls = rdr.GetInt32("classType"), stat = rdr.GetInt32("stat");
                        if (stat < 0 || stat >= Exaltation.StatCount) continue;
                        int[] l;
                        if (!levels.TryGetValue(cls, out l)) levels[cls] = l = new int[Exaltation.StatCount];
                        l[stat] = rdr.GetInt32("level");
                    }
            }
            return levels;
        }

        public HashSet<int> ReadOwnedPetSkins(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT ownedPetSkins FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                var owned = new HashSet<int>();
                int n;
                foreach (var s in ((cmd.ExecuteScalar() as string) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    if (int.TryParse(s, out n)) owned.Add(n);
                return owned;
            }
        }

        public void WriteExaltation(int accId, int classType, int stat, ExaltationProgress p)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO exaltations (accId, classType, stat, level, completions, bosses) VALUES (@accId, @cls, @stat, @level, @n, @bosses) " +
                                  "ON DUPLICATE KEY UPDATE level=@level, completions=@n, bosses=@bosses;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@cls", classType);
                cmd.Parameters.AddWithValue("@stat", stat);
                cmd.Parameters.AddWithValue("@level", p.Level[stat]);
                cmd.Parameters.AddWithValue("@n", p.Completions[stat]);
                cmd.Parameters.AddWithValue("@bosses", p.BossText(stat));
                cmd.ExecuteNonQuery();
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
