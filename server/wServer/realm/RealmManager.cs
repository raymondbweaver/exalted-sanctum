using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using db;
using log4net;
using wServer.logic;
using wServer.networking;
using wServer.realm.commands;
using wServer.realm.entities;
using wServer.realm.worlds;
using System.Threading.Tasks;

namespace wServer.realm
{
    public struct RealmTime
    {
        public int thisTickCounts;
        public int thisTickTimes;
        public long tickCount;
        public long tickTimes;
    }

    public class TimeEventArgs : EventArgs
    {
        public TimeEventArgs(RealmTime time)
        {
            Time = time;
        }

        public RealmTime Time { get; private set; }
    }

    public enum PendingPriority
    {
        Emergent,
        Destruction,
        Networking,
        Normal,
        Creation,
    }

    public class RealmManager
    {
        public const int MAX_INREALM = 85;
        public static int MaxInRealm = MAX_INREALM;
        public const string RealmFull = "Realm is full";
        private static readonly ILog log = LogManager.GetLogger(typeof (RealmManager));

        public static readonly string[] AllRealmNames =
        {
            "Bat", "Beholder", "Blob", "Chimera", "Cube", "Cyclops", "Deathmage", "Demon", "Djinn",
            "Dragon", "Drake", "Flayer", "Gargoyle", "Ghost", "Giant", "Goblin", "Golem", "Gorgon",
            "Harpy", "Hobbit", "Hydra", "Imp", "Kraken", "Leviathan", "Lich", "Medusa", "Minotaur",
            "Mummy", "Ogre", "Orc", "Phoenix", "Pirate", "Reaper", "Satyr", "Scorpion", "Skeleton",
            "Slime", "Snake", "Spectre", "Spider", "Sprite", "Titan", "Unicorn", "Wyrm", "Hearth",
            "Squall", "Frontier", "Reverie", "Horizon", "Lumen", "Cronus", "Mesa", "Zephyr", "Meridian"
        };

        public static List<string> realmNames { get; } = new List<string>(AllRealmNames);

        public static bool IsRealmName(string name)
        {
            return name != null && Array.IndexOf(AllRealmNames, name) >= 0;
        }

        public static List<string> CurrentRealmNames = new List<string>();

        public ConcurrentDictionary<int, Client> Clients { get; } = new ConcurrentDictionary<int, Client>();

        public ConcurrentDictionary<int, World> Worlds { get; } = new ConcurrentDictionary<int, World>();
        private Thread logic;
        private Thread network;
        private Thread save;
        private int nextWorldId;

        public RealmManager(int maxClient, int tps)
        {
            MaxClient = maxClient;
            TPS = tps;
            Drain = new WorldDrain(this);
            Restart = new RestartCountdown(this);
        }

        public void SetWorldIdBase(int start) { nextWorldId = start; }

        public WorldDrain Drain { get; private set; }

        public RestartCountdown Restart { get; private set; }

        public int MaxClient { get; internal set; }
        public int TPS { get; private set; }

        public RealmPortalMonitor Monitor { get; private set; }
        public NetworkTicker Network { get; private set; }
        public LogicTicker Logic { get; private set; }
        public AutoSave Save { get; private set; }

        public XmlData GameData { get; private set; }
        public BehaviorDb Behaviors { get; private set; }

        public ChatManager Chat { get; private set; }
        public CommandManager Commands { get; private set; }
        public bool Terminating { get; private set; }

        public ConcurrentDictionary<int, int> TransferTimes { get; } = new ConcurrentDictionary<int, int>();

        public ConcurrentDictionary<int, int> Destinations { get; } = new ConcurrentDictionary<int, int>();

        public bool TryConnect(Client client)
        {
            if (Clients.TryAdd(client.Account.AccountId, client))
                return true;
            Client old;
            if (Clients.TryGetValue(client.Account.AccountId, out old) && old != client &&
                (old.IsReconnecting || old.Stage == ProtocalStage.Disconnected))
            {
                Clients[client.Account.AccountId] = client;
                return true;
            }
            return false;
        }

        public void Unregister(Client psr)
        {
            if (psr?.Account == null) return;
            ((System.Collections.Generic.ICollection<System.Collections.Generic.KeyValuePair<int, Client>>)Clients)
                .Remove(new System.Collections.Generic.KeyValuePair<int, Client>(psr.Account.AccountId, psr));
        }

