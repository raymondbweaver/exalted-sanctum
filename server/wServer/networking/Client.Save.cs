using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using db;
using Char = db.Char;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking
{
    public sealed partial class Client
    {
        [ThreadStatic] private static Client handling;
        internal static Client Handling { get { return handling; } }

        private bool releaseAtEnd;
        private volatile bool sessionEnded;
        private int endClaimed;
        internal bool SessionEnded { get { return sessionEnded; } }

        private static int sessionsEnding;
        internal static int SessionsEnding { get { return Volatile.Read(ref sessionsEnding); } }

        internal bool SavesClosed { get { return AccountUnlockQueued || sessionEnded; } }

        internal bool Leaving { get { return disconnecting == 1 || reconnected || SavesClosed; } }

        internal volatile bool LockLost;

        private sealed class SaveState
        {
            public Client Of;
            public Account Account;
            public Char Character;
            public long Version;
            public KeyValuePair<string, OwedWrite>[] Owed;
        }

        private sealed class OwedWrite { public Action<Database> Work; public bool Written; }

        private readonly Dictionary<string, OwedWrite> owed = new Dictionary<string, OwedWrite>();
        private long saveVersion;
        private readonly object writeGate = new object();
        private long writtenVersion;
        private int saveSoon;

        internal void SaveWith(string name, Action<Database> work)
        {
            if (SavesClosed) return;
            Owe(name, work);
            if (Interlocked.Exchange(ref saveSoon, 1) == 1) return;
            Manager.Logic.AddPendingAction(t => { Interlocked.Exchange(ref saveSoon, 0); Save(); });
        }

        internal void Owe(string name, Action<Database> work)
        {
            lock (owed) owed[name] = new OwedWrite { Work = work };
        }

        private SaveState TakeState()
        {
            var acc = Account;
            var p = Player;
            if (acc == null || p == null || LockLost) return null;
            Char snapshot = null;
            if (p.Owner != null && Character != null && !Character.Dead)
            {
                (p.Owner as realm.worlds.Vault)?.OweChangedRows(this);
                p.SaveToCharacter();
                snapshot = Character.Snapshot();
            }
            KeyValuePair<string, OwedWrite>[] with;
            lock (owed) with = owed.ToArray();
            if (snapshot == null && with.Length == 0) return null;
            return new SaveState { Of = this, Account = acc, Character = snapshot, Version = NextVersion(), Owed = with };
        }

        internal long NextVersion() { return Interlocked.Increment(ref saveVersion); }
        internal void WroteVersion(long version) { lock (writeGate) if (version > writtenVersion) writtenVersion = version; }

        private sealed class Trade { public SaveState A, B; }
        private readonly List<Trade> trades = new List<Trade>();

        internal void WriteTrades(Database db)
        {
            SaveState mine = null;
            lock (trades)
                foreach (var t in trades) mine = t.A.Of == this ? t.A : t.B;
            if (mine != null) Write(db, mine);
        }

        private static SaveState[] WithTrades(IEnumerable<SaveState> first)
        {
            var need = new Dictionary<Client, SaveState>();
            var next = new Queue<SaveState>(first);
            while (next.Count > 0)
            {
                var s = next.Dequeue();
                SaveState had;
                if (need.TryGetValue(s.Of, out had) && had.Version >= s.Version) continue;
                need[s.Of] = s;
                lock (s.Of.trades)
                    foreach (var t in s.Of.trades)
                    {
                        var mine = t.A.Of == s.Of ? t.A : t.B;
                        if (mine.Version <= s.Version && mine.Version > Interlocked.Read(ref s.Of.writtenVersion)) next.Enqueue(mine == t.A ? t.B : t.A);
                    }
            }
            return need.Values.OrderBy(s => s.Of.ConnId).ToArray();
        }

        private static void Write(Database db, params SaveState[] first)
        {
            var states = WithTrades(first);
            int held = 0;
            try
            {
                for (; held < states.Length; held++) Monitor.Enter(states[held].Of.writeGate);
                WriteHeld(db, states);
            }
            catch (AccountHeldException)
            {
                foreach (var s in states) s.Of.LoseLock();
                throw;
            }
            finally
            {
                while (held > 0) Monitor.Exit(states[--held].Of.writeGate);
            }
        }

        private void LoseLock()
        {
            LockLost = true;
            Manager.Logic.AddPendingAction(t => Disconnect("account lock is held by another server"));
        }

        private static void WriteHeld(Database db, SaveState[] states)
        {
            var due = states.Where(s => s.Version > s.Of.writtenVersion).ToArray();
            if (due.Length == 0) return;
            if (due.Any(s => s.Of.LockLost)) throw new AccountHeldException();
            db.SaveTogether(due.Select(s => new KeyValuePair<Account, Char>(s.Account, s.Character)).ToArray(),
                due.SelectMany(s => s.Owed).Where(o => !o.Value.Written).Select(o => o.Value.Work).ToArray());
            foreach (var s in due)
            {
                Interlocked.Exchange(ref s.Of.writtenVersion, s.Version);
                lock (s.Of.trades) s.Of.trades.RemoveAll(t => (t.A.Of == s.Of ? t.A : t.B).Version <= s.Version);
                lock (s.Of.owed)
                    foreach (var o in s.Owed)
                    {
                        o.Value.Written = true;
                        OwedWrite now;
                        if (s.Of.owed.TryGetValue(o.Key, out now) && now == o.Value) s.Of.owed.Remove(o.Key);
                    }
            }
        }

        private bool saveWaits;

        public void Save()
        {
            if (Stage == ProtocalStage.Disconnected || disconnecting == 1 || SavesClosed) return;
            var p = Player;
            if (p != null && p.AwaitingDatabase)
            {
                if (saveWaits) return;
                saveWaits = true;
                p.WhenSettled(() => { saveWaits = false; Save(); });
                return;
            }
            try
            {
                var state = TakeState();
                if (state == null) return;
                if (log.IsDebugEnabled) log.Debug("Save queued for " + Describe());
                DataHandler?.EnqueueFoldable(state, (db, fold) => Write(db, (SaveState)fold.Take()), "Client.cs Save", 0, error =>
                {
                    if (error == null) saveFailed = false;
                    else SaveFailed(error, true, false);
                });
            }
            catch (Exception e)
            {
                log.Error("Save failed for " + Describe(), e);
            }
        }

        private void LastSave(bool unlock)
        {
            if (AccountUnlockQueued) return;
            var acc = Account;
            var state = TakeState();
            AccountUnlockQueued = true;
            var queue = DataHandler;
            if (queue == null || acc == null || (state == null && !unlock)) { ReleaseWritten(); return; }
            if (unlock) CountRelease();
            queue.Enqueue(db =>
            {
                if (state != null) Write(db, state);
                if (unlock) db.UnlockAccount(acc);
            }, "Client.cs Save", 0, error =>
            {
                ReleaseWritten();
                if (error != null) SaveFailed(error, state != null, unlock);
                else saveFailed = false;
            });
        }

        private int releaseCounted;
        private int releaseAccount;
        private void CountRelease()
        {
            var acc = Account;
            if (acc == null || Interlocked.CompareExchange(ref releaseCounted, 1, 0) != 0) return;
            releaseAccount = acc.AccountId;
            releasesPending.AddOrUpdate(releaseAccount, 1, (k, n) => n + 1);
        }
        private void ReleaseWritten()
        {
            if (Interlocked.CompareExchange(ref releaseCounted, 2, 1) == 1) releasesPending.AddOrUpdate(releaseAccount, 0, (k, n) => n - 1);
        }

        internal void SaveWithPet(PetRecord pet)
        {
            if (SavesClosed) return;
            if (Player == null || Player.Owner == null || Character == null || Account == null)
            {
                QueueDatabaseOperation(db => db.SavePet(pet));
                return;
            }
            Owe("pet " + pet.Id, db => db.SavePet(pet));
            Save();
        }

        internal static void SaveTogether(Client a, Client b)
        {
            var sa = a.TakeState();
            var sb = b.TakeState();
            if (sa == null || sb == null) { a.Save(); b.Save(); return; }
            var trade = new Trade { A = sa, B = sb };
            lock (a.trades) a.trades.Add(trade);
            lock (b.trades) b.trades.Add(trade);
            QueueTogether(sa, sb, 0);
        }

        private const int TogetherTries = 5;
        private static void QueueTogether(SaveState a, SaveState b, int tries)
        {
            a.Of.DataHandler?.Enqueue(db => Write(db, a, b), "Client.cs SaveTogether", 0, error =>
            {
                if (error == null) return;
                if (error is AccountHeldException)
                {
                    log.WarnFormat("The trade of {0} and {1} was not written: another server holds one of the accounts. Both sessions end unsaved", a.Of.Describe(), b.Of.Describe());
                    return;
                }
                log.ErrorFormat("Save failed for {0} and {1} together, try {2} of {3}: neither was written ({4}: {5})", a.Of.Describe(), b.Of.Describe(),
                    tries + 1, TogetherTries, error.GetType().Name, error.Message);
                if (tries + 1 < TogetherTries)
                    System.Threading.Tasks.Task.Delay(500 * (tries + 1)).ContinueWith(_ => QueueTogether(a, b, tries + 1));
            });
        }

        private volatile bool saveFailed;
        private int retrying;

        private void SaveFailed(Exception error, bool save, bool unlock)
        {
            saveFailed = true;
            if (error is AccountHeldException)
            {
                log.WarnFormat("Not saved: another server took the account of {0}. This session is the older one and ends", Describe());
                return;
            }
            bool uncertain = error is UncertainWriteException;
            log.ErrorFormat("Save failed for {0}: {1}{2}{3}", Describe(),
                !save ? "the account unlock failed" : uncertain ? "it may or may not have been written (the COMMIT failed)" : "nothing was written",
                unlock ? "; the account stays locked until 300 s after its last heartbeat" : "",
                " (" + error.GetType().Name + ": " + error.Message + ")");
            if (!save) return;
            Manager.Logic.AddPendingAction(t => Player?.SendError(unlock
                ? "Your character could not be saved. Log in again in a few minutes; your last saved progress is kept."
                : "Your character could not be saved just now. Keep playing; it is saved again shortly."));
            if (unlock || Interlocked.Exchange(ref retrying, 1) == 1) return;
            System.Threading.Tasks.Task.Delay(2000).ContinueWith(_ => Manager.Logic.AddPendingAction(t => { Interlocked.Exchange(ref retrying, 0); Save(); }));
        }

        private int workQueued;
        private List<Action> whenQuiet;
        private long workSeq;
        private HashSet<long> ranEarly;
        internal long WorkQueued() { Interlocked.Increment(ref workQueued); return Interlocked.Increment(ref workSeq); }

        internal bool RunsEarly(long seq) { return (ranEarly ?? (ranEarly = new HashSet<long>())).Add(seq); }
        internal bool RanEarly(long seq) { return ranEarly != null && ranEarly.Remove(seq); }

        internal void WorkDone()
        {
            if (Interlocked.Decrement(ref workQueued) > 0 || whenQuiet == null) return;
            var next = whenQuiet;
            whenQuiet = null;
            foreach (var a in next)
                try { a(); }
                catch (Exception e) { log.Error("Ending the session of " + Describe() + " failed", e); }
        }

        private bool WaitsForWork(Action again)
        {
            if (Volatile.Read(ref workQueued) > 0) Manager.Logic.RunQueuedOf(this);
            if (Volatile.Read(ref workQueued) > 0)
            {
                if (whenQuiet == null) whenQuiet = new List<Action>();
                whenQuiet.Add(again);
                return true;
            }
            var p = Player;
            if (p == null || !p.AwaitingDatabase) return false;
            p.WhenSettled(again);
            return true;
        }

        private void QueueEndSession()
        {
            var h = handling;
            handling = null;
            try { Manager.Logic.AddPromptAction(t => EndSession()); }
            finally { handling = h; }
        }

        private void EndSession()
        {
            if (!WaitsForWork(EndSession)) EndSessionNow();
        }

        internal void EndSessionNow()
        {
            if (Interlocked.Exchange(ref endClaimed, 1) == 1) return;
            try
            {
                if (!reconnected && Player != null && Player.Party != null) Player.Party.Leave(Player);
            }
            catch (Exception e) { log.Error("Leaving the party failed for " + Describe(), e); }
            try
            {
                LastSave(releaseAtEnd);
                if (!reconnected) Manager.Unregister(this);
            }
            catch (Exception e) { log.Error("The last save failed for " + Describe(), e); ReleaseWritten(); }
            finally
            {
                sessionEnded = true;
                Interlocked.Decrement(ref sessionsEnding);
            }
        }

        internal static bool WaitForSessions(int ms)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            while (SessionsEnding > 0 && watch.ElapsedMilliseconds < ms) Thread.Sleep(10);
            return SessionsEnding <= 0;
        }

        private void WorldGone()
        {
            log.WarnFormat("{0}: the world {1} is gone since its Hello; sent to the Nexus", Describe(), targetWorld);
            Reconnect(new ReconnectPacket { Host = "", Port = Program.Port, GameId = World.NEXUS_ID, Name = "Nexus", Key = Empty<byte>.Array });
            Manager.Network.AddPendingAction(() =>
            {
                loginWaiting = false;
                ReleaseHeldPackets();
            });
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
                if (disconnecting == 1) return;
                reconnected = true;
                Interlocked.Increment(ref sessionsEnding);
                HandOver(pkt, crossing);
            });
        }

        private void HandOver(ReconnectPacket pkt, bool crossing)
        {
            if (WaitsForWork(() => HandOver(pkt, crossing))) return;
            try
            {
                if (Player != null && Player.Party != null && Player.Party.Leader != Player)
                    Player.Party.Members.Remove(Player);
                LastSave(Player != null || CharacterReserved);
            }
            finally { Interlocked.Decrement(ref sessionsEnding); }
            var acc = Account;
            Manager.Unregister(this);
            QueueAfterDatabaseWork(() =>
            {
                if (saveFailed)
                {
                    LastFailure = "Your character could not be saved. Log in again in a few minutes.";
                    SendPacket(new FailurePacket { Message = LastFailure });
                    Disconnect("world change to " + pkt.Name + " stopped: the character save failed");
                    return;
                }
                if (acc != null && !crossing)
                {
                    Manager.TransferTimes[acc.AccountId] = Environment.TickCount64;
                    Manager.Destinations[acc.AccountId] = pkt.GameId;
                }
                SendPacket(pkt);
            });
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
