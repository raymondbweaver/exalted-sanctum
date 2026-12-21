using System;
using System.Linq;
using MySqlConnector;
using ExaltedSanctum.Protocol;

namespace db
{
    public class DustState
    {
        public int[] Dust = new int[3];
        public int[] CapBonus = new int[3];
        public bool Tutorial;

        public int Cap(EnchantSettings s, int kind) { return s.DustCap + CapBonus[kind]; }

        public DustState Copy() { return new DustState { Dust = (int[])Dust.Clone(), CapBonus = (int[])CapBonus.Clone(), Tutorial = Tutorial }; }
    }

    public partial class Database
    {
        private static volatile bool dustTable;
        private static readonly object dustTableLock = new object();

        public void EnsureDustTable()
        {
            if (dustTable) return;
            lock (dustTableLock)
            {
                if (dustTable) return;
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "CREATE TABLE IF NOT EXISTS dust (accId INT NOT NULL PRIMARY KEY, dust VARCHAR(64) NOT NULL DEFAULT '0,0,0', " +
                                      "capBonus VARCHAR(64) NOT NULL DEFAULT '0,0,0') ENGINE=InnoDB DEFAULT CHARSET=utf8;";
                    cmd.ExecuteNonQuery();
                    cmd.CommandText = "ALTER TABLE dust ADD COLUMN IF NOT EXISTS tutorial TINYINT NOT NULL DEFAULT 0;";
                    cmd.ExecuteNonQuery();
                }
                dustTable = true;
            }
        }

        public DustState ReadDust(int accId)
        {
            EnsureDustTable();
            var d = new DustState();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT dust, capBonus, tutorial FROM dust WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                    if (rdr.Read())
                    {
                        d.Dust = Three(rdr.GetString("dust"));
                        d.CapBonus = Three(rdr.GetString("capBonus"));
                        d.Tutorial = rdr.GetInt32("tutorial") != 0;
                    }
            }
            return d;
        }

        public void SaveDust(int accId, DustState d)
        {
            EnsureDustTable();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO dust(accId, dust, capBonus, tutorial) VALUES(@accId, @dust, @capBonus, @tutorial) " +
                                  "ON DUPLICATE KEY UPDATE dust=@dust, capBonus=@capBonus, tutorial=@tutorial;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@dust", string.Join(",", d.Dust));
                cmd.Parameters.AddWithValue("@capBonus", string.Join(",", d.CapBonus));
                cmd.Parameters.AddWithValue("@tutorial", d.Tutorial ? 1 : 0);
                cmd.ExecuteNonQuery();
            }
        }

        private static int[] Three(string s)
        {
            var v = (s ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(w => EnchantRules.Int(w.Trim(), 0)).ToArray();
            return Enumerable.Range(0, 3).Select(i => i < v.Length ? Math.Max(0, v[i]) : 0).ToArray();
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
