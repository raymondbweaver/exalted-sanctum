using db;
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
// Last modified by raymond at 1:10 AM EST December 14th, 2026
