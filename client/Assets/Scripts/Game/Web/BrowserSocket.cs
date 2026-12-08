#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using ExaltedSanctum.Protocol;

namespace ExaltedSanctum.Game
{
    internal sealed class BrowserSocket : IPumpedSocket
    {
        [DllImport("__Internal")] private static extern int EsWsOpen(string url);
        [DllImport("__Internal")] private static extern int EsWsState(int id);
        [DllImport("__Internal")] private static extern int EsWsSend(int id, byte[] buffer, int offset, int count);
        [DllImport("__Internal")] private static extern int EsWsReceive(int id, byte[] buffer, int offset, int count);
        [DllImport("__Internal")] private static extern string EsWsError(int id);
        [DllImport("__Internal")] private static extern void EsWsClose(int id);

        private int id;

        public BrowserSocket(Uri uri) { id = EsWsOpen(uri.AbsoluteUri); }

        public int State { get { return id == 0 ? 3 : EsWsState(id); } }

        public string Error
        {
            get
            {
                if (id == 0) return "closed";
                var e = EsWsError(id);
                return string.IsNullOrEmpty(e) ? null : e;
            }
        }

        public int Receive(byte[] buffer, int offset, int count)
        {
            if (id == 0) return -1;
            if (offset < 0 || count < 0 || offset + count > buffer.Length) throw new ArgumentOutOfRangeException("count");
            return count == 0 ? 0 : EsWsReceive(id, buffer, offset, count);
        }

        public void Send(byte[] buffer, int offset, int count)
        {
            if (id == 0) throw new System.IO.IOException("The connection is closed");
            if (offset < 0 || count < 0 || offset + count > buffer.Length) throw new ArgumentOutOfRangeException("count");
            if (EsWsSend(id, buffer, offset, count) == 0) throw new System.IO.IOException("Connection lost: " + (Error ?? "the WebSocket closed"));
        }

        public void Dispose()
        {
            var was = id;
            id = 0;
            if (was != 0) EsWsClose(was);
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
