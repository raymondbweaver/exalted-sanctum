using db;

namespace wServer.networking.cliPackets
{
    public class PluginPressPacket : ClientPacket
    {
        public int Device { get; set; }
        public byte Button { get; set; }

        public override PacketID ID
        {
            get { return PacketID.PluginPanel; }
        }

        public override Packet CreateInstance()
        {
            return new PluginPressPacket();
        }

        protected override void Read(NReader rdr)
        {
            Device = rdr.ReadInt32();
            Button = rdr.ReadByte();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Device);
            wtr.Write(Button);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
