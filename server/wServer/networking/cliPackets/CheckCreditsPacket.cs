using db;
namespace wServer.networking.cliPackets
{
    public class CheckCreditsPacket : ClientPacket
    {
        public override PacketID ID
        {
            get { return PacketID.CheckCredits; }
        }

        public override Packet CreateInstance()
        {
            return new CheckCreditsPacket();
        }

        protected override void Read(NReader rdr)
        {
        }

        protected override void Write(NWriter wtr)
        {
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
