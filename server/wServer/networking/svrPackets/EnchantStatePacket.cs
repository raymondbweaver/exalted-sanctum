using db;
namespace wServer.networking.svrPackets
{
    public class EnchantStatePacket : ServerPacket
    {
        public int[] Dust { get; set; }
        public int[] Caps { get; set; }
        public bool TutorialDone { get; set; }

        public override PacketID ID
        {
            get { return PacketID.EnchantState; }
        }

        public override Packet CreateInstance()
        {
            return new EnchantStatePacket();
        }

        protected override void Read(NReader rdr)
        {
            int n = rdr.ReadInt16();
            Dust = new int[n];
            Caps = new int[n];
            for (int i = 0; i < n; i++) { Dust[i] = rdr.ReadInt32(); Caps[i] = rdr.ReadInt32(); }
            TutorialDone = rdr.ReadBoolean();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write((short)Dust.Length);
            for (int i = 0; i < Dust.Length; i++) { wtr.Write(Dust[i]); wtr.Write(Caps[i]); }
            wtr.Write(TutorialDone);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
