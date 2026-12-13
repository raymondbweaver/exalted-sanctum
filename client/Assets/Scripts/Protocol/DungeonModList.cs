using System.Collections.Generic;

namespace ExaltedSanctum.Protocol
{
    public sealed class DungeonModList
    {
        public struct Mod
        {
            public string Name;
            public int Tier;
        }

        public readonly List<Mod> Mods = new List<Mod>();
        public string Grade = "";

        public bool IsEmpty { get { return Mods.Count == 0 && Grade.Length == 0; } }

        public static DungeonModList Parse(string s)
        {
            var list = new DungeonModList();
            if (string.IsNullOrEmpty(s)) return list;
            int bar = s.LastIndexOf('|');
            if (bar >= 0) list.Grade = s.Substring(bar + 1).Trim();
            string mods = bar >= 0 ? s.Substring(0, bar) : s;
            foreach (var part in mods.Split(';'))
            {
                string p = part.Trim();
                if (p.Length == 0) continue;
                int us = p.LastIndexOf('_'), tier;
                if (us > 0 && int.TryParse(p.Substring(us + 1), out tier)) list.Mods.Add(new Mod { Name = p.Substring(0, us), Tier = tier });
                else list.Mods.Add(new Mod { Name = p, Tier = 0 });
            }
            return list;
        }

        public static string Roman(int tier)
        {
            switch (tier) { case 1: return "I"; case 2: return "II"; case 3: return "III"; case 4: return "IV"; }
            return "";
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
