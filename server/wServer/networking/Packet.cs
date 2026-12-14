using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using wServer.networking.svrPackets;
using db;

namespace wServer.networking
{
    public abstract class Packet
    {
        public static Dictionary<PacketID, Packet> Packets = new Dictionary<PacketID, Packet>();

        static Packet()
        {
            foreach (Type i in typeof (Packet).Assembly.GetTypes())
                if (typeof (Packet).IsAssignableFrom(i) && !i.IsAbstract)
                {
                    var pkt = (Packet) Activator.CreateInstance(i);
                    if (!(pkt is ServerPacket))
                        Packets.Add(pkt.ID, pkt);
                }
        }

        public abstract PacketID ID { get; }
        public abstract Packet CreateInstance();

        public int WireBytes;

        public void Read(Client client, byte[] body, int offset, int len)
        {
            WireBytes = len;
            var r = bodyReader;
            if (r == null || r.Busy) { Read(new NReader(new MemoryStream(body, offset, len))); return; }
            r.Busy = true;
            try
            {
                r.Body.Reset(body, offset, len);
                Read(r.Reader);
            }
            finally { r.Body.Reset(null, 0, 0); r.Busy = false; }
        }

        [ThreadStatic] private static BodyReader bodyReaderOfThread;
        private static BodyReader bodyReader { get { return bodyReaderOfThread ?? (bodyReaderOfThread = new BodyReader()); } }

        private sealed class BodyReader
        {
            public readonly BodyStream Body = new BodyStream();
            public readonly NReader Reader;
            public bool Busy;
            public BodyReader() { Reader = new NReader(Body); }
        }

        public int Write(Client client, byte[] buff, int offset)
        {
            return Write(client, new PacketBuffer(buff), offset);
        }

        public int Write(Client client, PacketBuffer pb, int offset)
        {
            var s = pb.Stream;
            s.Position = offset + 5;
            Write(pb.Writer);

            var len = (int) s.Position - offset - 5;
            var buff = pb.Array;
            int total = len + 5;
            buff[offset] = (byte) (total >> 24);
            buff[offset + 1] = (byte) (total >> 16);
            buff[offset + 2] = (byte) (total >> 8);
            buff[offset + 3] = (byte) total;
            buff[offset + 4] = (byte) ID;
            return total;
        }

        protected abstract void Read(NReader rdr);
        protected abstract void Write(NWriter wtr);

        public override string ToString()
        {
            var ret = new StringBuilder("{");
            PropertyInfo[] arr = GetType().GetProperties();
            for (int i = 0; i < arr.Length; i++)
            {
                if (i != 0) ret.Append(", ");
                ret.AppendFormat("{0}: {1}", arr[i].Name, arr[i].GetValue(this, null));
            }
            ret.Append("}");
            return ret.ToString();
        }
    }

    internal sealed class BodyStream : Stream
    {
        private byte[] buf;
        private int start, end, pos;

        public void Reset(byte[] array, int offset, int count)
        {
            buf = array;
            start = pos = offset;
            end = offset + count;
        }

        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return true; } }
        public override bool CanWrite { get { return false; } }
        public override long Length { get { return end - start; } }
        public override long Position
        {
            get { return pos - start; }
            set { if (value < 0) throw new ArgumentOutOfRangeException("value"); pos = (int) Math.Min(end, start + value); }
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int n = Math.Min(count, end - pos);
            if (n <= 0) return 0;
            Buffer.BlockCopy(buf, pos, buffer, offset, n);
            pos += n;
            return n;
        }

        public override int Read(Span<byte> buffer)
        {
            int n = Math.Min(buffer.Length, end - pos);
            if (n <= 0) return 0;
            new ReadOnlySpan<byte>(buf, pos, n).CopyTo(buffer);
            pos += n;
            return n;
        }

        public override int ReadByte()
        {
            return pos < end ? buf[pos++] : -1;
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            long at = origin == SeekOrigin.Begin ? offset : origin == SeekOrigin.Current ? Position + offset : Length + offset;
            Position = at;
            return Position;
        }

        public override void Flush() { }
        public override void SetLength(long value) { throw new NotSupportedException(); }
        public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
    }

    public sealed class PacketBuffer
    {
        public byte[] Array { get; }
        public readonly MemoryStream Stream;
        public readonly NWriter Writer;

        public PacketBuffer(byte[] array)
        {
            Array = array;
            Stream = new MemoryStream(array, 0, array.Length, true, true);
            Writer = new NWriter(Stream);
        }
    }

    public class NopPacket : Packet
    {
        public override PacketID ID
        {
            get { return PacketID.Packet; }
        }

        public override Packet CreateInstance()
        {
            return new NopPacket();
        }

        protected override void Read(NReader rdr)
        {
        }

        protected override void Write(NWriter wtr)
        {
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
