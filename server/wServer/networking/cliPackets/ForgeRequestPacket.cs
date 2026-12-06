namespace wServer.networking.cliPackets
{
    public class ForgeRequestPacket : ClientPacket
    {
        public byte Mode { get; set; }
        public int Target { get; set; }
        public ObjectSlot[] Offers { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ForgeRequest; }
        }

        public override Packet CreateInstance()
        {
            return new ForgeRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            Mode = rdr.ReadByte();
            Target = rdr.ReadInt32();
            Offers = new ObjectSlot[rdr.ReadInt16()];
            for (int i = 0; i < Offers.Length; i++) Offers[i] = ObjectSlot.Read(rdr);
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Mode);
            wtr.Write(Target);
            wtr.Write((short)Offers.Length);
            foreach (var o in Offers) o.Write(wtr);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
