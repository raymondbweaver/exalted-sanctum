using db;
namespace wServer.networking.cliPackets
{
    public class CreatePacket : ClientPacket
    {
        public ushort ObjectType { get; set; }
        public ushort SkinType { get; set; }

        public override PacketID ID
        {
            get { return PacketID.Create; }
        }

        public override Packet CreateInstance()
        {
            return new CreatePacket();
        }

        protected override void Read(NReader rdr)
        {
            ObjectType = rdr.ReadUInt16();
            if (rdr.BaseStream.Length - rdr.BaseStream.Position >= 2) SkinType = rdr.ReadUInt16();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectType);
            wtr.Write(SkinType);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
