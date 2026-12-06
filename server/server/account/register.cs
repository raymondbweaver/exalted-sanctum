using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using db;
using MySql.Data.MySqlClient;

namespace server.account
{
    [HttpUrlRequest("/account/register")]
    internal class register : RequestHandler
    {
        public static bool IsUsername(string username)
        {
            if (string.IsNullOrEmpty(username)) return false;
            string pattern;
            pattern = @"^[a-zA-Z][a-zA-Z]{3,20}$";

            var regex = new Regex(pattern);
            return regex.IsMatch(username);
        }

        protected override void HandleRequest()
        {
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                byte[] status;
                if (!ExaltedSanctum.Authentication.PasswordHash.Acceptable(NameValueCollection["newPassword"]))
                    status = Encoding.UTF8.GetBytes("<Error>Password must contain 8 to 128 characters</Error>");
                else if (!IsUsername(NameValueCollection["newGUID"]))
                    status = Encoding.UTF8.GetBytes("<Error>Invalid username</Error>");
                else
                {
                    if (db.HasUuid(GUID) &&
                        db.Verify(GUID, "") != null)
                    {
                        if (db.HasUuid(NameValueCollection["newGUID"]))
                            status = Encoding.UTF8.GetBytes("<Error>Duplicate username</Error>");
                        else if (db.HasEmail(NameValueCollection["email"]))
                            status = Encoding.UTF8.GetBytes("<Error>Duplicate email</Error>");
                        else
                        {
                            using (var cmd = db.CreateQuery())
                            {
                                cmd.CommandText =
                                "UPDATE accounts SET uuid=@newUuid, password=@password, email=@email, guest=FALSE WHERE uuid=@uuid;";
                                cmd.Parameters.AddWithValue("@uuid", GUID);
                                cmd.Parameters.AddWithValue("@newUuid", NameValueCollection["newGUID"]);
                                cmd.Parameters.AddWithValue("@password", ExaltedSanctum.Authentication.PasswordHash.Create(NameValueCollection["newPassword"]));
                                cmd.Parameters.AddWithValue("@email", NameValueCollection["email"]);
                                if (cmd.ExecuteNonQuery() > 0)
                                    status = Encoding.UTF8.GetBytes("<Success />");
                                else
                                    status = Encoding.UTF8.GetBytes("<Error>Internal Error</Error>");
                            }
                        }
                    }
                    else
                    {
                        if (db.HasUuid(NameValueCollection["newGUID"]))
                        {
                            status = Encoding.UTF8.GetBytes("<Error>Duplicate username</Error>");
                        }
                        else if (db.HasEmail(NameValueCollection["email"]))
                        {
                            status = Encoding.UTF8.GetBytes("<Error>Duplicate email</Error>");
                        }
                        else
                        {
                            if (db.Register(NameValueCollection["newGUID"], NameValueCollection["newPassword"], NameValueCollection["email"], false) != null)
                                status = Encoding.UTF8.GetBytes("<Success />");
                            else if (db.HasUuid(NameValueCollection["newGUID"]))
                                status = Encoding.UTF8.GetBytes("<Error>Duplicate username</Error>");
                            else
                                status = Encoding.UTF8.GetBytes("<Error>Internal Error</Error>");
                        }
                    }
                }
                Output.Write(status, 0, status.Length);
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
