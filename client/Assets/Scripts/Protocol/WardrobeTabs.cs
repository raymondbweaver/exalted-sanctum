using System;
using System.Collections.Generic;
using System.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class WardrobeTitle
    {
        public int Type, Tier;
        public string Name = "", Kind = "", Unlock = "";
        public bool Secret;
        public string Needs = "";
        public bool Free { get { return Unlock.Length == 0; } }

        public List<KeyValuePair<string, long>> Requirements()
        {
            var list = new List<KeyValuePair<string, long>>();
            foreach (var part in Needs.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int colon = part.IndexOf(':');
                long amount;
                if (colon > 0 && long.TryParse(part.Substring(colon + 1), out amount)) list.Add(new KeyValuePair<string, long>(part.Substring(0, colon), amount));
            }
            return list;
        }
    }

    public static class WardrobeTabRules
    {
        public const string DefaultTheme = "Default";
        public const int Tiers = 11;
        public const byte List = 1, BuyGrave = 2, ChooseTheme = 3, ChooseTitle = 4, FavouriteTitle = 5, ChooseTier = 6;
        public const byte Done = 0, Refused = 1;
        public const string Full = "Full", Prefix = "Prefix", Suffix = "Suffix";

        public static int Tier(int level, int maxed)
        {
            if (level <= 1) return 0;
            if (level < 20) return 1;
            return maxed > 0 ? 2 + Math.Min(maxed, 8) : 2;
        }

        public static int[] ParseChoice(string s)
        {
            var choice = new int[Tiers];
            var parts = (s ?? "").Split(',');
            for (int i = 0; i < Tiers && i < parts.Length; i++) int.TryParse(parts[i].Trim(), out choice[i]);
            return choice;
        }

        public static string PackChoice(int[] choice) { return choice == null || choice.All(t => t == 0) ? "" : string.Join(",", choice); }

        public static int? LifetimeMs(int tier)
        {
            return tier == 0 ? 30 * 1000 : tier == 1 ? 60 * 1000 : tier == 2 ? 5 * 60 * 1000 : (int?)null;
        }

        public static string TitleText(WardrobeTitle a, WardrobeTitle b)
        {
            if (a != null && a.Kind == Full) return a.Name;
            return ((a != null ? a.Name : "") + " " + (b != null ? b.Name : "")).Trim();
        }

        public static bool CanWear(WardrobeTitle a, WardrobeTitle b, int typeA, int typeB, ICollection<int> owned, out string why)
        {
            why = null;
            if ((typeA != 0 && a == null) || (typeB != 0 && b == null)) { why = "That is not a title."; return false; }
            if (a != null && a.Kind == Full && b != null) { why = "A Full title is worn alone."; return false; }
            if (a != null && a.Kind == Suffix) { why = "That title is a Suffix."; return false; }
            if (b != null && b.Kind != Suffix) { why = "That title is not a Suffix."; return false; }
            foreach (var t in new[] { a, b })
                if (t != null && !t.Free && (owned == null || !owned.Contains(t.Type))) { why = "You do not own the title " + t.Name + "."; return false; }
            return true;
        }

        public static HashSet<int> ParseOwned(string s)
        {
            var owned = new HashSet<int>();
            foreach (var part in (s ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int t;
                if (int.TryParse(part.Trim(), out t) && t > 0) owned.Add(t);
            }
            return owned;
        }

        public static string Pack(IEnumerable<int> owned) { return string.Join(",", owned.OrderBy(t => t)); }

        public static List<T> FavouritesFirst<T>(IEnumerable<T> list, Func<T, int> type, ICollection<int> favourites)
        {
            return list.OrderBy(t => favourites != null && favourites.Contains(type(t)) ? 0 : 1).ToList();
        }
    }

    public sealed class WardrobeStone
    {
        public int Type, Tier;
        public string Theme = "", Name = "";
    }

    public sealed class WardrobeTabTable
    {
        private const int Default78 = 0x072c, Default88 = 0x072d;

        public readonly Dictionary<int, WardrobeTitle> Titles = new Dictionary<int, WardrobeTitle>();
        public readonly Dictionary<string, int[]> Graves = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<int, WardrobeStone> Stones = new Dictionary<int, WardrobeStone>();
        public readonly Dictionary<int, int> Prices = new Dictionary<int, int>();

        public void Add(string tag, Func<string, string> attr)
        {
            int type = Hex(attr("type")), tier;
            int.TryParse(attr("tier") ?? "0", out tier);
            if (tag == "WardrobeTitle" && type > 0)
                Titles[type] = new WardrobeTitle { Type = type, Tier = tier, Name = attr("name") ?? "", Kind = attr("kind") ?? "", Unlock = attr("unlock") ?? "", Secret = attr("secret") == "1", Needs = attr("needs") ?? "" };
            else if (tag == "WardrobeGravestone" && type > 0 && tier >= 0 && tier <= 10)
            {
                string theme = attr("theme") ?? DefaultThemeName;
                Stones[type] = new WardrobeStone { Type = type, Tier = tier, Theme = theme, Name = attr("name") ?? "" };
                int[] tiers;
                if (!Graves.TryGetValue(theme, out tiers)) Graves[theme] = tiers = new int[11];
                if (theme == DefaultThemeName && tier == 9) type = Default78;
                else if (theme == DefaultThemeName && tier == 10) type = Default88;
                tiers[tier] = type;
            }
            else if (tag == "WardrobeGravestonePrice" && type > 0)
            {
                int gold;
                if (int.TryParse(attr("gold") ?? "", out gold) && gold > 0) Prices[type] = gold;
            }
        }

        private const string DefaultThemeName = WardrobeTabRules.DefaultTheme;

        public WardrobeTitle Title(int type)
        {
            WardrobeTitle t;
            return type != 0 && Titles.TryGetValue(type, out t) ? t : null;
        }

        public int GraveObject(string theme, int tier, ICollection<int> owned = null)
        {
            int[] tiers;
            tier = Math.Max(0, Math.Min(10, tier));
            if (!string.IsNullOrEmpty(theme) && Graves.TryGetValue(theme, out tiers) && tiers[tier] != 0 && (owned == null || OwnsStone(owned, tiers[tier])))
                return tiers[tier];
            return Graves.TryGetValue(DefaultThemeName, out tiers) && tiers[tier] != 0 ? tiers[tier] : 0;
        }

        public WardrobeStone Stone(int type)
        {
            WardrobeStone s;
            return Stones.TryGetValue(type, out s) ? s : null;
        }

        public bool OwnsStone(ICollection<int> owned, int type)
        {
            var s = Stone(type);
            if (s == null) return type == Default78 || type == Default88;
            return s.Theme == DefaultThemeName || (owned != null && owned.Contains(type));
        }

        public bool OwnsTheme(ICollection<int> owned, string theme)
        {
            if (string.IsNullOrEmpty(theme) || string.Equals(theme, DefaultThemeName, StringComparison.OrdinalIgnoreCase)) return true;
            int[] tiers;
            return Graves.TryGetValue(theme, out tiers) && tiers.Any(t => t != 0 && OwnsStone(owned, t));
        }

        public int GraveObject(int[] choice, int tier, ICollection<int> owned)
        {
            tier = Math.Max(0, Math.Min(10, tier));
            int type = choice != null && tier < choice.Length ? choice[tier] : 0;
            var s = Stone(type);
            if (s != null && s.Tier == tier && s.Theme != DefaultThemeName && OwnsStone(owned, type)) return type;
            return GraveObject(DefaultThemeName, tier);
        }

        public int[] ThemeChoice(string theme, ICollection<int> owned, int[] current)
        {
            var choice = new int[WardrobeTabRules.Tiers];
            if (current != null) Array.Copy(current, choice, Math.Min(current.Length, choice.Length));
            if (string.IsNullOrEmpty(theme) || string.Equals(theme, DefaultThemeName, StringComparison.OrdinalIgnoreCase)) return new int[WardrobeTabRules.Tiers];
            int[] tiers;
            if (!Graves.TryGetValue(theme, out tiers)) return null;
            for (int i = 0; i < choice.Length; i++)
                if (tiers[i] != 0 && OwnsStone(owned, tiers[i])) choice[i] = tiers[i];
            return choice;
        }

        public int[] TierChoice(int stone, int[] current)
        {
            var s = Stone(stone);
            if (s == null) return null;
            var choice = new int[WardrobeTabRules.Tiers];
            if (current != null) Array.Copy(current, choice, Math.Min(current.Length, choice.Length));
            choice[s.Tier] = s.Theme == DefaultThemeName ? 0 : stone;
            return choice;
        }

        public int Equipped(int[] choice, int tier)
        {
            int type = choice != null && tier >= 0 && tier < choice.Length ? choice[tier] : 0;
            if (Stone(type) != null) return type;
            var d = Stones.Values.FirstOrDefault(s => s.Theme == DefaultThemeName && s.Tier == tier);
            return d != null ? d.Type : 0;
        }

        public int? PriceOf(int type)
        {
            int gold;
            return Prices.TryGetValue(type, out gold) ? gold : (int?)null;
        }

        public IEnumerable<int> SoldStones() { return Stones.Values.Where(s => s.Theme != DefaultThemeName).Select(s => s.Type); }

        private static int Hex(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            try { return s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToInt32(s.Substring(2), 16) : int.Parse(s); }
            catch (FormatException) { return 0; }
            catch (OverflowException) { return 0; }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
