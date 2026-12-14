using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using db;

namespace wServer.networking.svrPackets
{
    public class CustomizeResultPacket : ServerPacket
    {
        public byte Result { get; set; }
        public string Message { get; set; }
        public int[] Owned { get; set; }
        public List<DyeRules.Preset> Presets { get; set; }

        public override PacketID ID
        {
            get { return PacketID.CustomizeResult; }
        }

        public override Packet CreateInstance()
        {
            return new CustomizeResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Result = rdr.ReadByte();
            Message = rdr.ReadUTF();
            short count = rdr.ReadInt16();
            Owned = count < 0 ? null : new int[count];
            for (int i = 0; i < count; i++) Owned[i] = rdr.ReadInt32();
            Presets = new List<DyeRules.Preset>();
            for (int i = rdr.ReadByte(); i > 0; i--)
                Presets.Add(new DyeRules.Preset { Index = rdr.ReadByte(), Cloth = rdr.ReadInt32(), Accessory = rdr.ReadInt32(), Style = rdr.ReadInt32() });
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Result);
            wtr.WriteUTF(Message ?? "");
            wtr.Write((short)(Owned == null ? -1 : Owned.Length));
            foreach (int t in Owned ?? new int[0]) wtr.Write(t);
            var presets = Presets ?? new List<DyeRules.Preset>();
            wtr.Write((byte)presets.Count);
            foreach (var p in presets)
            {
                wtr.Write((byte)p.Index);
                wtr.Write(p.Cloth);
                wtr.Write(p.Accessory);
                wtr.Write(p.Style);
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
