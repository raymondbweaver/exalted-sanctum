using System.Text;
using System.Text.RegularExpressions;
using db;

namespace server.account
{
    [HttpUrlRequest("/account/register")]
    internal class register : RequestHandler
    {
        public static bool IsUsername(string username)
        {
            if (string.IsNullOrEmpty(username)) return false;
            const string pattern = @"^[a-zA-Z][a-zA-Z]{3,20}\z";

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

        internal static RegisterLimits Limits = new RegisterLimits(RegisterLimits.PerAddressHour, RegisterLimits.PerAddressDay, RegisterLimits.AllPerHour);

        protected override bool PostOnly => true;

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
                    string name = NameValueCollection["newGUID"], refused = null;
                    if (db.HasUuid(name))
                        status = Encoding.UTF8.GetBytes("<Error>Duplicate username</Error>");
                    else if ((refused = Limits.Take(Caller)) != null)
                    {
                        log.WarnFormat("Registration refused from {0}: {1}", LogSafe(Caller), refused);
                        status = Encoding.UTF8.GetBytes("<Error>" + RegisterLimits.Refusal + "</Error>");
                    }
                    else if (db.Register(name, NameValueCollection["newPassword"], email, false) != null)
                        status = Encoding.UTF8.GetBytes("<Success />");
                    else
                    {
                        Limits.GiveBack(Caller);
                        status = Encoding.UTF8.GetBytes(db.HasUuid(name) ? "<Error>Duplicate username</Error>" : "<Error>Internal Error</Error>");
                    }
                }
                Output.Write(status, 0, status.Length);
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
