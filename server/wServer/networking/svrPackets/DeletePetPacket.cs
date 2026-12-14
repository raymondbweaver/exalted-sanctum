using db;
namespace wServer.networking.svrPackets
{
    public class DeletePetPacket : ServerPacket
    {
        public int PetId { get; set; }

        public override PacketID ID
        {
            get { return PacketID.DeletePet; }
        }

        public override Packet CreateInstance()
        {
            return new DeletePetPacket();
        }

        protected override void Read(NReader rdr)
        {
            PetId = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(PetId);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
