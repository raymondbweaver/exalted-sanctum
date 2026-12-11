using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ExaltedSanctum.Protocol
{
    public static class NoticeKeys
    {
        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>
        {
            { "s.dungeon_unlocked_by", "{name} unlocked by {player}" },
            { "s.something_by_player", "{name} by {player}" },
        };

        private static readonly Regex KeyPattern = new Regex("^\\{\"k\":\"([^\"]*)\"");
        private static readonly Regex TokenPattern = new Regex("\"([^\"]*)\":\"([^\"]*)\"");

        public static string Resolve(string text)
        {
            if (string.IsNullOrEmpty(text) || text[0] != '{') return text;
            Match key = KeyPattern.Match(text);
            string words;
            if (!key.Success || !Words.TryGetValue(key.Groups[1].Value, out words)) return text;
            int tokens = text.IndexOf("\"t\":{", StringComparison.Ordinal);
            if (tokens >= 0)
                foreach (Match token in TokenPattern.Matches(text.Substring(tokens + 5)))
                    words = words.Replace("{" + token.Groups[1].Value + "}", token.Groups[2].Value);
            return words;
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
