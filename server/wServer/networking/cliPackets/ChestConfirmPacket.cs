using db;
namespace wServer.networking.cliPackets
{
    public class ChestConfirmPacket : ClientPacket
    {
        public bool Confirm { get; set; }
        public int ObjectId { get; set; }
        public int SlotId { get; set; }
        public int ObjectType { get; set; }
        public short Choice { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ChestConfirm; }
        }

        public override Packet CreateInstance()
        {
            return new ChestConfirmPacket();
        }

        protected override void Read(NReader rdr)
        {
            Confirm = rdr.ReadBoolean();
            ObjectId = rdr.ReadInt32();
            SlotId = rdr.ReadInt32();
            ObjectType = rdr.ReadInt32();
            Choice = rdr.ReadInt16();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Confirm);
            wtr.Write(ObjectId);
            wtr.Write(SlotId);
            wtr.Write(ObjectType);
            wtr.Write(Choice);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
