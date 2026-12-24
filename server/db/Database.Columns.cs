using System;
using System.Collections.Generic;
using System.Linq;
using MySqlConnector;

namespace db
{
    public partial class Database
    {
        private object ReadColumn(int accId, string column)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT " + column + " FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                return cmd.ExecuteScalar();
            }
        }

        private string ReadTextOrEmpty(int accId, string column)
        {
            try { return ReadColumn(accId, column) as string ?? ""; }
            catch (MySqlException) { return ""; }
        }

        private int WriteColumn(int accId, string column, object value)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET " + column + "=@value WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@value", value);
                return cmd.ExecuteNonQuery();
            }
        }

        private bool AddToList(int accId, string column, int value)
        {
            var owned = new List<string>((ReadColumn(accId, column) as string ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            if (owned.Contains(value.ToString())) return false;
            owned.Add(value.ToString());
            return WriteColumn(accId, column, string.Join(",", owned)) > 0;
        }

        private List<int> ReadIdList(int accId, string column)
        {
            string list = ReadColumn(accId, column).ToString();
            return list == "" ? new List<int>() : list.Split(',').Select(int.Parse).ToList();
        }

        private int AddToStat(Account acc, string column, string totalColumn, int amount)
        {
            if (amount > 0)
                using (var cmd = CreateQuery())
                {
                    cmd.CommandText = "UPDATE stats SET " + totalColumn + " = " + totalColumn + " + @amount WHERE accId=@accId;";
                    cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                    cmd.Parameters.AddWithValue("@amount", amount);
                    cmd.ExecuteNonQuery();
                }
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE stats SET " + column + " = " + column + " + (@amount) WHERE accId=@accId; " +
                    "SELECT " + column + " FROM stats WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                cmd.Parameters.AddWithValue("@amount", amount);
                return (int)cmd.ExecuteScalar();
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
