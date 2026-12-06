namespace server.account
{
    [HttpUrlRequest("/account/sendVerifyEmail")]
    internal class sendVerifyEmail : RequestHandler
    {
        protected override void HandleRequest()
        {
            ListenerContext.Response.StatusCode = 410;
            WriteError("Use the Account screen to request a verification email.");
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
