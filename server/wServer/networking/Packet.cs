using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using wServer.networking.svrPackets;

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

        public abstract void Crypt(Client client, byte[] dat, int offset, int len);

        public int WireBytes;

        public void Read(Client client, byte[] body, int offset, int len)
        {
            WireBytes = len;
            Crypt(client, body, offset, len);
            Read(new NReader(new MemoryStream(body)));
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
            Crypt(client, buff, offset + 5, len);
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

    public sealed class PacketBuffer
    {
        public readonly byte[] Array;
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

        public override void Crypt(Client client, byte[] dat, int offset, int len)
        {
        }

        protected override void Read(NReader rdr)
        {
        }

        protected override void Write(NWriter wtr)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
