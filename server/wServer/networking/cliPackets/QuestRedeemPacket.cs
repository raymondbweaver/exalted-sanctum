using db;
namespace wServer.networking.cliPackets
{
    public class QuestRedeemPacket : ClientPacket
    {
        public string QuestId { get; set; }
        public int Item { get; set; }
        public ObjectSlot[] Slots { get; set; }

        public override PacketID ID
        {
            get { return PacketID.QuestRedeem; }
        }

        public override Packet CreateInstance()
        {
            return new QuestRedeemPacket();
        }

        protected override void Read(NReader rdr)
        {
            QuestId = rdr.ReadUTF();
            Item = rdr.ReadInt32();
            Slots = new ObjectSlot[rdr.ReadCount16(7)];
            for (int i = 0; i < Slots.Length; i++) Slots[i] = ObjectSlot.Read(rdr);
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(QuestId);
            wtr.Write(Item);
            wtr.Write((short)Slots.Length);
            foreach (var s in Slots) s.Write(wtr);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
