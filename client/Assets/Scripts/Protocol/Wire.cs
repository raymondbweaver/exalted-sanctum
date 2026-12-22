using System;
using System.IO;
using System.Text;

namespace ExaltedSanctum.Protocol
{
    public sealed class PacketReader
    {
        private readonly byte[] data;
        private readonly int end;
        private int pos;

        public PacketReader(byte[] data, int offset = 0) : this(data, offset, data.Length - offset) { }

        public PacketReader(byte[] data, int offset, int length)
        {
            this.data = data;
            pos = offset;
            end = offset + length;
        }

        public int Position { get { return pos; } }
        public int Remaining { get { return end - pos; } }

        private void Need(int n)
        {
            if (pos + n > end) throw new EndOfStreamException("Packet ended early (needed " + n + " more bytes)");
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
        private struct Bits
        {
            [System.Runtime.InteropServices.FieldOffset(0)] public float F;
            [System.Runtime.InteropServices.FieldOffset(0)] public int I;
        }

        public byte ReadByte() { Need(1); return data[pos++]; }
        public bool ReadBool() { return ReadByte() != 0; }

        public short ReadInt16() { Need(2); var v = (short)((data[pos] << 8) | data[pos + 1]); pos += 2; return v; }
        public ushort ReadUInt16() { return (ushort)ReadInt16(); }

        public int ReadInt32()
        {
            Need(4);
            var v = (data[pos] << 24) | (data[pos + 1] << 16) | (data[pos + 2] << 8) | data[pos + 3];
            pos += 4;
            return v;
        }
        public uint ReadUInt32() { return (uint)ReadInt32(); }
        public long ReadInt64() { long hi = (uint)ReadInt32(); return (hi << 32) | (uint)ReadInt32(); }

        public int ReadCompressed()
        {
            int b = ReadByte();
            bool negative = (b & 0x40) != 0;
            long v = b & 0x3F;
            int shift = 6;
            while ((b & 0x80) != 0)
            {
                if (shift > 27) throw new InvalidDataException("a compressed int longer than 5 bytes");
                b = ReadByte();
                v |= (long)(b & 0x7F) << shift;
                shift += 7;
            }
            if (negative) v = -v;
            if (v < int.MinValue || v > int.MaxValue) throw new InvalidDataException("a compressed int past 32 bits");
            return (int)v;
        }

        public int ReadCount(int count, int elementBytes)
        {
            if (count < 0 || (long)count * elementBytes > end - pos) throw new InvalidDataException("count " + count + " is more than the packet holds");
            return count;
        }

        public float ReadSingle()
        {
            return new Bits { I = ReadInt32() }.F;
        }

        private static readonly byte[] NoBytes = new byte[0];

        public byte[] ReadBytes(int n)
        {
            if (n < 0) throw new InvalidDataException("negative length");
            Need(n);
            if (n == 0) return NoBytes;
            var b = new byte[n];
            Buffer.BlockCopy(data, pos, b, 0, n);
            pos += n;
            return b;
        }

        public string ReadUTF() { return ReadString((ushort)ReadInt16()); }

        public string Read32UTF() { return ReadString(ReadInt32()); }

        private string ReadString(int n)
        {
            if (n < 0) throw new InvalidDataException("negative length");
            Need(n);
            var s = Encoding.UTF8.GetString(data, pos, n);
            pos += n;
            return s;
        }
    }

    public sealed class PacketWriter
    {
        private readonly MemoryStream ms = new MemoryStream();

        public void Reset() { ms.SetLength(0); }
        public int Length { get { return (int)ms.Length; } }
        public byte[] Buffer { get { return ms.GetBuffer(); } }

        public void Skip(int n) { for (int i = 0; i < n; i++) ms.WriteByte(0); }

        public void Write(byte v) { ms.WriteByte(v); }
        public void Write(bool v) { ms.WriteByte(v ? (byte)1 : (byte)0); }
        public void Write(short v) { ms.WriteByte((byte)(v >> 8)); ms.WriteByte((byte)v); }
        public void Write(ushort v) { Write((short)v); }

        public void Write(int v)
        {
            ms.WriteByte((byte)(v >> 24));
            ms.WriteByte((byte)(v >> 16));
            ms.WriteByte((byte)(v >> 8));
            ms.WriteByte((byte)v);
        }
        public void Write(uint v) { Write((int)v); }

        public void WriteCompressed(int v)
        {
            uint m = v < 0 ? (uint)(-(long)v) : (uint)v;
            int b = (int)(m & 0x3F) | (v < 0 ? 0x40 : 0);
            m >>= 6;
            while (m != 0)
            {
                ms.WriteByte((byte)(b | 0x80));
                b = (int)(m & 0x7F);
                m >>= 7;
            }
            ms.WriteByte((byte)b);
        }

        public void Write(float v) { Write(new FloatBits { F = v }.I); }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
        private struct FloatBits
        {
            [System.Runtime.InteropServices.FieldOffset(0)] public float F;
            [System.Runtime.InteropServices.FieldOffset(0)] public int I;
        }

        public void Write(byte[] v) { ms.Write(v, 0, v.Length); }

        public void WriteUTF(string s)
        {
            var b = Encoding.UTF8.GetBytes(s ?? "");
            Write((short)b.Length);
            Write(b);
        }

        public void Write32UTF(string s)
        {
            var b = Encoding.UTF8.GetBytes(s ?? "");
            Write(b.Length);
            Write(b);
        }

        public byte[] ToArray() { return ms.ToArray(); }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
