using db;

namespace wServer.networking.svrPackets
{
    public class ClaimPassResultPacket : ServerPacket
    {
        public bool Success { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ClaimBattlePassResult; }
        }

        public override Packet CreateInstance()
        {
            return new ClaimPassResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Success = rdr.ReadByte() != 0;
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write((byte)(Success ? 1 : 0));
        }
    }

    public class SeasonStatePacket : ServerPacket
    {
        public string Season { get; set; } = "";
        public string Pass { get; set; } = "";
        public string PassName { get; set; } = "";
        public string Claimed { get; set; } = "";
        public int SeasonSeconds { get; set; }
        public int PassSeconds { get; set; }
        public int Bxp { get; set; }

        public override PacketID ID
        {
            get { return PacketID.SeasonState; }
        }

        public override Packet CreateInstance()
        {
            return new SeasonStatePacket();
        }

        protected override void Read(NReader rdr)
        {
            Season = rdr.ReadUTF(); SeasonSeconds = rdr.ReadInt32();
            Pass = rdr.ReadUTF(); PassName = rdr.ReadUTF(); PassSeconds = rdr.ReadInt32();
            Bxp = rdr.ReadInt32(); Claimed = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(Season); wtr.Write(SeasonSeconds);
            wtr.WriteUTF(Pass); wtr.WriteUTF(PassName); wtr.Write(PassSeconds);
            wtr.Write(Bxp); wtr.WriteUTF(Claimed);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
