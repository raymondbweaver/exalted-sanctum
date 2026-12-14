using db;
namespace wServer.networking.svrPackets
{
    public class NewAbilityPacket : ServerPacket
    {
        public int Type { get; set; }

        public override PacketID ID
        {
            get { return PacketID.NewAbility; }
        }

        public override Packet CreateInstance()
        {
            return new NewAbilityPacket();
        }

        protected override void Read(NReader rdr)
        {
            Type = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Type);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
