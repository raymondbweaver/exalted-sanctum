using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Threading;
using log4net;
using wServer.networking;

namespace wServer.realm
{
    public class NetworkTicker
    {
        private struct Work
        {
            public Client Client;
            public NetworkHandler Handler;
            public PacketID Id;
            public byte[] Body;
            public int Len;
            public long At;
        }

        private static readonly ConcurrentQueue<Work> pendings = new ConcurrentQueue<Work>();
        private static readonly ConcurrentQueue<Action> actions = new ConcurrentQueue<Action>();
        private static readonly AutoResetEvent packetSignal = new AutoResetEvent(false);
        private static int mayWait;
        private readonly ILog log = LogManager.GetLogger(typeof(NetworkTicker));

        public NetworkTicker(RealmManager manager)
        {
            Manager = manager;
        }

        public RealmManager Manager { get; private set; }

        internal void AddPendingPacket(Client client, NetworkHandler handler, PacketID id, byte[] packet, int len)
        {
            pendings.Enqueue(new Work { Client = client, Handler = handler, Id = id, Body = packet, Len = len, At = TransportLimits.Now });
            Wake();
        }

        public void AddPendingAction(Action action)
        {
            actions.Enqueue(action);
            Wake();
        }

        private static void Wake()
        {
            if (Volatile.Read(ref mayWait) == 1) packetSignal.Set();
        }

        public void TickLoop()
        {
            log.Info("Network loop started.");
            while (true)
            {
                if (Manager.Terminating) break;

                int budget = TransportLimits.NetworkDrainPackets;
                Action action;
                for (int n = 0; n < budget && actions.TryDequeue(out action); n++)
                {
                    if (Manager.Terminating) return;
                    try { action(); }
                    catch (Exception ex) { log.Error("Network action failed", ex); }
                }
                Work work;
                int handled = 0;
                if (Manager.Logic != null && Manager.Logic.QueuedActions > TransportLimits.LogicQueue)
                {
                    TransportLimits.LogicHolds++;
                    Thread.Sleep(5);
                    budget = 0;
                }
                while (handled < budget && pendings.TryDequeue(out work))
                {
                    handled++;
                    if (Manager.Terminating) return;
                    TransportLimits.Max(ref TransportLimits.InOldestMax, TransportLimits.MsSince(work.At));
                    work.Handler?.Handled(work.Len);
                    if (work.Client.Stage == ProtocalStage.Disconnected && work.Client.Account != null)
                    {
                        ArrayPool<byte>.Shared.Return(work.Body);
                        try { Manager.Unregister(work.Client); }
                        catch (Exception ex) { log.Error("Unregister failed for " + work.Client.Describe(), ex); }
                        continue;
                    }
                    bool parsed = false;
                    try
                    {
                        var packet = Packet.Packets[work.Id].CreateInstance();
                        try { packet.Read(work.Client, work.Body, 0, work.Len); }
                        finally { ArrayPool<byte>.Shared.Return(work.Body); }
                        parsed = true;
                        work.Client.ProcessPacket(packet);
                    }
                    catch (Exception ex)
                    {
                        if (!parsed && work.Id == PacketID.Hello && work.Client.Stage == ProtocalStage.Connected)
                        {
                            log.WarnFormat("Unreadable Hello ({0} bytes) from {1}: {2}", work.Len, work.Client.Describe(), ex.Message);
                            work.Client.Disconnect("unreadable Hello (a client older than protocol " + Client.Version + "?)");
                            continue;
                        }
                        if (!parsed)
                        {
                            log.WarnFormat("Unreadable packet {0} ({1} bytes) from {2}: {3}: {4}", work.Id, work.Len, work.Client.Describe(), ex.GetType().Name, ex.Message);
                            work.Client.Disconnect("unreadable packet " + work.Id + " (" + work.Len + " bytes)");
                            continue;
                        }
                        RepeatedErrors.Error(log, "packet " + work.Id + "|" + ex.GetType().Name + "|" + ex.Message,
                            "Error handling packet " + work.Id + " (" + work.Len + " bytes) from " + work.Client.Describe(), ex);
                    }
                }
                if (handled >= budget && !pendings.IsEmpty) TransportLimits.NetworkDrainsCut++;
                while (pendings.IsEmpty && actions.IsEmpty && !Manager.Terminating)
                {
                    Interlocked.Exchange(ref mayWait, 1);
                    if (pendings.IsEmpty && actions.IsEmpty) packetSignal.WaitOne(50);
                    Volatile.Write(ref mayWait, 0);
                }
            }
            log.Info("Network loop stopped.");
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
