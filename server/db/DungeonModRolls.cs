using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace db
{

public class DungeonModRolls
{
    private sealed class Grade
    {
        public string Id;
        public int Min, Max;
        public HashSet<string> Include, Exclude;
    }

    private sealed class Template
    {
        public List<KeyValuePair<string, double>> Odds;
        public HashSet<string> Include, Exclude;
        public int LockCost;
    }

    public sealed class Mod
    {
        public string Id { get; internal set; }
        public int Type { get; internal set; }
        public string Kind { get; internal set; }
        public int Weight { get; internal set; }
        public string Name { get; internal set; }
        public string Text { get; internal set; }
        internal HashSet<string> Labels, Incompatible;
    }

    private readonly Dictionary<string, Grade> grades = new Dictionary<string, Grade>();
    private readonly Dictionary<string, Template> templates = new Dictionary<string, Template>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Template> refines = new Dictionary<string, Template>(StringComparer.OrdinalIgnoreCase);
    private readonly List<Mod> mods = new List<Mod>();
    private readonly Dictionary<string, Mod> byId = new Dictionary<string, Mod>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, Mod> byType = new Dictionary<int, Mod>();

    private static HashSet<string> Labels(XElement e, string attr)
    {
        return new HashSet<string>(((string)e.Attribute(attr) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()),
            StringComparer.OrdinalIgnoreCase);
    }

    public void Add(XElement root)
    {
        if (root.Name != "DungeonModRolls") return;
        foreach (var e in root.Elements("Grade"))
        {
            var g = new Grade
            {
                Id = (string)e.Attribute("id"), Min = (int)e.Attribute("min"), Max = (int)e.Attribute("max"),
                Include = Labels(e, "include"), Exclude = Labels(e, "exclude")
            };
            grades[g.Id] = g;
        }
        foreach (var e in root.Elements("Template"))
        {
            var odds = new List<KeyValuePair<string, double>>();
            foreach (var o in ((string)e.Attribute("odds") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int c = o.IndexOf(':');
                if (c > 0) odds.Add(new KeyValuePair<string, double>(o.Substring(0, c), double.Parse(o.Substring(c + 1), CultureInfo.InvariantCulture)));
            }
            templates[(string)e.Attribute("dungeon")] = new Template { Odds = odds, Include = Labels(e, "include"), Exclude = Labels(e, "exclude") };
        }
        foreach (var e in root.Elements("Refine"))
            refines[(string)e.Attribute("dungeon")] = new Template
            {
                Odds = new List<KeyValuePair<string, double>>(), Include = Labels(e, "include"), Exclude = Labels(e, "exclude"), LockCost = (int?)e.Attribute("lockCost") ?? 0
            };
        foreach (var e in root.Elements("Mod"))
        {
            var m = new Mod
            {
                Id = (string)e.Attribute("id"), Type = (int?)e.Attribute("type") ?? -1, Kind = (string)e.Attribute("kind"), Weight = (int)e.Attribute("weight"),
                Name = (string)e.Attribute("name"), Text = (string)e.Attribute("text"),
                Labels = Labels(e, "labels"), Incompatible = Labels(e, "incompatible")
            };
            mods.Add(m);
            byId[m.Id] = m;
            if (m.Type >= 0) byType[m.Type] = m;
        }
    }

    public int Count { get { return mods.Count; } }

    public Mod Find(string id)
    {
        Mod m;
        return id != null && byId.TryGetValue(id, out m) ? m : null;
    }

    public Mod FindType(int type)
    {
        Mod m;
        return byType.TryGetValue(type, out m) ? m : null;
    }

    public bool IsGrade(string grade) { return grade != null && grades.ContainsKey(grade); }

    public bool HasTemplate(string dungeon) { return dungeon != null && templates.ContainsKey(dungeon); }

    public int LockCost(string dungeon)
    {
        Template t;
        return dungeon != null && refines.TryGetValue(dungeon, out t) ? t.LockCost : 0;
    }

    public bool CanRefine(string dungeon)
    {
        Template t;
        if (dungeon == null || !refines.TryGetValue(dungeon, out t) || t.LockCost <= 0) return false;
        var none = new List<Mod>();
        return grades.Keys.Any(g => Candidates(t, g, none).Count > 0);
    }

    public List<Mod> Refine(string dungeon, string grade, IList<Mod> keep, Func<double> next)
    {
        Grade g;
        Template t;
        if (dungeon == null || !refines.TryGetValue(dungeon, out t) || grade == null || !grades.TryGetValue(grade, out g)) return null;
        int count = g.Min + (int)Math.Floor(next() * (g.Max - g.Min + 1));
        var picked = new List<Mod>(keep ?? new Mod[0]);
        while (picked.Count < count)
        {
            var c = Candidates(t, grade, picked);
            if (c.Count == 0) break;
            picked.Add(Pick(c, next()));
        }
        return picked;
    }

    private static Mod Pick(List<Mod> c, double draw)
    {
        double u = draw * c.Sum(m => (double)m.Weight);
        foreach (var m in c)
        {
            if (u < m.Weight) return m;
            u -= m.Weight;
        }
        return c[c.Count - 1];
    }

    public bool Rolls(string dungeon)
    {
        Template t;
        return dungeon != null && templates.TryGetValue(dungeon, out t) && t.Odds.Any(o => o.Value > 0);
    }

    public string GradeFor(string dungeon, double u)
    {
        Template t;
        if (dungeon == null || !templates.TryGetValue(dungeon, out t)) return null;
        double acc = 0;
        foreach (var o in t.Odds)
        {
            acc += o.Value;
            if (u < acc) return o.Key;
        }
        return null;
    }

    public List<Mod> Candidates(string dungeon, string grade, IList<Mod> picked)
    {
        Template t;
        if (dungeon == null || !templates.TryGetValue(dungeon, out t)) return new List<Mod>();
        return Candidates(t, grade, picked);
    }

    public List<Mod> RefineCandidates(string dungeon, string grade, IList<Mod> picked)
    {
        Template t;
        if (dungeon == null || !refines.TryGetValue(dungeon, out t)) return new List<Mod>();
        return Candidates(t, grade, picked);
    }

    private List<Mod> Candidates(Template t, string grade, IList<Mod> picked)
    {
        Grade g;
        var none = new List<Mod>();
        if (grade == null || !grades.TryGetValue(grade, out g)) return none;
        return mods.Where(m => m.Weight > 0 && m.Labels.Overlaps(g.Include) && m.Labels.Overlaps(t.Include) && !m.Labels.Overlaps(g.Exclude) &&
            !m.Labels.Overlaps(t.Exclude) && !picked.Contains(m) && !picked.Any(p => p.Incompatible.Overlaps(m.Labels) || m.Incompatible.Overlaps(p.Labels))).ToList();
    }

    public List<string> Breaks(string dungeon, string text)
    {
        var bad = new List<string>();
        Template t;
        Grade g;
        if (dungeon == null || !templates.TryGetValue(dungeon, out t)) { bad.Add("no template for " + dungeon); return bad; }
        if (text == null) text = "";
        int bar = text.IndexOf('|');
        if (bar < 0) { bad.Add("no grade in '" + text + "'"); return bad; }
        string grade = text.Substring(bar + 1);
        var names = text.Substring(0, bar).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        if (!grades.TryGetValue(grade, out g)) { bad.Add("grade " + grade); return bad; }
        if (!t.Odds.Any(o => o.Key == grade && o.Value > 0)) bad.Add(dungeon + " never rolls " + grade);
        if (names.Length < g.Min || names.Length > g.Max) bad.Add(names.Length + " mods for " + grade);
        var found = new List<Mod>();
        foreach (var n in names)
        {
            var m = Find(n);
            if (m == null) { bad.Add(n + " unknown"); continue; }
            if (!m.Labels.Overlaps(g.Include) || !m.Labels.Overlaps(t.Include) || m.Labels.Overlaps(g.Exclude) || m.Labels.Overlaps(t.Exclude))
                bad.Add(n + " not rollable in " + dungeon + " " + grade);
            foreach (var p in found)
                if (p.Incompatible.Overlaps(m.Labels) || m.Incompatible.Overlaps(p.Labels)) bad.Add(p.Id + " and " + n + " incompatible");
            found.Add(m);
        }
        return bad;
    }

    public static string FromKey(string predefined)
    {
        if (string.IsNullOrEmpty(predefined)) return "";
        int bar = predefined.IndexOf('|');
        if (bar < 0) return predefined;
        var names = predefined.Substring(bar + 1).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(names.Select(n => n.Trim() + ";")) + "|" + predefined.Substring(0, bar).Trim();
    }

    public string Roll(string dungeon, Func<double> next)
    {
        string grade = GradeFor(dungeon, next());
        Grade g;
        if (grade == null || !grades.TryGetValue(grade, out g)) return "";
        int count = g.Min + (int)Math.Floor(next() * (g.Max - g.Min + 1));
        var picked = new List<Mod>();
        while (picked.Count < count)
        {
            var c = Candidates(dungeon, grade, picked);
            if (c.Count == 0) break;
            picked.Add(Pick(c, next()));
        }
        return string.Concat(picked.Select(m => m.Id + ";")) + "|" + grade;
    }
}
}
// Last modified by raymond at 7:59 PM EST December 14th, 2026
