namespace ExaltedSanctum.Protocol
{
    public static class EmoteRules
    {
        public const int Presets = 8, Size = 8;
        public const int SayGapMs = 1400;
        public const int ServerGapMs = 1000;
        public const byte Say = 0, Save = 1, Buy = 2;
        public const string CooldownText = "You cannot do that again for {0} seconds";
    }

    public sealed class OwnedEmotesPacket : ServerPacket
    {
        public int[] Types = new int[0];
        public bool HasPresets;
        public int Active, Victory;
        public int[] Presets = new int[EmoteRules.Presets * EmoteRules.Size];
        public override PacketId Id { get { return PacketId.OwnedEmotes; } }
        public override void Read(PacketReader r)
        {
            Types = new int[r.ReadInt16()];
            for (int i = 0; i < Types.Length; i++) Types[i] = r.ReadInt32();
            HasPresets = r.ReadBool();
            if (!HasPresets) return;
            Active = r.ReadByte();
            Victory = r.ReadInt32();
            for (int i = 0; i < Presets.Length; i++) Presets[i] = r.ReadInt32();
        }
    }

    public sealed class EmoteRequestPacket : ClientPacket
    {
        public byte Kind;
        public int Type;
        public int Active, Victory;
        public int[] Presets = new int[EmoteRules.Presets * EmoteRules.Size];
        public override PacketId Id { get { return PacketId.EmoteRequest; } }
        public override void Write(PacketWriter w)
        {
            w.Write(Kind);
            w.Write(Type);
            if (Kind != EmoteRules.Save) return;
            w.Write((byte)Active);
            w.Write(Victory);
            for (int i = 0; i < EmoteRules.Presets * EmoteRules.Size; i++) w.Write(Presets != null && i < Presets.Length ? Presets[i] : 0);
        }
    }

    public sealed class EmoteShowPacket : ServerPacket
    {
        public int ObjectId, Type;
        public override PacketId Id { get { return PacketId.EmoteShow; } }
        public override void Read(PacketReader r) { ObjectId = r.ReadInt32(); Type = r.ReadInt32(); }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
