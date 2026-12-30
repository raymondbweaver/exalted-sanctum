namespace ExaltedSanctum.Protocol
{
    public sealed class PluginLookPacket : ServerPacket
    {
        public PluginLookMessage Message;
        public string Wrong;
        public override PacketId Id { get { return PacketId.PluginLook; } }
        public override void Read(PacketReader r) { Message = PluginLookMessage.Read(r.ReadBytes(r.Remaining), out Wrong); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
