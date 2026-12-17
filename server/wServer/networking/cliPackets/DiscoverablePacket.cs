using db;
namespace wServer.networking.cliPackets
{
    public class DiscoverablePacket : ClientPacket
    {
        public bool Visible { get; set; }
        public short Icon { get; set; }

        public override PacketID ID
        {
            get { return PacketID.Discoverable; }
        }

        public override Packet CreateInstance()
        {
            return new DiscoverablePacket();
        }

        protected override void Read(NReader rdr)
        {
            Visible = rdr.ReadBoolean();
            Icon = rdr.ReadInt16();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Visible);
            wtr.Write(Icon);
        }
    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
