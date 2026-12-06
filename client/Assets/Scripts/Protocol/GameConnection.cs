using System;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Threading;

namespace ExaltedSanctum.Protocol
{
    public sealed class GameConnection : IDisposable
    {
        private TcpClient tcp;
        private System.IO.Stream stream;
        private Thread reader;
        private readonly Rc4 sendCipher = new Rc4(WireKeys.ClientToServer);
        private readonly Rc4 receiveCipher = new Rc4(WireKeys.ServerToClient);
        private readonly object sendLock = new object();
        private readonly ConcurrentQueue<object> inbox = new ConcurrentQueue<object>();
        private volatile bool closed;

        public bool IsConnected { get { return tcp != null && tcp.Connected && !closed; } }

        private static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        public static int ClockMs { get { return (int)clock.ElapsedMilliseconds; } }

        public bool HoldSends;
        private readonly System.IO.MemoryStream held = new System.IO.MemoryStream();

        public void Connect(string host, int port, int timeoutMs = 5000)
        {
            var where = ServerAddress.Of(host);
            Connect(where.Host, port, timeoutMs, where.Secure, null);
        }

        public bool Secure { get; private set; }

        public void Connect(string host, int port, int timeoutMs, bool secure, System.Net.Security.RemoteCertificateValidationCallback validator)
        {
            tcp = new TcpClient { NoDelay = true };
            var ar = tcp.BeginConnect(host, port, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) { tcp.Close(); throw new TimeoutException("Could not connect to " + host + ":" + port); }
            tcp.EndConnect(ar);
            if (secure)
            {
                var ssl = new System.Net.Security.SslStream(tcp.GetStream(), false, validator);
                try { ssl.AuthenticateAsClient(host, null, System.Security.Authentication.SslProtocols.None, false); }
                catch (System.Security.Authentication.AuthenticationException ex)
                {
                    tcp.Close();
                    throw new System.Security.Authentication.AuthenticationException("The game server's certificate could not be verified for " + host + ": " + ex.Message, ex);
                }
                stream = ssl;
                Secure = true;
            }
            else stream = tcp.GetStream();
            reader = new Thread(ReadLoop) { IsBackground = true, Name = "GameConnection reader" };
            reader.Start();
        }

        private readonly PacketWriter frameWriter = new PacketWriter();

        public void Send(ClientPacket packet)
        {
            lock (sendLock)
            {
                if (closed) return;
                var w = frameWriter;
                w.Reset();
                w.Skip(5);
                packet.Write(w);
                int total = w.Length;
                var frame = w.Buffer;
                sendCipher.Crypt(frame, 5, total - 5);
                frame[0] = (byte)(total >> 24); frame[1] = (byte)(total >> 16); frame[2] = (byte)(total >> 8); frame[3] = (byte)total;
                frame[4] = (byte)packet.Id;
                if (HoldSends) held.Write(frame, 0, total);
                else stream.Write(frame, 0, total);
            }
        }

        public void FlushSends()
        {
            lock (sendLock)
            {
                if (closed || held.Length == 0) return;
                stream.Write(held.GetBuffer(), 0, (int)held.Length);
                held.SetLength(0);
            }
        }

        public ServerPacket Poll()
        {
            object item;
            if (!inbox.TryDequeue(out item)) return null;
            var ex = item as Exception;
            if (ex != null) throw new System.IO.IOException("Connection lost: " + ex.Message, ex);
            return (ServerPacket)item;
        }

        private void ReadLoop()
        {
            try
            {
                var header = new byte[5];
                var body = new byte[0x4000];
                while (!closed)
                {
                    ReadFully(header, 5);
                    int len = (header[0] << 24) | (header[1] << 16) | (header[2] << 8) | header[3];
                    var id = (PacketId)header[4];
                    int bodyLen = len - 5;
                    if (bodyLen < 0 || bodyLen > 1 << 22) throw new System.IO.InvalidDataException("Bad packet length " + len);
                    if (bodyLen > body.Length) body = new byte[Math.Max(bodyLen, body.Length * 2)];
                    ReadFully(body, bodyLen);
                    receiveCipher.Crypt(body, 0, bodyLen);

                    var packet = ServerPackets.Create(id);
                    if (packet == null) continue;
                    try { packet.Read(new PacketReader(body, 0, bodyLen)); }
                    catch (Exception ex)
                    {
                        throw new System.IO.InvalidDataException("Could not parse " + id + " (" + bodyLen + " bytes): " + ex.Message, ex);
                    }
                    packet.ArrivedMs = ClockMs;
                    inbox.Enqueue(packet);
                }
            }
            catch (Exception ex)
            {
                if (!closed) inbox.Enqueue(ex);
            }
        }

        private void ReadFully(byte[] buffer, int count)
        {
            int read = 0;
            while (read < count)
            {
                int n = stream.Read(buffer, read, count - read);
                if (n <= 0) throw new System.IO.EndOfStreamException("Server closed the connection");
                read += n;
            }
        }

        public void Dispose()
        {
            closed = true;
            try { if (tcp != null) tcp.Close(); } catch { }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
