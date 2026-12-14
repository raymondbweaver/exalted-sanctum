using db;
namespace wServer.networking.svrPackets
{
    public class ChestResultPacket : ServerPacket
    {
        public int[] Items { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ChestResult; }
        }

        public override Packet CreateInstance()
        {
            return new ChestResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Items = new int[rdr.ReadInt16()];
            for (int i = 0; i < Items.Length; i++) Items[i] = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write((short)Items.Length);
            foreach (var i in Items) wtr.Write(i);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
