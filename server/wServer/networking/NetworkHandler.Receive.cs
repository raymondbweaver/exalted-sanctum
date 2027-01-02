using System;
using System.Buffers;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace wServer.networking
{
    internal partial class NetworkHandler
    {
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
                long now = Environment.TickCount64;
                if (now - rateFrom >= 1000)
                {
                    TransportLimits.Rate(rateCount, rateKinds);
                    rateFrom = now;
                    rateCount = 0;
                    Array.Clear(rateKinds, 0, rateKinds.Length);
                }
                rateKinds[(byte) id]++;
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
                    log.WarnFormat("Flood from {0}: {1} in the last {2} ms: {3}", parent.Describe(), rateCount, now - rateFrom, TransportLimits.Kinds(rateKinds));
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
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
