namespace ExaltedSanctum.Protocol
{

    public sealed class ClaimMissionPacket : ClientPacket
    {
        public int Season, Mission;
        public byte Request;
        public short Unknown = -1;
        public override PacketId Id { get { return PacketId.ClaimMission; } }
        public override void Write(PacketWriter w) { w.Write(Season); w.Write(Mission); w.Write(Request); w.Write(Unknown); }
    }

    public sealed class ClaimMissionResultPacket : ServerPacket
    {
        public byte Request;
        public bool Success;
        public string Error = "";
        public override PacketId Id { get { return PacketId.ClaimMissionResult; } }
        public override void Read(PacketReader r) { Request = r.ReadByte(); Success = r.ReadByte() != 0; Error = r.ReadUTF(); }
    }

    public sealed class MissionListPacket : ServerPacket
    {
        public string Text = "";
        public override PacketId Id { get { return PacketId.MissionList; } }
        public override void Read(PacketReader r) { Text = r.ReadUTF(); }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
