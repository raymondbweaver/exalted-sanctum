using System;
using System.Collections.Generic;
using System.Linq;
using log4net;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.realm
{
    public class RealmPortalMonitor
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (RealmPortalMonitor));

        private readonly RealmManager manager;
        private Nexus nexus;
        private Random rand => wServer.logic.Behavior.Random;
        private readonly object worldLock = new object();
        public Dictionary<World, Portal> portals = new Dictionary<World, Portal>();
        public readonly int Wanted;
        private int loading;
        private readonly HashSet<World> closing = new HashSet<World>();

        public RealmPortalMonitor(RealmManager manager)
        {
            log.Info("Initalizing Portal Monitor...");
            this.manager = manager;
            nexus = manager.Worlds[World.NEXUS_ID] as Nexus;
            Wanted = WantedRealms();
            lock (worldLock)
                foreach (var i in manager.Worlds)
                {
                    if (i.Value is GameWorld)
                        WorldAdded(i.Value);
                }
            log.Info("Portal Monitor initialized.");
        }

        internal static int WantedRealms()
        {
            return Program.Settings.GetValue<bool>("hasRealm") ? Math.Max(1, Program.Settings.GetValue<int>("realms", "2")) : 0;
        }

        internal void MoveTo(Nexus fresh)
        {
            lock (worldLock)
            {
                nexus = fresh;
                pads = null;
                var old = portals.ToArray();
                portals.Clear();
                foreach (var i in old)
                {
                    Position pos = GetRandPosition();
                    var portal = new Portal(manager, i.Value.ObjectType, null) { Size = i.Value.Size, WorldInstance = i.Key, Name = i.Value.Name };
                    var realm = i.Key as GameWorld;
                    if (realm != null) portal.MarkOpened(DateTimeOffset.FromUnixTimeSeconds(realm.OpenedAt).UtcDateTime);
                    portal.Move((int)pos.X + 0.5f, (int)pos.Y + 0.5f);
                    nexus.EnterWorld(portal);
                    portals.Add(i.Key, portal);
                }
            }
        }

        private List<Position> pads;
        private Position GetRandPosition()
        {
            if (pads == null)
            {
                pads = new List<Position>();
                for (int y = 0; y < nexus.Map.Height; y++)
                    for (int x = 0; x < nexus.Map.Width; x++)
                        if (nexus.Map[x, y].Region == TileRegion.Realm_Portals) pads.Add(new Position { X = x, Y = y });
                if (pads.Count == 0) { log.Error("The Nexus map has no Realm Portals region: realm portals go on its middle tile"); pads.Add(new Position { X = (float)(nexus.Map.Width / 2), Y = (float)(nexus.Map.Height / 2) }); }
            }
            var free = pads.Where(p => !portals.Values.Any(_ => (int)_.X == (int)p.X && (int)_.Y == (int)p.Y)).ToList();
            if (free.Count == 0) { log.Warn("Every Realm Portals tile holds a portal (" + pads.Count + " pads, " + portals.Count + " portals): one is shared"); free = pads; }
            return free[rand.Next(free.Count)];
        }

        public void WorldAdded(World world)
        {
            lock (worldLock)
            {
                Position pos = GetRandPosition();
                var portal = new Portal(manager, 0x0712, null)
                {
                    Size = 80,
                    WorldInstance = world,
                    Name = world.Name
                };
                var opened = DateTime.UtcNow;
                portal.MarkOpened(opened);
                var realm = world as GameWorld;
                if (realm != null) realm.OpenedAt = (int) new DateTimeOffset(opened).ToUnixTimeSeconds();
                portal.Move(pos.X + 0.5f, pos.Y + 0.5f);
                nexus.EnterWorld(portal);
                portals.Add(world, portal);
                log.InfoFormat("World {0}({1}) added.", world.Id, world.Name);
            }
        }

        public void WorldRemoved(World world)
        {
            lock (worldLock)
            {
                if (portals.ContainsKey(world))
                {
                    Portal portal = portals[world];
                    nexus.LeaveWorld(portal);
                    lock (RealmManager.realmNames)
                        if (RealmManager.IsRealmName(world.Name) && !RealmManager.realmNames.Contains(world.Name))
                            RealmManager.realmNames.Add(world.Name);
                    RealmManager.CurrentRealmNames.Remove(world.Name);
                    portals.Remove(world);
                    log.InfoFormat("World {0}({1}) removed.", world.Id, world.Name);
                }
                closing.Remove(world);
                if (world is GameWorld) KeepOpen();
            }
        }

        public void KeepOpen()
        {
            lock (worldLock)
            {
                int have = portals.Count + loading + closing.Count;
                for (int i = have; i < Wanted; i++)
                    Open(GameWorld.AutoName(1, true));
            }
        }

        internal void Open(GameWorld realm, World replacing = null)
        {
            lock (worldLock)
            {
                if (replacing != null) closing.Remove(replacing);
                loading++;
            }
            try
            {
                manager.AddWorldAsync(realm, built =>
                {
                    bool last;
                    lock (worldLock) last = --loading == 0;
                    if (built == null) log.Error("The realm " + realm.Name + " could not open");
                });
            }
            catch (Exception ex)
            {
                log.Error("The realm " + realm.Name + " could not open", ex);
                lock (worldLock) loading--;
            }
        }

        private static void CompactWhileEmpty()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            long before = GC.GetTotalMemory(false);
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            TickJitter.InducedGen2 = GC.CollectionCount(2) + 1;
            GC.Collect(2, GCCollectionMode.Forced, true, true);
            log.InfoFormat("Nobody online after the realms' build: compacted the heap from {0} to {1} MB in {2} ms.",
                before >> 20, GC.GetTotalMemory(false) >> 20, watch.ElapsedMilliseconds);
        }

        public void WorldClosed(World world)
        {
            lock (worldLock)
            {
                Portal portal;
                if (!portals.TryGetValue(world, out portal)) return;
                nexus.LeaveWorld(portal);
                portals.Remove(world);
                closing.Add(world);
                log.InfoFormat("World {0}({1}) closed.", world.Id, world.Name);
            }
        }

        public void WorldOpened(World world)
        {
            lock (worldLock)
            {
                Position pos = GetRandPosition();
                var portal = new Portal(manager, 0x71c, null)
                {
                    Size = 150,
                    WorldInstance = world,
                    Name = world.Name
                };
                portal.Move(pos.X, pos.Y);
                nexus.EnterWorld(portal);
                portals.Add(world, portal);
                log.InfoFormat("World {0}({1}) opened.", world.Id, world.Name);
            }
        }

        public World[] OpenRealms()
        {
            lock (worldLock) return portals.Keys.ToArray();
        }

        public World GetRandomRealm()
        {
            lock (worldLock)
            {
                World[] worlds = portals.Keys.ToArray();
                if (worlds.Length == 0)
                    return manager.Worlds[World.NEXUS_ID];
                return worlds[Environment.TickCount%worlds.Length];
            }
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
