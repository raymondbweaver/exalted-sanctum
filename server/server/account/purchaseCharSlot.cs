using System;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Text;
using System.Web;
using db;
using MySql.Data.MySqlClient;

namespace server.account
{
    [HttpUrlRequest("/account/purchaseCharSlot")]
    internal class purchaseCharSlot : RequestHandler
    {
        protected override void HandleRequest()
        {
            byte[] status = Encoding.UTF8.GetBytes("<Error>Internal Error</Error>");
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                Account acc = ResolveAccount(db);
                if (acc == null)
                {
                    status = Encoding.UTF8.GetBytes("<Error>Account credentials not valid</Error>");
                }
                else
                {
                    using (var tx = db.BeginTransaction())
                    {
                        var cmd = db.CreateQuery();
                        cmd.Transaction = tx;
                        cmd.CommandText = "SELECT maxCharSlot FROM accounts WHERE id=@accId FOR UPDATE";
                        cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                        int slots = Convert.ToInt32(cmd.ExecuteScalar());
                        int price = Database.CharSlotPrice(slots);
                        cmd = db.CreateQuery();
                        cmd.Transaction = tx;
                        cmd.CommandText = "UPDATE stats SET fame = fame - @price WHERE accId=@accId AND fame >= @price";
                        cmd.Parameters.AddWithValue("@price", price);
                        cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                        if (cmd.ExecuteNonQuery() != 1)
                        {
                            tx.Rollback();
                            status = Encoding.UTF8.GetBytes("<Error>Not enough fame</Error>");
                        }
                        else
                        {
                            cmd = db.CreateQuery();
                            cmd.Transaction = tx;
                            cmd.CommandText = "UPDATE accounts SET maxCharSlot = @slots + 1 WHERE id=@accId AND maxCharSlot = @slots";
                            cmd.Parameters.AddWithValue("@slots", slots);
                            cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                            if (cmd.ExecuteNonQuery() == 1)
                            {
                                tx.Commit();
                                status = Encoding.UTF8.GetBytes("<Success/>");
                            }
                            else
                                tx.Rollback();
                        }
                    }
                }
            };
            Output.Write(status, 0, status.Length);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
