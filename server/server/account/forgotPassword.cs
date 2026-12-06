namespace server.account
{
    [HttpUrlRequest("/account/forgotPassword")]
    internal class forgotPassword : RequestHandler
    {
        protected override void HandleRequest()
        {
            ListenerContext.Response.StatusCode = 410;
            WriteError("Password recovery is unavailable until the secure recovery service is configured.");
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
