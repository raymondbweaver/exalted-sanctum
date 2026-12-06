using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public static class EntranceRules
    {
        public const int Price = 500;
        public const int Default = 0;
        public const byte List = 0, Choose = 1, Buy = 2;
        public const byte ShowEffect = 41;
        public const float BeamFall = 0.85f;
        public const float BeamLength = BeamFall + 1f / 6f;
        public const float WhiteTime = 0.075f;

        public static float WhiteGrow(float u)
        {
            u = Math.Max(0f, Math.Min(1f, u));
            return 1f - (1f - u) * (1f - u);
        }
        public const float AnimatedMax = 3f;
        public const float BurstDelay = 0.5f;
        public const float BurstDefaultDistance = 3f, BurstDefaultSpeed = 3f;
        public const int BurstDefaultCount = 4;

        public static HashSet<int> ParseOwned(string list)
        {
            var owned = new HashSet<int>();
            foreach (var s in (list ?? "").Split(','))
            {
                int t;
                if (int.TryParse(s.Trim(), out t) && t > 0) owned.Add(t);
            }
            return owned;
        }

        public static string JoinOwned(IEnumerable<int> owned) { return string.Join(",", owned.OrderBy(t => t)); }

        public static int Number(string s, int fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            s = s.Trim();
            int v;
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return int.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v) ? v : fallback;
            if (s.StartsWith("#")) return int.TryParse(s.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v) ? v : fallback;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        public static float Float(string s, float fallback)
        {
            float v;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }
    }

    public sealed class EntranceFrames
    {
        public string Sheet = "";
        public int Width, Height;
        public int[] Cells = new int[0];
        public float[] Times = new float[0];

        public float Length { get { return Times.Sum(); } }

        public int CellAt(float t)
        {
            if (Cells.Length == 0) return -1;
            for (int i = 0; i < Cells.Length; i++)
            {
                if (t < Times[i]) return Cells[i];
                t -= Times[i];
            }
            return Cells[Cells.Length - 1];
        }

        public static EntranceFrames Parse(XElement e)
        {
            if (e == null) return null;
            var f = new EntranceFrames
            {
                Sheet = (string)e.Attribute("sheet") ?? "",
                Width = EntranceRules.Number((string)e.Attribute("width"), 8),
                Height = EntranceRules.Number((string)e.Attribute("height"), 8)
            };
            var cells = new List<int>();
            var times = new List<float>();
            foreach (var pair in ((string)e.Attribute("frames") ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var bits = pair.Split(':');
                cells.Add(EntranceRules.Number(bits[0], 0));
                times.Add(bits.Length > 1 ? EntranceRules.Float(bits[1], 0f) : 0f);
            }
            f.Cells = cells.ToArray();
            f.Times = times.ToArray();
            return f;
        }
    }

    public sealed class EntranceDef
    {
        public int Type;
        public string Name = "", Description = "";
        public int Price = EntranceRules.Price;
        public bool InWardrobe = true;
        public EntranceFrames Icon;
        public int BeamColor = -1;
        public bool BeamRise;
        public EntranceFrames Animated;
        public float BottomOffset, Intensity;
        public EntranceFrames Burst;
        public int BurstCount;
        public float BurstDistance, BurstSpeed;

        public float BurstTime
        {
            get
            {
                if (Burst == null) return 0f;
                return EntranceRules.BurstDelay + Math.Min(3f, BurstDistance / Math.Max(0.01f, BurstSpeed));
            }
        }

        public float PartsLength
        {
            get
            {
                float l = BeamColor >= 0 ? EntranceRules.BeamLength : 0f;
                if (Animated != null) l = Math.Max(l, AnimatedTime);
                if (Burst != null) l = Math.Max(l, BurstTime);
                return l;
            }
        }

        public float AnimatedTime { get { return Animated == null ? 0f : Math.Min(Animated.Length, EntranceRules.AnimatedMax); } }

        public float ReturnAt
        {
            get
            {
                if (BeamColor >= 0) return EntranceRules.BeamFall + 2f / 30f;
                if (Animated != null) return AnimatedTime;
                return Burst != null ? BurstTime : 0f;
            }
        }

        public float Length { get { return Math.Max(PartsLength, ReturnAt + EntranceRules.WhiteTime); } }
    }

    public sealed class EntranceTable
    {
        public readonly List<EntranceDef> All = new List<EntranceDef>();
        public readonly Dictionary<int, EntranceDef> ByType = new Dictionary<int, EntranceDef>();

        public EntranceDef Get(int type)
        {
            EntranceDef d;
            return ByType.TryGetValue(type, out d) ? d : null;
        }

        public void Add(XElement root)
        {
            if (root == null || root.Name != "Entrances") return;
            foreach (var e in root.Elements("Entrance"))
            {
                var d = new EntranceDef
                {
                    Type = EntranceRules.Number((string)e.Attribute("type"), -1),
                    Name = (string)e.Attribute("name") ?? "",
                    Description = (string)e.Attribute("description") ?? "",
                    Price = EntranceRules.Number((string)e.Attribute("price"), EntranceRules.Price),
                    InWardrobe = (string)e.Attribute("wardrobe") != "false"
                };
                if (d.Type <= 0 || ByType.ContainsKey(d.Type)) continue;
                d.Icon = EntranceFrames.Parse(e.Element("Icon"));
                var beam = e.Element("Beam");
                if (beam != null)
                {
                    d.BeamColor = EntranceRules.Number((string)beam.Attribute("color"), 0xFFFFFF);
                    d.BeamRise = (string)beam.Attribute("kind") == "Rise";
                }
                var anim = e.Element("Animated");
                if (anim != null)
                {
                    d.Animated = EntranceFrames.Parse(anim);
                    d.BottomOffset = EntranceRules.Float((string)anim.Attribute("bottomOffset"), 0f);
                    d.Intensity = EntranceRules.Float((string)anim.Attribute("intensity"), 1f);
                }
                var burst = e.Element("Explosion");
                if (burst != null)
                {
                    d.Burst = EntranceFrames.Parse(burst);
                    d.BurstCount = EntranceRules.Number((string)burst.Attribute("count"), EntranceRules.BurstDefaultCount);
                    d.BurstDistance = EntranceRules.Float((string)burst.Attribute("distance"), EntranceRules.BurstDefaultDistance);
                    d.BurstSpeed = EntranceRules.Float((string)burst.Attribute("speed"), 0f);
                    if (d.BurstSpeed <= 0f) d.BurstSpeed = EntranceRules.BurstDefaultSpeed;
                }
                All.Add(d);
                ByType[d.Type] = d;
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
