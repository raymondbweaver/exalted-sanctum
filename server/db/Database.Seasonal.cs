using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using MySqlConnector;

namespace db
{
    public sealed class SeasonEndResult
    {
        public int Season, Characters, Spoils, Gifts, Chests, Destroyed;

        public override string ToString()
        {
            return string.Format("season {0}: {1} characters regular, {2} items to the Seasonal Spoils, {3} to the Gift Chest, {4} Vault chests kept, {5} items destroyed",
                Season, Characters, Spoils, Gifts, Chests, Destroyed);
        }
    }

    public partial class Database
    {
        public void OpenSeasonStorage(MySqlTransaction tx, int accId, int season)
        {
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "UPDATE accounts SET season=@season WHERE id=@accId;";
                new StorageOwner(accId, season).AddTo(cmd);
                cmd.ExecuteNonQuery();
            }
        }

        public int StartSeason(string name, int days, string pass = "")
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO " + SeasonsTable + "(id, name, startAt, endAt, pass, passEndAt) SELECT GREATEST(COALESCE(MAX(id), 0), 999) + 1, @name, @now, @end, @pass, IF(@pass='', NULL, @end) FROM seasons; " +
                                  "SELECT MAX(id) FROM " + SeasonsTable + ";";
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@pass", pass);
                cmd.Parameters.AddWithValue("@now", DateTime.UtcNow);
                cmd.Parameters.AddWithValue("@end", DateTime.UtcNow.AddDays(days));
                int id = Convert.ToInt32(cmd.ExecuteScalar());
                SeasonClock.Forget();
                return id;
            }
        }

        public int StopSeason()
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE " + SeasonsTable + " SET endAt=@now WHERE startAt<=@now AND endAt>@now;";
                cmd.Parameters.AddWithValue("@now", DateTime.UtcNow);
                int ended = cmd.ExecuteNonQuery();
                SeasonClock.Forget();
                return ended;
            }
        }

        public VaultData ReadOrOpenVault(StorageOwner owner)
        {
            var vault = ReadVault(owner);
            if (vault.Chests.Count == 0) vault.Chests.Add(CreateChest(owner));
            return vault;
        }

        public bool ConvertCharacter(int accId, int charId, IReadOnlyDictionary<ushort, ushort> swaps)
        {
            using (var tx = BeginTransaction())
            {
                int gone = 0;
                bool done = MakeRegular(tx, accId, charId, swaps, ref gone);
                if (done) tx.Commit(); else tx.Rollback();
                return done;
            }
        }

        private bool MakeRegular(MySqlTransaction tx, int accId, int charId, IReadOnlyDictionary<ushort, ushort> swaps, ref int gone)
        {
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@charId", charId);
                cmd.CommandText = "SELECT items FROM characters WHERE accId=@accId AND charId=@charId AND season<>0 AND dead=0 FOR UPDATE;";
                string items = cmd.ExecuteScalar() as string;
                if (items == null) return false;
                string[] slots = items.Split(',');
                for (int i = 0; i < slots.Length; i++)
                {
                    ushort type, to;
                    if (!ushort.TryParse(slots[i].Trim(), out type) || !swaps.TryGetValue(type, out to)) continue;
                    slots[i] = to.ToString();
                    if (to == 0xffff) gone++;
                }
                cmd.CommandText = "UPDATE characters SET season=0, items=@items WHERE accId=@accId AND charId=@charId;";
                cmd.Parameters.AddWithValue("@items", string.Join(", ", slots.Select(s => s.Trim())));
                return cmd.ExecuteNonQuery() == 1;
            }
        }

        public SeasonEndResult EndSeasonOf(int accId, int runningSeason, IReadOnlyDictionary<ushort, ushort> swaps, EnchantSettings enchanting, int maxChests)
        {
            SeasonEndResult result;
            StorageOwner owner;
            using (var tx = BeginTransaction())
            {
                int season;
                using (var cmd = CreateQuery())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = "SELECT season FROM accounts WHERE id=@accId FOR UPDATE;";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    season = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                }
                if (season == 0 || season == runningSeason) { tx.Rollback(); return null; }
                owner = new StorageOwner(accId, season);
                result = new SeasonEndResult { Season = season };
                together = tx;
                try
                {
                    foreach (int charId in SeasonCharacters(owner))
                        if (MakeRegular(tx, accId, charId, swaps, ref result.Destroyed)) result.Characters++;
                    MoveChests(owner, swaps, result);
                    MoveForgeChest(owner, swaps, result);
                    MovePotions(owner, swaps, result);
                    MoveDust(owner, enchanting);
                    foreach (var swap in swaps)
                        using (var cmd = CreateQuery())
                        {
                            if (swap.Value == 0xffff) cmd.CommandText = "DELETE FROM gifts WHERE accId=@accId AND season=@season AND itemType=@from;";
                            else cmd.CommandText = "UPDATE gifts SET itemType=@to WHERE accId=@accId AND season=@season AND itemType=@from;";
                            owner.AddTo(cmd);
                            cmd.Parameters.AddWithValue("@from", swap.Key);
                            cmd.Parameters.AddWithValue("@to", swap.Value);
                            int rows = cmd.ExecuteNonQuery();
                            if (swap.Value == 0xffff) result.Destroyed += rows;
                        }
                    using (var cmd = CreateQuery())
                    {
                        cmd.CommandText = "UPDATE gifts SET season=0 WHERE accId=@accId AND season=@season AND spoils=0;";
                        owner.AddTo(cmd);
                        result.Gifts += cmd.ExecuteNonQuery();
                        cmd.CommandText = "DELETE FROM forge WHERE accId=@accId AND season=@season; DELETE FROM forgechest WHERE accId=@accId AND season=@season; " +
                                          "DELETE FROM potion_storage WHERE accId=@accId AND season=@season; DELETE FROM dust WHERE accId=@accId AND season=@season;";
                        cmd.ExecuteNonQuery();
                    }
                }
                finally { together = null; }
                tx.Commit();
            }
            SettleChests(accId);
            result.Chests = KeepExpansions(owner, maxChests);
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET season=0, vaultCount=vaultCount+@kept WHERE id=@accId AND season=@season;";
                owner.AddTo(cmd);
                cmd.Parameters.AddWithValue("@kept", result.Chests);
                cmd.ExecuteNonQuery();
            }
            return result;
        }

        private List<int> SeasonCharacters(StorageOwner owner)
        {
            var ids = new List<int>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT charId FROM characters WHERE accId=@accId AND season=@season AND dead=0;";
                owner.AddTo(cmd);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) ids.Add(rdr.GetInt32(0));
            }
            return ids;
        }

        private void MoveItem(int accId, int type, ItemData data, bool spoils, IReadOnlyDictionary<ushort, ushort> swaps, SeasonEndResult result)
        {
            if (type < 0 || type == 0xffff) return;
            ushort to;
            if (swaps.TryGetValue((ushort)type, out to))
            {
                if (to == 0xffff) { result.Destroyed++; return; }
                type = to;
            }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO gifts(accId, itemType, itemData, spoils) VALUES(@accId, @type, @data, @spoils);";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@data", data == null ? "{}" : data.GetJson());
                cmd.Parameters.AddWithValue("@spoils", spoils ? 1 : 0);
                cmd.ExecuteNonQuery();
            }
            if (spoils) result.Spoils++; else result.Gifts++;
        }

        private void MoveChests(StorageOwner owner, IReadOnlyDictionary<ushort, ushort> swaps, SeasonEndResult result)
        {
            foreach (var chest in ReadVault(owner).Chests)
            {
                var items = chest.Items;
                if (items.All(t => t == 0xffff)) continue;
                var datas = chest.Datas;
                for (int i = 0; i < items.Length; i++)
                    MoveItem(owner.AccountId, items[i], i < datas.Length ? datas[i] : null, true, swaps, result);
                chest.Items = Enumerable.Repeat((ushort)0xffff, items.Length).ToArray();
                chest.Datas = new ItemData[items.Length];
                SaveChest(owner.AccountId, chest);
            }
        }

        private void MoveForgeChest(StorageOwner owner, IReadOnlyDictionary<ushort, ushort> swaps, SeasonEndResult result)
        {
            int[] items; ItemData[] datas;
            ReadForgeChest(owner, 0, out items, out datas);
            for (int i = 0; i < items.Length; i++) MoveItem(owner.AccountId, items[i], datas[i], true, swaps, result);
        }

        private void MovePotions(StorageOwner owner, IReadOnlyDictionary<ushort, ushort> swaps, SeasonEndResult result)
        {
            int size;
            foreach (ushort type in ReadPotions(owner, out size)) MoveItem(owner.AccountId, type, null, false, swaps, result);
        }

        private void MoveDust(StorageOwner owner, EnchantSettings enchanting)
        {
            var seasonal = ReadDust(owner);
            if (seasonal.Dust.All(d => d == 0) && !seasonal.Tutorial) return;
            var regularOwner = new StorageOwner(owner.AccountId, 0);
            var regular = ReadDust(regularOwner);
            for (int k = 0; k < regular.Dust.Length; k++)
                regular.Dust[k] = Math.Max(regular.Dust[k], Math.Min(regular.Cap(enchanting, k), regular.Dust[k] + seasonal.Dust[k]));
            regular.Tutorial |= seasonal.Tutorial;
            SaveDust(regularOwner, regular);
        }

        private int KeepExpansions(StorageOwner owner, int maxChests)
        {
            var chests = ReadVault(owner).Chests.Select(c => c.ChestId).ToList();
            if (chests.Count == 0) return 0;
            int room = Math.Max(0, maxChests - CountChests(new StorageOwner(owner.AccountId, 0)));
            int kept = 0;
            using (var cmd = CreateQuery())
            {
                owner.AddTo(cmd);
                var id = cmd.Parameters.AddWithValue("@chestId", 0);
                cmd.CommandText = "UPDATE vaults SET season=0 WHERE accId=@accId AND season=@season AND chestId=@chestId;";
                foreach (int chest in chests.Skip(1).Take(room)) { id.Value = chest; kept += cmd.ExecuteNonQuery(); }
                cmd.CommandText = "DELETE FROM vaults WHERE accId=@accId AND season=@season AND chestId=@chestId;";
                foreach (int chest in chests.Skip(1 + room)) { id.Value = chest; cmd.ExecuteNonQuery(); }
                id.Value = chests[0];
                cmd.ExecuteNonQuery();
            }
            return kept;
        }

        private void ShareBlueprints(int accId, HashSet<int> known)
        {
            if (known.Count == 0) return;
            var regular = new StorageOwner(accId, 0);
            var have = new HashSet<int>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT blueprints FROM forge WHERE accId=@accId AND season=@season;";
                regular.AddTo(cmd);
                var text = cmd.ExecuteScalar() as string;
                foreach (var b in (text ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) have.Add(ForgeRules.Int(b.Trim(), -1));
            }
            if (known.IsSubsetOf(have)) return;
            have.UnionWith(known);
            have.Remove(-1);
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO forge(accId, season, forgefire, fireMinute, blueprints) VALUES(@accId, @season, 0, 0, @blueprints) " +
                                  "ON DUPLICATE KEY UPDATE blueprints=@blueprints;";
                regular.AddTo(cmd);
                cmd.Parameters.AddWithValue("@blueprints", string.Join(",", have.OrderBy(t => t)));
                cmd.ExecuteNonQuery();
            }
        }
    }
}
// Last modified by raymond at 11:49 AM EST December 30th, 2026
