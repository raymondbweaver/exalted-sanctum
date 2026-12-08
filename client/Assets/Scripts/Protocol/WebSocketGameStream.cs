using System;
using System.IO;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace ExaltedSanctum.Protocol
{
    public sealed class WebSocketGameStream : Stream
    {
        private readonly WebSocket socket;
        private readonly Stream inner;
        private int disposed;

        public WebSocketGameStream(WebSocket socket, Stream inner = null)
        {
            this.socket = socket ?? throw new ArgumentNullException(nameof(socket));
            this.inner = inner;
        }

        public Stream Inner { get { return inner; } }

        public bool IsOpen { get { return socket.State == WebSocketState.Open; } }

        public override bool CanRead { get { return true; } }
        public override bool CanWrite { get { return true; } }
        public override bool CanSeek { get { return false; } }
        public override long Length { get { throw new NotSupportedException(); } }
        public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
        public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
        public override void SetLength(long value) { throw new NotSupportedException(); }
        public override void Flush() { }
        public override Task FlushAsync(CancellationToken cancellationToken) { return Task.CompletedTask; }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default(CancellationToken))
        {
            if (buffer.Length == 0) return new ValueTask<int>(0);
            ValueTask<ValueWebSocketReceiveResult> pending;
            try { pending = socket.ReceiveAsync(buffer, cancellationToken); }
            catch (Exception ex) { return new ValueTask<int>(Task.FromException<int>(Ended(ex))); }
            if (pending.IsCompletedSuccessfully)
            {
                int got = Count(pending.Result);
                if (got != 0) return new ValueTask<int>(got < 0 ? 0 : got);
                pending = socket.ReceiveAsync(buffer, cancellationToken);
            }
            return ReadSlow(pending, buffer, cancellationToken);
        }

        private async ValueTask<int> ReadSlow(ValueTask<ValueWebSocketReceiveResult> pending, Memory<byte> buffer, CancellationToken cancellationToken)
        {
            while (true)
            {
                int got;
                try { got = Count(await pending.ConfigureAwait(false)); }
                catch (Exception ex) when (!(ex is IOException)) { if (IsPeerGone(ex)) return 0; throw Ended(ex); }
                if (got != 0) return got < 0 ? 0 : got;
                pending = socket.ReceiveAsync(buffer, cancellationToken);
            }
        }

        private static int Count(ValueWebSocketReceiveResult result)
        {
            if (result.MessageType == WebSocketMessageType.Close) return -1;
            if (result.MessageType == WebSocketMessageType.Text) throw new IOException("A text message on the game's WebSocket: only binary frames carry the game");
            return result.Count;
        }

        private static bool IsPeerGone(Exception ex)
        {
            var ws = ex as WebSocketException;
            return ws != null && ws.WebSocketErrorCode == WebSocketError.ConnectionClosedPrematurely;
        }

        private static Exception Ended(Exception ex)
        {
            if (ex is IOException || ex is ObjectDisposedException || ex is OperationCanceledException) return ex;
            return new IOException("The game's WebSocket ended: " + ex.Message, ex);
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var pending = ReadAsync(new Memory<byte>(buffer, offset, count));
            return pending.IsCompletedSuccessfully ? pending.Result : pending.AsTask().GetAwaiter().GetResult();
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            return ReadAsync(new Memory<byte>(buffer, offset, count), cancellationToken).AsTask();
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default(CancellationToken))
        {
            try { return socket.SendAsync(buffer, WebSocketMessageType.Binary, true, cancellationToken); }
            catch (Exception ex) { return new ValueTask(Task.FromException(Ended(ex))); }
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            var pending = WriteAsync(new ReadOnlyMemory<byte>(buffer, offset, count));
            if (pending.IsCompletedSuccessfully) return;
            try { pending.AsTask().GetAwaiter().GetResult(); }
            catch (Exception ex) { throw Ended(ex); }
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            return WriteAsync(new ReadOnlyMemory<byte>(buffer, offset, count), cancellationToken).AsTask();
        }

        private Done reading, writing;
        private Memory<byte> readInto;
        private System.Runtime.CompilerServices.ConfiguredValueTaskAwaitable<ValueWebSocketReceiveResult>.ConfiguredValueTaskAwaiter receiving;
        private System.Runtime.CompilerServices.ConfiguredValueTaskAwaitable.ConfiguredValueTaskAwaiter sending;
        private Action onReceived, onSent;

        public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback callback, object state)
        {
            var done = new Done(callback, state);
            reading = done;
            readInto = new Memory<byte>(buffer, offset, count);
            if (count == 0 || ReceiveStep(done)) done.Finish(true);
            return done;
        }

        private bool ReceiveStep(Done done)
        {
            while (true)
            {
                ValueTask<ValueWebSocketReceiveResult> pending;
                try { pending = socket.ReceiveAsync(readInto, CancellationToken.None); }
                catch (Exception ex) { done.Error = ex; return true; }
                var awaiter = pending.ConfigureAwait(false).GetAwaiter();
                if (!awaiter.IsCompleted)
                {
                    receiving = awaiter;
                    if (onReceived == null) onReceived = Received;
                    awaiter.UnsafeOnCompleted(onReceived);
                    return false;
                }
                if (Take(done, awaiter)) return true;
            }
        }

        private static bool Take(Done done, System.Runtime.CompilerServices.ConfiguredValueTaskAwaitable<ValueWebSocketReceiveResult>.ConfiguredValueTaskAwaiter awaiter)
        {
            try
            {
                int got = Count(awaiter.GetResult());
                if (got == 0) return false;
                done.Value = got < 0 ? 0 : got;
            }
            catch (Exception ex) { if (!IsPeerGone(ex)) done.Error = ex; }
            return true;
        }

        private void Received()
        {
            var done = reading;
            if (!Take(done, receiving) && !ReceiveStep(done)) return;
            done.Finish(false);
        }

        public override int EndRead(IAsyncResult asyncResult) { return ((Done)asyncResult).End(); }

        public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback callback, object state)
        {
            var done = new Done(callback, state);
            writing = done;
            ValueTask pending;
            try { pending = socket.SendAsync(new ReadOnlyMemory<byte>(buffer, offset, count), WebSocketMessageType.Binary, true, CancellationToken.None); }
            catch (Exception ex) { done.Error = ex; done.Finish(true); return done; }
            var awaiter = pending.ConfigureAwait(false).GetAwaiter();
            if (awaiter.IsCompleted)
            {
                try { awaiter.GetResult(); } catch (Exception ex) { done.Error = ex; }
                done.Finish(true);
                return done;
            }
            sending = awaiter;
            if (onSent == null) onSent = Sent;
            awaiter.UnsafeOnCompleted(onSent);
            return done;
        }

        private void Sent()
        {
            var done = writing;
            try { sending.GetResult(); } catch (Exception ex) { done.Error = ex; }
            done.Finish(false);
        }

        public override void EndWrite(IAsyncResult asyncResult) { ((Done)asyncResult).End(); }

        public async Task ShutdownAsync(WebSocketCloseStatus status = WebSocketCloseStatus.NormalClosure, string reason = null)
        {
            try
            {
                while (reason != null && System.Text.Encoding.UTF8.GetByteCount(reason) > 123) reason = reason.Substring(0, reason.Length - 1);
                if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
                    await socket.CloseOutputAsync(status, reason, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception) { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && Interlocked.Exchange(ref disposed, 1) == 0)
            {
                try { socket.Abort(); } catch (Exception) { }
                try { socket.Dispose(); } catch (Exception) { }
                try { if (inner != null) inner.Dispose(); } catch (Exception) { }
            }
            base.Dispose(disposing);
        }

        private sealed class Done : IAsyncResult
        {
            private readonly AsyncCallback callback;
            private volatile bool completed;
            private bool sync;
            private ManualResetEvent handle;
            public int Value;
            public Exception Error;

            public Done(AsyncCallback callback, object state) { this.callback = callback; AsyncState = state; }

            public void Finish(bool now)
            {
                sync = now;
                completed = true;
                var h = Volatile.Read(ref handle);
                if (h != null) h.Set();
                if (callback != null) callback(this);
            }

            public object AsyncState { get; private set; }
            public bool CompletedSynchronously { get { return sync; } }
            public bool IsCompleted { get { return completed; } }

            public WaitHandle AsyncWaitHandle
            {
                get
                {
                    if (handle == null && Interlocked.CompareExchange(ref handle, new ManualResetEvent(false), null) == null && completed) handle.Set();
                    return handle;
                }
            }

            public int End()
            {
                if (!completed) AsyncWaitHandle.WaitOne();
                if (Error != null) throw Ended(Error);
                return Value;
            }
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
