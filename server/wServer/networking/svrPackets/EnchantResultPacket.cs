using db;
namespace wServer.networking.svrPackets
{
    public class EnchantResultPacket : ServerPacket
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int Slot { get; set; }

        public override PacketID ID
        {
            get { return PacketID.EnchantResult; }
        }

        public override Packet CreateInstance()
        {
            return new EnchantResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Success = rdr.ReadBoolean();
            Message = rdr.ReadUTF();
            Slot = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Success);
            wtr.WriteUTF(Message ?? "");
            wtr.Write(Slot);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
