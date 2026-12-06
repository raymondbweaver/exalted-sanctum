namespace wServer.networking.svrPackets
{
    public class SkinResultPacket : ServerPacket
    {
        public byte Kind { get; set; }
        public bool Success { get; set; }
        public int SkinType { get; set; }
        public string Message { get; set; }

        public override PacketID ID
        {
            get { return PacketID.SkinResult; }
        }

        public override Packet CreateInstance()
        {
            return new SkinResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Kind = rdr.ReadByte();
            Success = rdr.ReadByte() != 0;
            SkinType = rdr.ReadInt32();
            Message = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Kind);
            wtr.Write((byte)(Success ? 1 : 0));
            wtr.Write(SkinType);
            wtr.WriteUTF(Message ?? "");
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
