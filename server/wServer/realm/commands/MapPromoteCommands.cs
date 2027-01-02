using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ExaltedSanctum.Protocol;
using wServer.realm.entities;

namespace wServer.realm.commands
{

    internal class MapRegCommand : Command
    {
        public MapRegCommand() : base("mapreg", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            args = (args ?? "").Trim();
            int space = args.IndexOf(' ');
            string name = space < 0 ? args : args.Substring(0, space), keys = space < 0 ? "" : args.Substring(space + 1).Trim();
            if (!MapStore.ValidName.IsMatch(name))
            {
                player.SendHelp("Usage: /mapreg <map> world:Name;portal:Dungeon Portal;capacity:10;lifetime:30   (or replaces:World instead of portal)");
                return false;
            }
            var manager = player.Manager;
            var client = player.Client;
            Task.Run(() =>
            {
                var lines = new List<string>();
                bool ok = false;
                try { ok = Register(manager, name, keys, lines); }
                catch (Exception e) { lines.Add(name + ": " + e.Message); }
                manager.Logic.AddPendingAction(t =>
                {
                    if (client.Player != player) return;
                    foreach (var line in lines)
                        if (ok) player.SendInfo(line); else player.SendError(line);
                });
            });
            return true;
        }

        private static bool Register(RealmManager manager, string name, string keys, List<string> lines)
        {
            string regPath = FolderWorlds.RegistrationPath(name);
            var reg = FolderWorlds.ReadRegistration(regPath) ?? new MapRegistration();
            foreach (var item in keys.Split(';').Select(k => k.Trim()).Where(k => k.Length > 0))
            {
                int colon = item.IndexOf(':');
                string key = colon < 0 ? item : item.Substring(0, colon).Trim().ToLowerInvariant(), value = colon < 0 ? "" : item.Substring(colon + 1).Trim();
                int n;
                bool number = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
                switch (key)
                {
                    case "world": reg.World = value; break;
                    case "portal": reg.Portal = value.Length == 0 ? null : value; if (reg.Portal != null) reg.Replaces = null; break;
                    case "replaces": reg.Replaces = value.Length == 0 ? null : value; if (reg.Replaces != null) reg.Portal = null; break;
                    case "capacity": if (!number) { lines.Add("capacity is a number"); return false; } reg.Capacity = n; break;
                    case "lifetime": if (!number) { lines.Add("lifetime is a number of seconds"); return false; } reg.Lifetime = n; break;
                    default: lines.Add("Unknown key \"" + key + "\": world, portal, replaces, capacity, lifetime"); return false;
                }
            }
            string mapPath = MapStore.PathOf(name);
            JmMap map = mapPath == null ? null : JmMap.Parse(File.ReadAllText(mapPath));
            var errors = FolderWorlds.Check(manager, map, reg, name);
            if (map == null) errors.Insert(0, "There is no map called " + name + ".");
            string summary = name + ": world " + (reg.World ?? "(none)") + ", " + (reg.Replaces != null ? "replaces " + reg.Replaces : "portal " + (reg.Portal ?? "(none)")) +
                ", capacity " + reg.Capacity + ", lifetime " + reg.Lifetime + " s";
            if (errors.Count > 0)
            {
                lines.Add("Not registered. " + summary);
                lines.AddRange(errors);
                return false;
            }
            if (keys.Length > 0)
            {
                Directory.CreateDirectory(MapStore.EditorFolder);
                File.WriteAllText(regPath + ".tmp", FolderWorlds.WriteRegistration(reg));
                File.Move(regPath + ".tmp", regPath, true);
                lines.Add("Registered. " + summary);
            }
            else lines.Add(summary + (File.Exists(regPath) ? "" : " (not saved: give keys to register it)"));
            lines.Add("/promote " + name + " puts it in the game");
            return true;
        }
    }

    internal class PromoteMapCommand : Command
    {
        public PromoteMapCommand() : base("promote", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            return MapPromote.Run(player, (args ?? "").Trim(), "/promote <map>", (m, n) => { bool ok; string s = FolderWorlds.Promote(m, n, out ok); return Tuple.Create(ok, s); });
        }
    }

    internal class RollbackMapCommand : Command
    {
        public RollbackMapCommand() : base("rollback", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            return MapPromote.Run(player, (args ?? "").Trim(), "/rollback <map>", (m, n) => { bool ok; string s = FolderWorlds.Rollback(m, n, out ok); return Tuple.Create(ok, s); });
        }
    }

    internal static class MapPromote
    {
        internal static bool Run(Player player, string name, string usage, Func<RealmManager, string, Tuple<bool, string>> act)
        {
            if (name.Length == 0)
            {
                player.SendHelp("Usage: " + usage + "   (/promoted lists the live maps)");
                return false;
            }
            var manager = player.Manager;
            var client = player.Client;
            Task.Run(() =>
            {
                Tuple<bool, string> result;
                try { result = act(manager, name); }
                catch (Exception e) { result = Tuple.Create(false, name + ": " + e.Message); }
                manager.Logic.AddPendingAction(t =>
                {
                    if (client.Player != player) return;
                    if (result.Item1) player.SendInfo(result.Item2); else player.SendError(result.Item2);
                });
            });
            return true;
        }
    }

    internal class PromotedCommand : ConsoleCommand
    {
        public PromotedCommand() : base("promoted", 7) { }
        public override string Usage { get { return ""; } }
        public override string About { get { return "The editor maps that are live"; } }

        protected override bool Run(CommandCaller by, RealmTime time, string args)
        {
            var all = FolderWorlds.All(by.Manager);
            if (all.Count == 0) { by.SendInfo("No folder map is live."); return true; }
            foreach (var l in all)
                by.SendInfo(l.Map + ": " + l.Reg.World + ", " + (l.PortalType != 0 ? "portal " + l.Reg.Portal : "replaces " + l.Reg.Replaces) +
                    ", " + FolderWorlds.Versions(l.Map).Count + " kept");
            return true;
        }
    }

    internal class MapPortalCommand : Command
    {
        public MapPortalCommand() : base("mapportal", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string name = (args ?? "").Trim();
            var entry = name.Length == 0 ? null : FolderWorlds.Get(player.Manager, name);
            if (entry == null || entry.PortalType == 0)
            {
                player.SendError(name.Length == 0 ? "Usage: /mapportal <map>" : name + " is not a live folder dungeon (/promoted lists them).");
                return false;
            }
            var portal = new Portal(player.Manager, entry.PortalType, null) { FolderMap = entry.Map, Name = entry.Reg.World };
            portal.Move(player.X, player.Y);
            player.Owner.EnterWorld(portal);
            if (entry.Reg.Lifetime > 0) portal.Open(entry.Reg.Lifetime * 1000);
            player.SendInfo(entry.Reg.World + "'s portal is open" + (entry.Reg.Lifetime > 0 ? " for " + entry.Reg.Lifetime + " s." : "."));
            return true;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
