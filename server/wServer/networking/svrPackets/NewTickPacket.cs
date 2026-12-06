namespace wServer.networking.svrPackets
{
    public class NewTickPacket : ServerPacket
    {
        public int TickId { get; set; }
        public int TickTime { get; set; }
        public int ServerRealTimeMs { get; set; }
        public ushort ServerLastRttMs { get; set; }
        public ObjectStats[] UpdateStatuses { get; set; }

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

            wtr.Write((short) UpdateStatuses.Length);
            foreach (ObjectStats i in UpdateStatuses)
                i.Write(wtr);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
