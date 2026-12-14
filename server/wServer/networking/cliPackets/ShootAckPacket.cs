using db;
namespace wServer.networking.cliPackets
{
    public class ShootAckPacket : ClientPacket
    {
        public int Time { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ShootAck; }
        }

        public override Packet CreateInstance()
        {
            return new ShootAckPacket();
        }

        protected override void Read(NReader rdr)
        {
            Time = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Time);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
