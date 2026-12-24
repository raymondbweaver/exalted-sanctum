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

        private static readonly object sync = new object(), edit = new object();
        private static Dictionary<string, Live> live;

        private static readonly string[] None = new string[0], Pads = { "Realm Portals" };
        private static readonly Dictionary<string, string[]> Replaceable = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Nexus", Pads }, { "Winter Nexus", Pads },
            { "Vault", new[] { "Vault", "Potion Chest", "Gifting Chest", "Forge Chest" } },
            { "Arena", None }, { "Beachzone", None }, { "Cloth Bazaar", None }, { "Cnidarian Reef", None }, { "Daily Quest Room", None },
            { "Guild Hall", None }, { "Guild Hall 2", None }, { "Guild Hall 3", None }, { "Guild Hall 4", None }, { "Haunted Cemetery", None },
            { "Hidden Interregnum", None }, { "Kitchen", None }, { "Lair of Draconis", None }, { "Lair of Shaitan", None },
            { "Legacy Heroic Abyss of Demons", None }, { "Legacy Heroic Undead Lair", None }, { "Legacy Shatters", None },
            { "Moonlight Village", None }, { "Oryx Mania Sanctuary", None }, { "Oryx's Castle", None }, { "Oryx's Chamber", None },
            { "Oryx's Sanctuary", None }, { "Pet Yard", None }, { "Puppet Master's Encore", None }, { "Secluded Thicket", None }, { "Spectral Penitentiary", None },
            { "The Crawling Depths", None }, { "The Inner Workings", None }, { "The Machine", None }, { "The Shatters", None },
            { "Crystal Cavern", None }, { "High Tech Terror", None }, { "Ice Citadel", None }, { "Ice Tomb", None }, { "Santa Workshop", None },
            { "Tutorial", None }, { "The Tavern", None }, { "The Void", None }, { "Tomb of the Ancients", None }, { "Treasure Room", None }, { "Wine Cellar", None }
        };

        private static readonly string[] NexusPortals = { "Vault Portal", "Guild Hall Portal", "Cloth Bazaar Portal", "Pet Yard Portal", "Daily Quest Portal" };
        private static readonly string[] NexusNpcs = { "Guild Register", "Name Changer", "Character Changer", "Crucible Changer", "Nexus Crier" };

        private static bool IsNexus(Live entry)
        {
            return entry != null && string.Equals(entry.Reg.Replaces, "Nexus", StringComparison.OrdinalIgnoreCase);
        }

        public static bool CanBeReplaced(string worldName) { return worldName != null && Replaceable.ContainsKey(worldName); }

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

        public static List<string> Check(RealmManager manager, JmMap map, MapRegistration reg, string mapName, Dictionary<string, Live> against = null)
        {
            var errors = new List<string>();
            if (reg == null) { errors.Add("It has no registration: /mapreg " + mapName + " world:Name;portal:Portal Name"); return errors; }
            if (string.IsNullOrWhiteSpace(reg.World) || reg.World.Length > 40) errors.Add("world: a name of 1 to 40 characters");
            bool hasPortal = !string.IsNullOrWhiteSpace(reg.Portal), replaces = !string.IsNullOrWhiteSpace(reg.Replaces);
            if (hasPortal == replaces) errors.Add("Give a portal (a new dungeon) or replaces (a built-in world), not both or neither");
            if (hasPortal)
            {
                string refusal = PortalRefusal(manager, reg.Portal, mapName, against);
                if (refusal != null) errors.Add(refusal);
            }
            if (replaces && !CanBeReplaced(reg.Replaces))
                errors.Add("replaces: \"" + reg.Replaces + "\" is not a world a map can replace; the worlds are: " + string.Join(", ", Replaceable.Keys));
            else if (replaces)
            {
                Live other;
                lock (sync)
                {
                    other = (against ?? Loaded(manager)).Values.FirstOrDefault(l => string.Equals(l.Reg.Replaces, reg.Replaces, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(l.Map, mapName, StringComparison.OrdinalIgnoreCase));
                }
                if (other != null)
                    errors.Add("replaces: the live map " + other.Map + " already replaces the " + reg.Replaces + "; /rollback " + other.Map + " first, or save this one under that name");
            }
            if (reg.Capacity < 1 || reg.Capacity > RealmManager.MaxInRealm) errors.Add("capacity: 1 to " + RealmManager.MaxInRealm + " players");
            if (reg.Lifetime < 0 || reg.Lifetime > MapRegistration.MaxLifetime) errors.Add("lifetime: 0 to " + MapRegistration.MaxLifetime + " seconds");
            if (map == null) return errors;

            var catalog = MapStore.Catalog(manager);
            var issues = JmValidator.Check(map, catalog);
            errors.AddRange(issues.Where(i => i.IsError || i.Message == JmValidator.NoSpawn).Select(i => i.ToString()));
            string[] needs;
            if (replaces && Replaceable.TryGetValue(reg.Replaces, out needs))
                foreach (var region in needs.Where(n => !map.Region.Any(r => r != null && r.Replace('_', ' ') == n)))
                    errors.Add("A " + reg.Replaces + " needs a " + region + " region");
            if (replaces && string.Equals(reg.Replaces, "Nexus", StringComparison.OrdinalIgnoreCase) && !issues.Any(i => i.IsError))
                errors.AddRange(NexusLacks(map, catalog));
            if (hasPortal && !issues.Any(i => i.IsError))
            {
                string path = ExitPath(manager, map, catalog);
                if (path != null) errors.Add(path);
            }
            return errors;
        }

        private static string PortalRefusal(RealmManager manager, string portal, string mapName, Dictionary<string, Live> against)
        {
            ushort type;
            if (!manager.GameData.IdToObjectType.TryGetValue(portal, out type) || !manager.GameData.Portals.ContainsKey(type))
                return "portal: there is no portal called \"" + portal + "\"";
            if (wServer.networking.handlers.UsePortalPacketHandler.Opens.Contains(type) || Portal.IsExit(type) || type == GateOfDeparture)
                return "portal: \"" + portal + "\" already leads somewhere in the game; choose one that does not (Dungeon Portal does not)";
            Live other;
            lock (sync)
            {
                other = (against ?? Loaded(manager)).Values.FirstOrDefault(l => l.PortalType == type && !string.Equals(l.Map, mapName, StringComparison.OrdinalIgnoreCase));
            }
            return other == null ? null : "portal: \"" + portal + "\" already leads into the live map " + other.Map;
        }

        private static readonly int[] StepX = { 1, -1, 0, 0 }, StepY = { 0, 0, 1, -1 };

        private static string ExitPath(RealmManager manager, JmMap map, JmCatalog catalog)
        {
            var exitIds = new HashSet<string>(manager.GameData.IdToObjectType.Where(p => Portal.IsExit(p.Value) || p.Value == GateOfDeparture).Select(p => p.Key),
                StringComparer.OrdinalIgnoreCase);
            var exits = new List<int>();
            for (int i = 0; i < map.Width * map.Height; i++)
                if (map.Object[i] != null && exitIds.Contains(map.Object[i])) exits.Add(i);
            if (exits.Count == 0) return "A dungeon needs an exit: place a Portal of Cowardice or a Realm Portal";
            var seen = FromSpawn(map, catalog);
            if (exits.Any(e => Reached(map, seen, e))) return null;
            int first = exits[0];
            return "No walkable path from the Spawn to an exit (the first exit is at " + first % map.Width + "," + first / map.Width + ")";
        }

        private static bool[] FromSpawn(JmMap map, JmCatalog catalog)
        {
            var queue = new Queue<int>();
            var seen = new bool[map.Width * map.Height];
            for (int i = 0; i < seen.Length; i++)
                if (map.Region[i] == "Spawn" && Walkable(map, catalog, i)) { seen[i] = true; queue.Enqueue(i); }
            while (queue.Count > 0)
            {
                int i = queue.Dequeue(), x = i % map.Width, y = i / map.Width;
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
            return seen;
        }

        private static bool Reached(JmMap map, bool[] seen, int i)
        {
            int x = i % map.Width, y = i / map.Width;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (map.Contains(x + dx, y + dy) && seen[map.Index(x + dx, y + dy)]) return true;
            return false;
        }

        private static List<string> NexusLacks(JmMap map, JmCatalog catalog)
        {
            var lacks = new List<string>();
            var seen = FromSpawn(map, catalog);
            var tiles = Enumerable.Range(0, map.Width * map.Height).ToList();
            var pads = tiles.Where(i => map.Region[i] != null && map.Region[i].Replace('_', ' ') == "Realm Portals").ToList();
            int wanted = RealmPortalMonitor.WantedRealms(), reached = pads.Count(i => Reached(map, seen, i));
            if (pads.Count > 0 && reached < wanted)
                lacks.Add("A Nexus needs " + wanted + " Realm Portals tiles that can be walked to, one for each realm kept open; this has " + reached);
            foreach (var portal in NexusPortals.Concat(NexusNpcs))
            {
                var placed = tiles.Where(i => map.Object[i] == portal).ToList();
                if (placed.Count == 0) lacks.Add("A Nexus needs a " + portal);
                else if (!placed.Any(i => Reached(map, seen, i))) lacks.Add("The " + portal + " cannot be walked to from the Spawn");
            }
            return lacks;
        }

        private static bool Walkable(JmMap map, JmCatalog catalog, int i)
        {
            JmCatalog.Entry g, o;
            if (map.Ground[i] == null || !catalog.Grounds.TryGetValue(map.Ground[i], out g) || g.Blocks) return false;
            return map.Object[i] == null || !catalog.Objects.TryGetValue(map.Object[i], out o) || !o.Blocks;
        }

        private static Live Prepare(RealmManager manager, string mapName, string mapPath, string regPath, out List<string> errors, Dictionary<string, Live> against = null)
        {
            errors = new List<string>();
            try
            {
                if (mapPath == null || !File.Exists(mapPath)) { errors.Add("There is no map called " + mapName + "."); return null; }
                var reg = ReadRegistration(regPath);
                string json = File.ReadAllText(mapPath);
                errors = Check(manager, JmMap.Parse(json), reg, mapName, against);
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
            seenState = FolderState();
            live = new Dictionary<string, Live>(StringComparer.OrdinalIgnoreCase);
            ReadFolder(manager, live);
            return live;
        }

        private static void ReadFolder(RealmManager manager, Dictionary<string, Live> into)
        {
            if (!Directory.Exists(LiveFolder)) return;
            foreach (var file in Directory.GetFiles(LiveFolder, "*.jm"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                if (!MapStore.ValidName.IsMatch(name)) continue;
                List<string> errors;
                var entry = Prepare(manager, name, file, Path.Combine(LiveFolder, name + ".reg.json"), out errors, into);
                if (entry == null) { log.Error("Folder map " + name + " is not live: " + string.Join("; ", errors)); continue; }
                into[name] = entry;
                log.Info("Folder map " + name + " is live as " + entry.Reg.World);
            }
        }

        private static string seenState;
        private static System.Threading.Timer follower;
        private const int FollowMs = 2000;

        public static void FollowPartner(RealmManager manager)
        {
            lock (edit) lock (sync) Loaded(manager);
            log.Info("Following the other slot's promotes: the live folder " + LiveFolder + " is read every " + FollowMs + " ms");
            string last = null;
            follower = new System.Threading.Timer(_ =>
            {
                try
                {
                    string now = FolderState();
                    if (now == last) Follow(manager);
                    last = now;
                }
                catch (Exception e) { log.Error("Following the live folder failed", e); }
                finally { follower.Change(FollowMs, System.Threading.Timeout.Infinite); }
            }, null, System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
            follower.Change(FollowMs, System.Threading.Timeout.Infinite);
        }

        private static void Follow(RealmManager manager)
        {
            lock (edit)
            {
                string now = FolderState();
                if (now == seenState) return;
                var fresh = new Dictionary<string, Live>(StringComparer.OrdinalIgnoreCase);
                ReadFolder(manager, fresh);
                if (FolderState() != now) { log.Info("The live folder changed while it was read; it is read again at the next poll"); return; }
                seenState = now;
                Live before, after = fresh.Values.FirstOrDefault(IsNexus);
                lock (sync) before = Loaded(manager).Values.FirstOrDefault(IsNexus);
                Nexus nexus = null;
                if ((before == null) != (after == null) || (before != null && before.Json != after.Json))
                {
                    string why;
                    nexus = BuildNexus(manager, after, out why);
                    if (nexus == null)
                    {
                        log.Error("The other slot changed the Nexus, and this one could not follow: " + why);
                        if (after != null) fresh.Remove(after.Map);
                        if (before != null) fresh[before.Map] = before;
                    }
                }
                lock (sync) live = fresh;
                if (nexus != null) manager.ReplaceNexus(nexus);
                log.Info("The live folder changed (the other slot's promote or rollback): " + fresh.Count + " maps live" +
                    (nexus == null ? "" : after != null ? ", the Nexus is now " + after.Map : ", the built-in Nexus is back"));
            }
        }

        private static string FolderState()
        {
            if (!Directory.Exists(LiveFolder)) return "";
            var state = new System.Text.StringBuilder();
            foreach (var file in Directory.GetFiles(LiveFolder).Where(f => f.EndsWith(".jm", StringComparison.OrdinalIgnoreCase) ||
                f.EndsWith(".reg.json", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                var info = new FileInfo(file);
                state.Append(info.Name).Append('|').Append(info.Length).Append('|').Append(info.LastWriteTimeUtc.Ticks).Append(';');
            }
            return state.ToString();
        }

        private sealed class OwnWrite : IDisposable
        {
            private readonly string before = FolderState();
            private bool wrote;

            public void Wrote() => wrote = true;

            public void Dispose()
            {
                if (wrote && seenState != null && seenState == before) seenState = FolderState();
            }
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
            lock (edit)
            {
                using var own = new OwnWrite();
                List<string> errors;
                var entry = Prepare(manager, map, MapStore.PathOf(map), RegistrationPath(map), out errors);
                if (entry == null) return "Not promoted: " + string.Join("; ", errors);
                Live before;
                lock (sync) Loaded(manager).TryGetValue(map, out before);
                Nexus nexus = null;
                using var pending = new PendingNexus();
                if (IsNexus(entry) || IsNexus(before))
                {
                    string why;
                    pending.Nexus = nexus = BuildNexus(manager, IsNexus(entry) ? entry : null, out why);
                    if (nexus == null) return "Not promoted: " + why;
                }
                string stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture);
                try
                {
                    Directory.CreateDirectory(HistoryFolder);
                    ReplacePair(map, entry, VersionPath(map, stamp, ".jm"), VersionPath(map, stamp, ".reg.json"));
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    log.Error("Could not write the live pair of " + map, e);
                    return "Not promoted: the new version could not be written (" + e.Message + "); " + StillLive(map);
                }
                own.Wrote();
                lock (sync) live[map] = entry;
                pending.HandTo(manager);
                try { foreach (var old in Versions(map).Skip(KeepVersions)) DeleteVersion(map, old); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { log.Warn("Could not prune the old versions of " + map, e); }
                ok = true;
                if (nexus != null)
                    return map + " is live as " + entry.Reg.World + (IsNexus(entry) ? ": it is the Nexus now" : ": the built-in Nexus is back") +
                        ", and whoever stood in the old one is being moved there";
                return map + " is live as " + entry.Reg.World + (entry.PortalType != 0 ? ": /mapportal " + map + " opens its portal" :
                    " (it replaces " + entry.Reg.Replaces + "'s map in every " + entry.Reg.Replaces + " opened from now on; one open since the server started keeps its map until a restart)");
            }
        }

        private static Nexus BuildNexus(RealmManager manager, Live entry, out string why)
        {
            why = null;
            try { return manager.BuildNexus(entry == null ? null : entry.Wmap); }
            catch (Exception e)
            {
                log.Error("A Nexus could not be built" + (entry == null ? "" : " from " + entry.Map), e);
                why = "the Nexus could not be built from it (" + e.Message + "); the Nexus stays as it is";
                return null;
            }
        }

        private sealed class PendingNexus : IDisposable
        {
            public Nexus Nexus;
            private bool handed;

            public void HandTo(RealmManager manager)
            {
                if (Nexus == null) return;
                manager.ReplaceNexus(Nexus);
                handed = true;
            }

            public void Dispose()
            {
                if (!handed) Nexus?.Dispose();
            }
        }

        private static string Wrote(OwnWrite own, string message, bool ok)
        {
            if (ok) own.Wrote();
            return message;
        }

        private static string TakeOut(RealmManager manager, string map, Live before, string because, out bool ok)
        {
            ok = false;
            Nexus nexus = null;
            using var pending = new PendingNexus();
            if (IsNexus(before))
            {
                string why;
                pending.Nexus = nexus = BuildNexus(manager, null, out why);
                if (nexus == null) return "Not rolled back: " + why;
            }
            string liveMap = Path.Combine(LiveFolder, map + ".jm"), liveReg = Path.Combine(LiveFolder, map + ".reg.json");
            try
            {
                Directory.CreateDirectory(HistoryFolder);
                if (File.Exists(liveMap)) File.Copy(liveMap, VersionPath(map, "removed", ".jm"), true);
                if (File.Exists(liveReg)) File.Copy(liveReg, VersionPath(map, "removed", ".reg.json"), true);
                File.Delete(liveMap);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                log.Warn("Could not take " + map + " out of the game", e);
                return "Not rolled back: " + map + " could not be taken out (" + e.Message + "); " + StillLive(map);
            }
            TryDelete(liveReg);
            lock (sync) live.Remove(map);
            pending.HandTo(manager);
            ok = true;
            return map + " is out of the game: " + because +
                (nexus != null ? " The built-in Nexus is back, and whoever stood in the old one is being moved there." : "");
        }

        public static string Rollback(RealmManager manager, string map, out bool ok)
        {
            ok = false;
            if (map == null || !MapStore.ValidName.IsMatch(map)) return "A map name has only letters, digits, - and _.";
            lock (edit)
            {
                using var own = new OwnWrite();
                string liveMap = Path.Combine(LiveFolder, map + ".jm"), liveReg = Path.Combine(LiveFolder, map + ".reg.json");
                Live before;
                lock (sync) Loaded(manager).TryGetValue(map, out before);
                var stamps = Versions(map);
                if (stamps.Count == 0)
                {
                    if (before == null && !File.Exists(liveMap)) return map + " is not live and has no kept version.";
                    return Wrote(own, TakeOut(manager, map, before, "no version was kept before it.", out ok), ok);
                }
                var skipped = new List<string>();
                foreach (var stamp in stamps)
                {
                    List<string> errors;
                    var entry = Prepare(manager, map, VersionPath(map, stamp, ".jm"), VersionPath(map, stamp, ".reg.json"), out errors);
                    if (entry == null) { skipped.Add(stamp + " (" + string.Join("; ", errors) + ")"); continue; }
                    Nexus nexus = null;
                    using var pending = new PendingNexus();
                    if (IsNexus(entry) || IsNexus(before))
                    {
                        string why;
                        pending.Nexus = nexus = BuildNexus(manager, IsNexus(entry) ? entry : null, out why);
                        if (nexus == null) { skipped.Add(stamp + " (" + why + ")"); continue; }
                    }
                    string backMap = liveMap + ".bak", backReg = liveReg + ".bak";
                    try { ReplacePair(map, entry, backMap, backReg); }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                    {
                        log.Error("Could not write the live pair of " + map, e);
                        return "Not rolled back: the version of " + stamp + " could not be written (" + e.Message + "); " + StillLive(map);
                    }
                    own.Wrote();
                    lock (sync) live[map] = entry;
                    pending.HandTo(manager);
                    TryDelete(backMap);
                    TryDelete(backReg);
                    try { DeleteVersion(map, stamp); }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { log.Warn("Could not remove the kept version " + stamp + " of " + map, e); }
                    ok = true;
                    return map + " is back to the version of " + stamp + " UTC, live as " + entry.Reg.World + "." +
                        (nexus != null ? " Whoever stood in the old Nexus is being moved to it." : "") +
                        (skipped.Count > 0 ? " Skipped, newer and unable to go live: " + string.Join(", ", skipped) : "");
                }
                if (before != null && !string.IsNullOrWhiteSpace(before.Reg.Replaces))
                    return Wrote(own, TakeOut(manager, map, before, "no kept version can go live: " + string.Join(", ", skipped) + ".", out ok), ok);
                return "No kept version can go live: " + string.Join(", ", skipped) + "; nothing changed.";
            }
        }

        private static void ReplacePair(string map, Live entry, string keepMap, string keepReg)
        {
            string liveMap = Path.Combine(LiveFolder, map + ".jm"), liveReg = Path.Combine(LiveFolder, map + ".reg.json");
            string tmpMap = liveMap + ".tmp", tmpReg = liveReg + ".tmp";
            bool had = File.Exists(liveMap), swapped = false;
            try
            {
                File.WriteAllText(tmpMap, entry.Json);
                File.WriteAllText(tmpReg, WriteRegistration(entry.Reg));
                if (had) File.Copy(liveMap, keepMap, true);
                if (File.Exists(liveReg)) File.Copy(liveReg, keepReg, true);
                File.Move(tmpMap, liveMap, true);
                swapped = true;
                File.Move(tmpReg, liveReg, true);
            }
            catch
            {
                if (swapped) { if (had) File.Copy(keepMap, liveMap, true); else File.Delete(liveMap); }
                TryDelete(tmpMap);
                TryDelete(tmpReg);
                TryDelete(keepMap);
                TryDelete(keepReg);
                throw;
            }
        }

        private static string StillLive(string map)
        {
            return File.Exists(Path.Combine(LiveFolder, map + ".jm")) ? "the version live before is still live." : "nothing is live.";
        }

        private static void TryDelete(string path)
        {
            try { File.Delete(path); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { log.Warn("Could not delete " + path, e); }
        }

        private static string VersionPath(string map, string stamp, string extension)
        {
            return Path.Combine(HistoryFolder, map + "." + stamp + extension);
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
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
