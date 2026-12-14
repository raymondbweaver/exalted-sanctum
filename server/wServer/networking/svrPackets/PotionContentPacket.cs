using db;
namespace wServer.networking.svrPackets
{
    public class PotionContentPacket : ServerPacket
    {
        public int ObjectId { get; set; }
        public int[] Items { get; set; }
        public int NextMax { get; set; } = -1;
        public int UpgradeCost { get; set; } = -1;

        public override PacketID ID
        {
            get { return PacketID.PotionContent; }
        }

        public override Packet CreateInstance()
        {
            return new PotionContentPacket();
        }

        protected override void Read(NReader rdr)
        {
            ObjectId = rdr.ReadInt32();
            Items = new int[rdr.ReadInt16()];
            for (int i = 0; i < Items.Length; i++) Items[i] = rdr.ReadInt32();
            NextMax = rdr.ReadInt32();
            UpgradeCost = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectId);
            wtr.Write((short)Items.Length);
            for (int i = 0; i < Items.Length; i++) wtr.Write(Items[i]);
            wtr.Write(NextMax);
            wtr.Write(UpgradeCost);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
