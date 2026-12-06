namespace ExaltedSanctum.Protocol
{
    public sealed class EntranceRequestPacket : ClientPacket
    {
        public byte Mode;
        public int Type;
        public override PacketId Id { get { return PacketId.EntranceRequest; } }
        public override void Write(PacketWriter w) { w.Write(Mode); w.Write(Type); }
    }

    public sealed class EntranceResultPacket : ServerPacket
    {
        public byte Mode;
        public bool Success;
        public int Type, Chosen;
        public string Message;
        public int[] Owned = new int[0];
        public override PacketId Id { get { return PacketId.EntranceResult; } }
        public override void Read(PacketReader r)
        {
            Mode = r.ReadByte();
            Success = r.ReadByte() != 0;
            Type = r.ReadInt32();
            Message = r.ReadUTF();
            Chosen = r.ReadInt32();
            Owned = new int[r.ReadInt16()];
            for (int i = 0; i < Owned.Length; i++) Owned[i] = r.ReadInt32();
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
