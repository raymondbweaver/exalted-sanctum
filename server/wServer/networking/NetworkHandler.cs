using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Threading;
using log4net;
using db;

namespace wServer.networking
{
    internal class NetworkHandler : IDisposable
    {
        public const int BUFFER_SIZE = 0x10000;
        public const int SEND_BUFFER_SIZE = 0x40000;
        const int RECEIVE_SIZE = 5 + BUFFER_SIZE + 0x4000;
        const int RECEIVE_START_SIZE = 0x4000;
        const int MAX_SEND_SIZE = 0x1000000;
        private static readonly ILog log = LogManager.GetLogger(typeof(NetworkHandler));
        private readonly Client parent;
        private readonly SendQueue pendingPackets = new SendQueue();
        private readonly object sendLock = new object();
        private readonly Socket skt;
        private readonly System.IO.Stream ssl;

        private SocketAsyncEventArgs receive;
        private byte[] receiveBuff;
        private int rStart, rEnd;

        private SocketAsyncEventArgs send;
        private SendBufferLease sendLease;
        private byte[] sendBuff;
        private PacketBuffer sendWriter;
        private SendToken nextToken;
        private SendState sendState = SendState.Awaiting;
        private bool disposed;
        private bool disposeCalled;
        private volatile bool closeRequested;
        private int sendShutDown;
        private int closed;
        private int lastTickWritten = int.MinValue;
        private bool orderWarned;
        private Timer closeTimer;

        public static int HelloTimeoutMs = 15000;

        internal const bool PerTick = true;

        private static readonly List<NetworkHandler> waiting = new List<NetworkHandler>(), late = new List<NetworkHandler>();

        private static bool HoldNow
        {
            get
            {
                if (wServer.realm.LogicTicker.TickingWorld != null) return true;
                var phase = wServer.realm.LogicTicker.Phase;
                return phase == "pending actions" || phase == "arrivals";
            }
        }
        private static int pass;
        private int newTickPass = -1;
        private bool held;

        private void Hold(bool newTick)
        {
            if (newTick)
            {
                newTickPass = pass;
                held = false;
                StartIfQueued(true);
                return;
            }
            if (held) return;
            held = true;
            (newTickPass == pass ? late : waiting).Add(this);
        }

        internal static void WorldTickSent()
        {
            if (PerTick && late.Count > 0) SendHeld(late);
        }

        private static void SendHeld(List<NetworkHandler> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var h = list[i];
                if (!h.held) continue;
                h.held = false;
                h.StartIfQueued(true);
            }
            list.Clear();
        }

        private static void SendAllHeld()
        {
            if (late.Count > 0) SendHeld(late);
            if (waiting.Count > 0) SendHeld(waiting);
        }

        private void StartIfQueued(bool onLogic)
        {
            if (disposed || disposeCalled || Volatile.Read(ref closed) == 1) return;
            var e = send;
            if (e != null && CanSendPacket(e, false))
                StartSendOffLogic(e, onLogic);
        }
        private Timer helloTimer;
        private volatile bool helloSeen;

        private int inQueued, overflowed;
        private int rateFrom, rateCount;
        private long inBytes;

        private static readonly ConcurrentDictionary<NetworkHandler, byte> live = new ConcurrentDictionary<NetworkHandler, byte>();

        public NetworkHandler(Client parent, Socket skt, System.IO.Stream ssl = null)
        {
            this.parent = parent;
            this.skt = skt;
            this.ssl = ssl;
        }

        public void BeginHandling()
        {
            skt.NoDelay = true;
            live[this] = 0;

            send = new SocketAsyncEventArgs();
            send.Completed += SendCompleted;
            sendLease = new SendBufferLease();
            sendWriter = sendLease.Buffer;
            send.SetBuffer(sendBuff = sendWriter.Array, 0, SEND_BUFFER_SIZE);

            receive = new SocketAsyncEventArgs();
            receive.Completed += ReceiveCompleted;
            receiveBuff = new byte[RECEIVE_START_SIZE];

            helloTimer = new Timer(_ =>
            {
                if (!helloSeen && !disposeCalled) parent.Disconnect("no Hello within " + HelloTimeoutMs + " ms");
            }, null, HelloTimeoutMs, Timeout.Infinite);

            receive.SetBuffer(receiveBuff, 0, receiveBuff.Length);
            try
            {
                int got = 0;
                if (ssl == null ? !skt.ReceiveAsync(receive) : TlsRead(out got))
                    Received(ssl == null ? receive.SocketError : SocketError.Success, ssl == null ? receive.BytesTransferred : got);
            }
            catch (Exception ex) { OnError(ex, "receive"); }
        }

