using db;
namespace wServer.networking.svrPackets
{
    public class MarketTradeResultPacket : ServerPacket
    {
        public string ResultMessage { get; set; }
        public bool Success { get; set; }

        public override PacketID ID
        {
            get { return PacketID.MarketTradeResult; }
        }

        public override Packet CreateInstance()
        {
            return new MarketTradeResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Success = rdr.ReadBoolean();
            ResultMessage = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Success);
            wtr.WriteUTF(ResultMessage);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
