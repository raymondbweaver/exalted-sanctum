using db;
namespace wServer.networking.svrPackets
{
    public class OwnedEmotesPacket : ServerPacket
    {
        public int[] Types { get; set; }
        public bool HasPresets { get; set; }
        public int Active { get; set; }
        public int Victory { get; set; }
        public int[] Presets { get; set; }

        public override PacketID ID
        {
            get { return PacketID.OwnedEmotes; }
        }

        public override Packet CreateInstance()
        {
            return new OwnedEmotesPacket();
        }

        protected override void Read(NReader rdr)
        {
            Types = new int[rdr.ReadInt16()];
            for (int i = 0; i < Types.Length; i++) Types[i] = rdr.ReadInt32();
            HasPresets = rdr.ReadBoolean();
            if (!HasPresets) return;
            Active = rdr.ReadByte();
            Victory = rdr.ReadInt32();
            Presets = new int[EmoteShowPacket.PresetCells];
            for (int i = 0; i < Presets.Length; i++) Presets[i] = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            var types = Types ?? new int[0];
            wtr.Write((short)types.Length);
            foreach (int t in types) wtr.Write(t);
            wtr.Write(HasPresets);
            if (!HasPresets) return;
            wtr.Write((byte)Active);
            wtr.Write(Victory);
            for (int i = 0; i < EmoteShowPacket.PresetCells; i++) wtr.Write(Presets != null && i < Presets.Length ? Presets[i] : 0);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
