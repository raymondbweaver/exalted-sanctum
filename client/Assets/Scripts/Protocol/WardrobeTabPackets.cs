namespace ExaltedSanctum.Protocol
{

    public sealed class WardrobeTabsRequestPacket : ClientPacket
    {
        public byte Mode;
        public string Theme = "";
        public int TitleA, TitleB, Stone;
        public override PacketId Id { get { return PacketId.WardrobeTabsRequest; } }
        public override void Write(PacketWriter w) { w.Write(Mode); w.WriteUTF(Theme ?? ""); w.Write(TitleA); w.Write(TitleB); w.Write(Stone); }
    }

    public sealed class WardrobeTabsStatePacket : ServerPacket
    {
        public byte Mode, Result;
        public string Message = "";
        public int TitleA, TitleB;
        public int[] OwnedTitles = new int[0], OwnedGraves = new int[0], FavouriteTitles = new int[0], ChosenGraves = new int[0];
        public override PacketId Id { get { return PacketId.WardrobeTabsState; } }
        public override void Read(PacketReader r)
        {
            Mode = r.ReadByte();
            Result = r.ReadByte();
            Message = r.ReadUTF();
            TitleA = r.ReadInt32();
            TitleB = r.ReadInt32();
            OwnedTitles = Ints(r);
            OwnedGraves = Ints(r);
            FavouriteTitles = Ints(r);
            ChosenGraves = Ints(r);
        }

        private static int[] Ints(PacketReader r)
        {
            var list = new int[r.ReadInt16()];
            for (int i = 0; i < list.Length; i++) list[i] = r.ReadInt32();
            return list;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
