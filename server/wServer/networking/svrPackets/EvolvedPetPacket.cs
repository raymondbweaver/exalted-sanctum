using db;
namespace wServer.networking.svrPackets
{
    public class EvolvedPetPacket : ServerPacket
    {
        public int PetId { get; set; }
        public int InitialSkin { get; set; }
        public int FinalSkin { get; set; }

        public override PacketID ID
        {
            get { return PacketID.EvolvedPet; }
        }

        public override Packet CreateInstance()
        {
            return new EvolvedPetPacket();
        }

        protected override void Read(NReader rdr)
        {
            PetId = rdr.ReadInt32();
            InitialSkin = rdr.ReadInt32();
            FinalSkin = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(PetId);
            wtr.Write(InitialSkin);
            wtr.Write(FinalSkin);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
