using System;
using System.Collections.Generic;

namespace ExaltedSanctum.Protocol
{
    public sealed class ShopRequestPacket : ClientPacket
    {
        public byte Kind;
        public string Offer = "";
        public int Quantity = 1;
        public bool ToGiftChest = true;
        public string Recipient = "";
        public override PacketId Id { get { return PacketId.ShopRequest; } }
        public override void Write(PacketWriter w)
        {
            w.Write(Kind);
            w.WriteUTF(Offer ?? "");
            w.Write((byte)Quantity);
            w.Write(ToGiftChest);
            w.WriteUTF(Recipient ?? "");
        }
    }

    public sealed class ShopResultPacket : ServerPacket
    {
        public byte Kind;
        public bool Success;
        public string Offer = "", Message = "";
        public int[] Items = new int[0];
        public Dictionary<string, int> Bought = new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, int> SinceLegendary = new Dictionary<string, int>(StringComparer.Ordinal);
        public override PacketId Id { get { return PacketId.ShopResult; } }
        public override void Read(PacketReader r)
        {
            Kind = r.ReadByte();
            Success = r.ReadBool();
            Offer = r.ReadUTF();
            Message = r.ReadUTF();
            Items = new int[r.ReadInt16()];
            for (int i = 0; i < Items.Length; i++) Items[i] = r.ReadInt32();
            Bought = ReadCounts(r);
            SinceLegendary = ReadCounts(r);
        }

        private static Dictionary<string, int> ReadCounts(PacketReader r)
        {
            var d = new Dictionary<string, int>(StringComparer.Ordinal);
            int n = r.ReadInt16();
            for (int i = 0; i < n; i++) { string k = r.ReadUTF(); d[k] = r.ReadInt32(); }
            return d;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
