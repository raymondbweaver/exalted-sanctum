using db;

namespace wServer.networking.svrPackets
{
    public class ClaimMissionResultPacket : ServerPacket
    {
        public byte Request { get; set; }
        public bool Success { get; set; }
        public string Error { get; set; } = "";

        public override PacketID ID
        {
            get { return PacketID.ClaimMissionResult; }
        }

        public override Packet CreateInstance()
        {
            return new ClaimMissionResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Request = rdr.ReadByte();
            Success = rdr.ReadByte() != 0;
            Error = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Request);
            wtr.Write((byte)(Success ? 1 : 0));
            wtr.WriteUTF(Error ?? "");
        }
    }

    public class MissionListPacket : ServerPacket
    {
        public string Text { get; set; }

        public override PacketID ID
        {
            get { return PacketID.MissionList; }
        }

        public override Packet CreateInstance()
        {
            return new MissionListPacket();
        }

        protected override void Read(NReader rdr)
        {
            Text = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(Text ?? "");
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
