using db;
using ExaltedSanctum.Protocol;

namespace wServer.networking.svrPackets
{
    public class PluginEffectPacket : ServerPacket
    {
        private readonly byte[] body;

        public PluginEffectPacket() { body = new byte[0]; }
        internal PluginEffectPacket(PluginEffectMessage message) { body = message.ToBytes(); }

        public override PacketID ID
        {
            get { return PacketID.PluginEffect; }
        }

        public override Packet CreateInstance()
        {
            return new PluginEffectPacket();
        }

        protected override void Read(NReader rdr)
        {
            throw new System.NotSupportedException("no client sends it");
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(body);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
