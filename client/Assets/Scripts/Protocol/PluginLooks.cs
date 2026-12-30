using System;
using System.Collections.Generic;
using System.Text;

namespace ExaltedSanctum.Protocol
{
    public static class PluginLookRules
    {
        public const string Feature = "looks.1";
        public const int MaxLooks = 32, MaxLights = 16, MaxDarks = 4;
        public const int MaxCoordinate = 2047, MaxTarget = 0xFFFF;

        public const float MaxCover = 0.6f;

        public const byte Layer = 1, Floor = 2, Wall = 3, Light = 4, Dark = 5;
        public const int DepthBelow = 0, DepthGround = 1, DepthAbove = 2;
        public const int FacesAll = 0, FacesTop = 1, FacesSides = 2;

        private static EffectParam Num(string name, float min, float max, float normal) { return new EffectParam { Name = name, Min = min, Max = max, Default = normal }; }
        private static EffectParam Must(string name, float min, float max) { return new EffectParam { Name = name, Min = min, Max = max, Required = true }; }
        private static EffectParam Whole(string name, float min, float max, float normal) { return new EffectParam { Name = name, Type = EffectParamType.Whole, Min = min, Max = max, Default = normal }; }
        private static EffectParam Colour(string name, int normal) { return new EffectParam { Name = name, Type = EffectParamType.Colour, Max = 0xFFFFFF, Default = normal }; }
        private static EffectParam Choice(string name, int normal, params string[] choices) { return new EffectParam { Name = name, Type = EffectParamType.Choice, Max = choices.Length - 1, Default = normal, Choices = choices }; }
        private static EffectParam Fade() { return Whole("fadeMs", 300, 10000, 500); }

        private static EffectParam[] Material(params EffectParam[] own)
        {
            var all = new List<EffectParam>
            {
                new EffectParam { Name = "sheet", Type = EffectParamType.Sheet },
                Whole("index", 0, 4095, 0), Whole("frames", 1, 64, 1), Whole("frameMs", 50, 10000, 200),
                Num("tiles", 0.25f, 16, 1), Colour("color", 0xFFFFFF), Num("opacity", 0, 1, 1),
                Num("flowX", -8, 8, 0), Num("flowY", -8, 8, 0),
                Num("wave", 0, 0.5f, 0), Num("waveTiles", 1, 16, 4), Whole("waveMs", 500, 60000, 4000),
                Num("pulse", 0, 1, 0), Whole("pulseMs", 1000, 60000, 4000),
                Num("shine", 0, 0.5f, 0), Colour("shineColor", 0xFFFFFF), Whole("shineMs", 1000, 60000, 4000), Num("shineTiles", 2, 32, 8),
                Fade()
            };
            all.AddRange(own);
            return all.ToArray();
        }

        public static readonly EffectKind[] Kinds =
        {
            new EffectKind { Id = Layer, Name = "layer", Params = Material(Choice("depth", DepthGround, "below", "ground", "above"), Num("drift", 0, 0.9f, 0), Num("soft", 0, 8, 0)) },
            new EffectKind { Id = Floor, Name = "floor", Params = Material() },
            new EffectKind { Id = Wall, Name = "wall", Params = Material(Choice("faces", FacesAll, "all", "top", "sides")) },
            new EffectKind { Id = Light, Name = "light", Params = new[] { Must("radius", 0.5f, 20), Colour("color", 0xFFD080), Num("strength", 0, 0.5f, 0.2f), Num("clears", 0, 1, 1),
                Num("pulse", 0, 0.5f, 0), Whole("pulseMs", 1000, 60000, 3000), Fade() } },
            new EffectKind { Id = Dark, Name = "dark", Params = new[] { Must("strength", 0.05f, MaxCover), Colour("color", 0), Num("soft", 0, 8, 1), Fade() } }
        };

        public static EffectKind Find(string name) { foreach (var k in Kinds) if (k.Name == name) return k; return null; }
        public static EffectKind Find(byte id) { foreach (var k in Kinds) if (k.Id == id) return k; return null; }
    }

    public sealed class PluginLook
    {
        public EffectKind Kind;
        public float[] Numbers;
        public string Content = "";
        public int Target;
        public int X0, Y0, X1, Y1;

