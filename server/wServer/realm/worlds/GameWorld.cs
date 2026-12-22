using System;
using log4net;
using wServer.realm.entities;
using wServer.realm.setpieces;

namespace wServer.realm.worlds
{
    internal class GameWorld : World
    {
        public override bool TakesModifiers { get { return false; } }
        internal override bool EventBossesOnMinimap { get { return true; } }
        protected override bool NeverDisposed { get { return true; } }

        private static readonly ILog log = LogManager.GetLogger(typeof (GameWorld));

        private readonly int mapId;
        private readonly bool oryxPresent;

        public GameWorld(int mapId, string name, bool oryxPresent)
        {
            Name = name;
            Background = 0;
            Difficulty = 0;
            SetMusic("Overworld");
            this.oryxPresent = oryxPresent;
            this.mapId = mapId;
            SightRadius = ExtendedSightRadius;
            RescanOnMapChange = true;
            SetRemovalMS(18 * 60 * 60 * 1000);
        }

        public Oryx Overseer { get; private set; }

        public int OpenedAt;

        public static GameWorld AutoName(int mapId, bool oryxPresent)
        {
            string name;
            lock (RealmManager.realmNames)
            {
                if (RealmManager.realmNames.Count == 0)
                    name = RealmManager.AllRealmNames[wServer.logic.Behavior.Random.Next(RealmManager.AllRealmNames.Length)] + " II";
                else
                {
                    name = RealmManager.realmNames[wServer.logic.Behavior.Random.Next(RealmManager.realmNames.Count)];
                    RealmManager.realmNames.Remove(name);
                }
            }
            return new GameWorld(mapId, name, oryxPresent);
        }

        protected override void Init()
        {
            string realmMap = RealmMap.Configured;
            if (realmMap != null)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                log.InfoFormat("Initializing Game World {0}({1}) from {2}...", Id, Name, realmMap);
                MapName = realmMap;
                base.FromWorldMap(RealmMap.Open(Manager, realmMap));
                RealmMap.SetTerrain(this);
                Winter = Season.WinterActive && RealmMap.HasWinter;
                if (Winter) RealmMap.LayWinter(this);
                RealmSetpieces.KeepBareMap(this, realmMap);
                RealmMap.Strew(this);
                log.InfoFormat("Realm map {0} loaded in {1} ms", realmMap, watch.ElapsedMilliseconds);
            }
            else
            {
                log.InfoFormat("Initializing Game World {0}({1}) from map {2}...", Id, Name, mapId);
                base.FromWorldMap(
                    typeof (RealmManager).Assembly.GetManifestResourceStream("wServer.realm.worlds.world" + mapId + ".wmap"));
                SetPieces.ApplySetPieces(this);
            }
            if (oryxPresent)
            {
                if (realmMap != null) RealmSetpieces.Lay(this, realmMap);
                Overseer = new Oryx(this);
                if (realmMap != null)
                {
                    RealmSetpieces.Start(this, realmMap);
                    RealmBeacons.Start(this);
                    RealmSetpieces.CheckBeaconAreas(this);
                }
            }
            else
                Overseer = null;
            log.Info("Game World initalized.");
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Overseer != null && Manager != null)
                Overseer.Tick(time);
        }
        

        public bool Winter { get; private set; }

        public bool Closed { get { return Overseer != null && Overseer.ClosingStarted; } }

        public bool Full { get { return Players.Count >= RealmManager.MaxInRealm; } }

        public GameWorld Successor { get; private set; }

        public void Reset()
        {
            var next = new GameWorld(mapId, Name, oryxPresent);
            Successor = next;
            Manager.Monitor.Open(next, this);
            Timers.Add(new WorldTimer(1000, RemoveWhenEmpty));
        }

        private int emptyWaits;
        private void RemoveWhenEmpty(World w, RealmTime t)
        {
            if (Players.Count > 0 && ++emptyWaits < 30) { Timers.Add(new WorldTimer(1000, RemoveWhenEmpty)); return; }
            foreach (var p in Players.Values) p.Client?.Disconnect("its realm was closed and removed");
            log.InfoFormat("Closed realm {0}({1}) removed", Id, Name);
            isDisposing = true;
            Manager.RemoveWorld(this);
        }

        public static World Live(World w, RealmManager manager)
        {
            var realm = w as GameWorld;
            if (realm == null) return w != null && w.Manager != null ? w : manager.GetWorld(NEXUS_ID);
            while (realm.Closed && realm.Successor != null) realm = realm.Successor;
            return !realm.Closed && realm.Manager != null ? realm : manager.Monitor.GetRandomRealm();
        }

        public void EnemyKilled(Enemy enemy, Player killer)
        {
            if (Overseer != null)
                Overseer.OnEnemyKilled(enemy, killer);
        }

        public override void SpawnEntity(Entity entity)
        {
            float x, y;
            if (entity is Player && RealmPlatforms != null && RealmBeacons.EntryPoint(this, out x, out y))
                entity.Move(x, y);
            else
                base.SpawnEntity(entity);
        }

        public override int EnterWorld(Entity entity)
        {
            int ret = base.EnterWorld(entity);
            if (entity is Player)
                Overseer.OnPlayerEntered(entity as Player);
            return ret;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
