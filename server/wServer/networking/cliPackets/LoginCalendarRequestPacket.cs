using db;
namespace wServer.networking.cliPackets
{
    public class LoginCalendarRequestPacket : ClientPacket
    {
        public const byte Fetch = 0, Claim = 1, ClaimAll = 2;
        public byte Action { get; set; }
        public int Day { get; set; }

        public override PacketID ID
        {
            get { return PacketID.LoginCalendarRequest; }
        }

        public override Packet CreateInstance()
        {
            return new LoginCalendarRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            Action = rdr.ReadByte();
            Day = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Action);
            wtr.Write(Day);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
