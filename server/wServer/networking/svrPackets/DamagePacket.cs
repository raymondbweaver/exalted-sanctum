using System.Collections.Generic;
using db;

namespace wServer.networking.svrPackets
{
    public class DamagePacket : ServerPacket
    {
        public int TargetId { get; set; }
        public ConditionEffects Effects { get; set; }
        public ushort Damage { get; set; }
        public bool Killed { get; set; }
        public bool ArmorPierce { get; set; }
        public byte BulletId { get; set; }
        public int ObjectId { get; set; }

        public override PacketID ID
        {
            get { return PacketID.Damage; }
        }

        public override Packet CreateInstance()
        {
            return new DamagePacket();
        }

        protected override void Read(NReader rdr)
        {
            TargetId = rdr.ReadInt32();
            byte c = rdr.ReadByte();
            Effects = 0;
            for (int i = 0; i < c; i++)
                Effects |= ConditionEffect.Flag(rdr.ReadByte());
            Damage = rdr.ReadUInt16();
            byte flags = rdr.ReadByte();
            Killed = (flags & 1) != 0;
            ArmorPierce = (flags & 2) != 0;
            BulletId = rdr.ReadByte();
            ObjectId = rdr.ReadInt32();
        }

        protected override void Write(NWriter wtr)
        {
            wtr.Write(TargetId);
            byte count = 0;
            for (byte i = 1; i < 64; i++)
                if ((Effects & ConditionEffect.Flag(i)) != 0)
                    count++;
            wtr.Write(count);
            for (byte i = 1; i < 64; i++)
                if ((Effects & ConditionEffect.Flag(i)) != 0)
                    wtr.Write(i);
            wtr.Write(Damage);
            wtr.Write((byte) ((Killed ? 1 : 0) | (ArmorPierce ? 2 : 0)));
            wtr.Write(BulletId);
            wtr.Write(ObjectId);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
