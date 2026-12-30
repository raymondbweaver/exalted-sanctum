using System;
using System.Collections.Generic;
using System.Threading;

namespace wServer.networking
{
    internal partial class NetworkHandler
    {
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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
