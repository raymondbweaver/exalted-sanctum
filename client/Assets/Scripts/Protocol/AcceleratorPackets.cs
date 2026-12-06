namespace ExaltedSanctum.Protocol
{
    public sealed class AcceleratorsPacket : ServerPacket
    {
        public sealed class Entry { public string Id = "", Labels = "", Display = ""; public float Mult; public int Seconds; }
        public Entry[] Entries = new Entry[0];
        public override PacketId Id { get { return PacketId.Accelerators; } }
        public override void Read(PacketReader r)
        {
            Entries = new Entry[r.ReadByte()];
            for (int i = 0; i < Entries.Length; i++)
                Entries[i] = new Entry { Id = r.ReadUTF(), Labels = r.ReadUTF(), Display = r.ReadUTF(), Mult = r.ReadSingle(), Seconds = r.ReadInt32() };
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
