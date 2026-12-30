using System;
using System.Collections.Generic;
using System.Text;

namespace ExaltedSanctum.Protocol
{
    public enum EffectParamType : byte { Number, Whole, Flag, Colour, Choice, Sheet, Sound }

    public sealed class EffectParam
    {
        public string Name;
        public EffectParamType Type;
        public float Min, Max, Default;
        public bool Required;
        public string[] Choices;

        public bool IsText { get { return Type == EffectParamType.Sheet || Type == EffectParamType.Sound; } }

        public bool Takes(float v)
        {
            if (!(v >= Min && v <= Max)) return false;
            return Type == EffectParamType.Number || v.CompareTo((float)Math.Floor(v)) == 0;
        }
    }

    public sealed class EffectKind
    {
        public byte Id;
        public string Name;
        public EffectParam[] Params;
        public bool Placed = true;
        public bool Ends;
        public int MaxMs = PluginEffectRules.MaxMs;
        public int NormalMs;
        public string Feature = PluginEffectRules.Feature;

        public int IndexOf(string param)
        {
            for (int i = 0; i < Params.Length; i++) if (Params[i].Name == param) return i;
            return -1;
        }
    }

    public static class PluginEffectRules
    {
        public const string Feature = "effects.1", ThrowFeature = "effects.2";
        public const int MinMs = 50, MaxMs = 60000;
        public const int MaxAlive = 64, MaxPerSecond = 30, MaxPictures = 1024;
        public const int ClientBurst = 2 * MaxAlive;
        public const float MaxCoordinate = 2048f, MaxBeam = 60f;
        public const int SoundLateMs = 500;

        public const byte Circle = 1, Cone = 2, Line = 3, Rectangle = 4, Beam = 5, Picture = 6, Group = 7, Tint = 8, Shake = 9, Sound = 10, Throw = 11;
        public const int LayerGround = 0, LayerStanding = 1, LayerAbove = 2;

        private static EffectParam Must(string name, float min, float max) { return new EffectParam { Name = name, Min = min, Max = max, Required = true }; }
        private static EffectParam Num(string name, float min, float max, float normal) { return new EffectParam { Name = name, Min = min, Max = max, Default = normal }; }
        private static EffectParam Whole(string name, float min, float max, float normal) { return new EffectParam { Name = name, Type = EffectParamType.Whole, Min = min, Max = max, Default = normal }; }
        private static EffectParam Flag(string name, bool normal) { return new EffectParam { Name = name, Type = EffectParamType.Flag, Max = 1, Default = normal ? 1 : 0 }; }
        private static EffectParam Colour(string name, int normal) { return new EffectParam { Name = name, Type = EffectParamType.Colour, Max = 0xFFFFFF, Default = normal }; }
        private static EffectParam Text(string name, EffectParamType type) { return new EffectParam { Name = name, Type = type, Required = true }; }
        private static EffectParam Layer() { return new EffectParam { Name = "layer", Type = EffectParamType.Choice, Max = 2, Default = LayerStanding, Choices = new[] { "ground", "standing", "above" } }; }

        private static EffectParam[] Join(params EffectParam[][] parts)
        {
            var all = new List<EffectParam>();
            foreach (var p in parts) all.AddRange(p);
            return all.ToArray();
        }

        private static EffectParam[] Warning() { return new[] { Colour("color", 0xFF4020), Num("opacity", 0.05f, 0.8f, 0.35f), Flag("fill", true), Whole("fillMs", 0, MaxMs, 0) }; }
        private static EffectParam Angle() { return Num("angle", -360, 360, 0); }

        private static EffectParam[] Look()
        {
            return new[]
            {
                Text("sheet", EffectParamType.Sheet), Whole("index", 0, 4095, 0), Whole("frames", 1, 64, 1), Whole("frameMs", 20, 10000, 100), Flag("once", false),
                Whole("size", 10, 1000, 100), Num("opacity", 0.05f, 1, 1), Colour("color", 0xFFFFFF), Layer(), Num("height", 0, 10, 0),
                Whole("fadeInMs", 0, 10000, 0), Whole("fadeOutMs", 0, 10000, 0)
            };
        }

