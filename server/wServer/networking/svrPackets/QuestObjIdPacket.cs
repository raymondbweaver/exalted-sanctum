using db;
namespace wServer.networking.svrPackets
{
    public class QuestObjIdPacket : ServerPacket
    {
        public int ObjectID { get; set; }

        public int[] Bars { get; set; } = new int[0];

        public override PacketID ID
        {
            get { return PacketID.QuestObjId; }
        }

        public override Packet CreateInstance()
        {
            return new QuestObjIdPacket();
        }

        protected override void Read(NReader rdr)
        {
            ObjectID = rdr.ReadInt32();
            Bars = new int[rdr.ReadCountCompressed(1)];
            for (int i = 0; i < Bars.Length; i++) Bars[i] = rdr.ReadCompressed();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectID);
            wtr.WriteCompressed(Bars.Length);
            foreach (int id in Bars) wtr.WriteCompressed(id);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