        private bool TlsRead(out int got)
        {
            got = 0;
            var ar = ssl.BeginRead(receiveBuff, rEnd, receiveBuff.Length - rEnd, TlsReadDone, null);
            if (!ar.CompletedSynchronously) return false;
            got = ssl.EndRead(ar);
            return true;
        }

        private void TlsReadDone(IAsyncResult ar)
        {
            if (ar.CompletedSynchronously) return;
            int got;
            try { got = ssl.EndRead(ar); }
            catch (Exception ex) { ObserveRead(ar); OnError(ex, "receive"); return; }
            Received(SocketError.Success, got);
        }

        private static void ObserveRead(IAsyncResult ar)
        {
            System.Threading.Tasks.Task t;
            try { t = System.Threading.Tasks.TaskToAsyncResult.Unwrap(ar); }
            catch (ArgumentException) { t = ar as System.Threading.Tasks.Task; }
            if (t == null) return;
            if (t.IsCompleted) { _ = t.Exception; return; }
            t.ContinueWith(d => _ = d.Exception, System.Threading.Tasks.TaskContinuationOptions.ExecuteSynchronously);
        }

        private void ReceiveCompleted(object sender, SocketAsyncEventArgs e)
        {
            Received(e.SocketError, e.BytesTransferred);
        }

        private void Received(SocketError error, int transferred)
        {
            var e = receive;
            while (true)
            {
                if (disposeCalled)
                    Dispose();

                try
                {
                    if (!skt.Connected)
                    {
                        if (closeRequested) CloseNow();
                        ReleaseQueue();
                        parent.Disconnect("socket no longer connected");
                        return;
                    }

                    if (error != SocketError.Success)
                        throw new SocketException((int) error);

                    if (transferred <= 0)
                    {
                        if (closeRequested) CloseNow();
                        ReleaseQueue();
                        parent.Disconnect(rEnd > rStart ? "client closed the connection mid-packet" : "client closed the connection");
                        return;
                    }
                    rEnd += transferred;

                    int frame = 0;
                    while (rEnd - rStart >= 5)
                    {
                        int len = IPAddress.NetworkToHostOrder(BitConverter.ToInt32(receiveBuff, rStart)) - 5;
                        if (len < 0 || len > BUFFER_SIZE)
                        {
                            log.WarnFormat("Bad packet size {0} (id {1}) from {2}", len, receiveBuff[rStart + 4], parent.Describe());
                            parent.Disconnect("bad packet size " + len);
                            return;
                        }
                        if (rEnd - rStart - 5 < len) { frame = 5 + len; break; }
                        var body = ArrayPool<byte>.Shared.Rent(len);
                        Buffer.BlockCopy(receiveBuff, rStart + 5, body, 0, len);
                        var id = (PacketID) receiveBuff[rStart + 4];
                        rStart += 5 + len;
                        if (!OnPacketReceived(id, body, len) || !skt.Connected)
                            return;
                    }
                    if (rStart == rEnd) rStart = rEnd = 0;
                    else if (rStart > 0 || frame > receiveBuff.Length)
                    {
                        var to = frame > receiveBuff.Length ? new byte[RECEIVE_SIZE] : receiveBuff;
                        Buffer.BlockCopy(receiveBuff, rStart, to, 0, rEnd - rStart);
                        receiveBuff = to;
                        rEnd -= rStart;
                        rStart = 0;
                    }
                    if (ssl != null)
                    {
                        if (!TlsRead(out transferred)) return;
                        error = SocketError.Success;
                        continue;
                    }
                    e.SetBuffer(receiveBuff, rEnd, receiveBuff.Length - rEnd);
                    if (skt.ReceiveAsync(e))
                        return;
                    error = e.SocketError;
                    transferred = e.BytesTransferred;
                }
                catch (Exception ex)
                {
                    OnError(ex, "receive");
                    return;
                }
            }
        }

        private void SendCompleted(object sender, SocketAsyncEventArgs e)
        {
            bool pending = false;
            try { pending = SendNext(e); }
            finally { if (!pending) sendLease.Leave(); }
        }

