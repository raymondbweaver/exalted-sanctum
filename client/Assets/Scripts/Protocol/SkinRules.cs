using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public static class SkinRules
    {
        public const byte Reskin = 1, Buy = 2;

        public static bool Free(int skin, int unlockLevel) { return skin == 0 || unlockLevel == 0; }

        public static int PriceOf(int gold, string unlockSpecial, bool noSkinSelect)
        {
            if (noSkinSelect || gold <= 0 || !string.IsNullOrEmpty(unlockSpecial)) return -1;
            return gold;
        }

        public static bool ForSale(int price) { return price > 0; }

        public static bool Listed(bool noSkinSelect, bool setSkin, bool owned, int price, string unlockSpecial)
        {
            if (setSkin) return false;
            return owned || (!noSkinSelect && (price > 0 || !string.IsNullOrEmpty(unlockSpecial)));
        }
    }

    public sealed class SkinPriceTable
    {
        private readonly Dictionary<int, int> gold = new Dictionary<int, int>();

        public int Gold(int skin) { int g; return gold.TryGetValue(skin, out g) ? g : 0; }

        public IEnumerable<KeyValuePair<int, int>> All { get { return gold; } }

        public void Add(XElement root)
        {
            if (root == null || root.Name != "SkinPrices") return;
            foreach (var e in root.Elements("SkinPrice"))
            {
                string t = ((string)e.Attribute("type") ?? "").Trim();
                int type, g;
                if (!int.TryParse(t.StartsWith("0x") ? t.Substring(2) : t, t.StartsWith("0x") ? NumberStyles.HexNumber : NumberStyles.Integer, CultureInfo.InvariantCulture, out type)) continue;
                if (int.TryParse((string)e.Attribute("gold"), NumberStyles.Integer, CultureInfo.InvariantCulture, out g) && g > 0) gold[type] = g;
            }
        }
    }

    public sealed class EmotePriceTable
    {
        private readonly Dictionary<int, int> gold = new Dictionary<int, int>();
        private readonly Dictionary<int, int> set = new Dictionary<int, int>();
        private int all;

        public int Gold(int emote)
        {
            int g;
            if (set.TryGetValue(emote, out g)) return g;
            return gold.TryGetValue(emote, out g) ? g : all;
        }

        public void Set(int emote, int g) { if (g >= 0) set[emote] = g; else set.Remove(emote); }

        public void Add(XElement root)
        {
            if (root == null || root.Name != "EmotePrices") return;
            int g;
            if (int.TryParse((string)root.Attribute("gold"), NumberStyles.Integer, CultureInfo.InvariantCulture, out g) && g > 0) all = g;
            foreach (var e in root.Elements("EmotePrice"))
            {
                string t = ((string)e.Attribute("type") ?? "").Trim();
                int type;
                if (!int.TryParse(t.StartsWith("0x") ? t.Substring(2) : t, t.StartsWith("0x") ? NumberStyles.HexNumber : NumberStyles.Integer, CultureInfo.InvariantCulture, out type)) continue;
                if (int.TryParse((string)e.Attribute("gold"), NumberStyles.Integer, CultureInfo.InvariantCulture, out g) && g >= 0) gold[type] = g;
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
