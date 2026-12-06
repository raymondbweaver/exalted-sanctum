using System;
using System.Collections.Generic;
using wServer.networking;

namespace wServer.realm.entities
{
    partial class Player
    {
        private readonly Queue<Tuple<Packet, Predicate<Player>>> pendingPackets =
            new Queue<Tuple<Packet, Predicate<Player>>>();

        internal void Flush()
        {
            Tuple<Packet, Predicate<Player>>[] packets;
            lock (pendingPackets)
            {
                if (pendingPackets.Count == 0) return;
                packets = pendingPackets.ToArray();
                pendingPackets.Clear();
            }
            var owner = Owner;
            if (owner == null) return;
            foreach (var kv in owner.Players)
            {
                Player i = kv.Value;
                foreach (var j in packets)
                    if (j.Item2 == null || j.Item2(i))
                        i.client.SendPacket(j.Item1);
            }
        }

        public void BroadcastSync(Packet packet)
        {
            BroadcastSync(packet, _ => true);
        }

        public void BroadcastSync(Packet packet, Predicate<Player> cond)
        {
            lock (pendingPackets) pendingPackets.Enqueue(Tuple.Create(packet, cond));
        }

        public void BroadcastSync(IEnumerable<Packet> packets)
        {
            foreach (Packet i in packets)
                BroadcastSync(i, _ => true);
        }

        public void BroadcastSync(IEnumerable<Packet> packets, Predicate<Player> cond)
        {
            foreach (Packet i in packets)
                BroadcastSync(i, cond);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
