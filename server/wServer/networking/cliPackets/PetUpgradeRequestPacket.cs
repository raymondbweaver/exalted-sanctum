using db;
namespace wServer.networking.cliPackets
{
    public class PetUpgradeRequestPacket : ClientPacket
    {
        public byte PetTransType { get; set; }
        public int PidOne { get; set; }
        public int PidTwo { get; set; }
        public int ObjectId { get; set; }
        public byte PaymentTransType { get; set; }
        public ObjectSlot[] Items { get; set; }

        public override PacketID ID
        {
            get { return PacketID.PetUpgradeRequest; }
        }

        public override Packet CreateInstance()
        {
            return new PetUpgradeRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            PetTransType = rdr.ReadByte();
            PidOne = rdr.ReadInt32();
            PidTwo = rdr.ReadInt32();
            ObjectId = rdr.ReadInt32();
            PaymentTransType = rdr.ReadByte();
            Items = new ObjectSlot[rdr.ReadCount16(7)];
            for (int i = 0; i < Items.Length; i++) Items[i] = ObjectSlot.Read(rdr);
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(PetTransType);
            wtr.Write(PidOne);
            wtr.Write(PidTwo);
            wtr.Write(ObjectId);
            wtr.Write(PaymentTransType);
            wtr.Write((short)Items.Length);
            foreach (var o in Items) o.Write(wtr);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
