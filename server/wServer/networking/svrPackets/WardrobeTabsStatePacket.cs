using db;
namespace wServer.networking.svrPackets
{
    public class WardrobeTabsStatePacket : ServerPacket
    {
        public byte Mode { get; set; }
        public byte Result { get; set; }
        public string Message { get; set; }
        public int TitleA { get; set; }
        public int TitleB { get; set; }
        public int[] OwnedTitles { get; set; }
        public int[] OwnedGraves { get; set; }
        public int[] FavouriteTitles { get; set; }
        public int[] ChosenGraves { get; set; }

        public override PacketID ID
        {
            get { return PacketID.WardrobeTabsState; }
        }

        public override Packet CreateInstance()
        {
            return new WardrobeTabsStatePacket();
        }

        protected override void Read(NReader rdr)
        {
            Mode = rdr.ReadByte();
            Result = rdr.ReadByte();
            Message = rdr.ReadUTF();
            TitleA = rdr.ReadInt32();
            TitleB = rdr.ReadInt32();
            OwnedTitles = Ints(rdr);
            OwnedGraves = Ints(rdr);
            FavouriteTitles = Ints(rdr);
            ChosenGraves = Ints(rdr);
        }

        private static int[] Ints(NReader rdr)
        {
            var list = new int[rdr.ReadInt16()];
            for (int i = 0; i < list.Length; i++) list[i] = rdr.ReadInt32();
            return list;
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(Mode);
            wtr.Write(Result);
            wtr.WriteUTF(Message ?? "");
            wtr.Write(TitleA);
            wtr.Write(TitleB);
            foreach (var list in new[] { OwnedTitles, OwnedGraves, FavouriteTitles, ChosenGraves })
            {
                var l = list ?? new int[0];
                wtr.Write((short)l.Length);
                foreach (int t in l) wtr.Write(t);
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
