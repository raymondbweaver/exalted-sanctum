using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using wServer.realm.entities;
using wServer.realm.setpieces;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.realm
{
    internal partial class Oryx
    {
#pragma warning disable CS0649
        private sealed class EventFile
        {
            public Dictionary<string, List<SpotRow>> spots;
            public Dictionary<string, GroundRow> grounds;
        }

        private sealed class SpotRow
        {
            public int x, y;
            public string[] seen;
        }

        internal sealed class GroundRow
        {
            public string from;
            public int half;
            public Dictionary<string, string> key;
            public string[] rows;
            public object[][] objects;
        }

#pragma warning restore CS0649

        private static readonly object eventGate = new object();
        private static EventFile eventFile;
        private static string eventFileMap;

        private static EventFile Events()
        {
            string map = RealmMap.Configured;
            if (map == null) return new EventFile();
            lock (eventGate)
            {
                if (eventFile != null && eventFileMap == map) return eventFile;
                string path = Path.Combine(MapStore.Folder, Path.ChangeExtension(map, ".events.json"));
                EventFile read = null;
                if (File.Exists(path))
                    try { read = JsonConvert.DeserializeObject<EventFile>(File.ReadAllText(path)); }
                    catch (Exception e) { log.ErrorFormat("{0} is not readable: {1}", path, e.Message); }
                else
                    log.WarnFormat("{0} is missing: Realm events land at random in their biome", path);
                eventFile = read ?? new EventFile();
                eventFileMap = map;
                return eventFile;
            }
        }

        private static List<IntPoint> SpotsOf(WmapTerrain biome)
        {
            var file = Events();
            var list = new List<IntPoint>();
            if (file.spots == null) return list;
            foreach (var kv in file.spots)
            {
                WmapTerrain t;
                if (Enum.TryParse("Realm" + kv.Key.Replace(" ", ""), out t) && t == biome)
                    list.AddRange(kv.Value.Select(s => new IntPoint(s.x, s.y)));
            }
            return list;
        }

        internal static GroundRow GroundOf(string name)
        {
            GroundRow g = null;
            var file = Events();
            return file.grounds != null && file.grounds.TryGetValue(name, out g) ? g : null;
        }

        private static ISetPiece WithGround(string name, params string[] spawn)
        {
            return new CapturedGroundSetPiece(name, spawn.Length > 0 ? spawn : new[] { name });
        }

        private string offSpots;

        private string noGround;

        private bool lastOnSpot;

        internal const string OnSpotTag = " (on its spot)";

        private string FootprintName(Encounter evt)
        {
            return lastOnSpot ? evt.Name + OnSpotTag : evt.Name;
        }

        internal sealed class EventMark
        {
            public string Name;
        }

        private HashSet<string> StandingEncounters()
        {
            var alive = new HashSet<string>();
            foreach (var kv in world.Enemies)
            {
                if (kv.Value.ObjectDesc == null) continue;
                string kind = kv.Value.ObjectDesc.ObjectId, name;
                if (eventNames.Contains(kind)) alive.Add(kind);
                else if (keptBy.TryGetValue(kind, out name)) alive.Add(name);
            }
            return alive;
        }

        private void ReleaseGone(List<RealmSetpieces.Footprint> taken)
        {
            var alive = StandingEncounters();
            lock (taken) taken.RemoveAll(f => f.Owner is EventMark && !alive.Contains(((EventMark)f.Owner).Name));
        }

        private IntPoint? FixedSpot(Encounter evt, Random rnd, List<RealmSetpieces.Footprint> taken, bool dry, out int near)
        {
            int size = evt.SetPiece.Size, half = (size - 1) / 2;
            near = 0;
            foreach (var s in SpotsOf(evt.Biome).OrderBy(_ => rnd.Next()))
            {
                int x0 = s.X - half, y0 = s.Y - half, x1 = x0 + size - 1, y1 = y0 + size - 1;
                if (!SpotFits(taken, x0, y0, x1, y1)) continue;
                if (!dry && world.AnyPlayerNearby(s.X, s.Y))
                {
                    near++;
                    continue;
                }
                return new IntPoint(x0, y0);
            }
            return null;
        }

        private static Dictionary<WmapTerrain, int> spotHalves;
        private static string spotHalvesMap;

        private static int SpotHalf(WmapTerrain biome)
        {
            lock (eventGate)
            {
                if (spotHalves == null || spotHalvesMap != RealmMap.Configured)
                {
                    spotHalves = new Dictionary<WmapTerrain, int>();
                    foreach (Encounter e in AllEncounters())
                    {
                        int h, half = (e.SetPiece.Size - 1) / 2;
                        if (!spotHalves.TryGetValue(e.Biome, out h) || half > h) spotHalves[e.Biome] = half;
                    }
                    spotHalvesMap = RealmMap.Configured;
                }
                int got;
                return spotHalves.TryGetValue(biome, out got) ? got : 2;
            }
        }

        private static IEnumerable<KeyValuePair<WmapTerrain, IntPoint>> AllSpots()
        {
            var file = Events();
            if (file.spots == null) yield break;
            foreach (var kv in file.spots)
            {
                WmapTerrain t;
                if (!Enum.TryParse("Realm" + kv.Key.Replace(" ", ""), out t)) continue;
                foreach (SpotRow s in kv.Value) yield return new KeyValuePair<WmapTerrain, IntPoint>(t, new IntPoint(s.x, s.y));
            }
        }

        internal static void KeepSpots(List<RealmSetpieces.Footprint> taken, object owner)
        {
            foreach (var kv in AllSpots())
            {
                int half = SpotHalf(kv.Key);
                RealmSetpieces.Reserve(taken, "Event spot " + kv.Key.ToString().Substring(5) + " " + kv.Value.X + "," + kv.Value.Y,
                    kv.Value.X - half, kv.Value.Y - half, kv.Value.X + half, kv.Value.Y + half, owner);
            }
        }

        private bool SpotFits(List<RealmSetpieces.Footprint> taken, int x0, int y0, int x1, int y1)
        {
            return SpotBlockers(taken, x0, y0, x1, y1).Count == 0;
        }

        private List<string> SpotBlockers(List<RealmSetpieces.Footprint> taken, int x0, int y0, int x1, int y1)
        {
            var why = new List<string>();
            if (x0 < 0 || y0 < 0 || x1 >= world.Map.Width || y1 >= world.Map.Height) why.Add("the map's edge");
            if (RealmSetpieces.TouchesBeacon(x0, y0, x1, y1)) why.Add("a beacon area");
            lock (taken)
                foreach (var f in taken)
                    if (f.Overlaps(x0, y0, x1, y1) && RealmSetpieces.KindOf(f) != "hero place") why.Add(RealmSetpieces.KindOf(f) + " " + f.Name);
            return why;
        }

        public IEnumerable<string> SpotLines(bool all)
        {
            var taken = RealmSetpieces.Footprints(world);
            ReleaseGone(taken);
            var lines = new List<string>();
            int n = 0, free = 0, held = 0, laid = 0, never = 0;
            foreach (var kv in AllSpots())
            {
                n++;
                IntPoint s = kv.Value;
                RealmSetpieces.Footprint standing;
                lock (taken)
                    standing = taken.FirstOrDefault(f => f.Owner is EventMark && (f.X0 + f.X1) / 2 == s.X && (f.Y0 + f.Y1) / 2 == s.Y);
                if (standing != null)
                {
                    held++;
                    if (all) lines.Add(string.Format("Spot {0} {1},{2}: held by {3}", kv.Key.ToString().Substring(5), s.X, s.Y, standing.Name));
                    continue;
                }
                var blocked = new List<string>();
                var nevers = new List<string>();
                bool byLaid = false;
                foreach (Encounter e in events.Where(e => e.Biome == kv.Key && !e.EventOnly))
                {
                    int size = e.SetPiece.Size, half = (size - 1) / 2;
                    List<string> why = SpotBlockers(taken, s.X - half, s.Y - half, s.X - half + size - 1, s.Y - half + size - 1);
                    if (why.Count == 0) continue;
                    if (why.All(w => w == "a beacon area" || w == "the map's edge"))
                    {
                        nevers.Add(string.Format("{0} ({1}): {2}", e.Name, size, string.Join(", ", why)));
                        continue;
                    }
                    byLaid |= why.Any(w => w.StartsWith("setpiece ") || w.StartsWith("other "));
                    blocked.Add(string.Format("{0} ({1}): {2}", e.Name, size, string.Join(", ", why)));
                }
                if (blocked.Count == 0) free++;
                if (byLaid) laid++;
                never += nevers.Count;
                if (blocked.Count > 0 || nevers.Count > 0 || all)
                    lines.Add(string.Format("Spot {0} {1},{2}: {3}{4}", kv.Key.ToString().Substring(5), s.X, s.Y,
                        blocked.Count == 0 ? "free" : "blocked for " + string.Join("; ", blocked),
                        nevers.Count == 0 ? "" : "; never for " + string.Join("; ", nevers)));
            }
            yield return string.Format("Event spots: {0} of {1} free for every Encounter of their biome, {2} held by a standing event, {3} blocked, " +
                "{4} of them by what this Realm laid; {5} kinds never fit a spot (a beacon area or the map's edge)", free, n, held, n - free - held, laid, never);
            foreach (string l in lines) yield return l;
        }

        internal sealed class BiomeLog
        {
            public int Steps, Brought, Missed, Refused, HeroKills;
            public string LastHero, LastRefusal, LastBrought;
            public bool RollKept;
        }

        private readonly Dictionary<WmapTerrain, BiomeLog> biomeLogs = new Dictionary<WmapTerrain, BiomeLog>();

        internal BiomeLog LogOf(WmapTerrain biome)
        {
            BiomeLog l;
            if (!biomeLogs.TryGetValue(biome, out l)) biomeLogs[biome] = l = new BiomeLog();
            return l;
        }

        public string RecipeLine(WmapTerrain biome)
        {
            var l = LogOf(biome);
            int open = OpenEncounters().Count(e => e.Biome == biome && !e.EventOnly);
            return string.Format("{0}: {1} (mark {2}); steps {3}: {4} brought{5}, {6} missed the roll, {7} refused{8}; hero kills {9}{10}; " +
                                 "{11} spots, {12} Encounters may come{13}",
                biome.ToString().Substring(5), BiomeScore(biome), MarkOf(biome), l.Steps, l.Brought,
                l.LastBrought != null ? " (last " + l.LastBrought + ")" : "", l.Missed, l.Refused,
                l.LastRefusal != null ? " (last: " + l.LastRefusal + ")" : "", l.HeroKills, l.LastHero != null ? " (last " + l.LastHero + ")" : "",
                SpotsOf(biome).Count, open, l.RollKept ? "; a won roll is kept for the next step" : "");
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
