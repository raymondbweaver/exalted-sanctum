using db;
namespace wServer.networking.cliPackets
{
    public class EntranceRequestPacket : ClientPacket
    {
        public byte Mode { get; set; }
        public int Type { get; set; }

        public override PacketID ID
        {
            get { return PacketID.EntranceRequest; }
        }

        public override Packet CreateInstance()
        {
            return new EntranceRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            Mode = rdr.ReadByte();
            Type = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Mode);
            wtr.Write(Type);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
