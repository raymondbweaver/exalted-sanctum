using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using db;
using MySqlConnector;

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

        public static bool EmailAcceptable(string input)
        {
            var email = (input ?? "").Trim();
            if (email.Length == 0) return true;
            if (email.Length > 128) return false;
            try
            {
                var parsed = new System.Net.Mail.MailAddress(email);
                return parsed.Address == email && parsed.Host.Contains('.');
            }
            catch (System.FormatException) { return false; }
        }

        protected override void HandleRequest()
        {
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                byte[] status;
                string email = db.RegistrationEmail(NameValueCollection["email"]);
                if (!EmailAcceptable(NameValueCollection["email"]))
                    status = Encoding.UTF8.GetBytes("<Error>Invalid email address</Error>");
                else if (!ExaltedSanctum.Authentication.PasswordHash.Acceptable(NameValueCollection["newPassword"]))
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
                        else
                        {
                            using (var cmd = db.CreateQuery())
                            {
                                cmd.CommandText =
                                "UPDATE accounts SET uuid=@newUuid, password=@password, email=@email, guest=FALSE, verified=FALSE WHERE uuid=@uuid;";
                                cmd.Parameters.AddWithValue("@uuid", GUID);
                                cmd.Parameters.AddWithValue("@newUuid", NameValueCollection["newGUID"]);
                                cmd.Parameters.AddWithValue("@password", ExaltedSanctum.Authentication.PasswordHash.Create(NameValueCollection["newPassword"]));
                                cmd.Parameters.AddWithValue("@email", email);
                                try
                                {
                                    if (cmd.ExecuteNonQuery() > 0)
                                        status = Encoding.UTF8.GetBytes("<Success />");
                                    else
                                        status = Encoding.UTF8.GetBytes("<Error>Internal Error</Error>");
                                }
                                catch (MySqlException e) when (Database.IsDuplicateKey(e))
                                {
                                    status = Encoding.UTF8.GetBytes("<Error>Duplicate username</Error>");
                                }
                            }
                        }
                    }
                    else
                    {
                        if (db.HasUuid(NameValueCollection["newGUID"]))
                        {
                            status = Encoding.UTF8.GetBytes("<Error>Duplicate username</Error>");
                        }
                        else
                        {
                            if (db.Register(NameValueCollection["newGUID"], NameValueCollection["newPassword"], email, false) != null)
                                status = Encoding.UTF8.GetBytes("<Success />");
                            else
                                status = Encoding.UTF8.GetBytes(db.HasUuid(NameValueCollection["newGUID"])
                                    ? "<Error>Duplicate username</Error>" : "<Error>Internal Error</Error>");
                        }
                    }
                }
                Output.Write(status, 0, status.Length);
            }
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
