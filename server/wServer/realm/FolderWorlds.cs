using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using log4net;
using Newtonsoft.Json;
using ExaltedSanctum.Protocol;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.realm
{
    public sealed class MapRegistration
    {
        [JsonProperty("world")] public string World;
        [JsonProperty("portal")] public string Portal;
        [JsonProperty("replaces")] public string Replaces;
        [JsonProperty("capacity")] public int Capacity = 10;
        [JsonProperty("lifetime")] public int Lifetime = 30;

        public const int MaxLifetime = 3600;
    }

    public static class FolderWorlds
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(FolderWorlds));
        private const int KeepVersions = 5;
        private const ushort GateOfDeparture = 0x5145;

        public sealed class Live
        {
            public string Map;
            public MapRegistration Reg;
            public byte[] Wmap;
            public string Json;
            public ushort PortalType;
        }

        private static readonly object sync = new object();
        private static Dictionary<string, Live> live;

        public static string LiveFolder { get { return Path.Combine(MapStore.EditorFolder, "live"); } }
        public static string HistoryFolder { get { return Path.Combine(LiveFolder, "history"); } }
        public static string RegistrationPath(string map) { return Path.Combine(MapStore.EditorFolder, map + ".reg.json"); }

        public static MapRegistration ReadRegistration(string path)
        {
            return File.Exists(path) ? JsonConvert.DeserializeObject<MapRegistration>(File.ReadAllText(path)) : null;
        }

        public static string WriteRegistration(MapRegistration reg)
        {
            return JsonConvert.SerializeObject(reg, Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
        }

        public static List<string> Check(RealmManager manager, JmMap map, MapRegistration reg, string mapName)
        {
            var errors = new List<string>();
            if (reg == null) { errors.Add("It has no registration: /mapreg " + mapName + " world:Name;portal:Portal Name"); return errors; }
            if (string.IsNullOrWhiteSpace(reg.World) || reg.World.Length > 40) errors.Add("world: a name of 1 to 40 characters");
            bool hasPortal = !string.IsNullOrWhiteSpace(reg.Portal), replaces = !string.IsNullOrWhiteSpace(reg.Replaces);
            if (hasPortal == replaces) errors.Add("Give a portal (a new dungeon) or replaces (a built-in world), not both or neither");
            if (hasPortal)
            {
                string refusal = PortalRefusal(manager, reg.Portal, mapName);
                if (refusal != null) errors.Add(refusal);
            }
            if (replaces && (reg.Replaces == "Editor" || reg.Replaces.Length > 40)) errors.Add("replaces: the Name of a built-in world, such as Nexus or Vault");
            if (reg.Capacity < 1 || reg.Capacity > RealmManager.MaxInRealm) errors.Add("capacity: 1 to " + RealmManager.MaxInRealm + " players");
            if (reg.Lifetime < 0 || reg.Lifetime > MapRegistration.MaxLifetime) errors.Add("lifetime: 0 to " + MapRegistration.MaxLifetime + " seconds");
            if (map == null) return errors;

            var catalog = MapStore.Catalog(manager);
            var issues = JmValidator.Check(map, catalog);
            errors.AddRange(issues.Where(i => i.IsError || i.Message == JmValidator.NoSpawn).Select(i => i.ToString()));
            if (replaces && string.Equals(reg.Replaces, "Nexus", StringComparison.OrdinalIgnoreCase) && !map.Region.Any(r => r == "Realm Portals"))
                errors.Add("A Nexus needs a Realm Portals region: the realm portals stand on it");
            if (hasPortal && !issues.Any(i => i.IsError))
            {
                string path = ExitPath(manager, map, catalog);
                if (path != null) errors.Add(path);
            }
            return errors;
        }

        private static string PortalRefusal(RealmManager manager, string portal, string mapName)
        {
            ushort type;
            if (!manager.GameData.IdToObjectType.TryGetValue(portal, out type) || !manager.GameData.Portals.ContainsKey(type))
                return "portal: there is no portal called \"" + portal + "\"";
            if (wServer.networking.handlers.UsePortalPacketHandler.Opens.Contains(type) || Portal.IsExit(type) || type == GateOfDeparture)
                return "portal: \"" + portal + "\" already leads somewhere in the game; choose one that does not (Dungeon Portal does not)";
            Live other;
            lock (sync)
            {
                other = Loaded(manager).Values.FirstOrDefault(l => l.PortalType == type && !string.Equals(l.Map, mapName, StringComparison.OrdinalIgnoreCase));
            }
            return other == null ? null : "portal: \"" + portal + "\" already leads into the live map " + other.Map;
        }

        private static readonly int[] StepX = { 1, -1, 0, 0 }, StepY = { 0, 0, 1, -1 };

        private static string ExitPath(RealmManager manager, JmMap map, JmCatalog catalog)
        {
            var exitIds = new HashSet<string>(manager.GameData.IdToObjectType.Where(p => Portal.IsExit(p.Value) || p.Value == GateOfDeparture).Select(p => p.Key),
                StringComparer.OrdinalIgnoreCase);
            var exits = new List<int>();
            var queue = new Queue<int>();
            var seen = new bool[map.Width * map.Height];
            for (int i = 0; i < seen.Length; i++)
            {
                if (map.Object[i] != null && exitIds.Contains(map.Object[i])) exits.Add(i);
                if (map.Region[i] == "Spawn" && Walkable(map, catalog, i)) { seen[i] = true; queue.Enqueue(i); }
            }
            if (exits.Count == 0) return "A dungeon needs an exit: place a Portal of Cowardice or a Realm Portal";
            while (queue.Count > 0)
            {
                int i = queue.Dequeue(), x = i % map.Width, y = i / map.Width;
                if (exits.Any(e => Math.Abs(e % map.Width - x) <= 1 && Math.Abs(e / map.Width - y) <= 1)) return null;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + StepX[d], ny = y + StepY[d];
                    if (!map.Contains(nx, ny)) continue;
                    int n = map.Index(nx, ny);
                    if (seen[n] || !Walkable(map, catalog, n)) continue;
                    seen[n] = true;
                    queue.Enqueue(n);
                }
            }
            int first = exits[0];
            return "No walkable path from the Spawn to an exit (the first exit is at " + first % map.Width + "," + first / map.Width + ")";
        }

        private static bool Walkable(JmMap map, JmCatalog catalog, int i)
        {
            JmCatalog.Entry g, o;
            if (map.Ground[i] == null || !catalog.Grounds.TryGetValue(map.Ground[i], out g) || g.Blocks) return false;
            return map.Object[i] == null || !catalog.Objects.TryGetValue(map.Object[i], out o) || !o.Blocks;
        }

        private static Live Prepare(RealmManager manager, string mapName, string mapPath, string regPath, out List<string> errors)
        {
            errors = new List<string>();
            try
            {
                if (mapPath == null || !File.Exists(mapPath)) { errors.Add("There is no map called " + mapName + "."); return null; }
                var reg = ReadRegistration(regPath);
                string json = File.ReadAllText(mapPath);
                errors = Check(manager, JmMap.Parse(json), reg, mapName);
                if (errors.Count > 0) return null;
                ushort type = 0;
                if (!string.IsNullOrWhiteSpace(reg.Portal)) type = manager.GameData.IdToObjectType[reg.Portal];
                return new Live { Map = mapName, Reg = reg, Wmap = Json2Wmap.Convert(manager, json), Json = json, PortalType = type };
            }
            catch (JmFormatException e) { errors.Add(mapName + ": " + e.Message); }
            catch (JsonException e) { errors.Add(mapName + ".reg.json: " + e.Message); }
            catch (Exception e)
            {
                log.Error("Could not prepare folder map " + mapName, e);
                errors.Add(mapName + " could not be loaded.");
            }
            return null;
        }

        private static Dictionary<string, Live> Loaded(RealmManager manager)
        {
            if (live != null) return live;
            live = new Dictionary<string, Live>(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(LiveFolder)) return live;
            foreach (var file in Directory.GetFiles(LiveFolder, "*.jm"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                if (!MapStore.ValidName.IsMatch(name)) continue;
                List<string> errors;
                var entry = Prepare(manager, name, file, Path.Combine(LiveFolder, name + ".reg.json"), out errors);
                if (entry == null) { log.Error("Folder map " + name + " is not live: " + string.Join("; ", errors)); continue; }
                live[name] = entry;
                log.Info("Folder map " + name + " is live as " + entry.Reg.World);
            }
            return live;
        }

        public static List<Live> All(RealmManager manager)
        {
            lock (sync) return Loaded(manager).Values.OrderBy(l => l.Map).ToList();
        }

        public static Live Get(RealmManager manager, string map)
        {
            Live entry;
            lock (sync) return Loaded(manager).TryGetValue(map, out entry) ? entry : null;
        }

        public static string Promote(RealmManager manager, string map, out bool ok)
        {
            ok = false;
            if (map == null || !MapStore.ValidName.IsMatch(map)) return "A map name has only letters, digits, - and _.";
            List<string> errors;
            var entry = Prepare(manager, map, MapStore.PathOf(map), RegistrationPath(map), out errors);
            if (entry == null) return "Not promoted: " + string.Join("; ", errors);
            lock (sync)
            {
                Loaded(manager);
                Directory.CreateDirectory(HistoryFolder);
                string liveMap = Path.Combine(LiveFolder, map + ".jm"), liveReg = Path.Combine(LiveFolder, map + ".reg.json");
                if (File.Exists(liveMap))
                {
                    string stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture);
                    File.Move(liveMap, Path.Combine(HistoryFolder, map + "." + stamp + ".jm"));
                    if (File.Exists(liveReg)) File.Move(liveReg, Path.Combine(HistoryFolder, map + "." + stamp + ".reg.json"));
                }
                File.WriteAllText(liveMap + ".tmp", entry.Json);
                File.Move(liveMap + ".tmp", liveMap, true);
                File.WriteAllText(liveReg, WriteRegistration(entry.Reg));
                foreach (var old in Versions(map).Skip(KeepVersions)) DeleteVersion(map, old);
                live[map] = entry;
            }
            ok = true;
            return map + " is live as " + entry.Reg.World + (entry.PortalType != 0 ? ": /mapportal " + map + " opens its portal" :
                " (it replaces " + entry.Reg.Replaces + "'s map in every " + entry.Reg.Replaces + " opened from now on; one open since the server started keeps its map until a restart)");
        }

        public static string Rollback(RealmManager manager, string map, out bool ok)
        {
            ok = false;
            if (map == null || !MapStore.ValidName.IsMatch(map)) return "A map name has only letters, digits, - and _.";
            lock (sync)
            {
                Loaded(manager);
                string liveMap = Path.Combine(LiveFolder, map + ".jm"), liveReg = Path.Combine(LiveFolder, map + ".reg.json");
                var stamp = Versions(map).FirstOrDefault();
                if (stamp == null)
                {
                    if (!File.Exists(liveMap) && !live.ContainsKey(map)) return map + " is not live and has no kept version.";
                    File.Delete(liveMap);
                    File.Delete(liveReg);
                    live.Remove(map);
                    ok = true;
                    return map + " is out of the game: no version was kept before it.";
                }
                string oldMap = Path.Combine(HistoryFolder, map + "." + stamp + ".jm"), oldReg = Path.Combine(HistoryFolder, map + "." + stamp + ".reg.json");
                List<string> errors;
                var entry = Prepare(manager, map, oldMap, oldReg, out errors);
                if (entry == null) return "The kept version of " + stamp + " cannot go live (" + string.Join("; ", errors) + "); nothing changed.";
                File.Copy(oldMap, liveMap, true);
                File.Copy(oldReg, liveReg, true);
                DeleteVersion(map, stamp);
                live[map] = entry;
                ok = true;
                return map + " is back to the version of " + stamp + " UTC, live as " + entry.Reg.World + ".";
            }
        }

        public static List<string> Versions(string map)
        {
            if (!Directory.Exists(HistoryFolder)) return new List<string>();
            return Directory.GetFiles(HistoryFolder, map + ".*.jm").Select(f => Path.GetFileNameWithoutExtension(f).Substring(map.Length + 1))
                .Where(s => s.Length == 17 && s.All(char.IsDigit)).OrderByDescending(s => s, StringComparer.Ordinal).ToList();
        }

        private static void DeleteVersion(string map, string stamp)
        {
            File.Delete(Path.Combine(HistoryFolder, map + "." + stamp + ".jm"));
            File.Delete(Path.Combine(HistoryFolder, map + "." + stamp + ".reg.json"));
        }

        public static Live Replacing(RealmManager manager, string worldName)
        {
            lock (sync) return Loaded(manager).Values.FirstOrDefault(l => string.Equals(l.Reg.Replaces, worldName, StringComparison.OrdinalIgnoreCase));
        }

        public static bool WorldFor(RealmManager manager, Portal portal, out World world, out string refusal)
        {
            world = null;
            refusal = null;
            Live entry;
            lock (sync)
            {
                var all = Loaded(manager);
                if (portal.FolderMap != null) all.TryGetValue(portal.FolderMap, out entry);
                else entry = all.Values.FirstOrDefault(l => l.PortalType == portal.ObjectType);
            }
            if (entry == null)
            {
                if (portal.FolderMap == null) return false;
                refusal = portal.Name + " is no longer in the game.";
                return true;
            }
            world = new FolderDungeon(entry);
            return true;
        }
    }
}
// Last modified by raymond at 1:04 AM EST December 12th, 2026
