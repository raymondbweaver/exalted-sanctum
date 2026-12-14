using db;
namespace wServer.networking.cliPackets
{
    public class UseItemPacket : ClientPacket
    {
        public int Time { get; set; }
        public ObjectSlot Slot { get; set; }
        public Position Position { get; set; }
        public byte UseType { get; set; }

        public const byte UseStart = 1, UseEnd = 2;

        public override PacketID ID
        {
            get { return PacketID.UseItem; }
        }

        public override Packet CreateInstance()
        {
            return new UseItemPacket();
        }

        protected override void Read(NReader rdr)
        {
            Time = rdr.ReadInt32();
            Slot = ObjectSlot.Read(rdr);
            Position = Position.Read(rdr);
            UseType = rdr.BaseStream.Length - rdr.BaseStream.Position >= 1 ? rdr.ReadByte() : UseStart;
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Time);
            Slot.Write(wtr);
            Position.Write(wtr);
            wtr.Write(UseType);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
