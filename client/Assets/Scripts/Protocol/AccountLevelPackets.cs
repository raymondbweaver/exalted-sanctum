namespace ExaltedSanctum.Protocol
{

    public sealed class ClaimAccountLevelRewardPacket : ClientPacket
    {
        public string Indexes = "1";
        public int Level;
        public override PacketId Id { get { return PacketId.ClaimAccountLevelReward; } }
        public override void Write(PacketWriter w) { w.WriteUTF(Indexes ?? ""); w.Write(Level); }
    }

    public sealed class AccountLevelRewardResultPacket : ServerPacket
    {
        public bool Success;
        public int Level;
        public string Rewards = "";
        public override PacketId Id { get { return PacketId.AccountLevelRewardResult; } }
        public override void Read(PacketReader r)
        {
            Success = r.ReadByte() != 0;
            Level = r.ReadByte();
            Rewards = r.ReadUTF();
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
