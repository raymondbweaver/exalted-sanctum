using db;
namespace wServer.networking.cliPackets
{
    public class CreepMovePacket : ClientPacket
    {
        public int ObjectId { get; set; }
        public int Time { get; set; }
        public Position Position { get; set; }
        public bool Teleport { get; set; }

        public override PacketID ID
        {
            get { return PacketID.CreepMove; }
        }

        public override Packet CreateInstance()
        {
            return new CreepMovePacket();
        }

        protected override void Read(NReader rdr)
        {
            ObjectId = rdr.ReadInt32();
            Time = rdr.ReadInt32();
            Position = Position.Read(rdr);
            Teleport = rdr.ReadBoolean();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(ObjectId);
            wtr.Write(Time);
            Position.Write(wtr);
            wtr.Write(Teleport);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
