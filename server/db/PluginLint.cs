using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace db
{
    public sealed class PluginFinding
    {
        public string File, Path, Why;
        public int Line, Column;
    }

    public static class PluginLint
    {
        private sealed class State
        {
            public string Plugin;
            public bool Reading;
            public object Around;
            public int Faults;
            public readonly List<PluginFinding> Found = new List<PluginFinding>();
            public readonly HashSet<string> Lost = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, JContainer> Files = new Dictionary<string, JContainer>(StringComparer.OrdinalIgnoreCase);
        }

        private sealed class NotedException : Exception { }

        [ThreadStatic] private static State now;

        public static List<PluginFinding> Run(string dataDir, string folder, string plugin)
        {
            var state = now = new State { Plugin = plugin };
            try { GC.KeepAlive(new XmlData(dataDir, PluginSet.Read(folder))); }
            finally { now = null; }
            foreach (var f in state.Found.Where(f => f.Path == null && f.File != null && f.Line > 0)) f.Path = PathAt(state, f);
            return state.Found;
        }

        internal static bool On { get { return now != null && now.Reading; } }

        internal static void Turn(string plugin) { if (now != null) now.Reading = plugin == now.Plugin; }

        internal static void Refused(string plugin, string why) { if (now != null && plugin == now.Plugin && why.Length > 0) Note(new PluginRefusedException(why), null); }

        internal static bool Kept(Action part, object where = null)
        {
            if (!On) { part(); return true; }
            int before = now.Faults;
            object around = now.Around;
            if (HasLine(where)) now.Around = where;
            try { part(); }
            catch (NotedException) { now.Faults++; }
            catch (PluginRefusedException e) { Note(e, where); }
            catch (Exception) when (now.Faults > 0) { now.Faults++; }
            finally { now.Around = around; }
            return now.Faults == before;
        }

        internal static T Kept<T>(Func<T> part, T otherwise, object where = null)
        {
            T made = otherwise;
            Kept(() => { made = part(); }, where);
            return made;
        }

        internal static void Fault(PluginRefusedException e, object where = null)
        {
            if (!On) throw e;
            Note(e, where);
        }

        internal static int Faults { get { return On ? now.Faults : 0; } }

        internal static void Enough(int since) { if (On && now.Faults > since) throw new NotedException(); }

        internal static void Lose(string kind, string name = null) { if (On) now.Lost.Add(kind + "|" + name); }

        internal static void Find(string kind, string name) { if (On) now.Lost.Remove(kind + "|" + name); }

        internal static void Read(string path, JContainer file) { if (On) now.Files[path] = file; }

        private static void Note(PluginRefusedException e, object where)
        {
            now.Faults++;
            if (e.Follows || e.Names.Any(n => now.Lost.Contains(n) || now.Lost.Contains(n.Substring(0, n.IndexOf('|') + 1)))) return;
            var f = new PluginFinding { Why = e.Message, File = FileOf(e.Message), Line = e.Line, Column = e.Column };
            var at = HasLine(e.Where) ? e.Where : HasLine(where) ? where : now.Around;
            var line = at as IJsonLineInfo;
            var xml = at as IXmlLineInfo;
            if (f.Line == 0 && line != null && line.HasLineInfo()) { f.Line = line.LineNumber; f.Column = line.LinePosition; }
            if (f.Line == 0 && xml != null && xml.HasLineInfo()) { f.Line = xml.LineNumber; f.Column = xml.LinePosition; }
            if (at is XElement) f.Path = PathOf((XElement)at);
            if (!now.Found.Any(o => o.Why == f.Why && (o.Line == f.Line || f.Line == 0 || f.File != null && f.File.EndsWith(".jm", StringComparison.OrdinalIgnoreCase)))) now.Found.Add(f);
        }

        private static bool HasLine(object at) { return at is IJsonLineInfo json && json.HasLineInfo() || at is IXmlLineInfo xml && xml.HasLineInfo(); }

        private static string FileOf(string why)
        {
            var m = System.Text.RegularExpressions.Regex.Match(why, @"^(plugin\.json|(?:server|client)/[^:,""]*?\.[A-Za-z0-9]+)(?=[:, ]|\z)", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
            return m.Success ? m.Groups[1].Value : null;
        }

        private static string PathOf(XElement e)
        {
            string id = (string)e.Attribute("id");
            if (id != null && id.StartsWith(now.Plugin + ":", StringComparison.OrdinalIgnoreCase)) id = id.Substring(now.Plugin.Length + 1);
            return (e.Parent == null ? "" : PathOf(e.Parent) + "/") + e.Name.LocalName + (id == null ? "" : "[" + id + "]");
        }

        private static string PathAt(State state, PluginFinding f)
        {
            JContainer file;
            if (!state.Files.TryGetValue(f.File, out file)) return null;
            var there = file.DescendantsAndSelf().Where(t => ((IJsonLineInfo)t).HasLineInfo() && ((IJsonLineInfo)t).LineNumber == f.Line && ((IJsonLineInfo)t).LinePosition == f.Column).ToList();
            var token = there.FirstOrDefault(t => !(t is JProperty)) ?? there.FirstOrDefault();
            return token == null || token.Path.Length == 0 ? null : token.Path;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
