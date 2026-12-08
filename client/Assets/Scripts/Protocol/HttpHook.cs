using System;

namespace ExaltedSanctum.Protocol
{
    public sealed class HttpCall
    {
        public string Method, Url, ContentType, Bearer;
        public byte[] Body;
        public int TimeoutMs;
    }

    public sealed class HttpReply
    {
        public int Status;
        public byte[] Body;
        public bool TimedOut;
        public string Error;
    }

    public static class HttpHook
    {
        public static Func<HttpCall, HttpReply> Send;
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
