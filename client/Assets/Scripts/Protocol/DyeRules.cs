namespace ExaltedSanctum.Protocol
{
    public static class DyeRules
    {
        public const int AnimatedBit = 0x800000;
        public const byte List = 0, Apply = 1;
        public const int Keep = -1, Plain = 0;
        public const byte Done = 0, Refused = 1;
        public const byte Owned = 0, PayGold = 1, PayFame = 2;
        public const byte PayEach = 3;
        public const byte FameCloth = 1, FameAccessory = 2;
        public const byte SavePreset = 2;
        public const int MaxPresets = 5;

        public static int Price(int tex)
        {
            if (((tex >> 24) & 0xFF) == 1) return 50;
            return (tex & AnimatedBit) != 0 ? 150 : 100;
        }

        public static int FamePrice(int tex)
        {
            if (((tex >> 24) & 0xFF) == 1) return 550;
            return (tex & AnimatedBit) != 0 ? -1 : 600;
        }

        public static bool Offered(int tex1, int tex2) { return (tex1 != 0) != (tex2 != 0) && tex1 != -1 && tex2 != -1; }

        public static System.Collections.Generic.HashSet<int> ParseOwned(string list)
        {
            var owned = new System.Collections.Generic.HashSet<int>();
            foreach (var s in (list ?? "").Split(','))
            {
                int t;
                if (int.TryParse(s.Trim(), out t) && t > 0) owned.Add(t);
            }
            return owned;
        }

        public sealed class Preset
        {
            public int Index, Cloth, Accessory, Style;
        }

        public static System.Collections.Generic.List<Preset> ParsePresets(string text)
        {
            var sets = new System.Collections.Generic.SortedDictionary<int, Preset>();
            foreach (var entry in (text ?? "").Split(';'))
            {
                var f = entry.Split(',');
                int index, cloth, accessory, style;
                if (f.Length != 4 || !int.TryParse(f[0], out index) || !int.TryParse(f[1], out cloth) || !int.TryParse(f[2], out accessory)
                    || !int.TryParse(f[3], out style) || index < 1 || index > MaxPresets) continue;
                sets[index] = new Preset { Index = index, Cloth = cloth, Accessory = accessory, Style = style };
            }
            return new System.Collections.Generic.List<Preset>(sets.Values);
        }

        public static string FormatPresets(System.Collections.Generic.IEnumerable<Preset> presets)
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var p in presets) parts.Add(p.Index + "," + p.Cloth + "," + p.Accessory + "," + p.Style);
            return string.Join(";", parts.ToArray());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
