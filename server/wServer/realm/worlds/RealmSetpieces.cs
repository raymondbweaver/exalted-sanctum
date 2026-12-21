using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using log4net;
using Newtonsoft.Json;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    internal static partial class RealmSetpieces
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(RealmSetpieces));
        private const int RespawnMs = 5 * 60 * 1000;
        private const int LegionRespawnMs = 10 * 60 * 1000;
        private static readonly string[] legionSlow = { "Legion Surveyor", "Legion Excavator" };
        private const int CheckMs = 10 * 1000;
        private const int SnapRange = 4;
        private static readonly object gate = new object();
        private static string loadedName;
        private static Table table;

#pragma warning disable 0649
        private sealed class Fight
        {
            public string setpiece, kind, fight;
            public object[][] enemies;
            public object[][] props, tiles;
            public Dictionary<string, double> around;
        }

        private sealed class Table
        {
            public List<Fight> fights;
        }
#pragma warning restore 0649

        private static int ReturnMs(Fight f)
        {
            return f.enemies != null && f.enemies.Length > 0 && legionSlow.Contains((string)f.enemies[0][0]) ? LegionRespawnMs : RespawnMs;
        }

        private sealed class Placed
        {
            public Fight Fight;
            public List<Entity> Enemies = new List<Entity>();
            public int ClearedMs = -1;
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, List<Placed>> placedFor =
            new System.Runtime.CompilerServices.ConditionalWeakTable<World, List<Placed>>();

        public static string ReturnLine(World world)
        {
            List<Placed> placed;
            if (!placedFor.TryGetValue(world, out placed)) return "Fight returns: no fights in this Realm";
            lock (placed)
            {
                int slow = placed.Count(p => ReturnMs(p.Fight) == LegionRespawnMs), cleared = placed.Count(p => p.ClearedMs >= 0);
                Placed last;
                lastCleared.TryGetValue(world, out last);
                return string.Format("Fight returns: {0} fights, {1} back {2} s after a clear, {3} after {4} s ({5}); {6} cleared now{7}",
                    placed.Count, placed.Count - slow, RespawnMs / 1000, slow, LegionRespawnMs / 1000, string.Join(", ", legionSlow), cleared,
                    last == null ? "" : string.Format("; last cleared {0} ({1}): {2}", last.Fight.setpiece, last.Fight.fight,
                        last.ClearedMs < 0 ? "standing" : "cleared " + last.ClearedMs / 1000 + " s"));
            }
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, Placed> lastCleared =
            new System.Runtime.CompilerServices.ConditionalWeakTable<World, Placed>();

        private static Table Load(string mapName)
        {
            lock (gate)
            {
                if (loadedName == mapName) return table;
                loadedName = mapName;
                table = null;
                string path = Path.Combine(MapStore.Folder, Path.GetFileNameWithoutExtension(mapName) + ".setpieces.json");
                if (!File.Exists(path))
                    log.WarnFormat("{0} is missing: the Realm's setpieces will have no fights", path);
                else
                {
                    table = JsonConvert.DeserializeObject<Table>(File.ReadAllText(path), SharedRows.Settings());
                    AddBossFights(table, mapName);
                }
                return table;
            }
        }

        public static void Start(World world, string mapName)
        {
            Table t = Load(mapName);
            var fights = (t?.fights ?? new List<Fight>()).Select(f => MovedFight(world, f)).Where(f => f != null).ToList();
            tableFights.Remove(world);
            tableFights.Add(world, fights.ToList());
            fights.AddRange(Heroes(world, mapName));
            EventSpawners(world);
            if (fights.Count == 0) return;
            var placed = new List<Placed>();
            int count = 0;
            foreach (Fight f in fights)
            {
                var p = new Placed { Fight = f };
                count += Place(world, p);
                placed.Add(p);
            }
            log.InfoFormat("Realm setpieces: {0} fights, {1} enemies placed", placed.Count, count);
            HeroFights(world, placed);
            placedFor.Remove(world);
            placedFor.Add(world, placed);
            world.Timers.Add(new WorldTimer(CheckMs, (w, time) => Check(w, placed)));
        }

        private static void Check(World world, List<Placed> placed)
        {
            if (world.Enemies == null) return;
            foreach (Placed p in placed)
            {
                if (p.ClearedMs < 0)
                {
                    if (p.Enemies.TrueForAll(e => e.Owner == null)) p.ClearedMs = 0;
                    continue;
                }
                p.ClearedMs += CheckMs;
                var oryx = (world as GameWorld)?.Overseer;
                if (oryx != null && oryx.Score >= Oryx.ScoreGoal) continue;
                object[] anchor = p.Fight.enemies[0];
                if (p.ClearedMs >= ReturnMs(p.Fight) &&
                    !world.AnyPlayerNearby(Convert.ToDouble(anchor[1]), Convert.ToDouble(anchor[2])))
                {
                    Place(world, p);
                    log.InfoFormat("Realm setpieces: {0} ({1}) came back", p.Fight.setpiece, p.Fight.fight);
                }
            }
            world.Timers.Add(new WorldTimer(CheckMs, (w, time) => Check(w, placed)));
        }

        private static int Place(World world, Placed p)
        {
            p.Enemies.Clear();
            p.ClearedMs = -1;
            foreach (object[] e in p.Fight.enemies)
            {
                string name = (string)e[0];
                if (!world.Manager.GameData.IdToObjectType.ContainsKey(name))
                {
                    log.WarnFormat("Realm setpiece {0}: no enemy called {1} in the data", p.Fight.setpiece, name);
                    continue;
                }
                float x = (float)Convert.ToDouble(e[1]), y = (float)Convert.ToDouble(e[2]);
                if (!Snap(world, ref x, ref y)) continue;
                Entity entity = Entity.Resolve(world.Manager, name);
                entity.Move(x, y);
                var enemy = entity as Enemy;
                if (enemy != null) enemy.Terrain = WmapTerrain.None;
                world.EnterWorld(entity);
                p.Enemies.Add(entity);
            }
            return p.Enemies.Count;
        }

        private static bool Snap(World world, ref float x, ref float y)
        {
            int cx = (int)x, cy = (int)y;
            for (int r = 0; r <= SnapRange; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int tx = cx + dx, ty = cy + dy;
                        if (tx < 0 || ty < 0 || tx >= world.Map.Width || ty >= world.Map.Height || !world.IsPassable(tx, ty)) continue;
                        if (RealmMap.Configured != null && InBeaconArea(tx, ty)) continue;
                        if (r > 0) { x = tx + 0.5f; y = ty + 0.5f; }
                        return true;
                    }
            return false;
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
