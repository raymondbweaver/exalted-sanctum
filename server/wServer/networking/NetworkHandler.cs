using System;
using System.Collections.Concurrent;
using System.Net.Security;
using System.Net.Sockets;
using System.Threading;
using log4net;

namespace wServer.networking
{
    internal partial class NetworkHandler : IDisposable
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
        private Timer helloTimer;
        private volatile bool helloSeen;

        private int inQueued, overflowed;
        private long rateFrom;
        private int rateCount;
        private readonly int[] rateKinds = new int[256];
        private long inBytes;

        private static readonly ConcurrentDictionary<NetworkHandler, byte> live = new ConcurrentDictionary<NetworkHandler, byte>();

        public NetworkHandler(Client parent, Socket skt, System.IO.Stream ssl = null)
        {
            this.parent = parent;
            this.skt = skt;
            this.ssl = ssl;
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
// Last modified by raymond at 11:20 PM EST January 1st, 2027
