using db;
namespace wServer.networking.svrPackets
{
    public class DeathPacket : ServerPacket
    {
        public int AccountId { get; set; }
        public int CharId { get; set; }
        public string Killer { get; set; }
        public long AlxpBefore { get; set; }
        public long AlxpAfter { get; set; }

        public override PacketID ID
        {
            get { return PacketID.Death; }
        }

        public override Packet CreateInstance()
        {
            return new DeathPacket();
        }

        protected override void Read(NReader rdr)
        {
            AccountId = rdr.ReadInt32();
            CharId = rdr.ReadInt32();
            Killer = rdr.ReadUTF();
            AlxpBefore = rdr.ReadInt64();
            AlxpAfter = rdr.ReadInt64();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(AccountId);
            wtr.Write(CharId);
            wtr.WriteUTF(Killer);
            wtr.Write(AlxpBefore);
            wtr.Write(AlxpAfter);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
