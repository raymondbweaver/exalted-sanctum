namespace ExaltedSanctum.Protocol
{

    public sealed class LoginCalendarRequestPacket : ClientPacket
    {
        public const byte Fetch = 0, Claim = 1, ClaimAll = 2;
        public byte Action;
        public int Day;
        public override PacketId Id { get { return PacketId.LoginCalendarRequest; } }
        public override void Write(PacketWriter w) { w.Write(Action); w.Write(Day); }
    }

    public sealed class LoginCalendarPacket : ServerPacket
    {
        public string Month = "", Message = "";
        public int DaysCounted, Claimed, SecondsLeft, ClaimedNow;
        public int[] Items = new int[0], Quantities = new int[0];
        public override PacketId Id { get { return PacketId.LoginCalendar; } }
        public override void Read(PacketReader r)
        {
            Month = r.ReadUTF();
            DaysCounted = r.ReadInt32(); Claimed = r.ReadInt32(); SecondsLeft = r.ReadInt32();
            int n = r.ReadInt16();
            Items = new int[n]; Quantities = new int[n];
            for (int i = 0; i < n; i++) { Items[i] = r.ReadInt32(); Quantities[i] = r.ReadInt32(); }
            ClaimedNow = r.ReadByte();
            Message = r.ReadUTF();
        }

        public bool IsClaimed(int day) { return day >= 1 && day <= 31 && (Claimed & (1 << (day - 1))) != 0; }
        public bool Ready(int day) { return day <= DaysCounted && !IsClaimed(day) && day <= Items.Length && Items[day - 1] != 0; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
