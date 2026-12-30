using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;

namespace wServer.networking
{
    internal partial class NetworkHandler
    {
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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
