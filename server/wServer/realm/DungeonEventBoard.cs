using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;

namespace wServer.realm
{
    public static class DungeonEventBoard
    {
        private static readonly object gate = new object();
        private static List<DungeonEvent> events = new List<DungeonEvent>();

        public static long Now { get { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); } }

        public static List<DungeonEvent> Running()
        {
            long now = Now;
            lock (gate) return events.Where(e => e.End > now).ToList();
        }

        public static DungeonEvent ActiveFor(string dungeon)
        {
            return DungeonEvents.Active(Running(), dungeon, Now);
        }

        public static void Start(string dungeon, string mods, long end)
        {
            lock (gate)
            {
                events = events.Where(e => !string.Equals(e.Dungeon, dungeon, StringComparison.OrdinalIgnoreCase)).ToList();
                events.Add(new DungeonEvent { Dungeon = dungeon, Mods = DungeonEvents.Normalise(mods), End = end });
            }
        }

        public static int Stop(string dungeon)
        {
            lock (gate)
            {
                int before = events.Count;
                events = dungeon == null ? new List<DungeonEvent>() :
                    events.Where(e => !string.Equals(e.Dungeon, dungeon, StringComparison.OrdinalIgnoreCase)).ToList();
                return before - events.Count;
            }
        }

        public static DungeonEventsPacket Packet()
        {
            return new DungeonEventsPacket { Text = DungeonEvents.Write(Running()) };
        }

        public static void Broadcast(RealmManager manager)
        {
            var p = Packet();
            foreach (var c in manager.Clients.Values)
                if (c.Player != null) c.SendPacket(p);
        }
    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
