using System;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Text;
using System.Web;
using db;

namespace server.guild
{
    [HttpUrlRequest("/guild/listMembers")]
    internal class listMembers : RequestHandler
    {
        protected override void HandleRequest()
        {
            byte[] status = Encoding.UTF8.GetBytes("<Error>Internal Error</Error>");
            Account acc = null;
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                acc = ResolveAccountRow(db);
                int num, offset;
                if (!int.TryParse(NameValueCollection["num"], out num) || num <= 0) num = 50;
                if (!int.TryParse(NameValueCollection["offset"], out offset) || offset < 0) offset = 0;
                if (acc == null)
                    status = Encoding.UTF8.GetBytes("<Error>Account credentials not valid</Error>");
                else if (acc.Guild.Id == 0)
                    status = Encoding.UTF8.GetBytes("<Error>Not in a guild</Error>");
                else
                {
                    status = Encoding.UTF8.GetBytes(db.HttpGetGuildMembers(num, offset, acc));
                }
            }
            Output.Write(status, 0, status.Length);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
