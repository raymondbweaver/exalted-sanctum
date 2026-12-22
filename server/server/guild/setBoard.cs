using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Text;
using System.Web;
using db;

namespace server.guild
{
    [HttpUrlRequest("/guild/setBoard")]
    internal class setBoard : RequestHandler
    {
        protected override void HandleRequest()
        {
            byte[] status = Encoding.UTF8.GetBytes("<Error>Internal Error</Error>");
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                Account acc = ResolveAccountRow(db);
                if (acc == null)
                    status = Encoding.UTF8.GetBytes("<Error>Account credentials not valid</Error>");
                else if (acc.Guild.Id == 0 || acc.Guild.Rank < 20)
                    status = Encoding.UTF8.GetBytes("<Error>Only officers can edit the board</Error>");
                else
                    status = Encoding.UTF8.GetBytes(db.SetGuildBoard(NameValueCollection["board"] ?? "", acc));
            }
            Output.Write(status, 0, status.Length);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