        private bool SendNext(SocketAsyncEventArgs e)
        {
            while (true)
            {
                if (disposeCalled)
                    Dispose();

                try
                {
                    if (!skt.Connected || disposed) return false;

                    bool again = false;
                    switch (sendState)
                    {
                        case SendState.Ready:
                            sendState = SendState.Sending;
                            again = PrepareSend(e);
                            if (!again && closeRequested)
                                ShutdownSend();
                            break;
                        case SendState.Sending:
                            foreach (var callback in sentCallbacks)
                            {
                                var done = callback;
                                parent.Manager.Logic.AddPendingAction(t => done());
                            }
                            sentCallbacks.Clear();
                            ReleaseBig(e, sendBuff);

                            nextToken = default(SendToken);
                            if (CanSendPacket(e, true) && PrepareSend(e))
                                again = true;
                            else if (closeRequested)
                                ShutdownSend();
                            break;
                    }

                    if (!again)
                        return false;
                    if (IssueSend(e))
                        return true;
                }
                catch (Exception ex)
                {
                    OnError(ex, "send");
                    return false;
                }
            }
        }
        private bool IssueSend(SocketAsyncEventArgs e)
        {
            if (ssl == null) return skt.SendAsync(e);
            var ar = ssl.BeginWrite(e.Buffer, e.Offset, e.Count, TlsWriteDone, e);
            if (!ar.CompletedSynchronously) return true;
            ssl.EndWrite(ar);
            return false;
        }

        private void TlsWriteDone(IAsyncResult ar)
        {
            if (ar.CompletedSynchronously) return;
            try { ssl.EndWrite(ar); }
            catch (Exception ex)
            {
                try { OnError(ex, "send"); }
                finally { sendLease.Leave(); }
                return;
            }
            SendCompleted(this, (SocketAsyncEventArgs)ar.AsyncState);
        }

        private void OnError(Exception ex, string during)
        {
            if (closeRequested) CloseNow();
            ReleaseQueue();
            var se = ex as SocketException ?? ex.InnerException as SocketException;
            if (se == null && ssl is ExaltedSanctum.Protocol.WebSocketGameStream && (ex is OperationCanceledException || ex is System.Net.WebSockets.WebSocketException))
                parent.Disconnect("WebSocket ended during " + during + ": " + ex.Message);
            else if (se == null && ssl != null && ex is System.IO.IOException)
                parent.Disconnect((ssl is ExaltedSanctum.Protocol.WebSocketGameStream ? "WebSocket" : "TLS stream") + " ended during " + during + ": " + ex.Message);
            else if (se != null)
                parent.Disconnect("socket error " + se.SocketErrorCode + " during " + during);
            else if (ex is ObjectDisposedException || ex is OperationCanceledException)
                parent.Disconnect("socket already closed during " + during);
            else
            {
                log.Error("Socket " + during + " failed for " + parent.Describe(), ex);
                parent.Disconnect(during + " failed: " + ex.GetType().Name);
            }
        }

        private bool OnPacketReceived(PacketID id, byte[] pkt, int len)
        {
            if (id == PacketID.Hello && !helloSeen)
            {
                helloSeen = true;
                helloTimer?.Dispose();
            }
            if (parent.IsReady())
            {
                int n = Interlocked.Increment(ref inQueued);
                long bytes = Interlocked.Add(ref inBytes, len);
                string flood = null;
                int now = Environment.TickCount;
                if (unchecked(now - rateFrom) >= 1000)
                {
                    TransportLimits.Max(ref TransportLimits.RateMax, rateCount);
                    rateFrom = now;
                    rateCount = 0;
                }
                if (++rateCount > TransportLimits.PacketsPerSecond)
                    flood = rateCount + " packets in a second (packetsPerSecond " + TransportLimits.PacketsPerSecond + ")";
                else if (n > TransportLimits.InboundPackets)
                    flood = n + " packets not handled yet (inboundPackets " + TransportLimits.InboundPackets + ")";
                else if (bytes > TransportLimits.InboundBytes)
                    flood = bytes + " bytes not handled yet (inboundBytes " + TransportLimits.InboundBytes + ")";
                if (flood != null)
                {
                    Handled(len);
                    ArrayPool<byte>.Shared.Return(pkt);
                    TransportLimits.Floods++;
                    ReleaseQueue();
                    parent.Disconnect("flooding: " + flood);
                    return false;
                }
                parent.Manager.Network.AddPendingPacket(parent, this, id, pkt, len);
                return true;
            }
            ArrayPool<byte>.Shared.Return(pkt);
            if (closeRequested)
                return true;
            if (parent.Stage != ProtocalStage.Disconnected)
                log.WarnFormat("Stopped reading from {0} [{1}]: no player in a world (packet {2} dropped)", parent.Describe(), parent.Stage, id);
            return false;
        }

