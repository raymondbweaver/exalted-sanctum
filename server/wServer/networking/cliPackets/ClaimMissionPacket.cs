using db;

namespace wServer.networking.cliPackets
{
    public class ClaimMissionPacket : ClientPacket
    {
        public int Season { get; set; }
        public int Mission { get; set; }
        public byte Request { get; set; }
        public short Unknown { get; set; } = -1;

        public override PacketID ID
        {
            get { return PacketID.ClaimMission; }
        }

        public override Packet CreateInstance()
        {
            return new ClaimMissionPacket();
        }

        protected override void Read(NReader rdr)
        {
            Season = rdr.ReadInt32();
            Mission = rdr.ReadInt32();
            Request = rdr.ReadByte();
            Unknown = rdr.ReadInt16();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Season);
            wtr.Write(Mission);
            wtr.Write(Request);
            wtr.Write(Unknown);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
