using System.Linq;
using wServer.realm.commands;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    internal class PluginsCommand : Command
    {
        public PluginsCommand() : base("plugins", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (string.Equals((args ?? "").Trim(), "budget", System.StringComparison.OrdinalIgnoreCase)) return Budget(player);
            var set = player.Manager.GameData.Plugins;
            var live = FolderWorlds.All(player.Manager).Where(l => l.Plugin).ToList();
            if (set.Loaded.Count == 0) player.SendInfo("No plugin is loaded.");
            else player.SendInfo("Loaded: " + string.Join(", ", set.Loaded) + "; content " + set.ContentHash);
            foreach (var r in set.Refused) player.SendError("Refused: " + r.Key + ": " + r.Value);
            var off = set.Disabled.ToList();
            if (off.Count > 0) player.SendInfo("Disabled: " + string.Join(", ", off));
            foreach (var l in live) player.SendInfo("Dungeon " + l.Map + ": " + l.Reg.World + " (/mapportal " + l.Map + ")");
            foreach (var c in PluginDungeons.Closed) player.SendError("Closed: " + c.Key + ": " + c.Value);
            if (set.FreeObjects > 0) player.SendInfo("Numbers left: " + set.FreeObjects + " for objects and items, " + set.FreeGrounds + " for grounds");
            player.SendInfo("A change in the plugins folder counts after a restart of both servers.");
            return true;
        }

        private static bool Budget(Player player)
        {
            var world = player.Owner;
            if (world == null) return false;
            if (!world.HasPluginPeaks) { player.SendInfo("Budget: no plugin's rule, effect or boss has asked anything of a limit in " + world.Name + " yet."); return true; }
            foreach (var p in world.PluginPeaks.All)
                if (p.Dropped > 0) player.SendError("Budget: " + p); else player.SendInfo("Budget: " + p);
            return true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
