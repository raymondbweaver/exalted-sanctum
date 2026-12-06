using db;
using System;
using System.Collections.Specialized;
using System.IO;
using System.Net;
using System.Text;
using System.Web;

namespace server.picture
{
    [HttpUrlRequest("/picture/list")]
    internal class list : RequestHandler
    {
        protected override void HandleRequest()
        {
            byte[] status = Encoding.UTF8.GetBytes("<Error>Account credentials not valid</Error>");
            Output.Write(status, 0, status.Length);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
