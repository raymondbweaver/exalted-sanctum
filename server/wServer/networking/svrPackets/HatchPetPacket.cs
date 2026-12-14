using db;
namespace wServer.networking.svrPackets
{
    public class HatchPetPacket : ServerPacket
    {
        public string PetName { get; set; }
        public int PetSkin { get; set; }
        public int ItemType { get; set; }

        public override PacketID ID
        {
            get { return PacketID.HatchPet; }
        }

        public override Packet CreateInstance()
        {
            return new HatchPetPacket();
        }

        protected override void Read(NReader rdr)
        {
            PetName = rdr.ReadUTF();
            PetSkin = rdr.ReadInt32();
            ItemType = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(PetName);
            wtr.Write(PetSkin);
            wtr.Write(ItemType);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
