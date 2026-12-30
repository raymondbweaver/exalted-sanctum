using db;
using System;
using System.Collections.Generic;
using wServer.realm.entities;

namespace wServer.realm
{
    public abstract partial class World
    {
        public static long TickedEntities;
        public static Dictionary<object, long[]> PerfTypes { get; } = new Dictionary<object, long[]>(ReferenceEqualityComparer.Instance);
        public static string PerfTypeName(object key) { return key is ObjectDesc d ? d.ObjectId : ((Type) key).Name; }
        private static void PerfByType(Entity e, long ticks)
        {
            object n = (object) e.ObjectDesc ?? e.GetType();
            long[] v;
            if (!PerfTypes.TryGetValue(n, out v)) PerfTypes[n] = v = new long[2];
            v[0] += ticks; v[1]++;
        }
        private readonly List<Entity> activeInner = new List<Entity>(), activeOuter = new List<Entity>();
        public static bool ActivateToView = true;
        private readonly List<CollisionMap<Entity>.ViewReach> viewReach = new List<CollisionMap<Entity>.ViewReach>();

        internal long EntityTurn;
        private bool Unborn(Entity e) { return e.BornTurn == EntityTurn; }

        private void TickEntity(Entity e, RealmTime time)
        {
            TickingEntity = e;
            try { e.Tick(time); }
            catch (Exception ex)
            {
                string n = e.ObjectDesc != null ? e.ObjectDesc.ObjectId : e.GetType().Name;
                RepeatedErrors.Error(log, "tick " + n + " in " + Name + "(" + Id + ")|" + ex.GetType().Name + "|" + ex.Message,
                    "Tick failed for " + n + " (object " + e.Id + ") in " + Name + "(" + Id + ")", ex);
            }
            TickingEntity = null;
        }
        public static long PerfPlayersMs, PerfEnemiesMs, PerfProjectilesMs, PerfProjectileCount;

        private long lastTimers, lastPlayers, lastEnemies, lastProjectiles, lastTopTicks, lastTopTimerTicks;
        private int lastTicked, lastProjectileCount;
        private Entity lastTop;
        private WorldTimer lastTopTimer;
        private void NoteTop(Entity e, long ticks) { if (ticks > lastTopTicks) { lastTopTicks = ticks; lastTop = e; } }
        internal string DescribeLastTick()
        {
            var top = lastTop;
            var timer = lastTopTimer;
            return string.Format("timers {0:F2}, players {1:F2}, enemies {2:F2} ({3} ticked), projectiles {4:F2} ({5}); costliest {6} {7:F2} ms{8}",
                TickProfile.Ms(lastTimers), TickProfile.Ms(lastPlayers), TickProfile.Ms(lastEnemies), lastTicked, TickProfile.Ms(lastProjectiles),
                lastProjectileCount, top == null ? "-" : (top.ObjectDesc != null ? top.ObjectDesc.ObjectId : top.GetType().Name), TickProfile.Ms(lastTopTicks),
                timer != null && TickProfile.Ms(lastTopTimerTicks) >= 1 ? string.Format("; slowest timer {0} {1:F2} ms", timer.What, TickProfile.Ms(lastTopTimerTicks)) : "");
        }

        partial void CheckStaticIds(RealmTime time);

