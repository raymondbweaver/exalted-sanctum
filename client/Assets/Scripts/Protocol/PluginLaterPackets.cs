namespace ExaltedSanctum.Protocol
{

    public sealed class PluginBeneathPacket : ServerPacket
    {
        public PluginBeneathMessage Message;
        public string Wrong;
        public override PacketId Id { get { return PacketId.PluginBeneath; } }
        public override void Read(PacketReader r) { Message = PluginBeneathMessage.Read(r.ReadBytes(r.Remaining), out Wrong); }
    }

    public sealed class PluginTrailPacket : ServerPacket
    {
        public PluginTrailMessage Message;
        public string Wrong;
        public override PacketId Id { get { return PacketId.PluginTrail; } }
        public override void Read(PacketReader r) { Message = PluginTrailMessage.Read(r.ReadBytes(r.Remaining), out Wrong); }
    }

    public sealed class PluginMusicPacket : ServerPacket
    {
        public PluginMusicMessage Message;
        public string Wrong;
        public override PacketId Id { get { return PacketId.PluginMusic; } }
        public override void Read(PacketReader r) { Message = PluginMusicMessage.Read(r.ReadBytes(r.Remaining), out Wrong); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
