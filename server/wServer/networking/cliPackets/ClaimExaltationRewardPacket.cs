using db;
namespace wServer.networking.cliPackets
{
    public class ClaimExaltationRewardPacket : ClientPacket
    {
        public override PacketID ID
        {
            get { return PacketID.ClaimExaltationReward; }
        }

        public override Packet CreateInstance()
        {
            return new ClaimExaltationRewardPacket();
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
