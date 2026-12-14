using db;
namespace wServer.networking.svrPackets
{
    public class ActivePetPacket : ServerPacket
    {
        public int InstanceId { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ActivePet; }
        }

        public override Packet CreateInstance()
        {
            return new ActivePetPacket();
        }

        protected override void Read(NReader rdr)
        {
            InstanceId = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(InstanceId);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
