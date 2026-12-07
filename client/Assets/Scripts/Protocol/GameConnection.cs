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
        private readonly object sendLock = new object();
        private readonly ConcurrentQueue<Queued> inbox = new ConcurrentQueue<Queued>();
        private volatile bool closed;

        private struct Queued { public object Item; public int Bytes; }

        public long InboxByteLimit = 64L << 20;
        public int InboxPacketLimit = 100000;
        public int StallLimitMs = 30000;
        private long inboxBytes;
        private int inboxPackets;
        private volatile bool readPaused;
        private readonly object drainGate = new object();
        private volatile Exception overflow;

        public long InboxBytes { get { return Interlocked.Read(ref inboxBytes); } }
        public int InboxPackets { get { return Volatile.Read(ref inboxPackets); } }
        private long bytesOut;
        public long BytesOut { get { return Interlocked.Read(ref bytesOut); } }
        public bool ReadPaused { get { return readPaused; } }

        public bool IsConnected { get { var t = tcp; return t != null && !closed && t.Connected; } }

        public long BytesIn, PacketsIn;
        public readonly long[] BytesById = new long[256];
        public readonly int[] PacketsById = new int[256];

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
            var client = new TcpClient { NoDelay = true };
            tcp = client;
            try
            {
                var ar = client.BeginConnect(host, port, null, null);
                var wait = ar.AsyncWaitHandle;
                if (!wait.WaitOne(timeoutMs))
                {
                    CloseTransport();
                    if (wait.WaitOne(1000)) { try { client.EndConnect(ar); } catch { } wait.Dispose(); }
                    throw new TimeoutException("Could not connect to " + host + ":" + port);
                }
                client.EndConnect(ar);
                if (!ar.CompletedSynchronously) wait.Dispose();
                if (secure)
                {
                    var ssl = new System.Net.Security.SslStream(client.GetStream(), false, validator);
                    stream = ssl;
                    try { ssl.AuthenticateAsClient(host, null, System.Security.Authentication.SslProtocols.None, false); }
                    catch (System.Security.Authentication.AuthenticationException ex)
                    {
                        throw new System.Security.Authentication.AuthenticationException("The game server's certificate could not be verified for " + host + ": " + ex.Message, ex);
                    }
                    Secure = true;
                }
                else stream = client.GetStream();
            }
            catch
            {
                CloseTransport();
                throw;
            }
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
                frame[0] = (byte)(total >> 24); frame[1] = (byte)(total >> 16); frame[2] = (byte)(total >> 8); frame[3] = (byte)total;
                frame[4] = (byte)packet.Id;
                if (HoldSends) held.Write(frame, 0, total);
                else Writable().Write(frame, 0, total);
                Interlocked.Add(ref bytesOut, total);
            }
        }

        public void FlushSends()
        {
            lock (sendLock)
            {
                if (closed || held.Length == 0) return;
                Writable().Write(held.GetBuffer(), 0, (int)held.Length);
                held.SetLength(0);
            }
        }

        private System.IO.Stream Writable()
        {
            var s = stream;
            if (s == null) throw new System.IO.IOException("The connection is closed");
            return s;
        }

        public ServerPacket Poll()
        {
            var full = overflow;
            if (full != null) throw new System.IO.IOException("Connection lost: " + full.Message, full);
            Queued q;
            if (!inbox.TryDequeue(out q)) return null;
            if (q.Bytes > 0)
            {
                long bytes = Interlocked.Add(ref inboxBytes, -q.Bytes);
                int packets = Interlocked.Decrement(ref inboxPackets);
                if (readPaused && Drained(bytes, packets)) lock (drainGate) Monitor.PulseAll(drainGate);
            }
            var ex = q.Item as Exception;
            if (ex != null) throw new System.IO.IOException("Connection lost: " + ex.Message, ex);
            return (ServerPacket)q.Item;
        }

        private bool OverMark(long bytes, int packets) { return bytes > InboxByteLimit || packets > InboxPacketLimit; }
        private bool Drained(long bytes, int packets) { return bytes <= InboxByteLimit / 2 && packets <= InboxPacketLimit / 2; }

        private void WaitForDrain()
        {
            if (!OverMark(InboxBytes, InboxPackets)) return;
            var over = System.Diagnostics.Stopwatch.StartNew();
            lock (drainGate)
            {
                readPaused = true;
                try
                {
                    while (!closed)
                    {
                        long bytes = InboxBytes; int packets = InboxPackets;
                        if (Drained(bytes, packets)) return;
                        if (!OverMark(bytes, packets)) over.Restart();
                        else if (over.ElapsedMilliseconds >= StallLimitMs)
                            throw new System.IO.InternalBufferOverflowException("the game stopped taking the server's packets for " +
                                StallLimitMs / 1000 + " s (" + packets + " packets, " + (bytes >> 20) + " MB waiting)");
                        Monitor.Wait(drainGate, 250);
                    }
                }
                finally { readPaused = false; }
            }
        }

        private void ReadLoop()
        {
            try
            {
                var stream = new System.IO.BufferedStream(Writable(), 0x10000);
                var header = new byte[5];
                var body = new byte[0x4000];
                while (!closed)
                {
                    ReadFully(stream, header, 5);
                    int len = (header[0] << 24) | (header[1] << 16) | (header[2] << 8) | header[3];
                    var id = (PacketId)header[4];
                    int bodyLen = len - 5;
                    if (bodyLen < 0 || bodyLen > 1 << 22) throw new System.IO.InvalidDataException("Bad packet length " + len);
                    if (bodyLen > body.Length) body = new byte[Math.Max(bodyLen, body.Length * 2)];
                    ReadFully(stream, body, bodyLen);
                    Interlocked.Add(ref BytesIn, len);
                    Interlocked.Increment(ref PacketsIn);
                    BytesById[header[4]] += len;
                    PacketsById[header[4]]++;

                    var packet = ServerPackets.Create(id);
                    if (packet == null) continue;
                    try { packet.Read(new PacketReader(body, 0, bodyLen)); }
                    catch (Exception ex)
                    {
                        throw new System.IO.InvalidDataException("Could not parse " + id + " (" + bodyLen + " bytes): " + ex.Message, ex);
                    }
                    packet.ArrivedMs = ClockMs;
                    Interlocked.Add(ref inboxBytes, len);
                    Interlocked.Increment(ref inboxPackets);
                    inbox.Enqueue(new Queued { Item = packet, Bytes = len });
                    WaitForDrain();
                }
            }
            catch (System.IO.InternalBufferOverflowException ex)
            {
                if (closed) return;
                overflow = ex;
                closed = true;
                Queued dropped;
                while (inbox.TryDequeue(out dropped)) { }
                Interlocked.Exchange(ref inboxBytes, 0); Interlocked.Exchange(ref inboxPackets, 0);
                CloseTransport();
            }
            catch (Exception ex)
            {
                if (!closed) inbox.Enqueue(new Queued { Item = ex });
            }
        }

        private static void ReadFully(System.IO.Stream stream, byte[] buffer, int count)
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
            lock (drainGate) Monitor.PulseAll(drainGate);
            CloseTransport();
        }

        private void CloseTransport()
        {
            var s = Interlocked.Exchange(ref stream, null);
            var t = Interlocked.Exchange(ref tcp, null);
            try { if (s != null) s.Dispose(); } catch { }
            try { if (t != null) t.Close(); } catch { }
        }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
