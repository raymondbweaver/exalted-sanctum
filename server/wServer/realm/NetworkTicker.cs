using System;
using System.Collections.Concurrent;
using System.Threading;
using log4net;
using wServer.networking;

namespace wServer.realm
{
    public class NetworkTicker
    {
        private sealed class Work
        {
            public Client Client;
            public NetworkHandler Handler;
            public PacketID Id;
            public byte[] Body;
            public long At;
        }

        private static readonly ConcurrentQueue<Work> pendings = new ConcurrentQueue<Work>();
        private static readonly ConcurrentQueue<Action> actions = new ConcurrentQueue<Action>();
        private static readonly AutoResetEvent packetSignal = new AutoResetEvent(false);
        private readonly ILog log = LogManager.GetLogger(typeof(NetworkTicker));

        public NetworkTicker(RealmManager manager)
        {
            Manager = manager;
        }

        public RealmManager Manager { get; private set; }

        internal void AddPendingPacket(Client client, NetworkHandler handler, PacketID id, byte[] packet)
        {
            pendings.Enqueue(new Work { Client = client, Handler = handler, Id = id, Body = packet, At = TransportLimits.Now });
            packetSignal.Set();
        }

        public void AddPendingAction(Action action)
        {
            actions.Enqueue(action);
            packetSignal.Set();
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
                while (handled < budget && pendings.TryDequeue(out work))
                {
                    handled++;
                    if (Manager.Terminating) return;
                    TransportLimits.Max(ref TransportLimits.InOldestMax, TransportLimits.MsSince(work.At));
                    work.Handler?.Handled(work.Body.Length);
                    if (work.Client.Stage == ProtocalStage.Disconnected && work.Client.Account != null)
                    {
                        try { Manager.Unregister(work.Client); }
                        catch (Exception ex) { log.Error("Unregister failed for " + work.Client.Describe(), ex); }
                        continue;
                    }
                    try
                    {
                        var packet = Packet.Packets[work.Id].CreateInstance();
                        packet.Read(work.Client, work.Body, 0, work.Body.Length);
                        work.Client.ProcessPacket(packet);
                    }
                    catch (Exception ex)
                    {
                        RepeatedErrors.Error(log, "packet " + work.Id + "|" + ex.GetType().Name + "|" + ex.Message,
                            "Error reading packet " + work.Id + " (" + work.Body.Length + " bytes) from " + work.Client.Describe(), ex);
                    }
                }
                if (handled >= budget && !pendings.IsEmpty) TransportLimits.NetworkDrainsCut++;
                while (pendings.IsEmpty && actions.IsEmpty && !Manager.Terminating)
                    packetSignal.WaitOne(50);
            }
            log.Info("Network loop stopped.");
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
