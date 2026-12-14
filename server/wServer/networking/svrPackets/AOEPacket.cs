using db;
namespace wServer.networking.svrPackets
{
    public class AOEPacket : ServerPacket
    {
        public Position Position { get; set; }
        public float Radius { get; set; }
        public ushort Damage { get; set; }
        public ConditionEffectIndex Effects { get; set; }
        public float EffectDuration { get; set; }
        public ushort OriginType { get; set; }
        public int Color { get; set; } = 0xFF0000;
        public bool ArmorPierce { get; set; }

        public override PacketID ID
        {
            get { return PacketID.AOE; }
        }

        public override Packet CreateInstance()
        {
            return new AOEPacket();
        }

        protected override void Read(NReader rdr)
        {
            Position = Position.Read(rdr);
            Radius = rdr.ReadSingle();
            Damage = rdr.ReadUInt16();
            Effects = (ConditionEffectIndex) rdr.ReadByte();
            EffectDuration = rdr.ReadSingle();
            OriginType = rdr.ReadUInt16();
            Color = rdr.ReadInt32();
            ArmorPierce = rdr.ReadBoolean();
        }

        protected override void Write(NWriter wtr)
        {
            Position.Write(wtr);
            wtr.Write(Radius);
            wtr.Write(Damage);
            wtr.Write((byte) Effects);
            wtr.Write(EffectDuration);
            wtr.Write(OriginType);
            wtr.Write(Color);
            wtr.Write(ArmorPierce);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
