namespace wServer.networking.svrPackets
{
    public class MissionProgressPacket : ServerPacket
    {
        public string Text { get; set; }

        public override PacketID ID
        {
            get { return PacketID.MissionProgress; }
        }

        public override Packet CreateInstance()
        {
            return new MissionProgressPacket();
        }

        protected override void Read(NReader rdr)
        {
            Text = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(Text);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
