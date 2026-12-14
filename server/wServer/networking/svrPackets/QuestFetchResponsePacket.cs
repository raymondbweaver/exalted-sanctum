using db;
namespace wServer.networking.svrPackets
{
    public class QuestFetchResponsePacket : ServerPacket
    {
        public class Quest
        {
            public string Id = "", Name = "", Description = "", Expiration = "";
            public int Weight, Category;
            public int[] Requirements = new int[0], Rewards = new int[0];
            public bool Completed, ItemOfChoice, Repeatable;
        }

        public Quest[] Quests { get; set; }
        public short RefreshPrice { get; set; }
        public short RefreshesLeft { get; set; }
        public int SecondsToReset { get; set; }
        public int[] Storage { get; set; } = new int[0];

        public override PacketID ID
        {
            get { return PacketID.QuestFetchResponse; }
        }

        public override Packet CreateInstance()
        {
            return new QuestFetchResponsePacket();
        }

        protected override void Read(NReader rdr)
        {
            Quests = new Quest[rdr.ReadInt16()];
            for (int i = 0; i < Quests.Length; i++)
            {
                var q = Quests[i] = new Quest { Id = rdr.ReadUTF(), Name = rdr.ReadUTF(), Description = rdr.ReadUTF(), Expiration = rdr.ReadUTF(),
                                                Weight = rdr.ReadInt32(), Category = rdr.ReadInt32() };
                q.Requirements = new int[rdr.ReadInt16()];
                for (int k = 0; k < q.Requirements.Length; k++) q.Requirements[k] = rdr.ReadInt32();
                q.Rewards = new int[rdr.ReadInt16()];
                for (int k = 0; k < q.Rewards.Length; k++) q.Rewards[k] = rdr.ReadInt32();
                q.Completed = rdr.ReadBoolean(); q.ItemOfChoice = rdr.ReadBoolean(); q.Repeatable = rdr.ReadBoolean();
            }
            RefreshPrice = rdr.ReadInt16();
            RefreshesLeft = rdr.ReadInt16();
            rdr.ReadInt16();
            SecondsToReset = rdr.ReadInt32();
            Storage = new int[rdr.ReadInt16()];
            for (int i = 0; i < Storage.Length; i++) Storage[i] = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write((short)Quests.Length);
            foreach (var q in Quests)
            {
                wtr.WriteUTF(q.Id); wtr.WriteUTF(q.Name); wtr.WriteUTF(q.Description); wtr.WriteUTF(q.Expiration);
                wtr.Write(q.Weight); wtr.Write(q.Category);
                wtr.Write((short)q.Requirements.Length);
                foreach (var t in q.Requirements) wtr.Write(t);
                wtr.Write((short)q.Rewards.Length);
                foreach (var t in q.Rewards) wtr.Write(t);
                wtr.Write(q.Completed); wtr.Write(q.ItemOfChoice); wtr.Write(q.Repeatable);
            }
            wtr.Write(RefreshPrice);
            wtr.Write(RefreshesLeft);
            wtr.Write((short)0);
            wtr.Write(SecondsToReset);
            wtr.Write((short)(Storage ?? new int[0]).Length);
            foreach (var t in Storage ?? new int[0]) wtr.Write(t);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