        public int Id;
        public bool Shown;

        public PluginLook() { }
        public PluginLook(EffectKind kind)
        {
            Kind = kind;
            Numbers = new float[kind.Params.Length];
            for (int i = 0; i < Numbers.Length; i++) Numbers[i] = kind.Params[i].Default;
        }

        public float this[string param]
        {
            get { int i = Kind.IndexOf(param); return i < 0 ? 0f : Numbers[i]; }
            set { Numbers[Kind.IndexOf(param)] = value; }
        }

        public PluginLook Copy() { return (PluginLook)MemberwiseClone(); }

        public float Cover
        {
            get
            {
                if (Kind.Id == PluginLookRules.Dark) return this["strength"];
                if (Kind.Id != PluginLookRules.Layer || (int)this["depth"] != PluginLookRules.DepthAbove) return 0f;
                return 1f - (1f - this["opacity"]) * (1f - this["shine"]);
            }
        }

        public bool HasTarget { get { return Kind.Id == PluginLookRules.Floor || Kind.Id == PluginLookRules.Wall; } }
        public bool IsLight { get { return Kind.Id == PluginLookRules.Light; } }
        public bool Covers(int x, int y) { return x >= X0 && x <= X1 && y >= Y0 && y <= Y1; }

        public string WrongParams()
        {
            if (Kind == null || Numbers == null || Numbers.Length != Kind.Params.Length) return "it is of no known kind";
            for (int i = 0; i < Numbers.Length; i++)
            {
                var p = Kind.Params[i];
                if (!p.IsText) { if (!p.Takes(Numbers[i])) return p.Name + " is out of its range"; }
                else if (!string.IsNullOrEmpty(Content) && !PluginEffectRules.IsContentId(Content)) return p.Name + " names no content of a plugin";
            }
            if (string.IsNullOrEmpty(Content) && (this["frames"] > 1f || this["index"] > 0f)) return "index and frames need a sheet";
            if (Kind.IndexOf("opacity") >= 0 && this["opacity"] <= 0f && this["shine"] <= 0f) return "with opacity 0 and no shine it shows nothing";
            return null;
        }

        public string Wrong()
        {
            string wrong = WrongParams();
            if (wrong != null) return wrong;
            if (Id < 1 || Id > PluginLookRules.MaxLooks) return "its number is out of range";
            if (HasTarget ? Target < 1 || Target > PluginLookRules.MaxTarget : Target != 0) return "what it is on is out of range";
            if (X0 < 0 || Y0 < 0 || X1 < X0 || Y1 < Y0 || X1 > PluginLookRules.MaxCoordinate || Y1 > PluginLookRules.MaxCoordinate) return "its place is outside every map";
            return null;
        }

        public static string TooMany(List<PluginLook> all)
        {
            int lights = 0, darks = 0;
            foreach (var k in all) { if (k.IsLight) lights++; else if (k.Kind.Id == PluginLookRules.Dark) darks++; }
            if (all.Count > PluginLookRules.MaxLooks) return "there are " + all.Count + " looks, and " + PluginLookRules.MaxLooks + " are the most";
            if (lights > PluginLookRules.MaxLights) return "there are " + lights + " lights, and " + PluginLookRules.MaxLights + " are the most";
            if (darks > PluginLookRules.MaxDarks) return "there are " + darks + " darks, and " + PluginLookRules.MaxDarks + " are the most";
            foreach (var k in all)
            {
                if (k.Cover <= 0f) continue;
                float left = 1f;
                foreach (var o in all) if (o.X0 <= k.X1 && o.X1 >= k.X0 && o.Y0 <= k.Y1 && o.Y1 >= k.Y0) left *= 1f - o.Cover;
                if (left < 1f - PluginLookRules.MaxCover - 0.001f) return "darks and layers above that lie over one another cover more than " + PluginLookRules.MaxCover.ToString(System.Globalization.CultureInfo.InvariantCulture) + " together";
            }
            return null;
        }

        public int Cell(double ms) { return (int)this["index"] + (int)((long)(ms / this["frameMs"]) % (int)this["frames"]); }

