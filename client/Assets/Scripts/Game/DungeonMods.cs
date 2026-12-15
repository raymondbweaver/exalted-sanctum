using System.Collections.Generic;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class DungeonMods
    {
        public struct Row
        {
            public string Id, Name, Desc, Loot, Dust, Xp;
            public int Category;
        }

        private static Dictionary<string, Row> texts;

        public static Row RowFor(DungeonModList.Mod m)
        {
            Row r;
            if (texts == null) Load();
            if (texts.TryGetValue(IdOf(m), out r)) return r;
            return new Row { Id = IdOf(m), Name = IdOf(m), Desc = "", Loot = "", Dust = "", Xp = "" };
        }

        public static bool Known(DungeonModList.Mod m)
        {
            if (texts == null) Load();
            return texts.ContainsKey(IdOf(m));
        }

        private static string IdOf(DungeonModList.Mod m) { return m.Tier > 0 ? m.Name + "_" + m.Tier : m.Name; }

        private static void Load()
        {
            texts = new Dictionary<string, Row>();
            try
            {
                var root = XDocument.Parse(AssetFiles.ReadText("Data/exalt_dungeon_modifier_text.xml")).Root;
                foreach (var e in root.Elements("Text"))
                {
                    string cat = (string)e.Attribute("category") ?? "";
                    var r = new Row
                    {
                        Id = (string)e.Attribute("id") ?? "", Name = (string)e.Attribute("name") ?? "", Desc = (string)e.Attribute("desc") ?? "",
                        Loot = (string)e.Attribute("loot") ?? "", Dust = (string)e.Attribute("dust") ?? "", Xp = (string)e.Attribute("xp") ?? "",
                        Category = cat == "unique" ? 1 : cat == "dungeon" ? 2 : cat == "reward" ? 3 : 0,
                    };
                    if (r.Id.Length > 0) texts[r.Id] = r;
                }
            }
            catch (System.Exception ex) { Debug.LogWarning("Dungeon modifier texts: " + ex.Message); }
        }

        private static Dictionary<string, int> lockCosts;

        public static int LockCost(string dungeon)
        {
            if (lockCosts == null)
            {
                lockCosts = new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase);
                try
                {
                    foreach (var e in XDocument.Parse(AssetFiles.ReadText("Data/exalt_dungeon_mod_rolls.xml")).Root.Elements("Refine"))
                        lockCosts[(string)e.Attribute("dungeon") ?? ""] = (int?)e.Attribute("lockCost") ?? 0;
                }
                catch (System.Exception ex) { Debug.LogWarning("Dungeon refine costs: " + ex.Message); }
            }
            int cost;
            return dungeon != null && lockCosts.TryGetValue(dungeon, out cost) ? cost : 0;
        }

        public static string Total(List<Row> rows, System.Func<Row, string> pick)
        {
            float sum = 0f; bool any = false;
            foreach (var r in rows)
            {
                string s = pick(r);
                if (string.IsNullOrEmpty(s)) continue;
                float v;
                if (float.TryParse(s.TrimEnd('%'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) { sum += v; any = true; }
            }
            if (!any) return "";
            return (sum >= 0f ? "+" : "") + sum.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }
    }
}
// Last modified by raymond at 7:59 PM EST December 14th, 2026