        public virtual void Tick(RealmTime time)
        {
            if (IsLimbo || Quarantined) return;
            CheckStaticIds(time);
            long tTimers = System.Diagnostics.Stopwatch.GetTimestamp();
            lastTimers = lastPlayers = lastEnemies = lastProjectiles = lastTopTicks = lastTopTimerTicks = 0;
            lastTicked = lastProjectileCount = 0;
            lastTop = null;
            lastTopTimer = null;

            TickDisposal();
            TickTimers(time);
            if (Fights.Count > 0 && Players != null) foreach (var f in Fights.ToArray()) f.Watch(time);

            try
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp(), a0 = TickJitter.Allocated();
                lastTimers = t0 - tTimers;
                TickPlayersAndPets(time);
                long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
                PerfPlayersMs += (t1 - t0);
                lastPlayers = t1 - t0;
                TickProfile.PlayerTicks += t1 - t0;
                long a1 = TickJitter.Allocated();
                TickProfile.AllocPlayers += a1 - a0;

                if (isDisposing) return;

                TickEnemiesAndStatics(time);
                foreach (var i in AgingBags) i.Value.AgeOutOfSight(time);
                EntityTurn++;
                long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
                PerfEnemiesMs += (t2 - t1);
                lastEnemies = t2 - t1;
                long a2 = TickJitter.Allocated();
                TickProfile.AllocEnemies += a2 - a1;
                foreach (var i in Projectiles)
                    TickEntity(i.Value, time);
                TickProfile.AllocShots += TickJitter.Allocated() - a2;
                lastProjectiles = System.Diagnostics.Stopwatch.GetTimestamp() - t2;
                PerfProjectilesMs += lastProjectiles;
                lastProjectileCount = Projectiles.Count;
                PerfProjectileCount += lastProjectileCount;
                TickPluginEffects();
            }
            catch (Exception e)
            {
                if (!QuarantinedOnTickError)
                    RepeatedErrors.Error(log, "world tick " + Name + "(" + Id + ")|" + e.GetType().Name + "|" + e.Message,
                        "World tick failed in " + Name + "(" + Id + ")", e);
                else
                    Quarantine(time, e);
            }
            finally
            {
                SendTickEnds();
            }
        }

        private void TickDisposal()
        {
            if (!disposable) return;
            if (PlayerCount <= 0 && !isDisposing)
            {
                isDisposing = true;
                if  (RemovalMS < 25000)
                {
                    RemovalMS = 25000;
                }
                WorldTimer timer = new WorldTimer(RemovalMS, (w, t) =>
                {
                    if (w.AwaitsLogin()) { w.isDisposing = false; return; }
                    manager.RemoveWorld(w);
                });
                Timers.Add(timer);
            }
            else if (isDisposing && PlayerCount >= 1)
            {
                isDisposing = false;
            }
        }

        private void TickTimers(RealmTime time)
        {
            if (Timers == null || Timers.Count == 0) return;
            int present = Timers.Count;
            for (int i = 0; i < present && i < Timers.Count; i++)
            {
                var timer = Timers[i];
                long w0 = System.Diagnostics.Stopwatch.GetTimestamp();
                bool fired;
                try { fired = timer.Tick(this, time); }
                catch (Exception ex)
                {
                    fired = true;
                    RepeatedErrors.Error(log, "timer " + timer.What + " in " + Name + "|" + ex.GetType().Name + "|" + ex.Message,
                        "World timer " + timer.What + " threw in " + Name + "(" + Id + "); the timer is dropped and the world ticks on", ex);
                }
                long wd = System.Diagnostics.Stopwatch.GetTimestamp() - w0;
                if (wd > lastTopTimerTicks) { lastTopTimerTicks = wd; lastTopTimer = timer; }
                if (fired)
                {
                    if (i >= Timers.Count) break;
                    Timers.RemoveAt(i);
                    i--; present--;
                }
            }
        }

        private void TickPlayersAndPets(RealmTime time)
        {
            viewReach.Clear();
            if (PlayerCount > 0)
                foreach (var i in Players)
                {
                    long p0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    TickEntity(i.Value, time);
                    NoteTop(i.Value, System.Diagnostics.Stopwatch.GetTimestamp() - p0);
                    if (ActivateToView && i.Value.ViewRadius > SightRadius + 2 && i.Value.Owner == this)
                        viewReach.Add(new CollisionMap<Entity>.ViewReach { X = i.Value.X, Y = i.Value.Y, R = i.Value.ViewRadius });
                }
            foreach (var i in Pets)
                if (i.Value is Pet && !Unborn(i.Value)) TickEntity(i.Value, time);
        }

        private void TickEnemiesAndStatics(RealmTime time)
        {
            if (EnemiesCollision != null)
            {
                TickActiveRings(time);
            }
            else
            {
                foreach (var i in Enemies)
                    if (!Unborn(i.Value)) TickEntity(i.Value, time);
                foreach (var i in StaticObjects)
                    if (!Unborn(i.Value)) TickEntity(i.Value, time);
            }
        }

