#nullable disable
using System;
using System.Collections.Generic;
using System.Net;

namespace ExaltedSanctum.Protocol
{
    public sealed class ServerAddress
    {
        public const int DefaultHttpsPort = 8443;

        public readonly string Host;
        public readonly bool Secure;
        public readonly int HttpsPort;

        private ServerAddress(string host, bool secure, int httpsPort) { Host = host; Secure = secure; HttpsPort = httpsPort; }

        private static readonly Dictionary<string, ServerAddress> known = new Dictionary<string, ServerAddress>(StringComparer.OrdinalIgnoreCase);

        public static ServerAddress Of(string text)
        {
            text = (text ?? "").Trim();
            lock (known)
            {
                ServerAddress found;
                if (known.TryGetValue(text, out found)) return found;
            }
            var parsed = Parse(text);
            lock (known) known[text] = parsed;
            return parsed;
        }

        private static ServerAddress Parse(string text)
        {
            string host = text;
            int port = DefaultHttpsPort;
            Uri uri;
            if (text.Length > 0 && Uri.TryCreate("https://" + text, UriKind.Absolute, out uri))
            {
                host = uri.Host;
                if (!uri.IsDefaultPort || text.EndsWith(":" + uri.Port)) port = uri.Port;
            }
            return new ServerAddress(host, !Plain(host), port);
        }

        public static bool PlainNames
        {
            get { return plainNames; }
            set { lock (known) { plainNames = value; known.Clear(); } }
        }
        private static bool plainNames = Array.IndexOf(Environment.GetCommandLineArgs(), "-plain") >= 0;

        public static bool Plain(string host)
        {
            host = (host ?? "").Trim();
            if (host.Length == 0) return false;
            IPAddress literal;
            if (IPAddress.TryParse(host.TrimStart('[').TrimEnd(']'), out literal)) return PrivateNetwork.IsPrivate(literal);
            if (string.Equals(host.TrimEnd('.'), "localhost", StringComparison.OrdinalIgnoreCase)) return true;
            return plainNames && PrivateNetwork.Resolve(host) != null;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