        internal void Handled(int length)
        {
            Interlocked.Decrement(ref inQueued);
            Interlocked.Add(ref inBytes, -length);
        }

        private void ReleaseQueue()
        {
            pendingPackets.Clear();
        }

        private void Overflow(string why, bool flooding)
        {
            if (Interlocked.Exchange(ref overflowed, 1) == 1) return;
            if (flooding) TransportLimits.Floods++; else TransportLimits.Stalls++;
            ThreadPool.UnsafeQueueUserWorkItem(_ => parent.Disconnect(why), null);
        }

        internal static void SampleQueues()
        {
            SendAllHeld();
            pass++;
            int inAll = 0, outAll = 0, inMost = 0, outMost = 0, oldest = 0, players = 0;
            long inBytesAll = 0;
            NetworkHandler inTop = null, outTop = null;
            foreach (var kv in live)
            {
                var h = kv.Key;
                if (Volatile.Read(ref h.closed) == 1 || h.disposeCalled || (h.parent.Stage == ProtocalStage.Disconnected && !h.closeRequested))
                {
                    h.ReleaseQueue();
                    byte gone;
                    live.TryRemove(h, out gone);
                    continue;
                }
                if (h.parent.Player != null) players++;
                int qi = Volatile.Read(ref h.inQueued), qo = h.pendingPackets.Count;
                inAll += qi;
                outAll += qo;
                inBytesAll += Interlocked.Read(ref h.inBytes);
                if (qi > inMost) { inMost = qi; inTop = h; }
                if (qo > outMost) { outMost = qo; outTop = h; }
                SendToken head;
                int age = qo > 0 && h.pendingPackets.TryPeek(out head) ? TransportLimits.MsSince(head.At) : 0;
                if (age > oldest) oldest = age;
                if (Volatile.Read(ref h.overflowed) == 1) continue;
                if (qo > TransportLimits.OutboundPackets)
                    h.Overflow("not reading: " + qo + " packets waiting to be written (outboundPackets " + TransportLimits.OutboundPackets + ")", false);
                else if (age > TransportLimits.OutboundStallMs)
                    h.Overflow("not reading: a packet has waited " + age + " ms to be written (outboundStallMs " + TransportLimits.OutboundStallMs + ")", false);
            }
            if ((inAll > TransportLimits.InboundGlobalPackets || inBytesAll > TransportLimits.InboundGlobalBytes) && inTop != null)
                inTop.Overflow("flooding: " + inMost + " of the " + inAll + " packets (" + inBytesAll + " bytes) waiting on the server, the most of any connection (inboundGlobalPackets " +
                    TransportLimits.InboundGlobalPackets + ", inboundGlobalBytes " + TransportLimits.InboundGlobalBytes + ")", true);
            if (outAll > TransportLimits.OutboundGlobalPackets && outTop != null)
                outTop.Overflow("not reading: " + outMost + " of the " + outAll + " packets waiting to be written, the most of any connection (outboundGlobalPackets " +
                    TransportLimits.OutboundGlobalPackets + ")", false);
            TransportLimits.Max(ref TransportLimits.InDepthMax, inAll);
            TransportLimits.Max(ref TransportLimits.InBytesMax, inBytesAll);
            TransportLimits.Max(ref TransportLimits.InConnMax, inMost);
            TransportLimits.Max(ref TransportLimits.OutDepthMax, outAll);
            TransportLimits.Max(ref TransportLimits.OutConnMax, outMost);
            TransportLimits.Max(ref TransportLimits.OutOldestMax, oldest);
            NetPath.Tick(players);
        }

        private bool CanSendPacket(SocketAsyncEventArgs e, bool ignoreSending)
        {
            lock (sendLock)
            {
                if (sendState == SendState.Ready ||
                    (!ignoreSending && sendState == SendState.Sending))
                    return false;
                SendToken token;
                if (pendingPackets.TryDequeue(out token))
                {
                    nextToken = token;
                    sendState = SendState.Ready;
                    return true;
                }
                sendState = SendState.Awaiting;
                return false;
            }
        }

