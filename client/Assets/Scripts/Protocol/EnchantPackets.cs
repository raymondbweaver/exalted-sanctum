namespace ExaltedSanctum.Protocol
{

    public sealed class EnchantRequestPacket : ClientPacket
    {
        public byte Mode;
        public int Slot = -1, ObjectType = -1, LockMask, ArtifactSlot = -1, ArtifactType = -1;
        public byte ArtifactFrom;
        public override PacketId Id { get { return PacketId.EnchantRequest; } }
        public override void Write(PacketWriter w) { w.Write(Mode); w.Write(Slot); w.Write(ObjectType); w.Write(LockMask); w.Write(ArtifactSlot); w.Write(ArtifactType); w.Write(ArtifactFrom); }
    }

    public sealed class EnchantStatePacket : ServerPacket
    {
        public int[] Dust = new int[3], Caps = new int[3];
        public bool TutorialDone = true;
        public override PacketId Id { get { return PacketId.EnchantState; } }
        public override void Read(PacketReader r)
        {
            int n = r.ReadInt16();
            Dust = new int[n];
            Caps = new int[n];
            for (int i = 0; i < n; i++) { Dust[i] = r.ReadInt32(); Caps[i] = r.ReadInt32(); }
            TutorialDone = r.Remaining < 1 || r.ReadBool();
        }
    }

    public sealed class EnchantResultPacket : ServerPacket
    {
        public bool Success;
        public string Message = "";
        public int Slot;
        public override PacketId Id { get { return PacketId.EnchantResult; } }
        public override void Read(PacketReader r) { Success = r.ReadBool(); Message = r.ReadUTF(); Slot = r.ReadInt32(); }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
