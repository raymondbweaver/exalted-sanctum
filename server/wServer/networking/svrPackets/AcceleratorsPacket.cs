using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using db;

namespace wServer.networking.svrPackets
{
    public class AcceleratorsPacket : ServerPacket
    {
        public List<Accelerator> Running { get; set; }
        public long Now { get; set; }

        public override PacketID ID
        {
            get { return PacketID.Accelerators; }
        }

        public override Packet CreateInstance()
        {
            return new AcceleratorsPacket();
        }

        protected override void Read(NReader rdr)
        {
        }

        protected override void Write(NWriter wtr)
        {
            var list = Running ?? new List<Accelerator>();
            wtr.Write((byte)list.Count);
            foreach (var a in list)
            {
                wtr.WriteUTF(a.Id);
                wtr.WriteUTF(a.Labels);
                wtr.WriteUTF(a.Display);
                wtr.Write(a.Mult);
                wtr.Write(a.Season > 0 ? -1 : (int)System.Math.Max(0, System.Math.Min(int.MaxValue, a.EndUnix - Now)));
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
