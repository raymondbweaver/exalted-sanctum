using db;
namespace wServer.networking.cliPackets
{
    public class ReskinPacket : ClientPacket
    {
        public int SkinType { get; set; }

        public override PacketID ID
        {
            get { return PacketID.Reskin; }
        }

        public override Packet CreateInstance()
        {
            return new ReskinPacket();
        }

        protected override void Read(NReader rdr)
        {
            SkinType = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(SkinType);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
