using db;
namespace wServer.networking.svrPackets
{
    public class EntranceResultPacket : ServerPacket
    {
        public byte Mode { get; set; }
        public bool Success { get; set; }
        public int Type { get; set; }
        public string Message { get; set; }
        public int Chosen { get; set; }
        public int[] Owned { get; set; }

        public override PacketID ID
        {
            get { return PacketID.EntranceResult; }
        }

        public override Packet CreateInstance()
        {
            return new EntranceResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Mode = rdr.ReadByte();
            Success = rdr.ReadByte() != 0;
            Type = rdr.ReadInt32();
            Message = rdr.ReadUTF();
            Chosen = rdr.ReadInt32();
            Owned = new int[rdr.ReadInt16()];
            for (int i = 0; i < Owned.Length; i++) Owned[i] = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Mode);
            wtr.Write((byte)(Success ? 1 : 0));
            wtr.Write(Type);
            wtr.WriteUTF(Message ?? "");
            wtr.Write(Chosen);
            var owned = Owned ?? new int[0];
            wtr.Write((short)owned.Length);
            foreach (int t in owned) wtr.Write(t);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
