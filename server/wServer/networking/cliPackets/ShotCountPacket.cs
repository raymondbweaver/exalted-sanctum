using db;
namespace wServer.networking.cliPackets
{
    public class ShotCountPacket : ClientPacket
    {
        public int Time { get; set; }
        public short Count { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ShotCount; }
        }

        public override Packet CreateInstance()
        {
            return new ShotCountPacket();
        }

        protected override void Read(NReader rdr)
        {
            Time = rdr.ReadInt32();
            Count = rdr.ReadInt16();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Time);
            wtr.Write(Count);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
