namespace wServer.networking.svrPackets
{
    public class QuestObjIdPacket : ServerPacket
    {
        public int ObjectID { get; set; }

        public override PacketID ID
        {
            get { return PacketID.QuestObjId; }
        }

        public override Packet CreateInstance()
        {
            return new QuestObjIdPacket();
        }

        protected override void Read(NReader rdr)
        {
            ObjectID = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectID);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
