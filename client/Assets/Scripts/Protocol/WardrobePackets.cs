namespace ExaltedSanctum.Protocol
{

    public sealed class ReskinPacket : ClientPacket
    {
        public int SkinType;
        public override PacketId Id { get { return PacketId.Reskin; } }
        public override void Write(PacketWriter w) { w.Write(SkinType); }
    }

    public sealed class BuySkinPacket : ClientPacket
    {
        public int SkinType;
        public override PacketId Id { get { return PacketId.BuySkin; } }
        public override void Write(PacketWriter w) { w.Write(SkinType); }
    }

    public sealed class SkinResultPacket : ServerPacket
    {
        public byte Kind;
        public bool Success;
        public int SkinType;
        public string Message;
        public override PacketId Id { get { return PacketId.SkinResult; } }
        public override void Read(PacketReader r) { Kind = r.ReadByte(); Success = r.ReadByte() != 0; SkinType = r.ReadInt32(); Message = r.ReadUTF(); }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
