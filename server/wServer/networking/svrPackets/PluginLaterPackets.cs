using db;
using ExaltedSanctum.Protocol;

namespace wServer.networking.svrPackets
{
    public abstract class PluginBodyPacket : ServerPacket
    {
        private readonly byte[] body;
        protected PluginBodyPacket(byte[] body) { this.body = body; }
        protected override void Read(NReader rdr) { throw new System.NotSupportedException("no client sends it"); }
        protected override void Write(NWriter wtr) { wtr.Write(body); }
    }

    public class PluginBeneathPacket : PluginBodyPacket
    {
        public PluginBeneathPacket() : base(new byte[0]) { }
        internal PluginBeneathPacket(PluginBeneathMessage message) : base(message.ToBytes()) { }
        public override PacketID ID { get { return PacketID.PluginBeneath; } }
        public override Packet CreateInstance() { return new PluginBeneathPacket(); }
    }

    public class PluginMusicPacket : PluginBodyPacket
    {
        public PluginMusicPacket() : base(new byte[0]) { }
        internal PluginMusicPacket(PluginMusicMessage message) : base(message.ToBytes()) { }
        public override PacketID ID { get { return PacketID.PluginMusic; } }
        public override Packet CreateInstance() { return new PluginMusicPacket(); }
    }

    public class PluginTrailPacket : PluginBodyPacket
    {
        public PluginTrailPacket() : base(new byte[0]) { }
        internal PluginTrailPacket(byte[] body) : base(body) { }
        public override PacketID ID { get { return PacketID.PluginTrail; } }
        public override Packet CreateInstance() { return new PluginTrailPacket(); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
