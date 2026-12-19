using db;
namespace wServer.networking.svrPackets
{
    public class AccountLevelRewardResultPacket : ServerPacket
    {
        public bool Success { get; set; }
        public byte Level { get; set; }
        public string Rewards { get; set; }

        public override PacketID ID
        {
            get { return PacketID.AccountLevelRewardResult; }
        }

        public override Packet CreateInstance()
        {
            return new AccountLevelRewardResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Success = rdr.ReadByte() != 0;
            Level = rdr.ReadByte();
            Rewards = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write((byte)(Success ? 1 : 0));
            wtr.Write(Level);
            wtr.WriteUTF(Rewards ?? "");
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
