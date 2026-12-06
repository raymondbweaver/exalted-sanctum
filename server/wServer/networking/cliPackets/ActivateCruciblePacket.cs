namespace wServer.networking.cliPackets
{
    public class ActivateCruciblePacket : ClientPacket
    {
        public string CrucibleId { get; set; }
        public bool Activate { get; set; }
        public byte Kind { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ActivateCrucible; }
        }

        public override Packet CreateInstance()
        {
            return new ActivateCruciblePacket();
        }

        protected override void Read(NReader rdr)
        {
            CrucibleId = rdr.ReadUTF();
            Activate = rdr.ReadBoolean();
            Kind = rdr.ReadByte();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.WriteUTF(CrucibleId);
            wtr.Write(Activate);
            wtr.Write(Kind);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
