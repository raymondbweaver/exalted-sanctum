using db;
namespace wServer.networking.svrPackets
{
    public class PetUpgradeResultPacket : ServerPacket
    {
        public byte PetTransType { get; set; }
        public bool Success { get; set; }
        public int PetId { get; set; }
        public string Message { get; set; }

        public override PacketID ID
        {
            get { return PacketID.PetUpgradeResult; }
        }

        public override Packet CreateInstance()
        {
            return new PetUpgradeResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            PetTransType = rdr.ReadByte();
            Success = rdr.ReadByte() != 0;
            PetId = rdr.ReadInt32();
            Message = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(PetTransType);
            wtr.Write((byte)(Success ? 1 : 0));
            wtr.Write(PetId);
            wtr.WriteUTF(Message ?? "");
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
