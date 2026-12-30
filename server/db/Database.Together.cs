using System;
using System.Collections.Generic;
using MySqlConnector;

namespace db
{
    public sealed class AccountHeldException : Exception
    {
        public AccountHeldException() : base("another server holds the account") { }
    }

    public partial class Database
    {
        private MySqlTransaction together;
        private bool chestsWritten;

        public void SaveTogether(IList<KeyValuePair<Account, Char>> characters, IList<Action<Database>> rows)
        {
            chestsWritten = false;
            using (var tx = BeginTransaction())
            {
                foreach (var c in characters)
                    if (c.Value != null) SaveCharacter(tx, c.Key, c.Value);
                    else HoldAccount(tx, c.Key);
                together = tx;
                try { foreach (var write in rows) write(this); }
                finally { together = null; }
                try { tx.Commit(); }
                catch (Exception e) { throw new UncertainWriteException("the save's COMMIT failed", e); }
            }
            if (!chestsWritten) return;
            foreach (var c in characters)
                try { SettleChests(c.Key.AccountId); }
                catch (Exception e) { log.WarnFormat("The chests of account {0} are saved but not in vaults yet; the next one or a login brings them there ({1})", c.Key.AccountId, e.Message); }
        }

        private void SettleChests(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.CommandText = "SELECT COUNT(*) FROM vaultwrites WHERE accId=@accId;";
                if (Convert.ToInt32(cmd.ExecuteScalar()) == 0) return;
                cmd.CommandText = "UPDATE vaults v JOIN vaultwrites w ON w.accId=v.accId AND w.chestId=v.chestId SET v.items=w.items, v.itemDatas=w.itemDatas WHERE w.accId=@accId;";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "DELETE w FROM vaultwrites w JOIN vaults v ON v.accId=w.accId AND v.chestId=w.chestId " +
                    "WHERE w.accId=@accId AND BINARY v.items=BINARY w.items AND BINARY v.itemDatas=BINARY w.itemDatas;";
                cmd.ExecuteNonQuery();
            }
        }

        private void HoldAccount(MySqlTransaction tx, Account acc)
        {
            if (acc.LockTake == 0) return;
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT 1 FROM accounts WHERE id=@accId AND lockTakes=@take AND (lockOwner IS NULL OR lockOwner=@owner) FOR UPDATE;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@take", acc.LockTake);
                cmd.Parameters.AddWithValue("@owner", LockOwner ?? "unknown");
                if (cmd.ExecuteScalar() == null) throw new AccountHeldException();
            }
        }

        public int BuyChest(Account acc, int price, out VaultChest chest)
        {
            chest = null;
            using (var tx = BeginTransaction())
            {
                together = tx;
                try
                {
                    int left = TrySpend(acc, false, price);
                    if (left < 0) { tx.Rollback(); return left; }
                    chest = CreateChest(new StorageOwner(acc.AccountId, 0));
                    tx.Commit();
                    return left;
                }
                finally { together = null; }
            }
        }

        public bool ReserveCharacter(Account acc, int charId)
        {
            if (!LockAccount(acc)) return false;
            SettleChests(acc.AccountId);
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET activeCharacterId=@charId,lastSeen=UTC_TIMESTAMP() WHERE id=@id";
                cmd.Parameters.AddWithValue("@id", acc.AccountId);
                cmd.Parameters.AddWithValue("@charId", charId);
                cmd.ExecuteNonQuery();
            }
            return true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
