using db;
namespace wServer.networking.cliPackets
{
    public class ChestContentsRequestPacket : ClientPacket
    {
        public int ObjectType { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ChestContentsRequest; }
        }

        public override Packet CreateInstance()
        {
            return new ChestContentsRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            ObjectType = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectType);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
