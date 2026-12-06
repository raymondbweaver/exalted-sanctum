namespace wServer.networking.cliPackets
{
    public class RequestTradePacket : ClientPacket
    {
        public string Name { get; set; }

        public override PacketID ID
        {
            get { return PacketID.RequestTrade; }
        }

        public override Packet CreateInstance()
        {
            return new RequestTradePacket();
        }

        protected override void Read(NReader rdr)
        {
            Name = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(Name);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
