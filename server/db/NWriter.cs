using System;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;

namespace db
{
public class NWriter : BinaryWriter
{
    public NWriter(Stream s) : base(s, Encoding.UTF8)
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

    private byte[] utf = new byte[256];

    private int Utf8(string str)
    {
        int max = Encoding.UTF8.GetMaxByteCount(str.Length);
        if (max > utf.Length) utf = new byte[Math.Max(max, utf.Length * 2)];
        return Encoding.UTF8.GetBytes(str, 0, str.Length, utf, 0);
    }

    public override void Write(short value)
    {
        base.Write(IPAddress.HostToNetworkOrder(value));
    }

    public override void Write(int value)
    {
        base.Write(IPAddress.HostToNetworkOrder(value));
    }

    public override void Write(long value)
    {
        base.Write(IPAddress.HostToNetworkOrder(value));
    }

    public override void Write(ushort value)
    {
        base.Write((ushort) IPAddress.HostToNetworkOrder((short) value));
    }

    public override void Write(uint value)
    {
        base.Write((uint) IPAddress.HostToNetworkOrder((int) value));
    }

    public override void Write(ulong value)
    {
        base.Write((ulong) IPAddress.HostToNetworkOrder((long) value));
    }

    public override void Write(float value)
    {
        Write(new Bits { F = value }.I);
    }

    public override void Write(double value)
    {
        Write(new Bits { D = value }.L);
    }

    public void WriteCompressed(int value)
    {
        uint m = value < 0 ? (uint)(-(long)value) : (uint)value;
        int b = (int)(m & 0x3F) | (value < 0 ? 0x40 : 0);
        m >>= 6;
        while (m != 0)
        {
            Write((byte)(b | 0x80));
            b = (int)(m & 0x7F);
            m >>= 7;
        }
        Write((byte)b);
    }

    public void WriteNullTerminatedString(string str)
    {
        Write(utf, 0, Utf8(str));
        Write((byte) 0);
    }

    public void WriteUTF(string str)
    {
        if (str == null)
            Write((short) 0);
        else
        {
            int length = Utf8(str);
            if (length > ushort.MaxValue)
            {
                length = ushort.MaxValue;
                while (length > 0 && (utf[length] & 0xC0) == 0x80) length--;
            }
            Write((ushort) length);
            Write(utf, 0, length);
        }
    }

    public void Write32UTF(string str)
    {
        int length = Utf8(str);
        Write(length);
        Write(utf, 0, length);
    }
}
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
