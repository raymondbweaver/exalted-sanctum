using System.Collections.Generic;
using db;

namespace wServer.networking.cliPackets
{
    public class KeyRefinePacket : ClientPacket
    {
        public int ObjectId { get; set; }
        public int SlotId { get; set; }
        public int ItemType { get; set; }
        public short Action { get; set; }
        public List<byte> Locked { get; set; } = new List<byte>();

        public override PacketID ID
        {
            get { return PacketID.KeyRefine; }
        }

        public override Packet CreateInstance()
        {
            return new KeyRefinePacket();
        }

        protected override void Read(NReader rdr)
        {
            ObjectId = rdr.ReadInt32();
            SlotId = rdr.ReadInt32();
            ItemType = rdr.ReadInt32();
            Action = rdr.ReadInt16();
            int n = rdr.ReadByte();
            Locked = new List<byte>(n);
            for (int i = 0; i < n; i++) Locked.Add(rdr.ReadByte());
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectId);
            wtr.Write(SlotId);
            wtr.Write(ItemType);
            wtr.Write(Action);
            wtr.Write((byte)Locked.Count);
            foreach (var l in Locked) wtr.Write(l);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
