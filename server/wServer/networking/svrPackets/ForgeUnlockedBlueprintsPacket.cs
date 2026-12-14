using db;
namespace wServer.networking.svrPackets
{
    public class ForgeUnlockedBlueprintsPacket : ServerPacket
    {
        public int[] Types { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ForgeUnlockedBlueprints; }
        }

        public override Packet CreateInstance()
        {
            return new ForgeUnlockedBlueprintsPacket();
        }

        protected override void Read(NReader rdr)
        {
            Types = new int[rdr.ReadInt16()];
            for (int i = 0; i < Types.Length; i++) Types[i] = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write((short)Types.Length);
            foreach (int t in Types) wtr.Write(t);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
