using System;
using System.Collections.Generic;
using System.Linq;
using log4net;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.realm.worlds
{
    internal static class RealmBeacons
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(RealmBeacons));
        private const int CheckMs = 500;
        private const int RiseMs = 1200;
        private const int OverlapMs = 200;
        private const int HealMs = 100;
        private const float HealRadius = 4f;
        private static readonly string[] Unguarded = { "Shore", "Coral Reefs", "Deep Sea Abyss" };
        private const int EntryWest = -6, EntryEast = 6, EntryNorthFar = -9, EntryNorthNear = -6;
        private static HashSet<string> open;
        private static readonly Dictionary<string, float[]> GuardianStart = new Dictionary<string, float[]>
        {
            { "Runic Tundra", new[] { 0.65f, 8.95f } }, { "Sanguine Forest", new[] { 0.4f, 8.8f } }, { "Floral Escape", new[] { 4f, 0f } },
            { "Carboniferous", new[] { -10f, 0f } }
        };
        private static readonly float[][] FloralPoints = { new[] { -5f, -5f }, new[] { 5f, -5f }, new[] { -5f, 5f }, new[] { 5f, 5f } };

        private sealed class Platform
        {
            public RealmMap.Beacon Beacon;
            public Entity Captured;
            public List<Entity> Guards = new List<Entity>();
            public bool Free;
            public List<string> Cleared;
        }

        private static float BeaconX(RealmMap.Beacon b) { return b.x + 0.5f; }
        private static float BeaconY(RealmMap.Beacon b) { return b.y - 2.5f; }

        public static void Start(World world)
        {
            var platforms = new List<Platform>();
            foreach (var b in RealmMap.BeaconsOf(world))
            {
                var p = new Platform { Beacon = b };
                string guardian = "Beacon Guardian " + b.name;
                if (Unguarded.Contains(b.name) || !world.Manager.GameData.IdToObjectType.ContainsKey(guardian))
                {
                    Release(world, p, false, true);
                }
                else
                {
                    p.Captured = Place(world, "Captured Beacon " + b.name, BeaconX(b), BeaconY(b));
                    float[] at;
                    var guard = GuardianStart.TryGetValue(b.name, out at)
                        ? Place(world, guardian, BeaconX(b) + at[0], BeaconY(b) + at[1])
                        : Place(world, guardian, b.x + 0.5f, b.y + 2.5f);
                    if (guard != null) p.Guards.Add(guard);
                    string anchor = guardian + " Attack Anchor";
                    if (guard != null && world.Manager.GameData.IdToObjectType.ContainsKey(anchor))
                    {
                        var a = Place(world, anchor, BeaconX(b), BeaconY(b));
                        if (a != null) p.Guards.Add(a);
                    }
                    if (guard != null && b.name == "Floral Escape")
                        foreach (var pt in FloralPoints) Place(world, guardian + " Teleport Point", BeaconX(b) + pt[0], BeaconY(b) + pt[1]);
                    if (guard != null && b.name == "Carboniferous")
                        for (int px = -10; px <= 10; px += 10)
                            for (int py = -10; py <= 10; py += 10) Place(world, guardian + " Patrol Point", BeaconX(b) + px, BeaconY(b) + py);
                    if (p.Guards.Count == 0) Release(world, p, false, true);
                }
                platforms.Add(p);
            }
            log.InfoFormat("Realm beacons: {0} beacons, {1} guarded", platforms.Count, platforms.Count(p => !p.Free));
            world.Timers.Add(new WorldTimer(CheckMs, (w, t) => Check(w, platforms)));
            world.Timers.Add(new WorldTimer(HealMs, (w, t) => Heal(w, platforms)));
            world.RealmPlatforms = platforms;
        }

        private static void Heal(World world, List<Platform> platforms)
        {
            if (world.Players == null || world.Enemies == null) return;
            if (world.PlayerCount > 0) HealPlayers(world, platforms);
            world.Timers.Add(new WorldTimer(HealMs, (w, t) => Heal(w, platforms)));
        }

        private static void HealPlayers(World world, List<Platform> platforms)
        {
            var players = world.Players.Values;
            foreach (var p in platforms)
            {
                if (!p.Free) continue;
                var at = new Position { X = BeaconX(p.Beacon), Y = BeaconY(p.Beacon) };
                foreach (var player in players)
                {
                    if (player.Boost == null) continue;
                    int max = player.Stats[0] + player.Boost[0];
                    if (player.HP <= 0 || player.HP >= max || player.HasConditionEffect(ConditionEffects.Sick)) continue;
                    float dx = player.X - at.X, dy = player.Y - at.Y;
                    if (dx * dx + dy * dy > HealRadius * HealRadius) continue;
                    int n = max - player.HP;
                    world.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Trail, TargetId = player.Id, PosA = at, Color = new ARGB(0xffffffff) }, null);
                    world.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = player.Id, Color = new ARGB(0xffffffff) }, null);
                    world.BroadcastPacket(new NotificationPacket { ObjectId = player.Id, Text = "+" + n, Color = new ARGB(0xff00ff00) }, null);
                    player.Healed(n);
                    player.HP = max;
                    player.UpdateCount++;
                }
            }
        }

        private static void Check(World world, List<Platform> platforms)
        {
            if (world.Enemies == null) return;
            foreach (var p in platforms)
                if (!p.Free && p.Guards.TrueForAll(g => g.Owner == null))
                    Release(world, p, true, true);
            world.Timers.Add(new WorldTimer(CheckMs, (w, t) => Check(w, platforms)));
        }

        private static void Release(World world, Platform p, bool rise, bool clear)
        {
            p.Free = true;
            var b = p.Beacon;
            if (b.name == "Abandoned City") RealmCityRat.AfterBeacon(world);
            Place(world, "Teleport Beacon " + b.name, b.x + 0.5f, b.y + 0.5f);
            var captured = p.Captured;
            if (!rise)
            {
                if (captured != null && captured.Owner != null) world.LeaveWorld(captured);
                Place(world, "Actual Active Beacon " + b.name, BeaconX(b), BeaconY(b));
                if (!clear) return;
                var strangers = RealmSetpieces.ClearBeaconArea(world, b, null);
                if (strangers.Count > 0)
                    log.WarnFormat("Realm beacon area {0} {1},{2}: {3} strangers sent away at the open: {4}", b.name, b.x, b.y, strangers.Count,
                        string.Join(", ", strangers.Take(5)));
                return;
            }
            var active = Place(world, "Active Beacon " + b.name, BeaconX(b), BeaconY(b));
            world.Timers.Add(new WorldTimer(OverlapMs, (w, t) => { if (captured != null && captured.Owner != null) w.LeaveWorld(captured); }));
            world.Timers.Add(new WorldTimer(RiseMs, (w, t) =>
            {
                Place(w, "Actual Active Beacon " + b.name, BeaconX(b), BeaconY(b));
                w.Timers.Add(new WorldTimer(OverlapMs, (w2, t2) =>
                {
                    if (active != null && active.Owner != null) w2.LeaveWorld(active);
                    if (!clear) return;
                    var killed = RealmSetpieces.ClearBeaconArea(w2, b, t2);
                    p.Cleared = killed;
                    if (killed.Count > 0)
                        log.InfoFormat("Realm beacon {0} at {1},{2}: the clear killed {3}: {4}", b.name, b.x, b.y, killed.Count, string.Join(", ", killed.Take(12)));
                }));
            }));
            log.InfoFormat("Realm beacon {0} at {1},{2} is free", b.name, b.x, b.y);
        }

        private static Entity Place(World world, string name, float x, float y)
        {
            if (!world.Manager.GameData.IdToObjectType.ContainsKey(name))
            {
                log.WarnFormat("Realm beacons: no object called {0} in the data", name);
                return null;
            }
            Entity e = Entity.Resolve(world.Manager, name);
            e.Move(x, y);
            var enemy = e as Enemy;
            if (enemy != null) enemy.Terrain = WmapTerrain.None;
            world.EnterWorld(e);
            return e;
        }

        public static bool StartsUnlocked(string key)
        {
            if (open == null)
                open = new HashSet<string>(RealmMap.Beacons.Where(b => Unguarded.Contains(b.name)).Select(b => b.x + ":" + b.y));
            return open.Contains(key);
        }

        public static IEnumerable<string> OpenToAll { get { StartsUnlocked(""); return open; } }

        public static bool EntryPoint(World world, out float x, out float y)
        {
            var shores = RealmMap.Beacons.Where(b => b.name == "Shore").ToArray();
            var rand = wServer.logic.Behavior.Random;
            for (int i = 0; i < 100 && shores.Length > 0; i++)
            {
                var b = shores[rand.Next(shores.Length)];
                int tx = b.x + rand.Next(EntryWest, EntryEast + 1), ty = b.y + rand.Next(EntryNorthFar, EntryNorthNear + 1);
                if (tx < 0 || ty < 0 || tx >= world.Map.Width || ty >= world.Map.Height || !world.IsPassable(tx, ty, false)) continue;
                x = tx + 0.5f;
                y = ty + 0.5f;
                return true;
            }
            x = y = 0;
            return false;
        }

        internal static bool Guarded(World world, RealmMap.Beacon b)
        {
            var platforms = world.RealmPlatforms as List<Platform>;
            return platforms != null && platforms.Any(p => !p.Free && p.Beacon.x == b.x && p.Beacon.y == b.y);
        }

        public static IEnumerable<string> Describe(World world, Player player)
        {
            var platforms = world.RealmPlatforms as List<Platform>;
            if (platforms == null) yield break;
            foreach (var p in platforms)
            {
                var b = p.Beacon;
                var target = world.Beacons.Values.FirstOrDefault(t => (int)t.X == b.x && (int)t.Y == b.y);
                yield return string.Format("{0} {1},{2}: {3}, teleport id {4}{5}{6}", b.name, b.x, b.y, p.Free ? "free" : "guarded",
                    target != null ? target.Id : 0, player.HasBeacon(b.x + ":" + b.y) ? ", unlocked" : "",
                    p.Cleared != null ? "; its clear killed " + p.Cleared.Count + (p.Cleared.Count > 0 ? ": " + string.Join(", ", p.Cleared) : "") : "");
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
