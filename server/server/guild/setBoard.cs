using System.Text;
using db;

namespace server.guild
{
    [HttpUrlRequest("/guild/setBoard")]
    internal class setBoard : RequestHandler
    {
        private const int MaxBoard = 2000;

        private static string Clean(string board)
        {
            var kept = new StringBuilder();
            foreach (char c in board ?? "")
                if (!char.IsControl(c) || c == '\n' || c == '\r' || c == '\t') kept.Append(c);
            return kept.ToString();
        }

        protected override bool PostOnly => true;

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
                else if (Clean(NameValueCollection["board"]).Length > MaxBoard)
                    status = Encoding.UTF8.GetBytes("<Error>The board can have at most " + MaxBoard + " characters</Error>");
                else
                    status = Encoding.UTF8.GetBytes(db.SetGuildBoard(Clean(NameValueCollection["board"]), acc));
            }
            Output.Write(status, 0, status.Length);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
