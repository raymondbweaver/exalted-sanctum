using System;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;

namespace db
{
public class NReader : BinaryReader
{
    public NReader(Stream s) : base(s, Encoding.UTF8)
    {
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct Bits
    {
        [FieldOffset(0)] public float F;
        [FieldOffset(0)] public int I;
        [FieldOffset(0)] public double D;
        [FieldOffset(0)] public long L;
    }

    public override short ReadInt16()
    {
        return IPAddress.NetworkToHostOrder(base.ReadInt16());
    }

    public override int ReadInt32()
    {
        return IPAddress.NetworkToHostOrder(base.ReadInt32());
    }

    public override long ReadInt64()
    {
        return IPAddress.NetworkToHostOrder(base.ReadInt64());
    }

    public override ushort ReadUInt16()
    {
        return (ushort) IPAddress.NetworkToHostOrder((short) base.ReadUInt16());
    }

    public override uint ReadUInt32()
    {
        return (uint) IPAddress.NetworkToHostOrder((int) base.ReadUInt32());
    }

    public override ulong ReadUInt64()
    {
        return (ulong) IPAddress.NetworkToHostOrder((long) base.ReadUInt64());
    }

    public override float ReadSingle()
    {
        return new Bits { I = ReadInt32() }.F;
    }

    public override double ReadDouble()
    {
        return new Bits { L = ReadInt64() }.D;
    }

    public string ReadNullTerminatedString()
    {
        var ret = new StringBuilder();
        byte b = ReadByte();
        while (b != 0)
        {
            ret.Append((char) b);
            b = ReadByte();
        }
        return ret.ToString();
    }

    public const int MaxStringBytes = 0x10000;

    private byte[] ReadStringBytes(long length)
    {
        if (length < 0)
            throw new InvalidDataException("negative string length " + length);
        long room = BaseStream.CanSeek ? BaseStream.Length - BaseStream.Position : MaxStringBytes;
        if (length > room)
            throw new InvalidDataException("string length " + length + " is more than the " + room + " bytes left");
        return ReadBytes((int) length);
    }

    public int ReadCount16(int elementBytes)
    {
        return CheckCount(ReadInt16(), elementBytes);
    }

    public int ReadCount32(int elementBytes)
    {
        return CheckCount(ReadInt32(), elementBytes);
    }

    private int CheckCount(long count, int elementBytes)
    {
        if (count < 0)
            throw new InvalidDataException("negative count " + count);
        long room = BaseStream.CanSeek ? BaseStream.Length - BaseStream.Position : MaxStringBytes;
        if (count * elementBytes > room)
            throw new InvalidDataException("count " + count + " of " + elementBytes + " bytes is more than the " + room + " bytes left");
        return (int) count;
    }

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

    public int ReadCountCompressed(int elementBytes)
    {
        return CheckCount(ReadCompressed(), elementBytes);
    }

    public string ReadUTF()
    {
        return Encoding.UTF8.GetString(ReadStringBytes(ReadUInt16()));
    }

    public string Read32UTF()
    {
        return Encoding.UTF8.GetString(ReadStringBytes(ReadInt32()));
    }
}
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
