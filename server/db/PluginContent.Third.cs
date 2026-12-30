using System;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed partial class PluginContent
    {
        void PluginWorldReader.IPlugin.Needs(string feature, string at) { Needs(feature, at); }

        bool PluginWorldReader.IPlugin.Walkable(string full)
        {
            ushort type;
            return data.IdToTileType.TryGetValue(full, out type) ? !data.Tiles[type].NoWalk : Grounds.Values.First(g => g.Full == full).Element.Element("NoWalk") == null;
        }

        private void CheckWarnedRules()
        {
            foreach (var w in Worlds)
                foreach (var r in w.Rules.Where(r => r.When == PluginEvent.Warned))
                    PluginLint.Kept(() =>
                    {
                        var of = r.Subject.Split(new[] { '|' }, 2);
                        var enemy = Bosses.Concat(Enemies).FirstOrDefault(e => string.Equals(e.Name, of[0], StringComparison.OrdinalIgnoreCase));
                        if (enemy == null || !enemy.Root.Descendants().OfType<JObject>().Any(p => ((string)p["step"] == "warn" || (string)p["type"] == "WarnSaved") && (string)p["name"] == of[1]))
                            throw Refuse("server/worlds/" + w.Name.Substring(w.Name.IndexOf(':') + 1) + ".json, rule \"" + r.Name + "\": \"" + of[0] + "\" has no warning with the name \"" + of[1] + "\"").About("boss", "");
                    });
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
