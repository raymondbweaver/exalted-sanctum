using db;
namespace wServer.networking.svrPackets
{
    public class AllyShootPacket : ServerPacket
    {
        public byte BulletId { get; set; }
        public int OwnerId { get; set; }
        public ushort ContainerType { get; set; }
        public float Angle { get; set; }
        public int Damage { get; set; }
        public byte Kind { get; set; }
        public Position Position { get; set; }

        public override PacketID ID
        {
            get { return PacketID.AllyShoot; }
        }

        public override Packet CreateInstance()
        {
            return new AllyShootPacket();
        }

        protected override void Read(NReader rdr)
        {
            BulletId = rdr.ReadByte();
            OwnerId = rdr.ReadInt32();
            ContainerType = rdr.ReadUInt16();
            Angle = rdr.ReadSingle();
            Damage = rdr.ReadInt32();
            Kind = rdr.ReadByte();
            Position = Position.Read(rdr);
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(BulletId);
            wtr.Write(OwnerId);
            wtr.Write(ContainerType);
            wtr.Write(Angle);
            wtr.Write(Damage);
            wtr.Write(Kind);
            Position.Write(wtr);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
