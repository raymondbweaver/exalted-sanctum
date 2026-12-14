using db;
namespace wServer.networking.cliPackets
{
    public class UpdateAckPacket : ClientPacket
    {
        public override PacketID ID
        {
            get { return PacketID.UpdateAck; }
        }

        public override Packet CreateInstance()
        {
            return new UpdateAckPacket();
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