        private void TickActiveRings(RealmTime time)
        {
            activeInner.Clear(); activeOuter.Clear();
            float near = Map != null && Math.Max(Map.Width, Map.Height) >= LargeWorld ? SightRadius + 2 : Math.Max(SightRadius + 2, ActiveReach);
            for (int v = viewReach.Count - 1; v >= 0; v--)
                if (viewReach[v].R <= near) viewReach.RemoveAt(v);
            long c0 = System.Diagnostics.Stopwatch.GetTimestamp();
            EnemiesCollision.CollectActive(PlayersCollision, activeInner, activeOuter, near, ExtendedSightRadius + 3, viewReach);
            TickProfile.Took(TickProfile.Part.CollectActive, c0);
            int stillInner = 0, stillOuter = 0;
            for (int k = 0; k < activeInner.Count; k++)
            {
                if (activeInner[k].Still) { stillInner++; continue; }
                if (Unborn(activeInner[k])) continue;
                long q0 = System.Diagnostics.Stopwatch.GetTimestamp();
                TickEntity(activeInner[k], time);
                long qd = System.Diagnostics.Stopwatch.GetTimestamp() - q0;
                PerfByType(activeInner[k], qd);
                NoteTop(activeInner[k], qd);
                lastTicked++;
                TickedEntities++;
            }
            var slow = time;
            slow.thisTickTimes *= 2; slow.thisTickCounts *= 2;
            for (int k = 0; k < activeOuter.Count; k++)
            {
                var e = activeOuter[k];
                if (e.Still) { stillOuter++; continue; }
                if (((e.Id + time.tickCount) & 1) != 0 || Unborn(e)) continue;
                long q1 = System.Diagnostics.Stopwatch.GetTimestamp();
                TickEntity(e, slow);
                long qd = System.Diagnostics.Stopwatch.GetTimestamp() - q1;
                PerfByType(e, qd);
                NoteTop(e, qd);
                lastTicked++;
                TickedEntities++;
            }
            long f0 = System.Diagnostics.Stopwatch.GetTimestamp();
            int farTicked = 0;
            foreach (var i in farThinkers)
            {
                var e = i.Value;
                if (((e.Id + time.tickCount) & 1) != 0 || e.Owner != this || Unborn(e)) continue;
                if (activeInner.Contains(e) || activeOuter.Contains(e) || !PlayerWithinFarReach(e)) continue;
                TickEntity(e, slow);
                farTicked++;
                lastTicked++;
                TickedEntities++;
            }
            TickProfile.Took(TickProfile.Part.Far, f0, farTicked);
            foreach (var i in PlayerSideStatics)
                if (!Unborn(i.Value)) TickEntity(i.Value, time);
            ActiveNear = near; ActiveFull = activeInner.Count - stillInner; ActiveSlow = activeOuter.Count - stillOuter; ActiveViews = viewReach.Count;
        }

        private void SendTickEnds()
        {
            long s0 = System.Diagnostics.Stopwatch.GetTimestamp();
            if (PlayerCount > 0)
                foreach (var i in Players)
                {
                    try { i.Value.Flush(); }
                    catch (Exception e)
                    {
                        RepeatedErrors.Error(log, "tick flush " + Name + "(" + Id + ")|" + e.GetType().Name + "|" + e.Message,
                            "Sending the tick's broadcasts failed in " + Name + "(" + Id + ")", e);
                    }
                }
            bool parallel = ParallelNewTick.Use(this);
            Entity.SendPhase = true;
            if (PlayerCount > 0)
                foreach (var i in Players)
                {
                    i.Value.DeferNewTick = parallel;
                    try { i.Value.SendTickEnd(); }
                    catch (Exception e)
                    {
                        RepeatedErrors.Error(log, "tick end " + Name + "(" + Id + ")|" + e.GetType().Name + "|" + e.Message,
                            "Sending the tick failed in " + Name + "(" + Id + ")", e);
                    }
                }
            if (parallel) ParallelNewTick.Run(this);
            Entity.SendPhase = false;
            networking.NetworkHandler.WorldTickSent();
            long sd = System.Diagnostics.Stopwatch.GetTimestamp() - s0;
            PerfPlayersMs += sd;
            lastPlayers += sd;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
