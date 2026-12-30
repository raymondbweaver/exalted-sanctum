using System;
using System.Collections.Generic;
using System.Linq;
using MySqlConnector;
using ExaltedSanctum.Protocol;

namespace db
{
    public class ForgeState
    {
        public int Forgefire;
        public long FireMinute;
        public int[] Materials = new int[ForgeRules.Materials];
        public int[] CapBonus = new int[ForgeRules.Materials];
        public HashSet<int> Blueprints = new HashSet<int>();

        public static long NowMinute { get { return DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60; } }

        public int[] Caps(ForgeSettings s)
        {
            var caps = new int[ForgeRules.Materials];
            for (int m = 0; m < caps.Length; m++) caps[m] = s.Caps[m] + CapBonus[m];
            return caps;
        }

        public void Recharge(ForgeSettings s)
        {
            long now = NowMinute;
            if (Forgefire >= s.ForgefireMax) { FireMinute = now; return; }
            long steps = (now - FireMinute) / s.RechargeMinutes;
            if (steps <= 0) return;
            Forgefire = ForgeRules.Recharged(Forgefire, steps * s.RechargeMinutes, s);
            FireMinute = Forgefire >= s.ForgefireMax ? now : FireMinute + steps * s.RechargeMinutes;
        }

        public ForgeState Copy()
        {
            return new ForgeState
            {
                Forgefire = Forgefire, FireMinute = FireMinute, Materials = (int[])Materials.Clone(), CapBonus = (int[])CapBonus.Clone(),
                Blueprints = new HashSet<int>(Blueprints)
            };
        }
    }

    public partial class Database
    {
        private static bool forgeTable;

        public void EnsureForgeTable()
        {
            if (forgeTable) return;
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "CREATE TABLE IF NOT EXISTS forge (accId INT NOT NULL, season INT NOT NULL DEFAULT 0, forgefire INT NOT NULL, fireMinute BIGINT NOT NULL, " +
                                  "materials VARCHAR(64) NOT NULL DEFAULT '0,0,0,0', capBonus VARCHAR(64) NOT NULL DEFAULT '0,0,0,0', " +
                                  "blueprints MEDIUMTEXT NOT NULL, PRIMARY KEY (accId, season)) ENGINE=InnoDB DEFAULT CHARSET=utf8;";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "CREATE TABLE IF NOT EXISTS forgechest (accId INT NOT NULL, season INT NOT NULL DEFAULT 0, slots INT NOT NULL, items TEXT NOT NULL, " +
                                  "datas MEDIUMTEXT NOT NULL, PRIMARY KEY (accId, season)) ENGINE=InnoDB DEFAULT CHARSET=utf8;";
                cmd.ExecuteNonQuery();
            }
            forgeTable = true;
        }

        public ForgeState ReadForge(StorageOwner owner, ForgeSettings settings)
        {
            EnsureForgeTable();
            var f = new ForgeState { Forgefire = settings.ForgefireStart, FireMinute = ForgeState.NowMinute };
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT forgefire, fireMinute, materials, capBonus, blueprints FROM forge WHERE accId=@accId AND season=@season;";
                owner.AddTo(cmd);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (rdr.Read())
                    {
                        f.Forgefire = rdr.GetInt32("forgefire");
                        f.FireMinute = rdr.GetInt64("fireMinute");
                        f.Materials = ForgeRules.Amounts(rdr.GetString("materials"));
                        f.CapBonus = ForgeRules.Amounts(rdr.GetString("capBonus"));
                        foreach (var b in rdr.GetString("blueprints").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            int t = ForgeRules.Int(b.Trim(), -1);
                            if (t >= 0) f.Blueprints.Add(t);
                        }
                    }
                }
            }
            f.Recharge(settings);
            return f;
        }

        public void ReadForgeChest(StorageOwner owner, int slots, out int[] items, out ItemData[] datas)
        {
            EnsureForgeTable();
            items = Enumerable.Repeat(-1, slots).ToArray();
            datas = new ItemData[slots];
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT slots, items, datas FROM forgechest WHERE accId=@accId AND season=@season;";
                owner.AddTo(cmd);
                using (MySqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (!rdr.Read()) return;
                    int n = Math.Max(slots, rdr.GetInt32("slots"));
                    var types = rdr.GetString("items").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => ForgeRules.Int(s.Trim(), -1)).ToArray();
                    ItemData[] read = null;
                    try { read = ItemDataList.CreateData(rdr.GetString("datas")); }
                    catch (Exception) { log.WarnFormat("forge chest of account {0} has unreadable datas; they read as none", owner); }
                    items = Enumerable.Range(0, n).Select(i => i < types.Length ? types[i] : -1).ToArray();
                    datas = Enumerable.Range(0, n).Select(i => read != null && i < read.Length ? read[i] : null).ToArray();
                }
            }
        }

        public void SaveForgeChest(StorageOwner owner, int[] items, ItemData[] datas)
        {
            EnsureForgeTable();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO forgechest(accId, season, slots, items, datas) VALUES(@accId, @season, @slots, @items, @datas) " +
                                  "ON DUPLICATE KEY UPDATE slots=GREATEST(slots, @slots), items=@items, datas=@datas;";
                owner.AddTo(cmd);
                cmd.Parameters.AddWithValue("@slots", items.Length);
                cmd.Parameters.AddWithValue("@items", string.Join(",", items));
                cmd.Parameters.AddWithValue("@datas", ItemDataList.GetJson(datas));
                cmd.ExecuteNonQuery();
            }
        }

        public int UpgradeForgeChest(StorageOwner owner, int price, int from, int to)
        {
            EnsureForgeTable();
            using (var tx = BeginTransaction())
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                owner.AddTo(cmd);
                cmd.Parameters.AddWithValue("@items", string.Join(",", Enumerable.Repeat(-1, from)));
                cmd.Parameters.AddWithValue("@datas", ItemDataList.GetJson(new ItemData[from]));
                cmd.Parameters.AddWithValue("@from", from);
                cmd.Parameters.AddWithValue("@to", to);
                cmd.Parameters.AddWithValue("@price", price);
                return GrowAndSpend(tx, cmd, "INSERT IGNORE INTO forgechest(accId, season, slots, items, datas) VALUES(@accId, @season, @from, @items, @datas);",
                    "UPDATE forgechest SET slots=@to WHERE accId=@accId AND season=@season AND slots=@from;");
            }
        }

        public void SaveForge(StorageOwner owner, ForgeState f)
        {
            EnsureForgeTable();
            if (owner.Seasonal) ShareBlueprints(owner.AccountId, f.Blueprints);
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO forge(accId, season, forgefire, fireMinute, materials, capBonus, blueprints) VALUES(@accId, @season, @fire, @minute, @materials, @caps, @blueprints) " +
                                  "ON DUPLICATE KEY UPDATE forgefire=@fire, fireMinute=@minute, materials=@materials, capBonus=@caps, blueprints=@blueprints;";
                owner.AddTo(cmd);
                cmd.Parameters.AddWithValue("@fire", f.Forgefire);
                cmd.Parameters.AddWithValue("@minute", f.FireMinute);
                cmd.Parameters.AddWithValue("@materials", string.Join(",", f.Materials));
                cmd.Parameters.AddWithValue("@caps", string.Join(",", f.CapBonus));
                cmd.Parameters.AddWithValue("@blueprints", string.Join(",", f.Blueprints.OrderBy(t => t)));
                cmd.ExecuteNonQuery();
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
