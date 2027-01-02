using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm
{
    public static class BirthEffects
    {
        private sealed class Pending { public ShowEffectPacket[] Packets; public long Born; public HashSet<int> Sent = new HashSet<int>(); }

        private static readonly ConditionalWeakTable<Entity, Pending> pending = new ConditionalWeakTable<Entity, Pending>();

        private const int FreshMs = 500;

        public static void Attach(Entity e, params ShowEffectPacket[] packets)
        {
            if (e == null || packets.Length == 0) return;
            pending.Remove(e);
            pending.Add(e, new Pending { Packets = packets, Born = Environment.TickCount64 });
        }

        public static void Send(Entity e, params ShowEffectPacket[] packets)
        {
            if (e == null || e.Owner == null || packets.Length == 0) return;
            foreach (var pkt in packets) pkt.TargetId = e.Id;
            foreach (var p in e.Owner.Players.Values)
                if (p.HasOnClient(e))
                    foreach (var pkt in packets) p.Client.SendPacket(pkt);
            Attach(e, packets);
        }

        internal static void SendAfterUpdate(Player to, IEnumerable<Entity> sent)
        {
            foreach (var e in sent)
            {
                if (e.StasisMsLeft > 0)
                    to.Client.SendPacket(new ShowEffectPacket { EffectType = EffectType.StasisPulse, TargetId = e.Id, PosA = new Position { X = e.StasisMsLeft / 1000f }, Color = new ARGB(0xff00ffff) });
                Pending p;
                if (!pending.TryGetValue(e, out p)) continue;
                if (Environment.TickCount64 - p.Born > FreshMs) { pending.Remove(e); continue; }
                if (!p.Sent.Add(to.Id)) continue;
                foreach (var pkt in p.Packets)
                {
                    pkt.TargetId = e.Id;
                    to.Client.SendPacket(pkt);
                }
            }
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
