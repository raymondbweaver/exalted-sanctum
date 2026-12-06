using db;

namespace server.account
{
    [HttpUrlRequest("/account/changePassword")]
    internal class changePassword : RequestHandler
    {
        protected override void HandleRequest()
        {
            var next = NameValueCollection["newPassword"];
            if (!ExaltedSanctum.Authentication.PasswordHash.Acceptable(next))
            {
                WriteError("Password must contain 8 to 128 characters");
                return;
            }
            bool changed = false;
            if (PasswordGate())
            {
                using (var database = new Database(Program.Settings.GetValue("conn")))
                    changed = database.ChangePassword(GUID, PASS, next);
                PasswordResult(changed);
            }
            Write(changed ? "<Success />" : "<Error>Account credentials not valid</Error>");
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
