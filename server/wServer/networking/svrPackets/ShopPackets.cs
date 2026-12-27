using System.Collections.Generic;
using db;

namespace wServer.networking.cliPackets
{
    public class ShopRequestPacket : ClientPacket
    {
        public byte Kind { get; set; }
        public string Offer { get; set; }
        public int Quantity { get; set; }
        public bool ToGiftChest { get; set; }
        public string Recipient { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ShopRequest; }
        }

        public override Packet CreateInstance()
        {
            return new ShopRequestPacket();
        }

        protected override void Read(NReader rdr)
        {
            Kind = rdr.ReadByte();
            Offer = rdr.ReadUTF();
            Quantity = rdr.ReadByte();
            ToGiftChest = rdr.ReadBoolean();
            Recipient = rdr.ReadUTF();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Kind);
            wtr.WriteUTF(Offer ?? "");
            wtr.Write((byte)Quantity);
            wtr.Write(ToGiftChest);
            wtr.WriteUTF(Recipient ?? "");
        }
    }
}

namespace wServer.networking.svrPackets
{
    public class ShopResultPacket : ServerPacket
    {
        public byte Kind { get; set; }
        public bool Success { get; set; }
        public string Offer { get; set; }
        public string Message { get; set; }
        public int[] Items { get; set; }
        public Dictionary<string, int> Bought { get; set; }
        public Dictionary<string, int> SinceLegendary { get; set; }

        public override PacketID ID
        {
            get { return PacketID.ShopResult; }
        }

        public override Packet CreateInstance()
        {
            return new ShopResultPacket();
        }

        protected override void Read(NReader rdr)
        {
            Kind = rdr.ReadByte();
            Success = rdr.ReadBoolean();
            Offer = rdr.ReadUTF();
            Message = rdr.ReadUTF();
            Items = new int[rdr.ReadInt16()];
            for (int i = 0; i < Items.Length; i++) Items[i] = rdr.ReadInt32();
            Bought = ReadCounts(rdr);
            SinceLegendary = ReadCounts(rdr);
        }

        private static Dictionary<string, int> ReadCounts(NReader rdr)
        {
            var d = new Dictionary<string, int>();
            int n = rdr.ReadInt16();
            for (int i = 0; i < n; i++) { string k = rdr.ReadUTF(); d[k] = rdr.ReadInt32(); }
            return d;
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Kind);
            wtr.Write(Success);
            wtr.WriteUTF(Offer ?? "");
            wtr.WriteUTF(Message ?? "");
            var items = Items ?? new int[0];
            wtr.Write((short)items.Length);
            foreach (int t in items) wtr.Write(t);
            WriteCounts(wtr, Bought);
            WriteCounts(wtr, SinceLegendary);
        }

        private static void WriteCounts(NWriter wtr, Dictionary<string, int> d)
        {
            if (d == null) { wtr.Write((short)0); return; }
            wtr.Write((short)d.Count);
            foreach (var kv in d) { wtr.WriteUTF(kv.Key); wtr.Write(kv.Value); }
        }
    }
}

namespace wServer.networking.handlers
{
    internal class ShopRequestPacketHandler : PacketHandlerBase<cliPackets.ShopRequestPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ShopRequest; }
        }

        protected override void HandlePacket(Client client, cliPackets.ShopRequestPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player != null && player.Owner != null) player.ShopRequest(packet);
            });
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
