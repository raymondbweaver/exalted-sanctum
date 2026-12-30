using System;
using System.Collections.Generic;
using System.Linq;
using log4net;

namespace wServer.realm.plugins
{
    public sealed class PluginPeaks
    {
        internal const string Actions = "actions of rules in a tick", Deep = "rules set off by rules, deep", Effects = "effects at once", Fresh = "new effects in a burst",
            Pictures = "pictures of all effects", Beside = "\"beside\" of one boss", Enemies = "enemies when a rule or boss makes more";

        internal sealed class Peak
        {
            public string Kind;
            public int Used, Limit, Dropped;
            public override string ToString() { return Kind + ": at most " + Used + " of " + Limit + (Dropped > 0 ? "; past it " + Dropped + " times, and what was past it was dropped" : ""); }
        }

        private static readonly ILog log = LogManager.GetLogger(typeof(PluginPeaks));
        private readonly World world;
        private readonly List<Peak> peaks = new List<Peak>();

        internal PluginPeaks(World world) { this.world = world; }

        internal IReadOnlyList<Peak> All { get { return peaks; } }

        private Peak Of(string kind, int limit)
        {
            foreach (var p in peaks) if (ReferenceEquals(p.Kind, kind)) return p;
            var made = new Peak { Kind = kind, Limit = limit };
            peaks.Add(made);
            return made;
        }

        internal void Used(string kind, int used, int limit)
        {
            var p = Of(kind, limit);
            if (used > p.Used) p.Used = Math.Min(used, limit);
        }

        internal void Dropped(string kind, int limit, string what)
        {
            var p = Of(kind, limit);
            p.Used = limit;
            if (p.Dropped++ == 0) log.WarnFormat("Plugin limit in {0} ({1}): {2}, {3} of them: {4}", world.Name, world.Id, kind, limit, what);
        }

        internal void Tell()
        {
            foreach (var p in peaks.Where(p => p.Dropped > 0)) log.WarnFormat("Plugin limit in {0} ({1}), at its end: {2}", world.Name, world.Id, p);
            peaks.Clear();
        }
    }
}

namespace wServer.realm
{
    public abstract partial class World
    {
        private plugins.PluginPeaks pluginPeaks;

        internal plugins.PluginPeaks PluginPeaks { get { return pluginPeaks ?? (pluginPeaks = new plugins.PluginPeaks(this)); } }

        internal bool HasPluginPeaks { get { return pluginPeaks != null && pluginPeaks.All.Count > 0; } }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
