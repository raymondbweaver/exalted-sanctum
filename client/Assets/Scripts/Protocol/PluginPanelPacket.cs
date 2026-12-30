namespace ExaltedSanctum.Protocol
{
    public sealed class PluginPanelPacket : ServerPacket
    {
        public PluginPanelMessage Message;
        public string Wrong;
        public override PacketId Id { get { return PacketId.PluginPanel; } }
        public override void Read(PacketReader r) { Message = PluginPanelMessage.Read(r.ReadBytes(r.Remaining), out Wrong); }
    }

    public sealed class PluginPressPacket : ClientPacket
    {
        public int Device;
        public byte Button;
        public override PacketId Id { get { return PacketId.PluginPanel; } }
        public override void Write(PacketWriter w) { w.Write(Device); w.Write(Button); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
