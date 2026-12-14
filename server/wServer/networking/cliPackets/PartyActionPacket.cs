using db;
namespace wServer.networking.cliPackets
{
    public class PartyActionPacket : ClientPacket
    {
        public byte Action;
        public int PartyId;
        public string Name = "";
        public string Activity = "";
        public string Description = "";
        public byte Privacy, MaxedStats, Size;
        public bool AllowInvites;
        public ushort PowerLevel;

        public override PacketID ID
        {
            get { return PacketID.PartyAction; }
        }

        public override Packet CreateInstance()
        {
            return new PartyActionPacket();
        }

        protected override void Read(NReader rdr)
        {
            Action = rdr.ReadByte();
            PartyId = rdr.ReadInt32();
            Name = rdr.ReadUTF();
            Activity = rdr.ReadUTF();
            Description = rdr.ReadUTF();
            Privacy = rdr.ReadByte();
            MaxedStats = rdr.ReadByte();
            Size = rdr.ReadByte();
            AllowInvites = rdr.ReadBoolean();
            PowerLevel = rdr.ReadUInt16();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Action);
            wtr.Write(PartyId);
            wtr.WriteUTF(Name ?? "");
            wtr.WriteUTF(Activity ?? "");
            wtr.WriteUTF(Description ?? "");
            wtr.Write(Privacy);
            wtr.Write(MaxedStats);
            wtr.Write(Size);
            wtr.Write(AllowInvites);
            wtr.Write(PowerLevel);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
