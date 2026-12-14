using db;
namespace wServer.networking.svrPackets
{
    public class VaultContentPacket : ServerPacket
    {
        public int ObjectId { get; set; }
        public int[] Items { get; set; }
        public string[] Datas { get; set; }
        public int UpgradeCost { get; set; }
        public int UpgradeCurrency { get; set; }

        public override PacketID ID
        {
            get { return PacketID.VaultContent; }
        }

        public override Packet CreateInstance()
        {
            return new VaultContentPacket();
        }

        protected override void Read(NReader rdr)
        {
            ObjectId = rdr.ReadInt32();
            Items = new int[rdr.ReadInt16()];
            Datas = new string[Items.Length];
            for (int i = 0; i < Items.Length; i++)
            {
                Items[i] = rdr.ReadInt32();
                Datas[i] = rdr.ReadUTF();
            }
            UpgradeCost = rdr.ReadInt32();
            UpgradeCurrency = rdr.ReadByte();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectId);
            wtr.Write((short)Items.Length);
            for (int i = 0; i < Items.Length; i++)
            {
                wtr.Write(Items[i]);
                wtr.WriteUTF(Datas[i]);
            }
            wtr.Write(UpgradeCost);
            wtr.Write((byte)UpgradeCurrency);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
