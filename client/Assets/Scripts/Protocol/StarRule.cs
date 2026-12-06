using System.Text.RegularExpressions;

namespace ExaltedSanctum.Protocol
{
    public static class StarRule
    {
        public const int FromData = -1;

        private static readonly Regex Sentence = new Regex(@"[^.!\n]*only be used once you have (\d+) or more stars!?", RegexOptions.Compiled);

        public static string Apply(string text, int keyStars)
        {
            if (string.IsNullOrEmpty(text) || keyStars == FromData) return text;
            var m = Sentence.Match(text);
            if (!m.Success) return text;
            if (keyStars > 0)
                return text.Substring(0, m.Groups[1].Index) + keyStars + text.Substring(m.Groups[1].Index + m.Groups[1].Length);
            string rest = text.Substring(0, m.Index) + text.Substring(m.Index + m.Length);
            return rest.Trim('\n', ' ');
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
