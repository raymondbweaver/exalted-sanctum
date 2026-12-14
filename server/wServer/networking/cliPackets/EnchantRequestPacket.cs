using db;
namespace wServer.networking.cliPackets
{
    public class EnchantRequestPacket : ClientPacket
    {
        public byte Mode { get; set; }
        public int Slot { get; set; }
        public int ObjectType { get; set; }
        public int LockMask { get; set; }
        public int ArtifactSlot { get; set; } = -1;
        public int ArtifactType { get; set; } = -1;
        public byte ArtifactFrom { get; set; }

        public override PacketID ID
        {
            get { return PacketID.EnchantRequest; }
        }

        public override Packet CreateInstance()
        {
            return new EnchantRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            Mode = rdr.ReadByte();
            Slot = rdr.ReadInt32();
            ObjectType = rdr.ReadInt32();
            LockMask = rdr.ReadInt32();
            if (rdr.BaseStream.Length - rdr.BaseStream.Position >= 8)
            {
                ArtifactSlot = rdr.ReadInt32();
                ArtifactType = rdr.ReadInt32();
                if (rdr.BaseStream.Length - rdr.BaseStream.Position >= 1) ArtifactFrom = rdr.ReadByte();
            }
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Mode);
            wtr.Write(Slot);
            wtr.Write(ObjectType);
            wtr.Write(LockMask);
            wtr.Write(ArtifactSlot);
            wtr.Write(ArtifactType);
            wtr.Write(ArtifactFrom);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
