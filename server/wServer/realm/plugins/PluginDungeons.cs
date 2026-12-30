using System;
using System.Collections.Generic;
using System.Linq;
using log4net;
using db;
using ExaltedSanctum.Protocol;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.realm.plugins
{
    public static class PluginDungeons
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(PluginDungeons));

        public static SortedDictionary<string, string> Closed { get; } = new SortedDictionary<string, string>(StringComparer.Ordinal);

        internal static List<FolderWorlds.Live> Prepare(RealmManager manager, List<FolderWorlds.Live> before)
        {
            var made = new List<FolderWorlds.Live>();
            foreach (var def in manager.GameData.Plugins.Worlds)
            {
                string why;
                FolderWorlds.Live entry = null;
                try { entry = PrepareOne(manager, def, before.Concat(made), out why); }
                catch (Exception e)
                {
                    log.Error("Could not prepare plugin world " + def.Name, e);
                    why = "it could not be loaded";
                }
                if (entry != null)
                {
                    made.Add(entry);
                    continue;
                }
                Closed[def.Name] = why;
                log.Error("Plugin world " + def.Name + " is not live: " + why);
            }
            return made;
        }

        private static FolderWorlds.Live PrepareOne(RealmManager manager, PluginWorldDef def, IEnumerable<FolderWorlds.Live> before, out string why)
        {
            if (FolderWorlds.CanBeReplaced(def.World) || RealmManager.IsRealmName(def.World)) { why = "name: \"" + def.World + "\" is a world of the base game"; return null; }
            var reg = new MapRegistration { World = def.World, Portal = def.Portal, Capacity = def.Capacity, Lifetime = def.Lifetime };
            var against = before.ToDictionary(l => l.Map, StringComparer.OrdinalIgnoreCase);
            var maps = new List<byte[]>();
            foreach (var map in PluginMaps.Checked(manager.GameData, MapStore.Catalog(manager), def, open => FolderWorlds.Check(manager, open, reg, def.Name, against), out why))
                maps.Add(Json2Wmap.Convert(manager, map.ToJson()));
            if (why != null) return null;
            var entry = new FolderWorlds.Live { Map = def.Name, Reg = reg, Wmap = maps[0], PortalType = manager.GameData.IdToObjectType[def.Portal], Plugin = true };
            entry.Make = () => new PluginWorld(def, entry, maps[wServer.logic.Behavior.Random.Next(0, maps.Count)]);
            log.Info("Plugin world " + def.Name + " is live as " + def.World + (maps.Count > 1 ? " in " + maps.Count + " ways" : ""));
            why = null;
            return entry;
        }

        internal static string KeyRefusal(Player player, ushort portal)
        {
            if (!PluginIds.IsObject(portal)) return null;
            string name = player.Manager.GameData.ObjectTypeToId[portal];
            var def = player.Manager.GameData.Plugins.Worlds.FirstOrDefault(w => w.Portal == name);
            return def == null ? null : EntryRefusal(def, player);
        }

        internal static string EntryRefusal(PluginWorldDef def, Player player)
        {
            return def.AdminsOnly && player.Client.Account.Rank < 7 ? def.World + " is not open yet." : null;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
