using System;
using System.Globalization;
using ExaltedSanctum.Protocol;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private bool EmoteChatCommand(string text)
        {
            var parts = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;
            if (string.Equals(parts[0], "/setemote", StringComparison.OrdinalIgnoreCase))
            {
                int slot;
                if (parts.Length != 3 || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out slot) || slot < 1 || slot > EmoteSets.Size) return true;
                LoadEmotePreset();
                var o = EmoteByWord(parts[2]);
                if (o == null || !emoteSets.Owns(o)) return false;
                emotePreset[slot - 1] = o.Id;
                SaveEmotePreset();
                return true;
            }
            if (string.Equals(parts[0], "/resetemote", StringComparison.OrdinalIgnoreCase))
            {
                LoadEmotePreset();
                for (int i = 0; i < emotePreset.Length; i++) emotePreset[i] = "";
                SaveEmotePreset();
                return true;
            }
            if (string.Equals(parts[0], "/setvictory", StringComparison.OrdinalIgnoreCase))
            {
                if (parts.Length != 2) return true;
                LoadEmotePreset();
                var o = EmoteByWord(parts[1]);
                if (o == null) return false;
                emoteSets.Victory = o.Id;
                SaveEmotePreset();
                return true;
            }
            return false;
        }

        private ObjectInfo EmoteByWord(string word)
        {
            int type;
            if (int.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out type)) return type > 0 ? EmoteByType(type) : null;
            Func<string, string> key = s => s.Replace(" ", "").ToLowerInvariant();
            string w = key(word), withEmote = w + "emote";
            foreach (var o in Emotes()) if (key(o.Id) == w) return o;
            foreach (var o in Emotes()) if (key(o.Id) == withEmote) return o;
            return null;
        }

    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
