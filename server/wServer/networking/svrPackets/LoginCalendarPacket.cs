using db;
namespace wServer.networking.svrPackets
{
    public class LoginCalendarPacket : ServerPacket
    {
        public string Month { get; set; }
        public int DaysCounted { get; set; }
        public int Claimed { get; set; }
        public int SecondsLeft { get; set; }
        public int[] Items { get; set; }
        public int[] Quantities { get; set; }
        public byte ClaimedNow { get; set; }
        public string Message { get; set; }

        public override PacketID ID
        {
            get { return PacketID.LoginCalendar; }
        }

        public override Packet CreateInstance()
        {
            return new LoginCalendarPacket();
        }

        protected override void Read(NReader rdr)
        {
            Month = rdr.ReadUTF();
            DaysCounted = rdr.ReadInt32();
            Claimed = rdr.ReadInt32();
            SecondsLeft = rdr.ReadInt32();
            int n = rdr.ReadInt16();
            Items = new int[n];
            Quantities = new int[n];
            for (int i = 0; i < n; i++) { Items[i] = rdr.ReadInt32(); Quantities[i] = rdr.ReadInt32(); }
            ClaimedNow = rdr.ReadByte();
            Message = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(Month ?? "");
            wtr.Write(DaysCounted);
            wtr.Write(Claimed);
            wtr.Write(SecondsLeft);
            var items = Items ?? new int[0];
            wtr.Write((short)items.Length);
            for (int i = 0; i < items.Length; i++) { wtr.Write(items[i]); wtr.Write(Quantities[i]); }
            wtr.Write(ClaimedNow);
            wtr.WriteUTF(Message ?? "");
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