        public bool SendIdle
        {
            get { lock (sendLock) return sendState == SendState.Awaiting && (pendingPackets.IsEmpty || held); }
        }

        public void CloseAfterSends(int maxWaitMs, System.Net.WebSockets.WebSocketCloseStatus status = System.Net.WebSockets.WebSocketCloseStatus.NormalClosure, string reason = null)
        {
            wsCloseStatus = status; wsCloseReason = reason;
            closeRequested = true;
            closeTimer = new Timer(_ => CloseNow(), null, maxWaitMs, Timeout.Infinite);
            bool drained;
            lock (sendLock)
                drained = sendState == SendState.Awaiting && pendingPackets.IsEmpty;
            if (drained)
                ShutdownSend();
            else if (send != null && CanSendPacket(send, false))
                StartSendOffLogic(send, wServer.realm.LogicTicker.IsLogicThread);
        }

        private void ShutdownSend()
        {
            if (Interlocked.Exchange(ref sendShutDown, 1) == 1) return;
            try
            {
                if (ssl != null)
                {
                    CloseStream().ContinueWith(t =>
                    {
                        if (t.Exception != null) { CloseNow(); return; }
                        try { skt?.Shutdown(SocketShutdown.Send); } catch (Exception) { CloseNow(); }
                    });
                    return;
                }
                skt?.Shutdown(SocketShutdown.Send);
            }
            catch (Exception) { CloseNow(); }
        }

        public bool IsWebSocket { get { return ssl is ExaltedSanctum.Protocol.WebSocketGameStream; } }
        private System.Net.WebSockets.WebSocketCloseStatus wsCloseStatus = System.Net.WebSockets.WebSocketCloseStatus.NormalClosure;
        private string wsCloseReason;

        private async System.Threading.Tasks.Task CloseStream()
        {
            var ws = ssl as ExaltedSanctum.Protocol.WebSocketGameStream;
            if (ws != null) await ws.ShutdownAsync(wsCloseStatus, wsCloseReason).ConfigureAwait(false);
            var tls = (ws != null ? ws.Inner : ssl) as SslStream;
            if (tls != null) await tls.ShutdownAsync().ConfigureAwait(false);
        }

        internal bool Closed { get { return Volatile.Read(ref closed) == 1; } }

        private void CloseNow()
        {
            if (Interlocked.Exchange(ref closed, 1) == 1) return;
            closeTimer?.Dispose();
            ReleaseQueue();
            try { ssl?.Dispose(); } catch (Exception) { }
            try { skt?.Close(); } catch (Exception) { }
            if (disposeCalled) Dispose();
        }

        public void SendPacket(Packet pkt, Action callback)
        {
            if (!skt.Connected || Volatile.Read(ref closed) == 1) { ReleaseQueue(); return; }
            if (closeRequested || disposed || Volatile.Read(ref overflowed) == 1) return;
            bool onLogic = wServer.realm.LogicTicker.IsLogicThread;
            long s0 = onLogic ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            pendingPackets.Enqueue(new SendToken(pkt, callback));
            bool hold = onLogic && PerTick && HoldNow;
            NetPath.Queued(pkt.ID, hold, onLogic);
            if (hold)
                Hold(pkt is svrPackets.NewTickPacket);
            else
            {
                if (onLogic && PerTick) SendAllHeld();
                var e = send;
                if (e != null && CanSendPacket(e, false))
                    StartSendOffLogic(e, onLogic);
            }
            if (onLogic)
            {
                wServer.realm.TickProfile.SendOnLogic += System.Diagnostics.Stopwatch.GetTimestamp() - s0;
                wServer.realm.TickProfile.PacketsOnLogic++;
            }
        }

        private void StartSendOffLogic(SocketAsyncEventArgs send, bool onLogic)
        {
            if (!onLogic) { StartSend(send); return; }
            ThreadPool.UnsafeQueueUserWorkItem(startSendOffLogic ?? (startSendOffLogic = StartSendQueued), send);
        }

        private WaitCallback startSendOffLogic;

        private void StartSendQueued(object s)
        {
            if (disposed || (disposeCalled && !closeRequested)) return;
            try { StartSend((SocketAsyncEventArgs)s); }
            catch (Exception) when (disposed || disposeCalled) { }
        }

