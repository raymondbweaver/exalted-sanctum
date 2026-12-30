using System;
using System.Collections.Generic;
using System.Linq;
using db;

namespace wServer.networking.svrPackets
{
    public class ShotsEndedPacket : ServerPacket
    {
        public const int Most = 1000;

        private readonly KeyValuePair<int, byte>[] shots;

        public ShotsEndedPacket() { shots = new KeyValuePair<int, byte>[0]; }
        internal ShotsEndedPacket(KeyValuePair<int, byte>[] shots) { this.shots = shots; }

        internal ShotsEndedPacket Without(Func<int, bool> owner)
        {
            var kept = shots.Select(s => s.Key).Distinct().Where(o => !owner(o)).ToHashSet();
            var rest = shots.Where(s => kept.Contains(s.Key)).ToArray();
            return rest.Length == shots.Length ? this : rest.Length == 0 ? null : new ShotsEndedPacket(rest);
        }

        public override PacketID ID
        {
            get { return PacketID.ShotsEnded; }
        }

        public override Packet CreateInstance()
        {
            return new ShotsEndedPacket();
        }

        protected override void Read(NReader rdr)
        {
            throw new System.NotSupportedException("no client sends it");
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write((short)shots.Length);
            foreach (var s in shots)
            {
                wtr.Write(s.Key);
                wtr.Write(s.Value);
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
