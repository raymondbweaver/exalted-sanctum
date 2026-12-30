using db;

namespace wServer.networking.cliPackets
{
    public class ClaimPassPacket : ClientPacket
    {
        public string Pass { get; set; } = "";
        public byte Milestone { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ClaimBattlePass; }
        }

        public override Packet CreateInstance()
        {
            return new ClaimPassPacket();
        }

        protected override void Read(NReader rdr)
        {
            Pass = rdr.ReadUTF();
            Milestone = rdr.ReadByte();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(Pass);
            wtr.Write(Milestone);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