        private readonly ConcurrentDictionary<int, DungeonModifiers> nextDungeonModifiers = new ConcurrentDictionary<int, DungeonModifiers>();

        public void SetNextDungeonModifiers(int accountId, DungeonModifiers mods)
        {
            DungeonModifiers old;
            if (mods == null) nextDungeonModifiers.TryRemove(accountId, out old);
            else nextDungeonModifiers[accountId] = mods;
        }

        internal DungeonModifiers PeekNextDungeonModifiers(int accountId)
        {
            DungeonModifiers mods;
            return nextDungeonModifiers.TryGetValue(accountId, out mods) ? mods : DungeonModifiers.None;
        }

        internal DungeonModifiers TakeNextDungeonModifiers(int accountId)
        {
            DungeonModifiers mods;
            return nextDungeonModifiers.TryRemove(accountId, out mods) ? mods : DungeonModifiers.None;
        }

        public World AddWorld(int id, World world)
        {
            if (world.Manager != null)
                throw new InvalidOperationException("World already added.");
            world.Id = id;
            OnWorldAdded(world);
            Worlds[id] = world;
            return world;
        }

        public World AddWorld(World world, int? id = null)
        {
            if (world.Manager != null)
                throw new InvalidOperationException("World already added.");
            world.Id = id == null ? Interlocked.Increment(ref nextWorldId) : (int)id;
            OnWorldAdded(world);
            Worlds[world.Id] = world;
            return world;
        }

        public void AddWorldAsync(World world, Action<World> ready)
        {
            if (world.Manager != null || world.Building)
                throw new InvalidOperationException("World already added.");
            world.Id = Interlocked.Increment(ref nextWorldId);
            world.Building = true;
            System.Threading.Tasks.Task.Factory.StartNew(() =>
            {
                long started = Environment.TickCount;
                bool built = false;
                try
                {
                    world.Manager = this;
                    built = true;
                }
                catch (Exception ex) { log.Error("World " + world.Id + " " + world.GetType().Name + " could not be built", ex); }
                int took = Environment.TickCount - (int)started;
                OnLogicThread(t =>
                {
                    world.Building = false;
                    if (built)
                    {
                        Worlds[world.Id] = world;
                        if (world is GameWorld) Monitor.WorldAdded(world);
                        log.InfoFormat("World {0}({1}) {2} added, built off the logic thread in {3} ms.", world.Id, world.Name, world.GetType().Name, took);
                    }
                    else world.Manager = null;
                    ready(built ? world : null);
                });
            }, System.Threading.Tasks.TaskCreationOptions.LongRunning);
        }

        private readonly object handOver = new object();
        private readonly List<Action<RealmTime>> beforeLogic = new List<Action<RealmTime>>();

        private void OnLogicThread(Action<RealmTime> work)
        {
            lock (handOver)
                if (Logic == null) { beforeLogic.Add(work); return; }
            Logic.AddPromptAction(work);
        }

        internal Nexus BuildNexus(byte[] wmap)
        {
            var nexus = new Nexus(wmap);
            nexus.Manager = this;
            return nexus;
        }

        internal void ReplaceNexus(Nexus fresh)
        {
            OnLogicThread(t =>
            {
                var old = (Nexus)Worlds[World.NEXUS_ID];
                old.Id = Interlocked.Increment(ref nextWorldId);
                Worlds[old.Id] = old;
                Worlds[World.NEXUS_ID] = fresh;
                Worlds[0] = fresh;
                Monitor.MoveTo(fresh);
                int carried = fresh.TakeGroundFrom(old);
                old.Retire();
                log.InfoFormat("The Nexus changed: {0} players to move from the old one, now world {1}; {2} bags and opened portals carried over",
                    old.Players.Count, old.Id, carried);
            });
        }

        public void CloseWorld(World world)
        {
            Monitor.WorldRemoved(world);
        }

        public bool RemoveWorld(World world)
        {
            if (world.Manager == null)
            {
                log.ErrorFormat("RealmManager tried to remove an uninitialized world!");
                return false;
            }
            if (!world.isDisposing)
                return false;
            World dummy;
            if (Worlds.TryRemove(world.Id, out dummy))
            {
                OnWorldRemoved(dummy);
                world?.Dispose();
            }
            return false;
        }

