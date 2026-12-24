using System;
using System.Collections.Generic;
using System.Threading;

namespace wServer.networking
{
    internal static class SendBuffers
    {
        private const int Keep = 128;
        private static readonly Stack<PacketBuffer> free = new Stack<PacketBuffer>();
        private static long made, reused;

        public static long Made { get { return Interlocked.Read(ref made); } }
        public static long Reused { get { return Interlocked.Read(ref reused); } }

        public static PacketBuffer Rent()
        {
            lock (free)
                if (free.Count > 0) { reused++; return free.Pop(); }
            Interlocked.Increment(ref made);
            return new PacketBuffer(new byte[NetworkHandler.SEND_BUFFER_SIZE]);
        }

        public static void Return(PacketBuffer b)
        {
            Array.Clear(b.Array);
            lock (free)
            {
                if (free.Count < Keep) free.Push(b);
            }
        }
    }

    internal sealed class SendBufferLease
    {
        private readonly object gate = new object();
        private PacketBuffer buffer = SendBuffers.Rent();
        private int runs;
        private bool over;

        public PacketBuffer Buffer { get { return buffer; } }

        public bool Enter()
        {
            lock (gate)
            {
                if (over) return false;
                runs++;
                return true;
            }
        }

        public void Leave()
        {
            lock (gate)
            {
                if (--runs == 0 && over) GiveBack();
            }
        }

        public void End()
        {
            lock (gate)
            {
                over = true;
                if (runs == 0) GiveBack();
            }
        }

        private void GiveBack()
        {
            var b = buffer;
            buffer = null;
            if (b != null) SendBuffers.Return(b);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
