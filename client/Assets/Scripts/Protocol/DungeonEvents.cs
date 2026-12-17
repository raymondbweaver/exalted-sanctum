using System;
using System.Collections.Generic;
using System.Globalization;

namespace ExaltedSanctum.Protocol
{
    public sealed class DungeonEvent
    {
        public string Dungeon = "";
        public string Mods = "";
        public long End;
    }

    public static class DungeonEvents
    {
        public static DungeonEvent Active(IEnumerable<DungeonEvent> events, string dungeon, long now)
        {
            if (events == null || string.IsNullOrEmpty(dungeon)) return null;
            foreach (var e in events)
                if (e.End > now && string.Equals(e.Dungeon, dungeon, StringComparison.OrdinalIgnoreCase) && e.Mods.Length > 0) return e;
            return null;
        }

        public static string WithEvent(string keyMods, DungeonEvent ev)
        {
            if (ev == null || ev.Mods.Length == 0) return keyMods ?? "";
            string own = keyMods ?? "", grade = "";
            int bar = own.LastIndexOf('|');
            if (bar >= 0) { grade = own.Substring(bar + 1); own = own.Substring(0, bar); }
            string events = Normalise(ev.Mods);
            return events + own + "|" + grade;
        }

        public static string Normalise(string mods)
        {
            var parts = (mods ?? "").Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var s = "";
            foreach (var p in parts) if (p.Trim().Length > 0 && p.IndexOf('|') < 0) s += p.Trim().ToUpperInvariant() + ";";
            return s;
        }

        public static string Write(IEnumerable<DungeonEvent> events)
        {
            var lines = new List<string>();
            if (events != null)
                foreach (var e in events)
                    lines.Add(e.Dungeon.Replace('\t', ' ').Replace('\n', ' ') + "\t" + e.Mods + "\t" + e.End.ToString(CultureInfo.InvariantCulture));
            return string.Join("\n", lines.ToArray());
        }

        public static List<DungeonEvent> Read(string text)
        {
            var list = new List<DungeonEvent>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (var line in text.Split('\n'))
            {
                var f = line.Split('\t');
                long end;
                if (f.Length < 3 || !long.TryParse(f[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out end)) continue;
                list.Add(new DungeonEvent { Dungeon = f[0], Mods = Normalise(f[1]), End = end });
            }
            return list;
        }
    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
