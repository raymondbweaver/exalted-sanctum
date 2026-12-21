using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Threading;
using db;
using Char = db.Char;
using log4net;
using log4net.Core;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking
{
    public enum ProtocalStage
    {
        Connected,
        Handshaked,
        Ready,
        Disconnected
    }

    public sealed class Client : IDisposable
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(Client));

        public const int LOCKED_LIST_ID = 0;
        public const int IGNORED_LIST_ID = 1;
        public static readonly string Copyright = "450d6aefthfasdt45z4asd78b8227atfh37xdff";
        public static readonly string _5c2_ = "bledixon.com";
        public static readonly string Version = "reborn x2.3.0";

        internal int targetWorld = -1;
        internal World targetInstance;

        internal World EntryWorld()
        {
            var seen = targetInstance as realm.worlds.Nexus;
            return seen != null && seen.Retired && seen.Manager != null ? seen : Manager.Worlds[targetWorld];
        }
        volatile bool reconnected;

        public bool IsReconnecting { get { return reconnected; } }

        private readonly Socket skt;
        private readonly System.IO.Stream ssl;
        private NetworkHandler handler;
        private DatabaseHandler DataHandler;
        internal DatabaseHandler DbQueue { get { return DataHandler; } }
        internal readonly EntryTiming Entry = new EntryTiming();
        public Char Character { get; internal set; }
        public Account Account { get; internal set; }
        internal bool CharacterReserved;
        internal bool AccountUnlockQueued;
        internal System.Net.IPAddress CountedAddress;

        internal bool SavesClosed { get { return disconnecting == 1 || Stage == ProtocalStage.Disconnected || AccountUnlockQueued; } }

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, int> releasesPending = new System.Collections.Concurrent.ConcurrentDictionary<int, int>();
        internal static bool ReleasePending(int accountId) { int n; return releasesPending.TryGetValue(accountId, out n) && n > 0; }
        public ProtocalStage Stage { get; internal set; }
        public Player Player { get; internal set; }
        public wRandom Random { get; internal set; }

        public uint ShotSeed;
        public int ShotsReceived;
        public int MapInfoMs;
        public int UpdatesAcked;
        public long EnemyShotsAcked;

        private static int nextConnId;
        public readonly int ConnId = Interlocked.Increment(ref nextConnId);
        public readonly string RemoteAddress;
        internal string LastFailure;
        private int disconnecting;
        private readonly object stageLock = new object();

        internal bool MarkCharacterReserved()
        {
            lock (stageLock)
            {
                CharacterReserved = true;
                return Stage != ProtocalStage.Disconnected;
            }
        }

        internal bool AdvanceStage(ProtocalStage next)
        {
            lock (stageLock)
            {
                if (Stage == ProtocalStage.Disconnected) return false;
                Stage = next;
                return true;
            }
        }
        private const int FailureCloseWaitMs = 2000;
        private volatile bool redirected;

        public Client(RealmManager manager, Socket skt, string remoteAddress = null, System.IO.Stream ssl = null)
        {
            this.skt = skt;
            this.ssl = ssl;
            Manager = manager;
            if (remoteAddress != null) RemoteAddress = remoteAddress;
            else try { RemoteAddress = skt.RemoteEndPoint?.ToString(); } catch (Exception) { RemoteAddress = "?"; }
        }

        public RealmManager Manager { get; private set; }

        public Socket Socket
        {
            get { return skt; }
        }

        public void BeginProcess()
        {
            handler = new NetworkHandler(this, skt, ssl);
            DataHandler = new DatabaseHandler(this);
            handler.BeginHandling();
        }

        public void SendPacket(Packet pkt, Action callback = null)
        {
            if (pkt is GotoPacket) GotoSent((GotoPacket)pkt);
            if (pkt is AOEPacket) Player?.AoeSent((AOEPacket)pkt);
            handler?.SendPacket(pkt, callback);
        }

        public void SendPackets(IEnumerable<Packet> pkts)
        {
            if (handler == null) return;
            var list = pkts as ICollection<Packet> ?? new List<Packet>(pkts);
            foreach (var p in list)
            {
                if (p is GotoPacket) GotoSent((GotoPacket)p);
                if (p is AOEPacket) Player?.AoeSent((AOEPacket)p);
            }
            handler.SendPackets(list);
        }

        private readonly Queue<bool> gotosSent = new Queue<bool>();
        private const int GotosKept = 256;

        private void GotoSent(GotoPacket g)
        {
            var player = Player;
            lock (gotosSent)
            {
                if (gotosSent.Count >= GotosKept) gotosSent.Dequeue();
                gotosSent.Enqueue(player != null && g.ObjectId == player.Id);
            }
        }

        [Flags] internal enum DbRequest { Credits = 1, Name = 2 }
        private int dbRequests;

        internal bool BeginDbRequest(DbRequest kind)
        {
            int was, now;
            do { was = Volatile.Read(ref dbRequests); if ((was & (int)kind) != 0) return false; now = was | (int)kind; }
            while (Interlocked.CompareExchange(ref dbRequests, now, was) != was);
            return true;
        }

        internal void EndDbRequest(DbRequest kind)
        {
            int was;
            do was = Volatile.Read(ref dbRequests); while (Interlocked.CompareExchange(ref dbRequests, was & ~(int)kind, was) != was);
        }

        internal bool TakeGotoAck()
        {
            lock (gotosSent) return gotosSent.Count > 0 && gotosSent.Dequeue();
        }

        public bool SendIdle
        {
            get { return handler != null && handler.SendIdle; }
        }

        public void AddDatabaseOpperation(Action<Database> data, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            DataHandler?.Run(data, file, line);
        }

        public void QueueDatabaseOperation(Action<Database> data, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            DataHandler?.Enqueue(data, file, line);
        }

        public void QueueDatabaseWrite(Action<Database> data, Action<Exception> done, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            DataHandler?.Enqueue(data, file, line, done);
        }

        public void DatabaseThen<T>(Func<Database, T> work, Action<T, Exception> apply, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            if (DataHandler == null) return;
            T result = default(T);
            DataHandler.Enqueue(db => result = work(db), file, line, error =>
            {
                if (error != null)
                    log.Warn("Database work from " + System.IO.Path.GetFileName(file) + ":" + line + " for " + Describe() + " failed", error);
                Manager.Logic.AddPendingAction(t => apply(error == null ? result : default(T), error));
            });
        }

        internal object InstanceData;

        internal PlayerPreload Preload;

        internal T ReadNow<T>(Func<Database, T> read, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            throw new InvalidOperationException("no preloaded data for " + System.IO.Path.GetFileName(file) + ":" + line + "; refused instead of waiting for the database");
        }

        public void QueueAfterDatabaseWork(Action action)
        {
            if (DataHandler != null) DataHandler.EnqueuePlain(action);
            else action();
        }

        public bool IsReady()
        {
            if (Stage == ProtocalStage.Disconnected)
                return false;
            if (Stage == ProtocalStage.Ready &&
                (Player == null || Player != null && Player.Owner == null))
                return false;
            return true;
        }

        public string Describe()
        {
            var acc = Account;
            var chr = Character;
            var world = Player?.Owner;
            var s = "conn " + ConnId + " " + RemoteAddress;
            if (acc != null) s += " acc " + acc.AccountId + " '" + acc.Name + "'";
            if (chr != null) s += " char " + chr.CharacterId;
            if (world != null) s += " in " + world.Name + "(" + world.Id + ")";
            return s;
        }

        public override string ToString() { return Describe(); }

        private bool loginWaiting;
        private Queue<Packet> heldPackets;
        private int heldBytes;
        public const int MaxHeldPackets = 256, MaxHeldBytes = 256 * 1024;

        internal void LoginThen<T>(Func<Database, T> work, Action<T, Exception> then, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            loginWaiting = true;
            T result = default(T);
            DataHandler.Enqueue(db => result = work(db), file, line, error =>
            {
                if (error != null)
                {
                    result = default(T);
                    log.Warn("Login database work from " + System.IO.Path.GetFileName(file) + ":" + line + " for " + Describe() + " failed", error);
                }
                Manager.Network.AddPendingAction(() =>
                {
                    loginWaiting = false;
                    if (Stage == ProtocalStage.Disconnected) return;
                    try { then(result, error); }
                    catch (Exception e)
                    {
                        log.Error("Error handling the login of " + Describe(), e);
                        Disconnect("error handling login: " + e.GetType().Name);
                        return;
                    }
                    ReleaseHeldPackets();
                });
            });
        }

        internal void LoginAgainAfter(int ms, Action again)
        {
            loginWaiting = true;
            System.Threading.Tasks.Task.Delay(ms).ContinueWith(_ => Manager.Network.AddPendingAction(() =>
            {
                loginWaiting = false;
                if (Stage == ProtocalStage.Disconnected) return;
                try { again(); }
                catch (Exception e)
                {
                    log.Error("Error handling the login of " + Describe(), e);
                    Disconnect("error handling login: " + e.GetType().Name);
                    return;
                }
                ReleaseHeldPackets();
            }));
        }

        private void ReleaseHeldPackets()
        {
            while (!loginWaiting && heldPackets != null && heldPackets.Count > 0 && Stage != ProtocalStage.Disconnected)
            {
                var next = heldPackets.Dequeue();
                heldBytes -= next.WireBytes;
                ProcessPacket(next);
            }
        }

        internal void EnterWorldThenReady(World target)
        {
            loginWaiting = true;
            Manager.Logic.AddPromptAction(t =>
            {
                World now;
                if (Manager.Worlds.TryGetValue(target.Id, out now) && now == target) EnterNow(target, true);
                else target.Timers.Add(new WorldTimer(0, (w, tt) => EnterNow(target, false)));
            });
        }

        private void EnterNow(World target, bool firstUpdate)
        {
            Entry.TimerRan();
            if (Stage != ProtocalStage.Disconnected && Preload == null)
            {
                LastFailure = "Failed to load character.";
                SendPacket(new svrPackets.FailurePacket { Message = LastFailure });
                Disconnect("entering refused: the character's account data was not preloaded");
            }
            else
            {
                lock (stageLock)
                {
                    if (Stage != ProtocalStage.Disconnected)
                    {
                        int id = target.EnterWorld(Player = new Player(this));
                        Entry.Entered();
                        SendPacket(new CreateSuccessPacket { CharacterID = Character.CharacterId, ObjectID = id });
                        SendPacket(new MissionProgressPacket { Text = "pool/#" });
                        SendPacket(wServer.realm.DungeonEventBoard.Packet());
                        if (Stage != ProtocalStage.Disconnected) Stage = ProtocalStage.Ready;
                    }
                }
                var p = Player;
                if (firstUpdate && p != null && p.Owner == target && Stage == ProtocalStage.Ready) p.SendUpdate(false);
            }
            Manager.Network.AddPendingAction(() =>
            {
                loginWaiting = false;
                ReleaseHeldPackets();
            });
        }

        internal static bool WhileBothOpen(Client a, Client b, Action change)
        {
            Client first = a.ConnId < b.ConnId ? a : b, second = first == a ? b : a;
            lock (first.stageLock)
                lock (second.stageLock)
                {
                    if (a.SavesClosed || b.SavesClosed) return false;
                    change();
                    return true;
                }
        }

        private int afterReconnect;
        private void DropAfterReconnect(PacketID id)
        {
            if (++afterReconnect == 200) Disconnect("sent 200 packets after its world change (last " + id + ")");
        }

        internal void ProcessPacket(Packet pkt)
        {
            if (loginWaiting)
            {
                if (Stage == ProtocalStage.Disconnected) return;
                if (heldPackets == null) heldPackets = new Queue<Packet>();
                if (heldPackets.Count >= MaxHeldPackets || heldBytes + pkt.WireBytes > MaxHeldBytes)
                {
                    Disconnect("sent " + (heldPackets.Count + 1) + " packets, " + (heldBytes + pkt.WireBytes) + " bytes while its login step waited (bound " +
                        MaxHeldPackets + " packets, " + MaxHeldBytes + " bytes; the last was " + pkt.ID + ")");
                    heldPackets.Clear();
                    heldBytes = 0;
                    return;
                }
                heldPackets.Enqueue(pkt);
                heldBytes += pkt.WireBytes;
                return;
            }
            try
            {
                if (log.Logger.IsEnabledFor(Level.Verbose))
                    log.Logger.Log(typeof(Client), Level.Verbose, $"Handling packet '{pkt.ID}' from {Describe()}", null);
                if (pkt.ID == PacketID.Packet) return;
                if (reconnected) { DropAfterReconnect(pkt.ID); return; }
                IPacketHandler handler;
                if (!PacketHandlers.Handlers.TryGetValue(pkt.ID, out handler))
                    RepeatedErrors.Error(log, "unhandled packet " + pkt.ID, "Unhandled packet " + pkt.ID + " from " + Describe(), null);
                else
                    handler.Handle(this, (ClientPacket)pkt);
            }
            catch (Exception e)
            {
                log.Error("Error handling packet " + pkt.ID + " from " + Describe(), e);
                Disconnect("error handling packet " + pkt.ID + ": " + e.GetType().Name);
            }
        }

        public void Disconnect(string reason = null, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            if (Interlocked.Exchange(ref disconnecting, 1) == 1) return;
            TransportLimits.ReleaseAddress(CountedAddress);
            try
            {
                lock (stageLock)
                {
                    if (Stage == ProtocalStage.Disconnected) return;
                    log.InfoFormat("Disconnect {0} [{1}]: {2}{3}", Describe(), Stage,
                        reason ?? "server closed it at " + System.IO.Path.GetFileName(file) + ":" + line,
                        LastFailure == null ? "" : " (sent failure '" + LastFailure + "')");
                    Save(true);
                    Stage = ProtocalStage.Disconnected;
                }
                if (Account != null)
                    DisconnectFromRealm();

                if ((LastFailure != null || redirected) && handler != null)
                    handler.CloseAfterSends(FailureCloseWaitMs);
                else if (handler != null && handler.IsWebSocket)
                    handler.CloseAfterSends(FailureCloseWaitMs, System.Net.WebSockets.WebSocketCloseStatus.PolicyViolation, reason ?? "closed by the server");
                else
                    Socket.Close();
                handler?.Dispose();

            }
            catch (Exception e)
            {
                log.Error("Disconnect failed for conn " + ConnId, e);
            }
        }

        public void Save(bool releaseAccount = false)
        {
            if (!releaseAccount && (Stage == ProtocalStage.Disconnected || disconnecting == 1)) return;
            if (!releaseAccount && AccountUnlockQueued) return;
            if (releaseAccount && AccountUnlockQueued) return;
            try
            {
                if (Player != null)
                    Player.SaveToCharacter();
                var acc = Account;
                var snapshot = Character == null ? null : Character.Snapshot();
                bool save = Player != null && snapshot != null && Player.Owner != null && acc != null;
                bool unlock = releaseAccount && (Player != null || CharacterReserved) && acc != null;
                if (unlock) AccountUnlockQueued = true;
                if (!save && !unlock) return;
                if (save && log.IsDebugEnabled) log.Debug("Save queued for " + Describe());
                Action<Exception> done = error =>
                {
                    if (error != null) SaveFailed(error, save, unlock);
                    else if (save) saveFailed = false;
                };
                if (save && !unlock)
                {
                    DataHandler?.EnqueueFoldable(snapshot, (db, fold) => db.SaveCharacter(acc, (Char)fold.Take()), "Client.cs Save", 0, done);
                    return;
                }
                var queue = DataHandler;
                if (queue == null) return;
                if (unlock) releasesPending.AddOrUpdate(acc.AccountId, 1, (k, n) => n + 1);
                queue.Enqueue(db =>
                {
                    if (save) db.SaveCharacter(acc, snapshot);
                    if (unlock) db.UnlockAccount(acc);
                }, "Client.cs Save", 0, error =>
                {
                    if (unlock) releasesPending.AddOrUpdate(acc.AccountId, 0, (k, n) => n - 1);
                    done(error);
                });
            }
            catch (Exception e)
            {
                log.Error("Save failed for " + Describe(), e);
            }
        }

        internal void SaveWithPet(PetRecord pet)
        {
            if (SavesClosed) return;
            if (Player == null || Player.Owner == null || Character == null || Account == null)
            {
                QueueDatabaseOperation(db => db.SavePet(pet));
                return;
            }
            Player.SaveToCharacter();
            var acc = Account;
            var snapshot = Character.Snapshot();
            DataHandler?.Enqueue(db => db.SaveCharacterAndPet(acc, snapshot, pet), "Client.cs SaveWithPet", 0,
                error => { if (error != null) SaveFailed(error, true, false); else saveFailed = false; });
        }

        private volatile bool saveFailed;

        private void SaveFailed(Exception error, bool save, bool unlock)
        {
            saveFailed = true;
            bool uncertain = error is UncertainWriteException;
            log.ErrorFormat("Save failed for {0}: {1}{2}{3}", Describe(),
                !save ? "the account unlock failed" : uncertain ? "it may or may not have been written (the COMMIT failed)" : "nothing was written",
                unlock ? "; the account stays locked until 300 s after its last heartbeat" : "",
                " (" + error.GetType().Name + ": " + error.Message + ")");
            if (!save) return;
            Manager.Logic.AddPendingAction(t => Player?.SendError(unlock
                ? "Your character could not be saved. Log in again in a few minutes; your last saved progress is kept."
                : "Your character could not be saved just now. Keep playing; it is saved again shortly."));
        }

        private void DisconnectFromRealm()
        {
            Manager.Logic.AddPendingAction(t =>
            {
                if (reconnected)
                    return;
                if (Player != null)
                {
                    if (Player.Party != null)
                    {
                        Player.Party.Leave(Player);
                    }
                    Player.SaveToCharacter();
                }
                Manager.Disconnect(this);
            }, PendingPriority.Destruction);
        }

        public void Reconnect(ReconnectPacket pkt, [CallerFilePath] string file = "", [CallerMemberName] string member = "")
        {
            int handoff = Manager.Drain.HandoffPort;
            if (handoff > 0 && pkt.GameId < 0) pkt.Port = handoff;
            bool crossing = pkt.Port > 0 && pkt.Port != Program.Port;
            log.InfoFormat("Reconnect {0} -> {1}({2}){5}, sent by {3}.{4}", Describe(), pkt.Name, pkt.GameId,
                System.IO.Path.GetFileNameWithoutExtension(file), member, crossing ? " on the partner slot, port " + pkt.Port : "");
            Player?.ApplyConditionEffect(new ConditionEffect
            {
                DurationMS = -1,
                Effect = ConditionEffectIndex.Invincible
            });
            Manager.Logic.AddPromptAction(t =>
            {
                reconnected = true;
                if (Player != null)
                {
                    if (Player.Party != null && Player.Party.Leader != Player)
                        Player.Party.Members.Remove(Player);
                    Player.SaveToCharacter();
                    (Player.Owner as realm.worlds.Vault)?.SaveChangedRows(this);
                }
                Save(true);
                var acc = Account;
                Manager.Unregister(this);
                QueueAfterDatabaseWork(() =>
                {
                    if (saveFailed)
                    {
                        LastFailure = "Your character could not be saved. Log in again in a few minutes.";
                        SendPacket(new svrPackets.FailurePacket { Message = LastFailure });
                        Disconnect("world change to " + pkt.Name + " stopped: the character save failed");
                        return;
                    }
                    if (acc != null && !crossing)
                    {
                        Manager.TransferTimes[acc.AccountId] = Environment.TickCount;
                        Manager.Destinations[acc.AccountId] = pkt.GameId;
                    }
                    SendPacket(pkt);
                });
            });
        }

        public void Redirect(ReconnectPacket pkt, string why)
        {
            redirected = true;
            SendPacket(pkt);
            Disconnect(why);
        }

        public void Dispose()
        {
            if (Stage != ProtocalStage.Disconnected) return;
            handler?.Dispose();
            Account = null;
            Character = null;
            handler = null;
            Player?.Dispose();
            Player = null;
        }

        public void InvalidWorld(HelloPacket packet)
        {
            World world = Manager.GetWorld(packet.GameId);
            if (world == null)
            {
                Disconnect("no world " + packet.GameId);
                return;
            }
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
