using db;
namespace wServer.networking.cliPackets
{
    public class ViewRadiusPacket : ClientPacket
    {
        public byte Radius { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ViewRadius; }
        }

        public override Packet CreateInstance()
        {
            return new ViewRadiusPacket();
        }

        protected override void Read(NReader rdr)
        {
            Radius = rdr.ReadByte();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Radius);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
