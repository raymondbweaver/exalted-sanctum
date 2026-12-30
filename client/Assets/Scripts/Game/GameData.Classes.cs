using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameData
    {
        public List<ObjectInfo> PlayableClasses()
        {
            if (playable != null) return playable;
            playable = new List<ObjectInfo>();
            foreach (var info in Objects.Values) if (info.IsPlayer && info.Texture.IsValid) playable.Add(info);
            Func<ObjectInfo, int> place = c => { int at = Array.IndexOf(ClassOrder, c.Id); return at >= 0 ? at : ClassOrder.Length; };
            playable.Sort((p, q) => place(p) != place(q) ? place(p).CompareTo(place(q)) : p.Type.CompareTo(q.Type));
            return playable;
        }

        private List<ObjectInfo> createOrder;

        private static readonly string[] CreateClassOrder =
        {
            "Rogue", "Archer", "Wizard", "Priest", "Warrior", "Knight", "Paladin", "Assassin", "Necromancer", "Huntress",
            "Mystic", "Trickster", "Sorcerer", "Ninja", "Samurai", "Bard", "Summoner", "Kensei", "Druid"
        };

        public List<ObjectInfo> CreateClasses()
        {
            if (createOrder != null) return createOrder;
            createOrder = new List<ObjectInfo>(PlayableClasses());
            Func<ObjectInfo, int> place = c => { int at = Array.IndexOf(CreateClassOrder, c.Id); return at >= 0 ? at : CreateClassOrder.Length; };
            createOrder.Sort((p, q) => place(p) != place(q) ? place(p).CompareTo(place(q)) : p.Type.CompareTo(q.Type));
            return createOrder;
        }

        private static Color32 Rgb(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }

        public static bool TryColor(string s, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s.Substring(2);
            else if (s.StartsWith("#")) s = s.Substring(1);
            return int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }

        private static readonly HashSet<int> exaltClasses = new HashSet<int>
        {
            0x300, 0x307, 0x30e, 0x310, 0x31d, 0x31e, 0x31f, 0x320, 0x321, 0x322, 0x323, 0x324, 0x325, 0x326,
            0x311, 0x31c, 0x331, 0x332, 0x333,
        };

        public static int OurClass(int exalt)
        {
            return exaltClasses.Contains(exalt) ? exalt : -1;
        }

        public static bool TryHex(string s, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return int.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
