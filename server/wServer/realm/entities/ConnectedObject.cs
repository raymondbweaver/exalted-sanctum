using System;
using System.Collections.Generic;

namespace wServer.realm.entities
{
    public enum ConnectionType
    {
        Dot = 0,
        ShortLine = 1,
        L = 2,
        Line = 3,
        T = 4,
        Cross = 5
    }

    public class ConnectionInfo
    {
        public static Dictionary<uint, ConnectionInfo> Infos { get; } = new Dictionary<uint, ConnectionInfo>();

        public static Dictionary<Tuple<ConnectionType, int>, ConnectionInfo> Infos2 { get; } =
            new Dictionary<Tuple<ConnectionType, int>, ConnectionInfo>();

        static ConnectionInfo()
        {
            Build(0x02020202, ConnectionType.Dot);
            Build(0x01020202, ConnectionType.ShortLine);
            Build(0x01010202, ConnectionType.L);
            Build(0x01020102, ConnectionType.Line);
            Build(0x01010201, ConnectionType.T);
            Build(0x01010101, ConnectionType.Cross);
        }

        private ConnectionInfo(uint bits, ConnectionType type, int rotation)
        {
            Bits = bits;
            Type = type;
            Rotation = rotation;
        }

        public ConnectionType Type { get; private set; }
        public int Rotation { get; private set; }
        public uint Bits { get; private set; }

        private static void Build(uint bits, ConnectionType type)
        {
            for (int i = 0; i < 4; i++)
                if (!Infos.ContainsKey(bits))
                {
                    Infos[bits] = Infos2[Tuple.Create(type, i*90)] = new ConnectionInfo(bits, type, i*90);
                    bits = (bits >> 8) | (bits << 24);
                }
        }
    }

    public static class ConnectionComputer
    {
        public static ConnectionInfo Compute(Func<int, int, bool> offset)
        {
            var z = new bool[3, 3];
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                    z[x + 1, y + 1] = offset(x, y);

            if (z[1, 0] && z[1, 2] && z[0, 1] && z[2, 1])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.Cross, 0)];

            if (z[0, 1] && z[1, 1] && z[2, 1] && z[1, 0])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.T, 0)];
            if (z[1, 0] && z[1, 1] && z[1, 2] && z[2, 1])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.T, 90)];
            if (z[0, 1] && z[1, 1] && z[2, 1] && z[1, 2])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.T, 180)];
            if (z[1, 0] && z[1, 1] && z[1, 2] && z[0, 1])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.T, 270)];

            if (z[1, 0] && z[1, 1] && z[1, 2]) 
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.Line, 0)];
            if (z[0, 1] && z[1, 1] && z[2, 1])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.Line, 90)];

            if (z[1, 0] && z[2, 1])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.L, 0)];
            if (z[2, 1] && z[1, 2])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.L, 90)];
            if (z[1, 2] && z[0, 1])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.L, 180)];
            if (z[0, 1] && z[1, 0])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.L, 270)];

            if (z[1, 0])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.ShortLine, 0)];
            if (z[2, 1])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.ShortLine, 90)];
            if (z[1, 2])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.ShortLine, 180)];
            if (z[0, 1])
                return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.ShortLine, 270)];

            return ConnectionInfo.Infos2[Tuple.Create(ConnectionType.Dot, 0)];
        }

        public static string GetConnString(Func<int, int, bool> offset)
        {
            return "conn:" + Compute(offset).Bits;
        }
    }

    public class ConnectedObject : StaticObject
    {
        public ConnectedObject(RealmManager manager, ushort objType)
            : base(manager, objType, null, true, false, true)
        {
        }

        public ConnectionInfo Connection { get; set; }

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.ObjectConnection] = (int)ConnectionComputer.Compute((_x, _y) => false).Bits;
            base.ExportStats(stats);
        }

        public override bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            return true;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
