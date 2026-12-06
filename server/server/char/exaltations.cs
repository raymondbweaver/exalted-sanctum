using db;

namespace server.@char
{
    [HttpUrlRequest("/char/exaltations")]
    internal class exaltations : RequestHandler
    {
        protected override void HandleRequest()
        {
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                var account = ResolveAccount(db);
                if (account == null) { WriteError("Please sign in again."); return; }
                var xml = new System.Text.StringBuilder("<Exaltations>");
                foreach (var kv in db.ReadExaltationLevels(account.AccountId))
                    xml.Append("<Class type=\"" + kv.Key + "\">" + string.Join(",", kv.Value) + "</Class>");
                Write(xml.Append("</Exaltations>").ToString());
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