        private void StartSend(SocketAsyncEventArgs send)
        {
            if (!sendLease.Enter()) return;
            bool running = true;
            try
            {
                sendState = SendState.Sending;
                if (!PrepareSend(send))
                {
                    if (closeRequested) ShutdownSend();
                    return;
                }
                bool pending = IssueSend(send);
                running = false;
                if (!pending)
                    SendCompleted(this, send);
            }
            catch (ObjectDisposedException ex) { OnError(ex, "send"); }
            catch (SocketException ex) { OnError(ex, "send"); }
            catch (System.IO.IOException ex) { OnError(ex, "send"); }
            finally { if (running) sendLease.Leave(); }
        }

        private bool PrepareSend(SocketAsyncEventArgs e)
        {
            while (true)
            {
                byte[] buff;
                var first = nextToken;
                int len = Serialize(first.Packet, out buff);
                if (len > 0)
                {
                    Written(first.Packet);
                    NetPath.WroteId(first.Packet.ID, len);
                    sentCallbacks.Clear();
                    if (first.Callback != null) sentCallbacks.Add(first.Callback);
                    long now = TransportLimits.Now;
                    NetPath.Waited(first.At, now);
                    int count = 1;
                    if (buff == sendBuff) len = AppendQueued(buff, len, ref count, now);
                    NetPath.Wrote(len, count);
                    e.SetBuffer(buff, 0, len);
                    sendState = SendState.Sending;
                    return true;
                }
                if (!CanSendPacket(e, true))
                    return false;
            }
        }

        private const int BatchBytes = 0x8000;
        private readonly List<Action> sentCallbacks = new List<Action>();

        private int AppendQueued(byte[] buff, int len, ref int count, long now)
        {
            SendToken next;
            while (len < BatchBytes && pendingPackets.TryPeek(out next))
            {
                int more;
                try { more = next.Packet.Write(parent, sendWriter, len); }
                catch (NotSupportedException) { break; }
                catch (Exception ex)
                {
                    log.Error("Packet " + next.Packet.ID + " for " + parent.Describe() + " could not be written and was dropped", ex);
                    pendingPackets.TryDequeue(out next);
                    continue;
                }
                pendingPackets.TryDequeue(out next);
                if (next.Callback != null) sentCallbacks.Add(next.Callback);
                Written(next.Packet);
                NetPath.WroteId(next.Packet.ID, more);
                NetPath.Waited(next.At, now);
                count++;
                len += more;
            }
            return len;
        }

        private void Written(Packet pkt)
        {
            var tick = pkt as svrPackets.NewTickPacket;
            if (tick == null) return;
            tick.ReleaseStatuses();
            if (tick.TickId <= lastTickWritten)
            {
                UpdateOrder.Count(ref UpdateOrder.OutOfOrder);
                if (!orderWarned) { orderWarned = true; log.WarnFormat("NewTick {0} for {1} written after NewTick {2}", tick.TickId, parent.Describe(), lastTickWritten); }
            }
            else lastTickWritten = tick.TickId;
        }

        private const int BigSize = SEND_BUFFER_SIZE * 2;
        private static readonly System.Collections.Concurrent.ConcurrentStack<byte[]> BigPool = new System.Collections.Concurrent.ConcurrentStack<byte[]>();
        private static long bigCount, bigLogged;
        private void LogBig(Packet pkt, int len)
        {
            long n = Interlocked.Increment(ref bigCount);
            long now = System.Diagnostics.Stopwatch.GetTimestamp() / (System.Diagnostics.Stopwatch.Frequency / 1000), last = Interlocked.Read(ref bigLogged);
            if (last != 0 && now - last < 60000 || Interlocked.CompareExchange(ref bigLogged, now, last) != last) return;
            log.InfoFormat("Packet {0} for {1} is {2} bytes, over the {3} byte send buffer: sent from a pooled larger buffer ({4} such packets since the start)",
                pkt.ID, parent.Describe(), len, SEND_BUFFER_SIZE, n);
        }

        private static void ReleaseBig(SocketAsyncEventArgs e, byte[] own)
        {
            var b = e.Buffer;
            if (b == null || b == own) return;
            e.SetBuffer(own, 0, own.Length);
            if (b.Length == BigSize && BigPool.Count < 8) BigPool.Push(b);
        }

        private int Serialize(Packet pkt, out byte[] buff)
        {
            if (!wServer.realm.LogicTicker.IsLogicThread) return SerializeCore(pkt, out buff);
            long w0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try { return SerializeCore(pkt, out buff); }
            finally { wServer.realm.TickProfile.SerializeOnLogic += System.Diagnostics.Stopwatch.GetTimestamp() - w0; }
        }