        public static readonly EffectKind[] Kinds =
        {
            new EffectKind { Id = Circle, Name = "circle", Params = Join(new[] { Must("radius", 0.1f, 20), Num("inner", 0, 19.9f, 0) }, Warning()) },
            new EffectKind { Id = Cone, Name = "cone", Params = Join(new[] { Must("radius", 0.1f, 20), Num("arc", 5, 355, 60), Angle() }, Warning()) },
            new EffectKind { Id = Line, Name = "line", Params = Join(new[] { Must("length", 0.5f, 40), Must("width", 0.1f, 10), Angle() }, Warning()) },
            new EffectKind { Id = Rectangle, Name = "rectangle", Params = Join(new[] { Must("width", 0.1f, 40), Must("height", 0.1f, 40), Angle() }, Warning()) },
            new EffectKind { Id = Beam, Name = "beam", Ends = true, Params = new[]
            {
                Num("width", 0.05f, 4, 0.3f), Colour("color", 0x40A0FF), Colour("core", 0xFFFFFF), Num("opacity", 0.05f, 1, 0.9f),
                Whole("growMs", 0, 10000, 0), Whole("fadeMs", 0, 5000, 150)
            } },
            new EffectKind { Id = Picture, Name = "picture", Params = Join(Look(), new[] { Whole("grow", -990, 990, 0), Angle(), Num("turn", -1440, 1440, 0) }) },
            new EffectKind { Id = Group, Name = "group", Params = Join(Look(), new[]
            {
                new EffectParam { Name = "count", Type = EffectParamType.Whole, Min = 1, Max = 256, Required = true },
                Num("radius", 0, 20, 2), Num("grow", -20, 20, 0), Num("arc", 1, 360, 360), Angle(), Num("turn", -720, 720, 0),
                Num("scatter", 0, 1, 0), Num("driftX", -20, 20, 0), Num("driftY", -20, 20, 0), Flag("outward", false)
            }) },
            new EffectKind { Id = Tint, Name = "tint", Placed = false, Params = new[] { new EffectParam { Name = "color", Type = EffectParamType.Colour, Max = 0xFFFFFF, Required = true },
                Num("strength", 0.02f, 0.28f, 0.2f), Whole("fadeMs", 300, 10000, 500) } },
            new EffectKind { Id = Shake, Name = "shake", Placed = false, MaxMs = 5000, Params = new[] { Num("strength", 0.05f, 1, 0.5f), Num("range", 0, 40, 0) } },
            new EffectKind { Id = Sound, Name = "sound", Placed = false, MaxMs = 10000, NormalMs = 1000, Params = new[] { Text("sound", EffectParamType.Sound), Num("volume", 0.05f, 1, 1), Num("range", 0, 40, 0) } },
            new EffectKind { Id = Throw, Name = "throw", Ends = true, MaxMs = 10000, Feature = ThrowFeature, Params = new[]
            {
                Colour("color", 0xFF0000), Num("height", 0, 10, 2), Whole("size", 10, 400, 100)
            } }
        };

        public static EffectKind Find(string name)
        {
            foreach (var k in Kinds) if (k.Name == name) return k;
            return null;
        }

        public static EffectKind Find(byte id)
        {
            foreach (var k in Kinds) if (k.Id == id) return k;
            return null;
        }

