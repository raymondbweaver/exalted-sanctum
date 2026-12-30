#region

using System.Threading;
using wServer.networking.cliPackets;

#endregion

namespace wServer.realm.entities
{
    public partial class Player
    {
        const int MoveTimeoutMs = 17500;

        int lastAnswerMs = -1;
        public int LastRttMs;
        readonly int[] tickSentIds = new int[16], tickSentMs = new int[16];

        int tickAnswered;
        internal int TickAnswered { get { return Volatile.Read(ref tickAnswered); } }
        internal int LastTickSent { get { return tickId; } }

        void TickSent(int id, int ms)
        {
            tickSentIds[id & 15] = id;
            tickSentMs[id & 15] = ms;
        }

        internal void MoveArrived(int tickId, int ms)
        {
            Volatile.Write(ref lastAnswerMs, ms);
            Volatile.Write(ref tickAnswered, tickId);
            int slot = tickId & 15;
            if (tickSentIds[slot] == tickId) LastRttMs = ms - tickSentMs[slot];
        }

        bool KeepAlive()
        {
            int now = LogicTicker.ServerMs;
            int last = Volatile.Read(ref lastAnswerMs);
            if (last < 0) { Volatile.Write(ref lastAnswerMs, now); return true; }
            if (now - last > MoveTimeoutMs)
            {
                SendError("Lost connection to server.");
                client.Disconnect("timeout: no Move for " + (now - last) + " ms");
                return false;
            }
            return true;
        }

        internal void Pong(int time, PongPacket pkt)
        {
            Volatile.Write(ref lastAnswerMs, LogicTicker.ServerMs);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
