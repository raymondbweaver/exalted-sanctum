using System.Text;
using db;

namespace server.account
{
    [HttpUrlRequest("/account/verify")]
    internal class verify : RequestHandler
    {
        protected override void HandleRequest()
        {
            using (var db = new Database(Program.Settings.GetValue("conn")))
            {
                Account acc = VerifyPassword(db); 
                if (acc == null)
                {
                    byte[] status = Encoding.UTF8.GetBytes("<Error>Account credentials not valid</Error>");
                    Output.Write(status, 0, status.Length);
                }
                else
                {
                    XmlResponse.Write(Output, acc, acc.GetType().Name, acc.Namespaces);
                }
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
