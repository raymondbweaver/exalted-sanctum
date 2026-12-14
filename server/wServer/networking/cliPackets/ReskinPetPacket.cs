using db;
namespace wServer.networking.cliPackets
{
    public class ReskinPetPacket : ClientPacket
    {
        public int PetId { get; set; }
        public int SkinType { get; set; }
        public byte PaymentTransType { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ReskinPet; }
        }

        public override Packet CreateInstance()
        {
            return new ReskinPetPacket();
        }

        protected override void Read(NReader rdr)
        {
            PetId = rdr.ReadInt32();
            SkinType = rdr.ReadInt32();
            PaymentTransType = rdr.ReadByte();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(PetId);
            wtr.Write(SkinType);
            wtr.Write(PaymentTransType);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
