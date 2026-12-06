namespace wServer.networking.cliPackets
{
    public class SwitchAbilityPacket : ClientPacket
    {
        public int Time { get; set; }
        public Position Position { get; set; }

        public override PacketID ID
        {
            get { return PacketID.SwitchAbility; }
        }

        public override Packet CreateInstance()
        {
            return new SwitchAbilityPacket();
        }

        protected override void Read(NReader rdr)
        {
            Time = rdr.ReadInt32();
            Position = Position.Read(rdr);
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Time);
            Position.Write(wtr);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
