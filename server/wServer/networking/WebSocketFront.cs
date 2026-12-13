using System;
using System.IO;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using log4net;
using ExaltedSanctum.Protocol;
using wServer.realm;

namespace wServer.networking
{
    internal static class WebSocketFront
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(WebSocketFront));
        private const int MaxRequestBytes = 8192;
        private const string AcceptGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

        public static int Port { get; private set; }

        public static string[] Origins { get; private set; } = new string[0];

        public static void Configure(db.SimpleSettings settings, int gamePort)
        {
            Port = Math.Max(0, settings.GetValue<int>("wsPort", "0"));
            if (Port == 0) { log.Info("WebSocket off (wServer.cfg wsPort absent or 0)"); return; }
            if (Port == gamePort) throw new InvalidOperationException("wServer.cfg wsPort is the game port " + gamePort + "; give it a port of its own (a set uses the game port + 1000)");
            Origins = ParseOrigins(settings.GetValue<string>("wsOrigins", ""));
            log.InfoFormat("WebSocket on port {0}: {1}; {2}", Port, TlsFront.Enabled
                ? "wss with the game port's certificate, plain ws from loopback and the home network only, as on the game port"
                : "plain ws from loopback and the home network only (TLS off)",
                Origins.Length == 0 ? "any page origin (wsOrigins empty)" : "page origins " + string.Join(", ", Origins));
        }

        internal static string[] ParseOrigins(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new string[0];
            var list = new System.Collections.Generic.List<string>();
            foreach (var part in text.Split(','))
            {
                var origin = part.Trim().TrimEnd('/');
                if (origin.Length > 0) list.Add(origin);
            }
            return list.ToArray();
        }

        internal static bool OriginAllowed(string origin, string[] allowed)
        {
            if (origin == null || allowed.Length == 0) return true;
            foreach (var entry in allowed)
                if (string.Equals(entry, origin, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        internal static void Upgrade(RealmManager manager, Socket skt, string remote, Stream transport, bool tls, Action releasePermit, int deadlineMs)
        {
            var up = new Upgrading { Manager = manager, Socket = skt, Remote = remote, Transport = transport, Tls = tls, ReleasePermit = releasePermit };
            up.Deadline = new Timer(_ => up.TimedOut(deadlineMs), null, deadlineMs, Timeout.Infinite);
            _ = up.Run();
        }

        private sealed class Upgrading
        {
            public RealmManager Manager;
            public Socket Socket;
            public string Remote;
            public Stream Transport;
            public bool Tls;
            public Action ReleasePermit;
            public Timer Deadline;
            private int over;

            private bool Claim()
            {
                if (Interlocked.Exchange(ref over, 1) == 1) return false;
                try { Deadline?.Dispose(); } catch (Exception) { }
                return true;
            }

            public void TimedOut(int deadlineMs)
            {
                if (!Claim()) return;
                log.InfoFormat("WebSocket upgrade from {0} timed out after {1} ms", Remote, deadlineMs);
                Close();
            }

            private void Close()
            {
                ReleasePermit();
                try { Transport.Dispose(); } catch (Exception) { }
                try { Socket.Close(); } catch (Exception) { }
            }

            public async Task Run()
            {
                try
                {
                    var buffer = new byte[MaxRequestBytes];
                    int got = 0, end;
                    while ((end = HeaderEnd(buffer, got)) < 0)
                    {
                        if (got == buffer.Length) { await Refuse("431 Request Header Fields Too Large", "an upgrade request over " + MaxRequestBytes + " bytes"); return; }
                        int n = await Transport.ReadAsync(buffer.AsMemory(got)).ConfigureAwait(false);
                        if (n <= 0)
                        {
                            if (Claim()) { log.DebugFormat("{0} hung up during its WebSocket upgrade", Remote); Close(); }
                            return;
                        }
                        got += n;
                    }
                    if (end != got) { await Refuse("400 Bad Request", "data sent before the upgrade was answered"); return; }
                    string why, origin;
                    string key = ParseRequest(Encoding.ASCII.GetString(buffer, 0, end), out why, out origin);
                    if (key == null)
                    {
                        bool version = why == "version";
                        await Refuse(version ? "426 Upgrade Required" : "400 Bad Request", version ? "a WebSocket version other than 13" : why,
                            version ? "Sec-WebSocket-Version: 13\r\n" : "");
                        return;
                    }
                    if (!OriginAllowed(origin, Origins)) { await Refuse("403 Forbidden", "page origin " + Printable(origin, 100) + " is not in wsOrigins"); return; }
                    var reply = Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " +
                        AcceptOf(key) + "\r\n\r\n");
                    await Transport.WriteAsync(reply, 0, reply.Length).ConfigureAwait(false);
                    if (!Claim()) return;
                    ReleasePermit();
                    var ws = WebSocket.CreateFromStream(Transport, new WebSocketCreationOptions { IsServer = true, KeepAliveInterval = TimeSpan.Zero });
                    Server.Start(Manager, Socket, Remote, new WebSocketGameStream(ws, Transport), Tls ? "WebSocket, TLS" : "WebSocket");
                }
                catch (Exception ex)
                {
                    if (Claim()) { log.InfoFormat("WebSocket upgrade from {0} failed: {1}", Remote, ex.Message); Close(); }
                }
            }

            private async Task Refuse(string status, string why, string extraHeaders = "")
            {
                if (!Claim()) return;
                TlsFront.LogRefused("Refused WebSocket upgrade from " + Remote + ": " + why);
                try
                {
                    var bytes = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\n" + extraHeaders + "Connection: close\r\nContent-Length: 0\r\n\r\n");
                    using (var cut = new CancellationTokenSource(2000))
                        await Transport.WriteAsync(bytes, 0, bytes.Length, cut.Token).ConfigureAwait(false);
                }
                catch (Exception) { }
                Close();
            }
        }

        private static int HeaderEnd(byte[] buffer, int count)
        {
            for (int i = 3; i < count; i++)
                if (buffer[i] == '\n' && buffer[i - 1] == '\r' && buffer[i - 2] == '\n' && buffer[i - 3] == '\r') return i + 1;
            return -1;
        }

        private static string Printable(string text, int max)
        {
            var chars = text.ToCharArray();
            for (int i = 0; i < chars.Length; i++) if (char.IsControl(chars[i])) chars[i] = '?';
            var clean = new string(chars);
            return clean.Length > max ? clean.Substring(0, max) + "..." : clean;
        }

        internal static string ParseRequest(string request, out string why, out string origin)
        {
            origin = null;
            var lines = request.Split(new[] { "\r\n" }, StringSplitOptions.None);
            var first = lines[0].Split(' ');
            if (first.Length != 3 || first[0] != "GET" || first[2] != "HTTP/1.1") { why = "not an HTTP/1.1 GET"; return null; }
            string upgrade = null, connection = null, version = null, key = null;
            for (int i = 1; i < lines.Length; i++)
            {
                int colon = lines[i].IndexOf(':');
                if (colon <= 0) continue;
                string name = lines[i].Substring(0, colon).Trim(), value = lines[i].Substring(colon + 1).Trim();
                if (name.Equals("Upgrade", StringComparison.OrdinalIgnoreCase)) upgrade = value;
                else if (name.Equals("Connection", StringComparison.OrdinalIgnoreCase)) connection = value;
                else if (name.Equals("Sec-WebSocket-Version", StringComparison.OrdinalIgnoreCase)) version = value;
                else if (name.Equals("Sec-WebSocket-Key", StringComparison.OrdinalIgnoreCase)) key = value;
                else if (name.Equals("Origin", StringComparison.OrdinalIgnoreCase)) origin = value;
            }
            if (!HasToken(upgrade, "websocket") || !HasToken(connection, "upgrade")) { why = "no Upgrade: websocket and Connection: Upgrade"; return null; }
            if (version != "13") { why = "version"; return null; }
            byte[] raw = null;
            try { if (key != null) raw = Convert.FromBase64String(key); } catch (FormatException) { }
            if (raw == null || raw.Length != 16) { why = "no 16-byte Sec-WebSocket-Key"; return null; }
            why = null;
            return key;
        }

        private static bool HasToken(string header, string token)
        {
            if (header == null) return false;
            foreach (var part in header.Split(','))
                if (part.Trim().Equals(token, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        internal static string AcceptOf(string key)
        {
            return Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + AcceptGuid)));
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
