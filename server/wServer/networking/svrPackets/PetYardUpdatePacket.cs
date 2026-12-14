using db;
namespace wServer.networking.svrPackets
{
    public class PetYardUpdatePacket : ServerPacket
    {
        public int Type { get; set; }
        public int[] OwnedSkins { get; set; }
        public int Favorite { get; set; }

        public override PacketID ID
        {
            get { return PacketID.PetYardUpdate; }
        }

        public override Packet CreateInstance()
        {
            return new PetYardUpdatePacket();
        }

        protected override void Read(NReader rdr)
        {
            Type = rdr.ReadInt32();
            OwnedSkins = new int[rdr.ReadInt16()];
            for (int i = 0; i < OwnedSkins.Length; i++) OwnedSkins[i] = rdr.ReadInt32();
            Favorite = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Type);
            var skins = OwnedSkins ?? new int[0];
            wtr.Write((short)skins.Length);
            foreach (var s in skins) wtr.Write(s);
            wtr.Write(Favorite);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
