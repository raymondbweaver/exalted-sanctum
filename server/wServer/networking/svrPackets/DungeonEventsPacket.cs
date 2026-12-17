using db;
namespace wServer.networking.svrPackets
{
    public class DungeonEventsPacket : ServerPacket
    {
        public string Text { get; set; }

        public override PacketID ID
        {
            get { return PacketID.DungeonEvents; }
        }

        public override Packet CreateInstance()
        {
            return new DungeonEventsPacket();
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
// Last modified by raymond at 6:35 PM EST December 17th, 2026
