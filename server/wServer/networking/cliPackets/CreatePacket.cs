using db;
namespace wServer.networking.cliPackets
{
    public class CreatePacket : ClientPacket
    {
        public ushort ObjectType { get; set; }
        public ushort SkinType { get; set; }
        public bool FirstFlag { get; set; }
        public bool Seasonal { get; set; }
        public bool Upgrades { get; set; }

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
            if (rdr.BaseStream.Length - rdr.BaseStream.Position >= 3)
            {
                FirstFlag = rdr.ReadBoolean();
                Seasonal = rdr.ReadBoolean();
                Upgrades = rdr.ReadBoolean();
            }
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectType);
            wtr.Write(SkinType);
            wtr.Write(FirstFlag);
            wtr.Write(Seasonal);
            wtr.Write(Upgrades);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
