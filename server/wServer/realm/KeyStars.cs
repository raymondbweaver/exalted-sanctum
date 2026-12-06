using System.Text.RegularExpressions;
using db;

namespace wServer.realm
{
    internal static class KeyStars
    {
        public const int FromData = -1;

        public static int Configured = 0;

        public static void Read(SimpleSettings settings)
        {
            string text;
            int n;
            if (!settings.TryGetValue("keyStars", out text)) text = "";
            text = (text ?? "").Trim();
            Configured = text.Equals("exalt", System.StringComparison.OrdinalIgnoreCase) ? FromData
                : int.TryParse(text, out n) && n >= 0 ? n : 0;
        }

        public static int Needed(Item item)
        {
            if (item.MinStars <= 0) return 0;
            return Configured == FromData ? item.MinStars : Configured;
        }

        public static string Sentence(Item item, int stars)
        {
            return Regex.Replace(item.MinStarsText ?? "", @"\d+", stars.ToString(), RegexOptions.None, System.TimeSpan.FromSeconds(1));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