        private int SerializeCore(Packet pkt, out byte[] buff)
        {
            buff = sendBuff;
            if (buff == null) return -1;
            try { return pkt.Write(parent, sendWriter, 0); }
            catch (NotSupportedException) { }
            catch (Exception ex)
            {
                log.Error("Packet " + pkt.ID + " for " + parent.Describe() + " could not be written and was dropped", ex);
                return -1;
            }
            for (int size = SEND_BUFFER_SIZE * 2; size <= MAX_SEND_SIZE; size *= 2)
            {
                var big = size == BigSize && BigPool.TryPop(out var pooled) ? pooled : new byte[size];
                try
                {
                    int len = pkt.Write(parent, big, 0);
                    LogBig(pkt, len);
                    buff = big;
                    return len;
                }
                catch (NotSupportedException) { if (size == BigSize) BigPool.Push(big); }
                catch (Exception ex)
                {
                    if (size == BigSize) BigPool.Push(big);
                    log.Error("Packet " + pkt.ID + " for " + parent.Describe() + " could not be written and was dropped", ex);
                    return -1;
                }
            }
            log.ErrorFormat("Packet {0} for {1} is over {2} bytes and was dropped", pkt.ID, parent.Describe(), MAX_SEND_SIZE);
            return -1;
        }

        public void SendPackets(IEnumerable<Packet> pkts)
        {
            if (!skt.Connected || Volatile.Read(ref closed) == 1) { ReleaseQueue(); return; }
            if (closeRequested || disposed || Volatile.Read(ref overflowed) == 1) return;
            bool onLogic = wServer.realm.LogicTicker.IsLogicThread;
            long s0 = onLogic ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            bool newTick = false;
            foreach (var pkt in pkts)
            {
                pendingPackets.Enqueue(new SendToken(pkt, null));
                if (pkt is svrPackets.NewTickPacket) newTick = true;
                if (onLogic) wServer.realm.TickProfile.PacketsOnLogic++;
            }

            bool hold = onLogic && PerTick && HoldNow;
            foreach (var pkt in pkts) NetPath.Queued(pkt.ID, hold, onLogic);
            if (hold)
                Hold(newTick);
            else
            {
                if (onLogic && PerTick) SendAllHeld();
                var e = send;
                if (e != null && CanSendPacket(e, false))
                    StartSendOffLogic(e, onLogic);
            }
            if (onLogic) wServer.realm.TickProfile.SendOnLogic += System.Diagnostics.Stopwatch.GetTimestamp() - s0;
        }

        private enum SendState
        {
            Awaiting,
            Ready,
            Sending
        }

        private sealed class SendQueue
        {
            private readonly Queue<SendToken> q = new Queue<SendToken>();

            public void Enqueue(SendToken t) { lock (q) q.Enqueue(t); }
            public bool TryDequeue(out SendToken t)
            {
                lock (q)
                {
                    if (q.Count == 0) { t = default(SendToken); return false; }
                    t = q.Dequeue();
                    return true;
                }
            }
            public bool TryPeek(out SendToken t)
            {
                lock (q)
                {
                    if (q.Count == 0) { t = default(SendToken); return false; }
                    t = q.Peek();
                    return true;
                }
            }
            public int Count { get { lock (q) return q.Count; } }
            public bool IsEmpty { get { return Count == 0; } }
            public void Clear() { lock (q) q.Clear(); }
        }

        private struct SendToken
        {
            public readonly Packet Packet;
            public readonly Action Callback;
            public readonly long At;

            public SendToken(Packet pkt, Action callback)
            {
                Packet = pkt;
                Callback = callback;
                At = TransportLimits.Now;
            }
        }

        public void Dispose()
        {
            disposeCalled = true;
            helloTimer?.Dispose();
            byte gone;
            live.TryRemove(this, out gone);

            if (closeRequested && Volatile.Read(ref closed) == 0) return;
            ReleaseQueue();
            if (Interlocked.Exchange(ref disposedOnce, 1) == 1) return;
            disposed = true;
            closeTimer?.Dispose();
            try { ssl?.Dispose(); } catch (Exception) { }
            try { skt?.Close(); } catch (Exception) { }
            send?.Dispose();
            receive?.Dispose();
            sendLease?.End();
        }
        private int disposedOnce;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
