using System;

namespace ExaltedSanctum.Protocol
{
    public sealed class CustomizeRequestPacket : ClientPacket
    {
        public byte Mode, Buy = DyeRules.Owned;
        public int ClothType = DyeRules.Keep, AccessoryType = DyeRules.Keep, StyleType = DyeRules.Keep;
        public byte PresetIndex;
        public byte FameSlots;
        public override PacketId Id { get { return PacketId.CustomizeRequest; } }
        public override void Write(PacketWriter w)
        {
            w.Write(Mode); w.Write(ClothType); w.Write(AccessoryType); w.Write(Buy);
            w.Write(StyleType); w.Write(PresetIndex); w.Write(FameSlots);
        }
    }

    public sealed class CustomizeResultPacket : ServerPacket
    {
        public byte Result;
        public string Message;
        public int[] Owned = new int[0];
        public DyeRules.Preset[] Presets = new DyeRules.Preset[0];
        public override PacketId Id { get { return PacketId.CustomizeResult; } }
        public override void Read(PacketReader r)
        {
            Result = r.ReadByte();
            Message = r.ReadUTF();
            short count = r.ReadInt16();
            Owned = count < 0 ? null : new int[count];
            for (int i = 0; i < count; i++) Owned[i] = r.ReadInt32();
            Presets = new DyeRules.Preset[r.ReadByte()];
            for (int i = 0; i < Presets.Length; i++)
                Presets[i] = new DyeRules.Preset { Index = r.ReadByte(), Cloth = r.ReadInt32(), Accessory = r.ReadInt32(), Style = r.ReadInt32() };
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
