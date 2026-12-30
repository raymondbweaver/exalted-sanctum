using db;

namespace wServer.networking.svrPackets
{
    public class PluginPanelPacket : ServerPacket
    {
        private readonly byte[] body;

        public PluginPanelPacket() { body = new byte[0]; }
        internal PluginPanelPacket(byte[] body) { this.body = body; }

        public override PacketID ID
        {
            get { return PacketID.PluginPanel; }
        }

        public override Packet CreateInstance()
        {
            return new PluginPanelPacket();
        }

        protected override void Read(NReader rdr)
        {
            throw new System.NotSupportedException("the client's 111 is PluginPressPacket");
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(body);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
