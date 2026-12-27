using System.Collections.Generic;
using wServer.realm;
using db;

namespace wServer
{
    public struct IntPointComparer : IEqualityComparer<IntPoint>
    {
        public bool Equals(IntPoint x, IntPoint y)
        {
            return x.X == y.X && x.Y == y.Y;
        }

        public int GetHashCode(IntPoint obj)
        {
            return (obj.X << 16) ^ obj.Y;
        }
    }

    public struct IntPoint
    {
        public int X;
        public int Y;

        public IntPoint(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    public struct TradeItem
    {
        public bool Included;
        public int Item;
        public ItemData Data;
        public int SlotType;
        public bool Tradeable;

        public static TradeItem Read(NReader rdr)
        {
            var ret = new TradeItem();
            ret.Item = rdr.ReadInt32();
            ret.Data = ItemData.CreateData(rdr.ReadString());
            ret.SlotType = rdr.ReadInt32();
            ret.Tradeable = rdr.ReadBoolean();
            ret.Included = rdr.ReadBoolean();
            return ret;
        }

        public void Write(NWriter wtr)
        {
            wtr.Write(Item);
            wtr.WriteUTF(Data.GetJson());
            wtr.Write(SlotType);
            wtr.Write(Tradeable);
            wtr.Write(Included);
        }
    }

    public enum EffectType
    {
        Potion = 1,
        Teleport = 2,
        Stream = 3,
        Throw = 4,
        AreaBlast = 5,
        Dead = 6,
        Trail = 7,
        Diffuse = 8,
        Flow = 9,
        Trap = 10,
        Lightning = 11,
        Concentrate = 12,
        BlastWave = 13,
        Earthquake = 14,
        Flashing = 15,
        BeachBall = 16,
        Sparks = 17,
        HitFlash = 18,
        RisingFury = 19,
        NovaNoAoe = 20,
        HolyBeam = 22,
        ChaosRay = 24,
        CircleTelegraph = 23,
        Meteor = 26,
        Overlay = 33,
        Smoke = 25,
        StasisPulse = 31,
        AttackPose = 38,
        Summon = 35
    }

    public struct ARGB
    {
        public byte A;
        public byte B;
        public byte G;
        public byte R;

        public ARGB(uint argb)
        {
            A = (byte) ((argb & 0xff000000) >> 24);
            R = (byte) ((argb & 0x00ff0000) >> 16);
            G = (byte) ((argb & 0x0000ff00) >> 8);
            B = (byte) ((argb & 0x000000ff) >> 0);
        }

        public static ARGB Read(NReader rdr)
        {
            var ret = new ARGB();
            ret.A = rdr.ReadByte();
            ret.R = rdr.ReadByte();
            ret.G = rdr.ReadByte();
            ret.B = rdr.ReadByte();
            return ret;
        }

        public void Write(NWriter wtr)
        {
            wtr.Write(A);
            wtr.Write(R);
            wtr.Write(G);
            wtr.Write(B);
        }
    }

    public struct ObjectSlot
    {
        public int ObjectId;
        public short ObjectType;
        public byte SlotId;

        public static ObjectSlot Read(NReader rdr)
        {
            var ret = new ObjectSlot();
            ret.ObjectId = rdr.ReadInt32();
            ret.SlotId = rdr.ReadByte();
            ret.ObjectType = rdr.ReadInt16();
            return ret;
        }

        public void Write(NWriter wtr)
        {
            wtr.Write(ObjectId);
            wtr.Write(SlotId);
            wtr.Write(ObjectType);
        }

        public override string ToString()
        {
            return string.Format("{{ObjectId: {0}, SlotId: {1}, ObjectType: {2}}}", ObjectId, SlotId, ObjectType);
        }
    }

    public struct TimedPosition
    {
        public Position Position;
        public int Time;

        public static TimedPosition Read(NReader rdr)
        {
            var ret = new TimedPosition();
            ret.Time = rdr.ReadInt32();
            ret.Position = Position.Read(rdr);
            return ret;
        }

        public void Write(NWriter wtr)
        {
            wtr.Write(Time);
            Position.Write(wtr);
        }

        public override string ToString()
        {
            return string.Format("{{Time: {0}, Position: {1}}}", Time, Position);
        }
    }

    public struct Position
    {
        public float X;
        public float Y;

        public static Position Read(NReader rdr)
        {
            var ret = new Position();
            ret.X = rdr.ReadSingle();
            ret.Y = rdr.ReadSingle();
            return ret;
        }

        public void Write(NWriter wtr)
        {
            wtr.Write(X);
            wtr.Write(Y);
        }

        public bool Finite { get { return Number(X) && Number(Y); } }

        public static bool Number(float f) { return !float.IsNaN(f) && !float.IsInfinity(f); }

        public override string ToString()
        {
            return string.Format("{{X: {0}, Y: {1}}}", X, Y);
        }
    }

    public struct ObjectDef
    {
        public ushort ObjectType;
        public ObjectStats Stats;

        public static ObjectDef Read(NReader rdr)
        {
            var ret = new ObjectDef();
            ret.ObjectType = rdr.ReadUInt16();
            ret.Stats = ObjectStats.Read(rdr);
            return ret;
        }

        public void Write(NWriter wtr)
        {
            wtr.Write(ObjectType);
            Stats.Write(wtr);
        }
    }

    public struct QuickSlotStat
    {
        public int ItemType, Count;
        public QuickSlotStat(int itemType, int count) { ItemType = itemType; Count = count; }
        public override string ToString() { return ItemType + "x" + Count; }
    }

    public struct ObjectStats
    {
        public int Id;
        public Position Position;
        public KeyValuePair<StatsType, object>[] Stats;

        public static bool IsQuickSlot(StatsType type) { return type >= StatsType.QuickSlot0 && type <= StatsType.QuickSlot2; }

        public static ObjectStats Read(NReader rdr)
        {
            var ret = new ObjectStats();
            ret.Id = rdr.ReadCompressed();
            ret.Position = Position.Read(rdr);
            ret.Stats = new KeyValuePair<StatsType, object>[rdr.ReadCountCompressed(2)];
            for (int i = 0; i < ret.Stats.Length; i++)
            {
                var type = (StatsType) rdr.ReadByte();
                if (type == StatsType.Guild || type == StatsType.Name || type == StatsType.BackpackData || type == StatsType.DungeonModifiers || (type >= StatsType.InvData0 && type <= StatsType.InvData11) )
                    ret.Stats[i] = new KeyValuePair<StatsType, object>(type, rdr.ReadUTF());
                else if (IsQuickSlot(type))
                    ret.Stats[i] = new KeyValuePair<StatsType, object>(type, new QuickSlotStat(rdr.ReadCompressed(), rdr.ReadCompressed()));
                else
                    ret.Stats[i] = new KeyValuePair<StatsType, object>(type, rdr.ReadCompressed());
            }

            return ret;
        }

        public void Write(NWriter wtr)
        {
            wtr.WriteCompressed(Id);
            Position.Write(wtr);

            wtr.WriteCompressed(Stats.Length);
            foreach (var i in Stats)
            {
                wtr.Write((byte) i.Key);
                if (i.Value is string) wtr.WriteUTF(i.Value as string);
                else if (i.Value is QuickSlotStat)
                {
                    var q = (QuickSlotStat) i.Value;
                    wtr.WriteCompressed(q.ItemType);
                    wtr.WriteCompressed(q.Count);
                }
                else wtr.WriteCompressed((int) i.Value);
            }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
