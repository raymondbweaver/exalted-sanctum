using db;
namespace wServer.networking.svrPackets
{
    public class NewTickPacket : ServerPacket
    {
        public int TickId { get; set; }
        public int TickTime { get; set; }
        public int ServerRealTimeMs { get; set; }
        public ushort ServerLastRttMs { get; set; }
        public ObjectStats[] UpdateStatuses { get; set; }
        public int StatusCount = -1;
        public int Count { get { return StatusCount >= 0 ? StatusCount : UpdateStatuses.Length; } }

        internal void SetPooled(ObjectStats[] statuses, int count)
        {
            UpdateStatuses = statuses;
            StatusCount = count;
            pooled = true;
        }

        private bool pooled;

        internal void ReleaseStatuses()
        {
            if (!pooled) return;
            pooled = false;
            var a = UpdateStatuses;
            UpdateStatuses = System.Array.Empty<ObjectStats>();
            StatusCount = -1;
            System.Buffers.ArrayPool<ObjectStats>.Shared.Return(a, true);
        }

        public override PacketID ID
        {
            get { return PacketID.New_Tick; }
        }

        public override Packet CreateInstance()
        {
            return new NewTickPacket();
        }

        protected override void Read(NReader rdr)
        {
            TickId = rdr.ReadInt32();
            TickTime = rdr.ReadInt32();
            ServerRealTimeMs = rdr.ReadInt32();
            ServerLastRttMs = rdr.ReadUInt16();

            UpdateStatuses = new ObjectStats[rdr.ReadInt16()];
            for (int i = 0; i < UpdateStatuses.Length; i++)
                UpdateStatuses[i] = ObjectStats.Read(rdr);
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(TickId);
            wtr.Write(TickTime);
            wtr.Write(ServerRealTimeMs);
            wtr.Write(ServerLastRttMs);

            int n = Count;
            wtr.Write((short) n);
            for (int k = 0; k < n; k++)
                UpdateStatuses[k].Write(wtr);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
