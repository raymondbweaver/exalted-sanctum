using System.Text;
using db;

namespace server.guild
{
    [HttpUrlRequest("/guild/getBoard")]
    internal class getBoard : RequestHandler
    {
        protected override void HandleRequest()
        {

            byte[] status = Encoding.UTF8.GetBytes("<Error>Internal Error</Error>");
            Account acc = null;
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                acc = ResolveAccountRow(db);
                if (acc == null)
                    status = Encoding.UTF8.GetBytes("<Error>Account credentials not valid</Error>");
                else
                    status = Encoding.UTF8.GetBytes(db.GetGuildBoard(acc));
            }
            Output.Write(status, 0, status.Length);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
