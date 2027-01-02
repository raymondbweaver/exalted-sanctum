using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading;

namespace wServer.networking
{
    internal static class TransportLimits
    {
        public static int InboundPackets = 2000, InboundBytes = 1 << 20;
        public static int InboundGlobalPackets = 50000;
        public static long InboundGlobalBytes = 64L << 20;
        public static int OutboundPackets = 10000, OutboundStallMs = 30000;
        public static int OutboundGlobalPackets = 200000;
        public static int NetworkDrainPackets = 1000;
        public static int LogicDrainMs = 200;
        public static int DatabaseQueue = 1000, AfterDatabase = 256;
        public static int PacketsPerSecond = 5000, LogicQueue = 20000, ConnectionsPerAddress = 32;

        public static void Configure(db.SimpleSettings s)
        {
            InboundPackets = Math.Max(16, s.GetValue<int>("inboundPackets", "2000"));
            InboundBytes = Math.Max(0x20000, s.GetValue<int>("inboundBytes", "1048576"));
            InboundGlobalPackets = Math.Max(InboundPackets, s.GetValue<int>("inboundGlobalPackets", "50000"));
            InboundGlobalBytes = Math.Max(InboundBytes, s.GetValue<long>("inboundGlobalBytes", "67108864"));
            OutboundPackets = Math.Max(256, s.GetValue<int>("outboundPackets", "10000"));
            OutboundStallMs = Math.Max(5000, s.GetValue<int>("outboundStallMs", "30000"));
            OutboundGlobalPackets = Math.Max(OutboundPackets, s.GetValue<int>("outboundGlobalPackets", "200000"));
            NetworkDrainPackets = Math.Max(16, s.GetValue<int>("networkDrainPackets", "1000"));
            LogicDrainMs = Math.Max(10, s.GetValue<int>("logicDrainMs", "200"));
            DatabaseQueue = Math.Max(64, s.GetValue<int>("databaseQueue", "1000"));
            AfterDatabase = Math.Max(16, s.GetValue<int>("afterDatabase", "256"));
            PacketsPerSecond = Math.Max(100, s.GetValue<int>("packetsPerSecond", "5000"));
            LogicQueue = Math.Max(10000, s.GetValue<int>("logicQueue", "20000"));
            ConnectionsPerAddress = Math.Max(4, s.GetValue<int>("connectionsPerAddress", "32"));
        }

        private static readonly object addressLock = new object();
        private static readonly Dictionary<IPAddress, int> liveByAddress = new Dictionary<IPAddress, int>();

        public static bool TakeAddress(IPAddress address)
        {
            if (address == null) return true;
            lock (addressLock)
            {
                int n;
                liveByAddress.TryGetValue(address, out n);
                if (n >= ConnectionsPerAddress && !IPAddress.IsLoopback(address)) { AddressRefusals++; return false; }
                liveByAddress[address] = ++n;
                Max(ref AddressMax, n);
                return true;
            }
        }

        public static void ReleaseAddress(IPAddress address)
        {
            if (address == null) return;
            lock (addressLock)
            {
                int n;
                if (!liveByAddress.TryGetValue(address, out n)) return;
                if (n <= 1) liveByAddress.Remove(address); else liveByAddress[address] = n - 1;
            }
        }

        public static IPAddress AddressOf(System.Net.Sockets.Socket skt)
        {
            try
            {
                var address = (skt.RemoteEndPoint as IPEndPoint)?.Address;
                return address != null && address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
            }
            catch (Exception) { return null; }
        }

        public static long Now { get { return Stopwatch.GetTimestamp(); } }
        public static int MsSince(long at) { return (int)Math.Min(int.MaxValue, (Stopwatch.GetTimestamp() - at) * 1000 / Stopwatch.Frequency); }

        public static int InDepthMax, InConnMax, InOldestMax, OutDepthMax, OutConnMax, OutOldestMax, LogicDepthMax, LogicOldestMax;
        public static long InBytesMax;
        public static int LogicDrainsCut, NetworkDrainsCut, Floods, Stalls;
        public static int RateMax, AddressMax, LogicHolds, AddressRefusals;

        private static string rateMaxKinds = "";
        public static void Rate(int count, int[] kinds)
        {
            if (count <= RateMax) return;
            RateMax = count;
            rateMaxKinds = count < 200 ? "" : " (" + Kinds(kinds) + ")";
        }

        public static string Kinds(int[] kinds)
        {
            return string.Join(", ", kinds.Select((n, id) => new KeyValuePair<int, int>(id, n)).Where(k => k.Value > 0).OrderByDescending(k => k.Value).Take(5)
                .Select(k => (PacketID)k.Key + " " + k.Value));
        }

        public static void Max(ref int field, int value) { if (value > field) field = value; }
        public static void Max(ref long field, long value) { if (value > field) field = value; }

        public static string Report(int handshakes)
        {
            var line = string.Format("[perf] queues (most in the window): inbound {0} packets, {1} KB, oldest {2} ms, one connection {3} | outbound {4} packets, one connection {5}, oldest {6} ms | logic actions {7}, oldest {8} ms, drains cut {9} | network drains cut {10} | TLS handshakes now {11} | disconnected: {12} flooding, {13} not reading | one connection {14} packets a second{18} | one address {15} connections, {16} refused | network held for the logic queue {17} times",
                InDepthMax, InBytesMax >> 10, InOldestMax, InConnMax, OutDepthMax, OutConnMax, OutOldestMax, LogicDepthMax, LogicOldestMax, LogicDrainsCut,
                NetworkDrainsCut, handshakes, Floods, Stalls, RateMax, AddressMax, AddressRefusals, LogicHolds, rateMaxKinds);
            rateMaxKinds = "";
            RateMax = AddressMax = LogicHolds = AddressRefusals = 0;
            InDepthMax = InConnMax = InOldestMax = OutDepthMax = OutConnMax = OutOldestMax = LogicDepthMax = LogicOldestMax = 0;
            InBytesMax = 0;
            LogicDrainsCut = NetworkDrainsCut = Floods = Stalls = 0;
            return line;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
