using System;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using log4net;
using db;
using wServer.realm;

namespace wServer.networking
{
    internal class DatabaseHandler : IDisposable
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(DatabaseHandler));

        private sealed class Item
        {
            public Action<Database> Db;
            public Action Plain;
            public Action<Exception> Done;
            public string File;
            public int Line;
            public int State;
            public long QueuedAt = Environment.TickCount64;
            public Foldable Fold;
        }

        public sealed class Foldable
        {
            private readonly object gate = new object();
            private object state;
            private bool taken;
            public Foldable(object state) { this.state = state; }
            public object Take() { lock (gate) { taken = true; return state; } }
            internal bool Replace(object newer) { lock (gate) { if (taken) return false; state = newer; return true; } }
        }

        private const int Queued = 0, Started = 1, Abandoned = 2;

        public const int RunWaitMs = 5000;
        public const int SlowWorkMs = 2000;
        public const int MaxDrains = 10;
        private static readonly SemaphoreSlim drainSlots = new SemaphoreSlim(MaxDrains);

        private readonly Client parent;
        private readonly ConcurrentQueue<Item> queue = new ConcurrentQueue<Item>();
        private int draining;
        private int depth;
        private int overflowed;
        private int queuedEver;
        internal int Depth { get { return Volatile.Read(ref depth); } }
        internal int QueuedEver { get { return Volatile.Read(ref queuedEver); } }
        [ThreadStatic] private static bool onWorker;

        private static int pendingTotal;
        public static int PendingTotal { get { return Volatile.Read(ref pendingTotal); } }

        public DatabaseHandler(Client parent)
        {
            this.parent = parent;
        }

        public void Enqueue(Action<Database> work, string file = null, int line = 0, Action<Exception> done = null)
        {
            Add(new Item { Db = work, Done = done, File = file, Line = line });
        }

        public void EnqueuePlain(Action work, Action<Exception> done = null)
        {
            Add(new Item { Plain = work, Done = done });
        }

        public bool EnqueueFoldable(object state, Action<Database, Foldable> work, string file, int line, Action<Exception> done)
        {
            lock (addGate)
            {
                Item tail = last;
                if (tail != null && tail.Fold != null && tail.State == Queued && tail.Fold.Replace(state)) return false;
                var fold = new Foldable(state);
                Add(new Item { Db = db => work(db, fold), Done = done, File = file, Line = line, Fold = fold });
                return true;
            }
        }

        public void Run(Action<Database> work, string file = null, int line = 0)
        {
            if (onWorker)
            {
                using (var db = OpenDatabase()) work(db);
                return;
            }

            ExceptionDispatchInfo error = null;
            bool onLogic = LogicTicker.IsLogicThread;
            using (var done = new ManualResetEventSlim(false))
            {
                var item = new Item { Db = work, File = file, Line = line };
                item.Done = e =>
                {
                    if (e != null) error = ExceptionDispatchInfo.Capture(e);
                    done.Set();
                };
                if (onLogic) LogicTicker.WaitingFor = "database work from " + Origin(item) + " for " + parent.Describe();
                long w0 = System.Diagnostics.Stopwatch.GetTimestamp();
                try
                {
                    Add(item);
                    if (!done.Wait(RunWaitMs))
                    {
                        if (Interlocked.CompareExchange(ref item.State, Abandoned, Queued) == Queued)
                        {
                            log.WarnFormat("Database work from {0} for {1} gave up: not started after {2} ms ({3} items queued on all clients)",
                                Origin(item), parent.Describe(), RunWaitMs, PendingTotal);
                            throw new TimeoutException("The database is busy; try again.");
                        }
                        log.WarnFormat("Database work from {0} for {1} still running after {2} ms; waiting for it", Origin(item), parent.Describe(), RunWaitMs);
                        done.Wait();
                    }
                }
                finally
                {
                    if (onLogic)
                    {
                        LogicTicker.WaitingFor = null;
                        long waited = System.Diagnostics.Stopwatch.GetTimestamp() - w0;
                        TickProfile.DbWaits++;
                        TickProfile.DbWaitTicks += waited;
                        if (waited > TickProfile.DbWaitMax) TickProfile.DbWaitMax = waited;
                    }
                }
            }
            if (error != null) error.Throw();
        }

        private static string Origin(Item item)
        {
            return item.File == null ? "?" : System.IO.Path.GetFileName(item.File) + ":" + item.Line;
        }

        public static bool WaitForPending(int timeoutMS)
        {
            var end = Environment.TickCount64 + timeoutMS;
            while (PendingTotal > 0 && Environment.TickCount64 < end)
                Thread.Sleep(20);
            return PendingTotal == 0;
        }

        private Database OpenDatabase()
        {
            return new Database(Program.Settings.GetValue<string>("conn"));
        }

        private readonly object addGate = new object();
        private Item last;

        private void Add(Item item)
        {
            Interlocked.Increment(ref pendingTotal);
            int now = Interlocked.Increment(ref depth);
            Interlocked.Increment(ref queuedEver);
            int bound = TransportLimits.DatabaseQueue;
            TickProfile.DbDepth(now, parent.ConnId);
            lock (addGate)
            {
                queue.Enqueue(item);
                last = item;
            }
            Schedule();
            if (now > bound && Interlocked.Exchange(ref overflowed, 1) == 0)
            {
                log.WarnFormat("Database queue of {0} passed {1} items (databaseQueue), the newest from {2}: disconnecting", parent.Describe(), bound, Origin(item));
                TransportLimits.Floods++;
                parent.Manager.Logic.AddPendingAction(t => parent.Disconnect("database queue over " + bound + " items"));
            }
        }

        private void Schedule()
        {
            if (Interlocked.CompareExchange(ref draining, 1, 0) == 0)
            {
                long asked = Environment.TickCount64;
                drainSlots.WaitAsync().ContinueWith(t =>
                {
                    TickProfile.DbSlotWait((int)Math.Max(0, Environment.TickCount64 - asked));
                    Drain(null);
                }, TaskContinuationOptions.DenyChildAttach);
            }
        }

        private void Drain(object state)
        {
            onWorker = true;
            Database db = null;
            try
            {
                while (true)
                {
                    Item item;
                    while (queue.TryDequeue(out item))
                    {
                        try
                        {
                            if (Interlocked.CompareExchange(ref item.State, Started, Queued) != Queued)
                                continue;
                            Exception error = null;
                            long started = Environment.TickCount64;
                            TickProfile.DbQueueWait((int)Math.Max(0, Environment.TickCount64 - item.QueuedAt), parent.ConnId);
                            try
                            {
                                if (item.Plain != null)
                                    item.Plain();
                                else
                                {
                                    if (db == null) db = OpenDatabase();
                                    item.Db(db);
                                }
                            }
                            catch (Exception ex)
                            {
                                error = ex;
                                if (db != null) { db.Dispose(); db = null; }
                            }
                            long took = Environment.TickCount64 - started;
                            if (took > SlowWorkMs && item.Plain == null)
                                log.WarnFormat("Database work from {0} for {1} took {2} ms", Origin(item), parent.Describe(), took);
                            Complete(item, error);
                        }
                        finally
                        {
                            Interlocked.Decrement(ref depth);
                            Interlocked.Decrement(ref pendingTotal);
                        }
                    }

                    Volatile.Write(ref draining, 0);
                    if (queue.IsEmpty || Interlocked.CompareExchange(ref draining, 1, 0) != 0)
                        break;
                }
            }
            finally
            {
                onWorker = false;
                if (db != null) db.Dispose();
                drainSlots.Release();
            }
        }

        private void Complete(Item item, Exception error)
        {
            if (item.Done == null)
            {
                if (error != null) log.Error("Database work from " + Origin(item) + " failed for " + parent.Describe(), error);
                return;
            }
            try { item.Done(error); }
            catch (Exception ex) { log.Error("Completing database work from " + Origin(item) + " for " + parent.Describe() + " failed", ex); }
        }

        public void Dispose()
        {
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
