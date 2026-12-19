using db;
namespace wServer.networking.cliPackets
{
    public class ClaimAccountLevelRewardPacket : ClientPacket
    {
        public string Indexes { get; set; }
        public int Level { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ClaimAccountLevelReward; }
        }

        public override Packet CreateInstance()
        {
            return new ClaimAccountLevelRewardPacket();
        }

        protected override void Read(NReader rdr)
        {
            Indexes = rdr.ReadUTF();
            Level = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(Indexes ?? "");
            wtr.Write(Level);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
