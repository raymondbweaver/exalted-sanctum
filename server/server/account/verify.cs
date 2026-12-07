using System;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Text;
using System.Web;
using System.Xml;
using System.Xml.Serialization;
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
// Last modified by raymond at 9:47 PM EST December 6th, 2026
