using db;
namespace wServer.networking.svrPackets
{
    public class ForgeResultPacket : ServerPacket
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public ObjectSlot[] Results { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ForgeResult; }
        }

        public override Packet CreateInstance()
        {
            return new ForgeResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Success = rdr.ReadBoolean();
            Message = rdr.ReadUTF();
            Results = new ObjectSlot[rdr.ReadInt16()];
            for (int i = 0; i < Results.Length; i++) Results[i] = ObjectSlot.Read(rdr);
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Success);
            wtr.WriteUTF(Message ?? "");
            wtr.Write((short)(Results?.Length ?? 0));
            if (Results != null) foreach (var r in Results) r.Write(wtr);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
