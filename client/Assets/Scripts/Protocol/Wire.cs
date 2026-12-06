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

        public float ReadSingle()
        {
            return new Bits { I = ReadInt32() }.F;
        }

        public byte[] ReadBytes(int n)
        {
            if (n < 0) throw new InvalidDataException("negative length");
            Need(n);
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
// Last modified by raymond at 12:52 AM EST December 6th, 2026
