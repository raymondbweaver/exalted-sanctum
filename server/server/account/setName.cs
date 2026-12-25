using System.Text;
using System.Text.RegularExpressions;
using db;
using MySqlConnector;

namespace server.account
{
    [HttpUrlRequest("/account/setName")]
    internal class setName : RequestHandler
    {
        protected override bool PostOnly => true;

        protected override void HandleRequest()
        {
            byte[] status = Encoding.UTF8.GetBytes("<Error>Internal error</Error>");

            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                Account acc = ResolveAccountRow(db);
                if (acc == null)
                {
                    status = Encoding.UTF8.GetBytes("<Error>Account credentials not valid</Error>");
                }
                else
                {

                    string name = NameValueCollection["name"] ?? "";
                    MySqlCommand cmd = db.CreateQuery();
                    cmd.CommandText = "SELECT COUNT(name) FROM accounts WHERE name=@name;";
                    cmd.Parameters.AddWithValue("@name", NameValueCollection["name"]);
                    if (acc.NameChosen)
                        status = Encoding.UTF8.GetBytes("<Error>You already have a name: use the Name Changer in game</Error>");
                    else if (!Regex.IsMatch(name, @"^[A-Za-z]{3,10}\z", RegexOptions.None, System.TimeSpan.FromSeconds(1)) || WordFilter.Offensive(name, Program.GameData.FilterList))
                        status = Encoding.UTF8.GetBytes("<Error>Names are 3 to 10 letters</Error>");
                    else if ((int)(long)cmd.ExecuteScalar() > 0)
                        status = Encoding.UTF8.GetBytes("<Error>Duplicate username</Error>");
                    else
                    {
                        cmd = db.CreateQuery();
                        cmd.CommandText = "UPDATE accounts SET name=@name, namechosen=TRUE WHERE id=@accId AND namechosen=FALSE;";
                        cmd.Parameters.AddWithValue("@accId", acc.AccountId);
                        cmd.Parameters.AddWithValue("@name", NameValueCollection["name"]);
                        try
                        {
                            if (cmd.ExecuteNonQuery() > 0)
                                status = Encoding.UTF8.GetBytes("<Success />");
                            else
                                status = Encoding.UTF8.GetBytes("<Error>You already have a name: use the Name Changer in game</Error>");
                        }
                        catch (MySqlException e) when (Database.IsDuplicateKey(e))
                        {
                            status = Encoding.UTF8.GetBytes("<Error>Duplicate username</Error>");
                        }
                    }
                    
                }
            }
            Output.Write(status, 0, status.Length);
        }
    }
}
// Last modified by raymond at 1:47 PM EST December 25th, 2026
