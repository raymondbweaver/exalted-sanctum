namespace ExaltedSanctum.Protocol
{

    public sealed class QuestFetchAskPacket : ClientPacket
    {
        public override PacketId Id { get { return PacketId.QuestFetchAsk; } }
        public override void Write(PacketWriter w) { }
    }

    public sealed class QuestData
    {
        public const int Events = 7;
        public string Id = "", Name = "", Description = "", Expiration = "";
        public int Weight, Category;
        public int[] Requirements = new int[0], Rewards = new int[0];
        public bool Completed, ItemOfChoice, Repeatable;
    }

    public sealed class QuestFetchResponsePacket : ServerPacket
    {
        public QuestData[] Quests = new QuestData[0];
        public short RefreshPrice, RefreshesLeft, Unknown;
        public int SecondsToReset = -1;
        public int[] Storage = new int[0];
        public override PacketId Id { get { return PacketId.QuestFetchResponse; } }
        public override void Read(PacketReader r)
        {
            Quests = new QuestData[r.ReadInt16()];
            for (int i = 0; i < Quests.Length; i++)
            {
                var q = Quests[i] = new QuestData { Id = r.ReadUTF(), Name = r.ReadUTF(), Description = r.ReadUTF(), Expiration = r.ReadUTF(),
                                                    Weight = r.ReadInt32(), Category = r.ReadInt32() };
                q.Requirements = new int[r.ReadInt16()];
                for (int k = 0; k < q.Requirements.Length; k++) q.Requirements[k] = r.ReadInt32();
                q.Rewards = new int[r.ReadInt16()];
                for (int k = 0; k < q.Rewards.Length; k++) q.Rewards[k] = r.ReadInt32();
                q.Completed = r.ReadBool(); q.ItemOfChoice = r.ReadBool(); q.Repeatable = r.ReadBool();
            }
            RefreshPrice = r.ReadInt16(); RefreshesLeft = r.ReadInt16(); Unknown = r.ReadInt16();
            if (r.Remaining >= 4) SecondsToReset = r.ReadInt32();
            if (r.Remaining >= 2)
            {
                Storage = new int[r.ReadInt16()];
                for (int i = 0; i < Storage.Length; i++) Storage[i] = r.ReadInt32();
            }
        }
    }

    public sealed class QuestRedeemPacket : ClientPacket
    {
        public const int StorageObjectId = -2;
        public string QuestId = "";
        public int Item;
        public ObjectSlot[] Slots = new ObjectSlot[0];
        public override PacketId Id { get { return PacketId.QuestRedeem; } }
        public override void Write(PacketWriter w)
        {
            w.WriteUTF(QuestId);
            w.Write(Item);
            w.Write((short)Slots.Length);
            foreach (var s in Slots) s.Write(w);
        }
    }

    public sealed class QuestRedeemResponsePacket : ServerPacket
    {
        public bool Ok;
        public string Message = "";
        public override PacketId Id { get { return PacketId.QuestRedeemResponse; } }
        public override void Read(PacketReader r) { Ok = r.ReadBool(); Message = r.ReadUTF(); }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
