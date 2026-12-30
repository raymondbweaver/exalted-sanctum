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
                    cmd.CommandText = "CREATE TABLE IF NOT EXISTS dust (accId INT NOT NULL, season INT NOT NULL DEFAULT 0, dust VARCHAR(64) NOT NULL DEFAULT '0,0,0', " +
                                      "capBonus VARCHAR(64) NOT NULL DEFAULT '0,0,0', PRIMARY KEY (accId, season)) ENGINE=InnoDB DEFAULT CHARSET=utf8;";
                    cmd.ExecuteNonQuery();
                    cmd.CommandText = "ALTER TABLE dust ADD COLUMN IF NOT EXISTS tutorial TINYINT NOT NULL DEFAULT 0;";
                    cmd.ExecuteNonQuery();
                }
                dustTable = true;
            }
        }

        public DustState ReadDust(StorageOwner owner)
        {
            EnsureDustTable();
            var d = new DustState();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT season, dust, capBonus, tutorial FROM dust WHERE accId=@accId AND season IN (0, @season);";
                owner.AddTo(cmd);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                    while (rdr.Read())
                    {
                        d.Tutorial |= rdr.GetInt32("tutorial") != 0;
                        if (rdr.GetInt32("season") != owner.Season) continue;
                        d.Dust = Three(rdr.GetString("dust"));
                        d.CapBonus = Three(rdr.GetString("capBonus"));
                    }
            }
            return d;
        }

        public void SaveDust(StorageOwner owner, DustState d)
        {
            EnsureDustTable();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO dust(accId, season, dust, capBonus, tutorial) VALUES(@accId, @season, @dust, @capBonus, @tutorial) " +
                                  "ON DUPLICATE KEY UPDATE dust=@dust, capBonus=@capBonus, tutorial=@tutorial;";
                owner.AddTo(cmd);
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
// Last modified by raymond at 3:22 AM EST December 30th, 2026
