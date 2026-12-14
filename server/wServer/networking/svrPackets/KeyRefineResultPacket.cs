using db;
namespace wServer.networking.svrPackets
{
    public class KeyRefineResultPacket : ServerPacket
    {
        public bool Success { get; set; }
        public int ObjectId { get; set; }
        public int SlotId { get; set; }
        public int ItemType { get; set; }
        public string Data { get; set; }

        public override PacketID ID
        {
            get { return PacketID.KeyRefineResult; }
        }

        public override Packet CreateInstance()
        {
            return new KeyRefineResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Success = rdr.ReadBoolean();
            ObjectId = rdr.ReadInt32();
            SlotId = rdr.ReadInt32();
            ItemType = rdr.ReadInt32();
            Data = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Success);
            wtr.Write(ObjectId);
            wtr.Write(SlotId);
            wtr.Write(ItemType);
            wtr.WriteUTF(Data ?? "");
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
