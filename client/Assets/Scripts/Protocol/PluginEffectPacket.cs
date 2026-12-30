namespace ExaltedSanctum.Protocol
{
    public sealed class PluginEffectPacket : ServerPacket
    {
        public PluginEffectMessage Message;
        public string Wrong;
        public override PacketId Id { get { return PacketId.PluginEffect; } }
        public override void Read(PacketReader r) { Message = PluginEffectMessage.Read(r.ReadBytes(r.Remaining), out Wrong); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