        public float Pulse(double ms)
        {
            float pulse = this["pulse"];
            return pulse <= 0f ? 1f : 1f - pulse * (0.5f - 0.5f * (float)Math.Cos(ms / this["pulseMs"] * 2.0 * Math.PI));
        }
    }

    public sealed class PluginLookMessage
    {
        public enum Kinds : byte { All = 1, Change = 2 }

        public Kinds Kind;
        public int World;
        public List<PluginLook> Looks;
        public int Id; public bool Shown;

        public byte[] ToBytes()
        {
            var b = new List<byte> { (byte)Kind };
            b.AddRange(BitConverter.GetBytes(World));
            if (Kind == Kinds.Change) { b.Add((byte)Id); b.Add((byte)(Shown ? 1 : 0)); return b.ToArray(); }
            b.Add((byte)Looks.Count);
            foreach (var k in Looks)
            {
                b.Add((byte)k.Id); b.Add(k.Kind.Id); b.Add((byte)(k.Shown ? 1 : 0));
                foreach (int n in new[] { k.Target, k.X0, k.Y0, k.X1, k.Y1 }) b.AddRange(BitConverter.GetBytes((ushort)n));
                for (int i = 0; i < k.Numbers.Length; i++)
                {
                    if (!k.Kind.Params[i].IsText) { b.AddRange(BitConverter.GetBytes(k.Numbers[i])); continue; }
                    var text = Encoding.UTF8.GetBytes(k.Content);
                    b.Add((byte)text.Length);
                    b.AddRange(text);
                }
            }
            return b.ToArray();
        }

        public static PluginLookMessage Read(byte[] body, out string wrong)
        {
            try { return ReadBody(body ?? new byte[0], out wrong); }
            catch (ArgumentException) { wrong = "it ends too early"; return null; }
        }

        private static PluginLookMessage ReadBody(byte[] d, out string wrong)
        {
            wrong = null;
            int at = 0;
            var m = new PluginLookMessage { Kind = (Kinds)Byte(d, ref at) };
            m.World = BitConverter.ToInt32(d, at); at += 4;
            if (m.Kind == Kinds.Change)
            {
                m.Id = Byte(d, ref at);
                byte shown = Byte(d, ref at);
                m.Shown = shown == 1;
                if (m.Id < 1 || m.Id > PluginLookRules.MaxLooks || shown > 1) wrong = "its number is out of range";
            }
            else if (m.Kind == Kinds.All)
            {
                m.Looks = new List<PluginLook>();
                int count = Byte(d, ref at);
                if (count > PluginLookRules.MaxLooks) { wrong = "there are " + count; return null; }
                while (m.Looks.Count < count && wrong == null)
                {
                    int id = Byte(d, ref at);
                    var kind = PluginLookRules.Find(Byte(d, ref at));
                    if (kind == null) { wrong = "it is of no known kind"; return null; }
                    var k = new PluginLook(kind) { Id = id, Shown = Byte(d, ref at) == 1 };
                    k.Target = Short(d, ref at); k.X0 = Short(d, ref at); k.Y0 = Short(d, ref at); k.X1 = Short(d, ref at); k.Y1 = Short(d, ref at);
                    for (int i = 0; i < k.Numbers.Length; i++)
                    {
                        if (!kind.Params[i].IsText) { k.Numbers[i] = BitConverter.ToSingle(d, at); at += 4; continue; }
                        int length = Byte(d, ref at);
                        k.Content = Encoding.UTF8.GetString(d, at, length); at += length;
                    }
                    wrong = k.Wrong();
                    if (wrong == null && m.Looks.Exists(o => o.Id == k.Id)) wrong = "two have one number";
                    m.Looks.Add(k);
                }
                if (wrong == null) wrong = PluginLook.TooMany(m.Looks);
            }
            else wrong = "it says nothing known";
            if (wrong == null && at != d.Length) wrong = "there is more after its end";
            return wrong == null ? m : null;
        }

        private static byte Byte(byte[] d, ref int at)
        {
            if (at >= d.Length) throw new ArgumentException("past the end");
            return d[at++];
        }

        private static int Short(byte[] d, ref int at) { int n = BitConverter.ToUInt16(d, at); at += 2; return n; }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
