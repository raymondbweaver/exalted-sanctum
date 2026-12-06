using System;
using System.Globalization;

namespace ExaltedSanctum.Protocol
{
    public sealed class PacketLatency
    {
        public const int Buckets = 512;
        private readonly int[] apply = new int[Buckets], drawn = new int[Buckets];
        private readonly int[] frame = new int[4096];
        private int inFrame;
        private long packets, frames;

        public bool TrackDrawn;

        public long Packets { get { return packets; } }

        public void Applied(int arrivedMs, int nowMs)
        {
            apply[Bucket(nowMs - arrivedMs)]++;
            packets++;
            if (TrackDrawn && inFrame < frame.Length) frame[inFrame++] = arrivedMs;
        }

        public void FrameDrawn(int nowMs)
        {
            for (int i = 0; i < inFrame; i++) drawn[Bucket(nowMs - frame[i])]++;
            if (inFrame > 0) frames++;
            inFrame = 0;
        }

        public void Reset()
        {
            Array.Clear(apply, 0, Buckets);
            Array.Clear(drawn, 0, Buckets);
            inFrame = 0;
            packets = frames = 0;
        }

        private static int Bucket(int ms) { return ms < 0 ? 0 : ms >= Buckets ? Buckets - 1 : ms; }

        public int Percentile(int pct, bool toDrawn = false)
        {
            var b = toDrawn ? drawn : apply;
            long n = 0;
            for (int i = 0; i < Buckets; i++) n += b[i];
            if (n == 0) return -1;
            long want = Math.Max(1, (n * pct + 99) / 100), seen = 0;
            for (int i = 0; i < Buckets; i++)
                if ((seen += b[i]) >= want) return i;
            return Buckets - 1;
        }

        public int Max(bool toDrawn = false)
        {
            var b = toDrawn ? drawn : apply;
            for (int i = Buckets - 1; i >= 0; i--) if (b[i] > 0) return i;
            return -1;
        }

        public string Report()
        {
            return string.Format(CultureInfo.InvariantCulture, "packets {0} in {1} frames; apply p50 {2} p99 {3} max {4} ms; drawn p50 {5} p99 {6} max {7} ms",
                packets, frames, Percentile(50), Percentile(99), Max(), Percentile(50, true), Percentile(99, true), Max(true));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