        public static bool IsContentId(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length > 160) return false;
            int colon = s.IndexOf(':');
            if (colon < 3 || colon > 24 || colon == s.Length - 1) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool small = c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-';
                if (i < colon ? !small : i > colon && !(small || c >= 'A' && c <= 'Z' || c == '_' || c == '.' || c == ' ')) return false;
            }
            return s[0] >= 'a' && s[0] <= 'z';
        }
    }

    public sealed class PluginEffect
    {
        public EffectKind Kind;
        public float[] Numbers;
        public string Content = "";
        public int Ms;

        public int Id, AgeMs;
        public byte Room;
        public int Fight;
        public float X, Y, EndX, EndY;
        public int On, EndOn;

        public PluginEffect() { }
        public PluginEffect(EffectKind kind)
        {
            Kind = kind;
            Ms = kind.NormalMs;
            Numbers = new float[kind.Params.Length];
            for (int i = 0; i < Numbers.Length; i++) Numbers[i] = kind.Params[i].Default;
        }

        public PluginEffect Copy()
        {
            var e = (PluginEffect)MemberwiseClone();
            e.Numbers = (float[])Numbers.Clone();
            return e;
        }

        public float this[string param]
        {
            get { int i = Kind.IndexOf(param); return i < 0 ? 0f : Numbers[i]; }
            set { Numbers[Kind.IndexOf(param)] = value; }
        }
        public bool Is(string flag) { return this[flag] > 0.5f; }

        public int Pictures { get { return Kind.Id == PluginEffectRules.Group ? (int)this["count"] : Kind.Id == PluginEffectRules.Picture ? 1 : 0; } }

        public string WrongParams()
        {
            if (Kind == null || Numbers == null || Numbers.Length != Kind.Params.Length) return "it is of no known kind";
            for (int i = 0; i < Numbers.Length; i++)
            {
                var p = Kind.Params[i];
                if (p.IsText) { if (!PluginEffectRules.IsContentId(Content)) return p.Name + " names no content of a plugin"; }
                else if (!p.Takes(Numbers[i])) return p.Name + " is out of its range";
            }
            if (Ms < PluginEffectRules.MinMs || Ms > Kind.MaxMs) return "ms is out of its range";
            switch (Kind.Id)
            {
                case PluginEffectRules.Circle: if (this["inner"] >= this["radius"]) return "inner is not below radius"; break;
                case PluginEffectRules.Picture: if (this["size"] + this["grow"] < 0 || this["size"] + this["grow"] > 1000) return "size and grow together are not 0 to 1000"; break;
                case PluginEffectRules.Group: if (this["radius"] + this["grow"] < 0) return "radius and grow together are below 0"; break;
            }
            return Kind.IndexOf("fillMs") >= 0 && this["fillMs"] > Ms ? "fillMs is longer than ms" : null;
        }

        public string Wrong()
        {
            string wrong = WrongParams();
            if (wrong != null) return wrong;
            if (Id <= 0) return "it has no id";
            if (AgeMs < 0 || AgeMs >= Ms) return "its age is out of its time";
            if (On < 0 || EndOn < 0) return "it is on no object";
            foreach (float v in new[] { X, Y, EndX, EndY }) if (!(v >= 0f && v <= PluginEffectRules.MaxCoordinate)) return "its place is outside every map";
            if (Kind.Ends && On == 0 && EndOn == 0 && Math.Abs(EndX - X) + Math.Abs(EndY - Y) > PluginEffectRules.MaxBeam) return "it is too long";
            return null;
        }

        public float Filled(float ageMs)
        {
            if (!Is("fill")) return 0f;
            float time = this["fillMs"] > 0 ? this["fillMs"] : Ms;
            return Math.Max(0f, Math.Min(1f, ageMs / time));
        }

        public float Faded(float ageMs)
        {
            float into = Kind.IndexOf("fadeInMs") >= 0 ? this["fadeInMs"] : 0f, outOf = Kind.IndexOf("fadeOutMs") >= 0 ? this["fadeOutMs"] : 0f;
            if (Kind.IndexOf("fadeMs") >= 0) { outOf = this["fadeMs"]; if (Kind.Id == PluginEffectRules.Tint) into = outOf; }
            float a = into > 0f ? Math.Min(1f, ageMs / into) : 1f;
            return Math.Max(0f, outOf > 0f ? Math.Min(a, (Ms - ageMs) / outOf) : a);
        }

        public float Flown(float ageMs, out float height)
        {
            float t = Math.Max(0f, Math.Min(1f, ageMs / Ms));
            height = (float)Math.Sin(t * Math.PI) * this["height"];
            return t;
        }

        public int Cell(float ageMs)
        {
            int frames = (int)this["frames"], n = (int)(Math.Max(0f, ageMs) / this["frameMs"]);
            return (int)this["index"] + (Is("once") ? Math.Min(n, frames - 1) : n % frames);
        }

        public void Member(int i, float ageMs, out float x, out float y, out float turned)
        {
            float t = ageMs / 1000f, arc = this["arc"], scatter = this["scatter"];
            int count = (int)this["count"];
            float step = arc >= 360f ? arc / count : count > 1 ? arc / (count - 1) : 0f, first = arc >= 360f ? 0f : -arc / 2f;
            if (count == 1) first = 0f;
            float angle = this["angle"] + first + step * i + this["turn"] * t, radius = this["radius"] + this["grow"] * (ageMs / Ms);
            if (scatter > 0f)
            {
                angle += (Dice(i, 1) - 0.5f) * arc * scatter;
                radius *= 1f - scatter * Dice(i, 2);
            }
            double a = angle * Math.PI / 180.0;
            x = (float)Math.Cos(a) * radius + this["driftX"] * t;
            y = (float)Math.Sin(a) * radius + this["driftY"] * t;
            turned = Is("outward") ? angle : 0f;
        }

        private float Dice(int i, int salt)
        {
            unchecked
            {
                uint h = (uint)(Id * 73856093) ^ (uint)(i * 19349663) ^ (uint)(salt * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0xFFFF) / 65535f;
            }
        }
    }

    public sealed class PluginEffectMessage
    {
        public enum Kinds : byte { Show = 1, Cancel = 2, Fight = 3 }

        public Kinds Kind;
        public int World;
        public PluginEffect Effect;
        public List<int> Ids;
        public byte Room; public int Fight;

        private const byte HasOn = 1, HasEnd = 2, HasEndOn = 4;

        public byte[] ToBytes()
        {
            var b = new List<byte> { (byte)Kind };
            Put(b, World);
            switch (Kind)
            {
                case Kinds.Show:
                    var e = Effect;
                    b.Add(e.Room); Put(b, e.Fight); Put(b, e.Id); b.Add(e.Kind.Id); Put(b, e.AgeMs); Put(b, e.Ms);
                    b.Add((byte)((e.On != 0 ? HasOn : 0) | (e.Kind.Ends ? HasEnd : 0) | (e.EndOn != 0 ? HasEndOn : 0)));
                    Put(b, e.X); Put(b, e.Y);
                    if (e.On != 0) Put(b, e.On);
                    if (e.Kind.Ends) { Put(b, e.EndX); Put(b, e.EndY); }
                    if (e.EndOn != 0) Put(b, e.EndOn);
                    for (int i = 0; i < e.Numbers.Length; i++)
                    {
                        if (!e.Kind.Params[i].IsText) { Put(b, e.Numbers[i]); continue; }
                        var text = Encoding.UTF8.GetBytes(e.Content);
                        b.Add((byte)text.Length);
                        b.AddRange(text);
                    }
                    break;
                case Kinds.Cancel:
                    b.Add((byte)Ids.Count);
                    foreach (int id in Ids) Put(b, id);
                    break;
                default: b.Add(Room); Put(b, Fight); break;
            }
            return b.ToArray();
        }

        public static PluginEffectMessage Read(byte[] body, out string wrong)
        {
            wrong = null;
            var r = new Reader { Data = body ?? new byte[0] };
            var m = new PluginEffectMessage { Kind = (Kinds)r.Byte(), World = r.Int() };
            switch (m.Kind)
            {
                case Kinds.Show:
                    byte room = r.Byte(); int fight = r.Int(), id = r.Int();
                    var kind = PluginEffectRules.Find(r.Byte());
                    if (kind == null) { wrong = "it is of no known kind"; return null; }
                    var e = m.Effect = new PluginEffect(kind) { Room = room, Fight = fight, Id = id, AgeMs = r.Int(), Ms = r.Int() };
                    byte has = r.Byte();
                    if (has > 7 || (has & HasEnd) != 0 != kind.Ends || !kind.Ends && (has & HasEndOn) != 0) { wrong = "its end is not its kind's"; return null; }
                    e.X = r.Float(); e.Y = r.Float();
                    if ((has & HasOn) != 0) e.On = r.Int();
                    if (kind.Ends) { e.EndX = r.Float(); e.EndY = r.Float(); }
                    if ((has & HasEndOn) != 0) e.EndOn = r.Int();
                    for (int i = 0; i < e.Numbers.Length; i++)
                        if (kind.Params[i].IsText) e.Content = r.Text(); else e.Numbers[i] = r.Float();
                    if (!r.Short) wrong = e.Wrong();
                    break;
                case Kinds.Cancel:
                    int n = r.Byte();
                    if (n > PluginEffectRules.MaxAlive) { wrong = "it ends more effects than there can be"; return null; }
                    m.Ids = new List<int>(n);
                    for (int i = 0; i < n; i++) m.Ids.Add(r.Int());
                    break;
                case Kinds.Fight: m.Room = r.Byte(); m.Fight = r.Int(); break;
                default: wrong = "it is no message"; return null;
            }
            if (r.Short) wrong = "it is cut short";
            else if (wrong == null && r.At != r.Data.Length) wrong = "it goes on after its end";
            return wrong == null ? m : null;
        }

        private static void Put(List<byte> b, int v) { b.Add((byte)(v >> 24)); b.Add((byte)(v >> 16)); b.Add((byte)(v >> 8)); b.Add((byte)v); }
        private static void Put(List<byte> b, float v)
        {
            var four = BitConverter.GetBytes(v);
            if (BitConverter.IsLittleEndian) Array.Reverse(four);
            b.AddRange(four);
        }

        private sealed class Reader
        {
            public byte[] Data; public int At; public bool Short;
            public byte Byte() { if (At < Data.Length) return Data[At++]; Short = true; return 0; }
            public int Int() { return Byte() << 24 | Byte() << 16 | Byte() << 8 | Byte(); }
            public float Float() { return BitConverter.ToSingle(BitConverter.GetBytes(Int()), 0); }
            public string Text()
            {
                int n = Byte();
                if (At + n > Data.Length) { Short = true; At = Data.Length; return ""; }
                At += n;
                return Encoding.UTF8.GetString(Data, At - n, n);
            }
        }
    }

    public sealed class PluginEffectList
    {
        public sealed class Running
        {
            public PluginEffect Effect;
            public long Began;
            public object Drawn;
            public float Age(long now) { return Math.Max(0, now - Began); }
        }

        private readonly List<Running> alive = new List<Running>();
        public IReadOnlyList<Running> Alive { get { return alive; } }
        public Action<Running> Ended;
        private readonly Dictionary<byte, int> fights = new Dictionary<byte, int>();
        private int world;
        private bool inWorld;

        public int World { get { return world; } }
        private double room = PluginEffectRules.ClientBurst;
        private long last;

        public int Pictures { get { int n = 0; foreach (var r in Alive) n += r.Effect.Pictures; return n; } }

        public Running Find(int id)
        {
            foreach (var r in Alive) if (r.Effect.Id == id) return r;
            return null;
        }

        public string Take(PluginEffectMessage m, long now)
        {
            Tick(now);
            if (!inWorld) { inWorld = true; world = m.World; }
            else if (m.World != world) return "it is of another world";
            switch (m.Kind)
            {
                case PluginEffectMessage.Kinds.Cancel:
                    foreach (int id in m.Ids) End(Find(id));
                    return null;
                case PluginEffectMessage.Kinds.Fight: return NewFight(m.Room, m.Fight) ? null : "it is of an older fight";
            }
            var e = m.Effect;
            if (!NewFight(e.Room, e.Fight)) return "it is of an older fight";
            room = Math.Min(PluginEffectRules.ClientBurst, room + Math.Max(0, now - last) * PluginEffectRules.MaxPerSecond / 1000.0);
            last = now;
            if (room < 1) return "there are more than " + PluginEffectRules.MaxPerSecond + " a second";
            var old = Find(e.Id);
            if (Alive.Count - (old != null ? 1 : 0) >= PluginEffectRules.MaxAlive) return "there are " + PluginEffectRules.MaxAlive + " already";
            if (Pictures - (old != null ? old.Effect.Pictures : 0) + e.Pictures > PluginEffectRules.MaxPictures) return "there are too many pictures";
            room--;
            End(old);
            alive.Add(new Running { Effect = e, Began = now - e.AgeMs });
            return null;
        }

        private bool NewFight(byte where, int fight)
        {
            int current;
            fights.TryGetValue(where, out current);
            if (fight < current) return false;
            fights[where] = fight;
            if (fight > current)
                for (int i = Alive.Count - 1; i >= 0; i--) if (Alive[i].Effect.Room == where) End(Alive[i]);
            return true;
        }

        public void Tick(long now)
        {
            for (int i = Alive.Count - 1; i >= 0; i--) if (now - Alive[i].Began >= Alive[i].Effect.Ms) End(Alive[i]);
        }

        public void Clear()
        {
            for (int i = Alive.Count - 1; i >= 0; i--) End(Alive[i]);
            fights.Clear();
            inWorld = false;
        }

        private void End(Running r)
        {
            if (r == null) return;
            alive.Remove(r);
            if (Ended != null) Ended(r);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
