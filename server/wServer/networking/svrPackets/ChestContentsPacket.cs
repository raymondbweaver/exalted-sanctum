using db;
namespace wServer.networking.svrPackets
{
    public class ChestContentsPacket : ServerPacket
    {
        public const byte Normal = 1, Selection = 2, Random = 3;

        public int ObjectType { get; set; }
        public byte Kind { get; set; }
        public int[] Items { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ChestContents; }
        }

        public override Packet CreateInstance()
        {
            return new ChestContentsPacket();
        }

        protected override void Read(NReader rdr)
        {
            ObjectType = rdr.ReadInt32();
            Kind = rdr.ReadByte();
            Items = new int[rdr.ReadInt16()];
            for (int i = 0; i < Items.Length; i++) Items[i] = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectType);
            wtr.Write(Kind);
            wtr.Write((short)Items.Length);
            foreach (var i in Items) wtr.Write(i);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