        public World GetWorld(int id)
        {
            World ret;
            if (!Worlds.TryGetValue(id, out ret)) return null;
            if (ret.Id == 0 || ret.Quarantined) return null;
            return ret;
        }

        public Player FindPlayer(string name)
        {
            if (name.Split(' ').Length > 1)
                name = name.Split(' ')[1];
            return (from i in Worlds
                where i.Key != 0
                from e in i.Value.Players
                where String.Equals(e.Value.Client.Account.Name, name, StringComparison.CurrentCultureIgnoreCase)
                select e.Value).FirstOrDefault();
        }

        private void OnWorldAdded(World world)
        {
            world.Manager = this;
            if (world is GameWorld)
                Monitor.WorldAdded(world);
            log.InfoFormat("World {0}({1}) {2} added.", world.Id, world.Name, world.GetType().Name);
        }

        private void OnWorldRemoved(World world)
        {
            world.Manager = null;
            if (world is GameWorld)
                Monitor.WorldRemoved(world);
            RepeatedErrors.Forget(world.Name + "(" + world.Id + ")|");
            log.InfoFormat("World {0}({1}) {2} removed.", world.Id, world.Name, world.GetType().Name);
        }

        public void Initialize()
        {
            log.Info("Initializing Realm Manager...");

            GameData = new XmlData();
            ObjectDesc.WinterNow = () => Season.WinterActive;
            Behaviors = new BehaviorDb(this);

            AddWorld(World.NEXUS_ID, Worlds[0] = new Nexus());
            Monitor = new RealmPortalMonitor(this);

            AddWorld(World.TUT_ID, new Tutorial(true));
            AddWorld(World.VAULT_ID, new Vault(true));
            AddWorld(World.PET_YARD_ID, new PetYard(true));
            AddWorld(World.DAILY_QUEST_ID, new DailyQuestRoom(true));
            AddWorld(World.TEST_ID, new Test());
            AddWorld(World.RAND_REALM, new RandomRealm());
            AddWorld(World.MARKET_ID, new Market());

            Monitor.KeepOpen();
               

            Chat = new ChatManager(this);
            Commands = new CommandManager(this);

            log.Info("Realm Manager initialized.");
        }

        public void Run()
        {
            log.Info("Starting Realm Manager...");

            Network = new NetworkTicker(this);
            lock (handOver)
            {
                Logic = new LogicTicker(this);
                foreach (var work in beforeLogic) Logic.AddPromptAction(work);
                beforeLogic.Clear();
            }
            Player.WatchGifts(this);
            Save = new AutoSave(this);
            network = new Thread(Network.TickLoop)
            {
                Name = "Network",
                CurrentCulture = CultureInfo.InvariantCulture
            };
            logic = new Thread(Logic.TickLoop)
            {
                Name = "Logic",
                CurrentCulture = CultureInfo.InvariantCulture
            };
            save = new Thread(Save.TickLoop)
            {
                Name = "Save",
                CurrentCulture = CultureInfo.InvariantCulture
            };
            logic.Start();
            network.Start();
            save.Start();
            LogicWatchdog.Start(this);

            log.Info("Realm Manager started.");
        }

        public int EndAllSessions(string reason)
        {
            var open = Clients.Values.ToArray();
            var accounts = open.Select(c => c.Account).Where(a => a != null).ToArray();
            foreach (var c in open) c.Disconnect(reason);
            if (!Client.WaitForSessions(10000))
            {
                log.WarnFormat("{0} sessions' last saves were not taken within 10 s; taking them now", Client.SessionsEnding);
                foreach (var c in open) c.EndSessionNow();
            }
            if (!DatabaseHandler.WaitForPending(15000)) log.Warn("Some saves were still pending after 15 s");
            try
            {
                using (var db = new Database(Program.Settings.GetValue("conn")))
                    foreach (var a in accounts) db.UnlockAccount(a);
            }
            catch (Exception e) { log.Error("Freeing the accounts failed; they are free 300 s after their last heartbeat", e); }
            return open.Length;
        }

        public void Stop()
        {
            log.Info("Stopping Realm Manager...");

            EndAllSessions("server stopping");
            Terminating = true;
            foreach (var thread in new[] { logic, save, network })
                if (!thread.Join(10000)) log.WarnFormat("The {0} thread did not stop within 10 s", thread.Name);
            GameData.Dispose();

            log.Info("Realm Manager stopped.");
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
