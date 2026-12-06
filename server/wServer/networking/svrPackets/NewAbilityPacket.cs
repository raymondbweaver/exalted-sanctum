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
// Last modified by raymond at 12:52 AM EST December 6th, 2026
