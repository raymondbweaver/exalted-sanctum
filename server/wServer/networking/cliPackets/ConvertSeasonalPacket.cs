using db;
namespace wServer.networking.cliPackets
{
    public class ConvertSeasonalPacket : ClientPacket
    {
        public override PacketID ID
        {
            get { return PacketID.ConvertSeasonal; }
        }

        public override Packet CreateInstance()
        {
            return new ConvertSeasonalPacket();
        }

        protected override void Read(NReader rdr) { }

        protected override void Write(NWriter wtr) { }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
