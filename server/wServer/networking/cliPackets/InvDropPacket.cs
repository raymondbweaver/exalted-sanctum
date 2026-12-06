namespace wServer.networking.cliPackets
{
    public class InvDropPacket : ClientPacket
    {
        public ObjectSlot Slot { get; set; }

        public override PacketID ID
        {
            get { return PacketID.InvDrop; }
        }

        public override Packet CreateInstance()
        {
            return new InvDropPacket();
        }

        protected override void Read(NReader rdr)
        {
            Slot = ObjectSlot.Read(rdr);
        }

        protected override void Write(NWriter wtr)
        {
            Slot.Write(wtr);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
