using ExaltedSanctum.Protocol;
using db;

namespace wServer.networking.cliPackets
{
    public class CustomizeRequestPacket : ClientPacket
    {
        public byte Mode { get; set; }
        public int ClothType { get; set; }
        public int AccessoryType { get; set; }
        public byte Buy { get; set; }
        public int StyleType { get; set; }
        public byte PresetIndex { get; set; }
        public byte FameSlots { get; set; }

        public override PacketID ID
        {
            get { return PacketID.CustomizeRequest; }
        }

        public override Packet CreateInstance()
        {
            return new CustomizeRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            Mode = rdr.ReadByte();
            ClothType = rdr.ReadInt32();
            AccessoryType = rdr.ReadInt32();
            Buy = rdr.ReadByte();
            StyleType = rdr.ReadInt32();
            PresetIndex = rdr.ReadByte();
            FameSlots = rdr.ReadByte();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Mode);
            wtr.Write(ClothType);
            wtr.Write(AccessoryType);
            wtr.Write(Buy);
            wtr.Write(StyleType);
            wtr.Write(PresetIndex);
            wtr.Write(FameSlots);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
