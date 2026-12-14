using db;
namespace wServer.networking.cliPackets
{
    public class WardrobeTabsRequestPacket : ClientPacket
    {
        public byte Mode { get; set; }
        public string Theme { get; set; }
        public int TitleA { get; set; }
        public int TitleB { get; set; }
        public int Stone { get; set; }

        public override PacketID ID
        {
            get { return PacketID.WardrobeTabsRequest; }
        }

        public override Packet CreateInstance()
        {
            return new WardrobeTabsRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            Mode = rdr.ReadByte();
            Theme = rdr.ReadUTF();
            TitleA = rdr.ReadInt32();
            TitleB = rdr.ReadInt32();
            Stone = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Mode);
            wtr.WriteUTF(Theme ?? "");
            wtr.Write(TitleA);
            wtr.Write(TitleB);
            wtr.Write(Stone);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
