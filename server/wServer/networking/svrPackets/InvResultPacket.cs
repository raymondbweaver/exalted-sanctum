using db;
namespace wServer.networking.svrPackets
{
    public class InvResultPacket : ServerPacket
    {
        public int Result { get; set; }

        public override PacketID ID
        {
            get { return PacketID.InvResult; }
        }

        public override Packet CreateInstance()
        {
            return new InvResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Result = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Result);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
