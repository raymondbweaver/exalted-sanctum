using db;
namespace wServer.networking.cliPackets
{
    public class DashStartPacket : ClientPacket
    {
        public int Time { get; set; }
        public Position Start { get; set; }
        public Position End { get; set; }

        public override PacketID ID
        {
            get { return PacketID.DashStart; }
        }

        public override Packet CreateInstance()
        {
            return new DashStartPacket();
        }

        protected override void Read(NReader rdr)
        {
            Time = rdr.ReadInt32();
            Start = Position.Read(rdr);
            End = Position.Read(rdr);
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Time);
            Start.Write(wtr);
            End.Write(wtr);
        }
    }

    public class DashEndPacket : ClientPacket
    {
        public int Time { get; set; }

        public override PacketID ID
        {
            get { return PacketID.DashEnd; }
        }

        public override Packet CreateInstance()
        {
            return new DashEndPacket();
        }

        protected override void Read(NReader rdr)
        {
            Time = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Time);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
