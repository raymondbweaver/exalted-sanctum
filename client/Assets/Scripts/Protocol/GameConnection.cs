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
        private System.Net.WebSockets.ClientWebSocket webSocket;
        private IPumpedSocket pumped;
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

        public bool IsConnected
        {
            get
            {
                if (closed) return false;
                var t = tcp;
                if (t != null) return t.Connected;
                var p = pumped;
                if (p != null) return p.State == 1;
                var w = webSocket;
                return w != null && w.State == System.Net.WebSockets.WebSocketState.Open;
            }
        }

        public long BytesIn, PacketsIn;
        public readonly long[] BytesById = new long[256];
        public readonly int[] PacketsById = new int[256];

        private static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        public static int ClockMs { get { return (int)clock.ElapsedMilliseconds; } }

        public bool HoldSends;
        private readonly System.IO.MemoryStream held = new System.IO.MemoryStream();

        public void Connect(string host, int port, int timeoutMs = 5000)
        {
            if (IsWebSocketUrl(host)) { ConnectWebSocket(WebSocketUri(host, port, false), timeoutMs, null); return; }
            var where = ServerAddress.Of(host);
            Connect(where.Host, port, timeoutMs, where.Secure, null);
        }

        public bool Secure { get; private set; }

        public void Connect(string host, int port, int timeoutMs, bool secure, System.Net.Security.RemoteCertificateValidationCallback validator)
        {
            if (IsWebSocketUrl(host)) { ConnectWebSocket(WebSocketUri(host, port, secure), timeoutMs, validator); return; }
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
            StartReader();
        }

        private void StartReader()
        {
            reader = new Thread(ReadLoop) { IsBackground = true, Name = "GameConnection reader" };
            reader.Start();
        }

        public static bool IsWebSocketUrl(string host)
        {
            return host != null && (host.StartsWith("ws://", StringComparison.OrdinalIgnoreCase) || host.StartsWith("wss://", StringComparison.OrdinalIgnoreCase));
        }

        private static Uri WebSocketUri(string url, int port, bool secure)
        {
            int start = url.IndexOf("//", StringComparison.Ordinal) + 2;
            int end = url.IndexOfAny(new[] { '/', '?', '#' }, start);
            string authority = end < 0 ? url.Substring(start) : url.Substring(start, end - start);
            var b = new UriBuilder(url);
            if (secure && b.Scheme == "ws") b.Scheme = "wss";
            if (authority.LastIndexOf(':') <= authority.LastIndexOf(']')) b.Port = port;
            return b.Uri;
        }

        public static Func<Uri, IPumpedSocket> PumpedSockets;
        private Uri pumpedUri;
        private int pumpedSince, pumpedTimeoutMs;
        private byte[] rx;
        private int rxStart, rxEnd;

        private void ConnectWebSocket(Uri uri, int timeoutMs, System.Net.Security.RemoteCertificateValidationCallback validator)
        {
            if (PumpedSockets != null) { ConnectPumped(uri, timeoutMs); return; }
            var ws = new System.Net.WebSockets.ClientWebSocket();
            webSocket = ws;
            try
            {
                ws.Options.KeepAliveInterval = TimeSpan.Zero;
                if (validator != null) ws.Options.RemoteCertificateValidationCallback = validator;
                using (var timeout = new CancellationTokenSource(timeoutMs))
                {
                    try { ws.ConnectAsync(uri, timeout.Token).GetAwaiter().GetResult(); }
                    catch (Exception) when (timeout.IsCancellationRequested) { throw new TimeoutException("Could not connect to " + uri); }
                }
                stream = new WebSocketGameStream(ws);
                Secure = uri.Scheme == "wss";
            }
            catch
            {
                CloseTransport();
                throw;
            }
            StartReader();
        }

        private void ConnectPumped(Uri uri, int timeoutMs)
        {
            var socket = PumpedSockets(uri);
            pumped = socket;
            pumpedUri = uri; pumpedSince = ClockMs; pumpedTimeoutMs = timeoutMs;
            rx = new byte[0x10000];
            stream = new PumpedWriter(socket);
            Secure = uri.Scheme == "wss";
        }

        private sealed class PumpedWriter : System.IO.Stream
        {
            private readonly IPumpedSocket socket;
            public PumpedWriter(IPumpedSocket socket) { this.socket = socket; }
            public override void Write(byte[] buffer, int offset, int count) { socket.Send(buffer, offset, count); }
            public override bool CanRead { get { return false; } }
            public override bool CanSeek { get { return false; } }
            public override bool CanWrite { get { return true; } }
            public override long Length { get { throw new NotSupportedException(); } }
            public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
            public override long Seek(long offset, System.IO.SeekOrigin origin) { throw new NotSupportedException(); }
            public override void SetLength(long value) { throw new NotSupportedException(); }
            protected override void Dispose(bool disposing) { if (disposing) socket.Dispose(); }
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
                if (HoldSends || sender != null) held.Write(frame, 0, total);
                else Writable().Write(frame, 0, total);
                Interlocked.Add(ref bytesOut, total);
                if (!HoldSends && sender != null) FlushSends();
            }
        }

        private Thread sender;
        private readonly object sendGate = new object();
        private System.IO.MemoryStream outgoing = new System.IO.MemoryStream(), writing = new System.IO.MemoryStream();
        private bool sending;
        private volatile Exception sendFailed;
        public int SendQueueLimit = 4 << 20;
        public int SendStallMs = 30000;
        public long SendQueued { get { lock (sendGate) return outgoing.Length + (sending ? writing.Length : 0); } }

        public void FlushSends()
        {
            lock (sendLock)
            {
                var failed = sendFailed;
                if (failed != null) throw new System.IO.IOException("Connection lost: " + failed.Message, failed);
                if (closed || held.Length == 0) return;
                bool here = rx != null;
                if (here) { Writable().Write(held.GetBuffer(), 0, (int)held.Length); held.SetLength(0); return; }
                Writable();
                lock (sendGate)
                {
                    var waited = System.Diagnostics.Stopwatch.StartNew();
                    while (outgoing.Length > 0 && outgoing.Length + held.Length > SendQueueLimit && sendFailed == null && !closed)
                    {
                        if (waited.ElapsedMilliseconds >= SendStallMs)
                            throw new System.IO.IOException("Connection lost: the server took nothing the game sent for " + SendStallMs / 1000 + " s");
                        Monitor.Wait(sendGate, 100);
                    }
                    failed = sendFailed;
                    if (failed != null) throw new System.IO.IOException("Connection lost: " + failed.Message, failed);
                    outgoing.Write(held.GetBuffer(), 0, (int)held.Length);
                    Monitor.PulseAll(sendGate);
                }
                held.SetLength(0);
                if (sender == null) { sender = new Thread(SendLoop) { IsBackground = true, Name = "GameConnection sender" }; sender.Start(); }
            }
        }

        private void SendLoop()
        {
            try
            {
                while (true)
                {
                    lock (sendGate)
                    {
                        while (outgoing.Length == 0 && !closed) Monitor.Wait(sendGate);
                        if (outgoing.Length == 0) return;
                        var t = outgoing; outgoing = writing; writing = t;
                        sending = true;
                    }
                    Writable().Write(writing.GetBuffer(), 0, (int)writing.Length);
                    writing.SetLength(0);
                    lock (sendGate) { sending = false; Monitor.PulseAll(sendGate); }
                }
            }
            catch (Exception ex)
            {
                lock (sendGate) { if (!closed) sendFailed = ex; sending = false; Monitor.PulseAll(sendGate); }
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
            if (rx != null) return PollPumped();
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
#if !UNITY_5_3_OR_NEWER
            if (BotViewRadius > 0 && q.Item is CreateSuccessPacket) Send(new ViewRadiusPacket { Radius = BotViewRadius });
#endif
            return (ServerPacket)q.Item;
        }

#if !UNITY_5_3_OR_NEWER
        public static byte BotViewRadius;
#endif

        private ServerPacket PollPumped()
        {
            while (true)
            {
                var socket = pumped;
                if (closed || socket == null) return null;
                int state = socket.State;
                if (state == 0)
                {
                    if (ClockMs - pumpedSince < pumpedTimeoutMs) return null;
                    Lost(new TimeoutException("Could not connect to " + pumpedUri));
                }
                int have = rxEnd - rxStart;
                if (have >= 5)
                {
                    int len = (rx[rxStart] << 24) | (rx[rxStart + 1] << 16) | (rx[rxStart + 2] << 8) | rx[rxStart + 3];
                    int bodyLen = len - 5;
                    if (bodyLen < 0 || bodyLen > 1 << 22) Lost(new System.IO.InvalidDataException("Bad packet length " + len));
                    if (have >= len)
                    {
                        byte id = rx[rxStart + 4];
                        int at = rxStart + 5;
                        rxStart += len;
                        BytesIn += len; PacketsIn++;
                        BytesById[id] += len;
                        PacketsById[id]++;
                        ServerPacket packet;
                        try { packet = Parse((PacketId)id, rx, at, bodyLen); }
                        catch (Exception ex) { Lost(ex); throw; }
                        if (packet == null) continue;
                        packet.ArrivedMs = ClockMs;
                        return packet;
                    }
                    if (len > rx.Length) { var bigger = new byte[Math.Max(len, rx.Length * 2)]; Buffer.BlockCopy(rx, rxStart, bigger, 0, have); rx = bigger; rxStart = 0; rxEnd = have; }
                }
                if (rxStart > 0 && (rxStart == rxEnd || rx.Length - rxEnd < 0x1000)) { Buffer.BlockCopy(rx, rxStart, rx, 0, have); rxStart = 0; rxEnd = have; }
                int n = socket.Receive(rx, rxEnd, rx.Length - rxEnd);
                if (n > 0) { rxEnd += n; continue; }
                if (n < 0) Lost(new System.IO.EndOfStreamException(string.IsNullOrEmpty(socket.Error) ? "Server closed the connection" : socket.Error));
                return null;
            }
        }

        private void Lost(Exception ex)
        {
            closed = true;
            CloseTransport();
            throw new System.IO.IOException("Connection lost: " + ex.Message, ex);
        }

        private static ServerPacket Parse(PacketId id, byte[] buffer, int offset, int bodyLen)
        {
            var packet = ServerPackets.Create(id);
            if (packet == null) return null;
            try { packet.Read(new PacketReader(buffer, offset, bodyLen)); }
            catch (Exception ex)
            {
                throw new System.IO.InvalidDataException("Could not parse " + id + " (" + bodyLen + " bytes): " + ex.Message, ex);
            }
            return packet;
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

                    var packet = Parse(id, body, 0, bodyLen);
                    if (packet == null) continue;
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
            if (sender != null && !closed)
                lock (sendGate)
                {
                    int until = ClockMs + 500;
                    while ((outgoing.Length > 0 || sending) && sendFailed == null && ClockMs < until) Monitor.Wait(sendGate, 50);
                }
            closed = true;
            lock (sendGate) Monitor.PulseAll(sendGate);
            lock (drainGate) Monitor.PulseAll(drainGate);
            CloseTransport();
        }

        private void CloseTransport()
        {
            var s = Interlocked.Exchange(ref stream, null);
            var t = Interlocked.Exchange(ref tcp, null);
            var w = Interlocked.Exchange(ref webSocket, null);
            var p = Interlocked.Exchange(ref pumped, null);
            try { if (s != null) s.Dispose(); } catch { }
            try { if (p != null) p.Dispose(); } catch { }
            try { if (t != null) t.Close(); } catch { }
            try { if (w != null) { w.Abort(); w.Dispose(); } } catch { }
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
