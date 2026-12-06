namespace ExaltedSanctum.Protocol
{

    public static class ChestKind
    {
        public const byte None = 0, Normal = 1, Selection = 2, Random = 3, NormalCls = 6, SelectionCls = 7, RandomCls = 8;
        public static bool IsSelection(byte k) { return k == Selection || k == SelectionCls; }
        public static bool IsRandom(byte k) { return k == Random || k == RandomCls; }
    }

    public sealed class ChestContentsRequestPacket : ClientPacket
    {
        public int ObjectType;
        public override PacketId Id { get { return PacketId.ChestContentsRequest; } }
        public override void Write(PacketWriter w) { w.Write(ObjectType); }
    }

    public sealed class ChestContentsPacket : ServerPacket
    {
        public int ObjectType;
        public byte Kind;
        public int[] Items = new int[0];
        public override PacketId Id { get { return PacketId.ChestContents; } }
        public override void Read(PacketReader r)
        {
            ObjectType = r.ReadInt32();
            Kind = r.ReadByte();
            Items = new int[r.ReadInt16()];
            for (int i = 0; i < Items.Length; i++) Items[i] = r.ReadInt32();
        }
    }

    public sealed class ChestConfirmPacket : ClientPacket
    {
        public bool Confirm = true;
        public int ObjectId, SlotId, ObjectType;
        public short Choice;
        public override PacketId Id { get { return PacketId.ChestConfirm; } }
        public override void Write(PacketWriter w) { w.Write(Confirm); w.Write(ObjectId); w.Write(SlotId); w.Write(ObjectType); w.Write(Choice); }
    }

    public sealed class ChestResultPacket : ServerPacket
    {
        public int[] Items = new int[0];
        public override PacketId Id { get { return PacketId.ChestResult; } }
        public override void Read(PacketReader r)
        {
            Items = new int[r.ReadInt16()];
            for (int i = 0; i < Items.Length; i++) Items[i] = r.ReadInt32();
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
