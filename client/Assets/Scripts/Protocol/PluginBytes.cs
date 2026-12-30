using System;
using System.Collections.Generic;
using System.Text;

namespace ExaltedSanctum.Protocol
{
    public sealed class PluginBytes
    {
        private readonly List<byte> made = new List<byte>();
        private readonly byte[] data;
        private int at;

        public PluginBytes() { }
        public PluginBytes(byte[] body) { data = body ?? new byte[0]; }

        public byte[] ToArray() { return made.ToArray(); }
        public void Byte(int n) { made.Add((byte)n); }
        public void Flag(bool on) { made.Add((byte)(on ? 1 : 0)); }
        public void Short(int n) { made.AddRange(BitConverter.GetBytes((ushort)n)); }
        public void Int(int n) { made.AddRange(BitConverter.GetBytes(n)); }
        public void Real(float n) { made.AddRange(BitConverter.GetBytes(n)); }
        public void Text(string s)
        {
            var b = Encoding.UTF8.GetBytes(s ?? "");
            if (b.Length > 255) throw new ArgumentException("the text is too long");
            made.Add((byte)b.Length);
            made.AddRange(b);
        }

        public bool AtEnd { get { return at == data.Length; } }
        private int Take(int n)
        {
            if (at + n > data.Length) throw new ArgumentException("past the end");
            at += n;
            return at - n;
        }
        public int Byte() { return data[Take(1)]; }
        public bool Flag()
        {
            int n = Byte();
            if (n > 1) throw new ArgumentException("no yes or no");
            return n == 1;
        }
        public int Short() { return BitConverter.ToUInt16(data, Take(2)); }
        public int Int() { return BitConverter.ToInt32(data, Take(4)); }
        public float Real(float min, float max)
        {
            float n = BitConverter.ToSingle(data, Take(4));
            if (!(n >= min && n <= max)) throw new ArgumentException("a number is out of its range");
            return n;
        }
        public int Whole(int min, int max)
        {
            int n = Int();
            if (n < min || n > max) throw new ArgumentException("a number is out of its range");
            return n;
        }
        public string Text() { int n = Byte(); return Encoding.UTF8.GetString(data, Take(n), n); }

        public string Content()
        {
            string s = Text();
            if (s.Length > 0 && !PluginEffectRules.IsContentId(s)) throw new ArgumentException("a name is of no plugin's content");
            return s;
        }

        public void Grounds(int[] all) { Byte(all.Length); foreach (int g in all) Short(g); }
        public int[] Grounds(int least)
        {
            int n = Byte();
            if (n < least || n > PluginBeneathRules.MaxGrounds) throw new ArgumentException("so many grounds do not go");
            var all = new int[n];
            for (int i = 0; i < n; i++) if ((all[i] = Short()) == 0) throw new ArgumentException("a ground has no number");
            return all;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
