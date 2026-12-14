using db;
namespace wServer.networking.svrPackets
{
    public class ForgeStatePacket : ServerPacket
    {
        public int Forgefire { get; set; }
        public int ForgefireMax { get; set; }
        public int[] Materials { get; set; }
        public int[] Caps { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ForgeState; }
        }

        public override Packet CreateInstance()
        {
            return new ForgeStatePacket();
        }

        protected override void Read(NReader rdr)
        {
            Forgefire = rdr.ReadInt32();
            ForgefireMax = rdr.ReadInt32();
            Materials = new int[4];
            Caps = new int[4];
            for (int m = 0; m < 4; m++) Materials[m] = rdr.ReadInt32();
            for (int m = 0; m < 4; m++) Caps[m] = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Forgefire);
            wtr.Write(ForgefireMax);
            for (int m = 0; m < 4; m++) wtr.Write(Materials[m]);
            for (int m = 0; m < 4; m++) wtr.Write(Caps[m]);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
