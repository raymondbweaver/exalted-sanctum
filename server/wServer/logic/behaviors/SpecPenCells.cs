using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal interface ISpecPenCells
    {
        bool Caged(Entity prisoner);
        int OpenCells(Entity cellSwitch);
        void CellsCleared(RealmTime time);
        void CellsTutorialDone();
    }

    internal static class SpecPenCells
    {
        internal const string BarTitle = "Objective: Free Prisoners!";
        internal const int TutorialSteps = 2, BranchSteps = 15;
        internal const double NearTiles = 6;
        internal const double RoomTiles = 9;
        internal const double SightTiles = 15;
        internal const int OpenMs = 200;
        internal const int TutorialBarMs = 3300;
        internal const int BranchBarMs = 8150;
        internal const int UnchainMs = 600;
        internal const int TutorialGoneMs = 2100;
        internal const int SoulGoneMs = 550;
        internal const string SwitchId = "SpecPen Cell Switch", CounterId = "SpecPen Cell Counter";

        private sealed class Branch
        {
            public long TutorialBarTick = -1, BranchBarTick = -1, LastTick = -1;
            public int Tutorial, Freed;
            public string Title;
            public int Max, Value;
            public readonly HashSet<int> Told = new HashSet<int>();
        }

        private static readonly ConditionalWeakTable<World, Branch> branches = new ConditionalWeakTable<World, Branch>();

        private static Branch Of(World w) { return branches.GetValue(w, _ => new Branch()); }

        internal static long After(Entity host, RealmTime time, int ms) { return time.tickCount + host.Manager.Logic.TicksFor(ms); }

        internal static bool Near(Entity host, double tiles) { return host.GetNearestEntity(tiles, null) != null; }

        internal static void Tick(Entity host, RealmTime time)
        {
            World w = host.Owner;
            if (w == null) return;
            Branch b = Of(w);
            if (b.LastTick == time.tickCount) return;
            b.LastTick = time.tickCount;
            if (b.TutorialBarTick >= 0 && time.tickCount >= b.TutorialBarTick) { b.TutorialBarTick = -1; Show(w, b, TutorialSteps); }
            if (b.BranchBarTick >= 0 && time.tickCount >= b.BranchBarTick) { b.BranchBarTick = -1; Show(w, b, BranchSteps); }
            if (b.Title == null) return;
            foreach (var p in w.Players.Values)
                if (b.Told.Add(p.Id)) Send(p, b, true);
        }

        internal static void TutorialSeen(Entity host, RealmTime time)
        {
            Branch b = Of(host.Owner);
            if (b.TutorialBarTick < 0 && b.Title == null && b.Tutorial == 0) b.TutorialBarTick = After(host, time, TutorialBarMs);
            Log("tutorial seen at tick " + time.tickCount + ", meter due " + b.TutorialBarTick);
        }

        internal static void TutorialFreed(Entity host, RealmTime time)
        {
            Branch b = Of(host.Owner);
            if (b.Title == null) Show(host.Owner, b, TutorialSteps);
            b.Tutorial++;
            if (b.Max == TutorialSteps) Step(host.Owner, b, b.Tutorial);
            if (b.Tutorial != TutorialSteps) return;
            b.BranchBarTick = After(host, time, BranchBarMs);
            (host.Owner as ISpecPenCells)?.CellsTutorialDone();
        }

        internal static void SoulFreed(Entity host, RealmTime time)
        {
            World w = host.Owner;
            Branch b = Of(w);
            Entity counter = Entity.Resolve(host.Manager, CounterId);
            counter.Move(host.X, host.Y);
            w.EnterWorld(counter);
            if (b.Max != BranchSteps) { b.BranchBarTick = -1; Show(w, b, BranchSteps); }
            b.Freed++;
            Step(w, b, Math.Min(b.Freed, BranchSteps));
            if (b.Freed != BranchSteps) return;
            b.Title = null;
            (w as ISpecPenCells)?.CellsCleared(time);
        }

        private static void Show(World w, Branch b, int max)
        {
            Log("meter of " + max + " shown to " + w.Players.Count + " player(s)");
            b.Title = BarTitle;
            b.Max = max;
            b.Value = 0;
            b.Told.Clear();
            foreach (var p in w.Players.Values) { b.Told.Add(p.Id); Send(p, b, true); }
        }

        private static void Log(string text) { log4net.LogManager.GetLogger(typeof(SpecPenCells)).Info("[cells] " + text); }

        private static void Step(World w, Branch b, int value)
        {
            if (value == b.Value) return;
            b.Value = value;
            foreach (var p in w.Players.Values) Send(p, b, false);
        }

        private static void Send(Player p, Branch b, bool fresh)
        {
            if (p.Client == null) return;
            p.Client.SendPacket(new TypedNotificationPacket
            {
                Type = NoticeType.ProgressBar, Flag = (byte)(fresh ? 0x2a : 0x28), Text = fresh ? b.Title : "", A = b.Max, B = b.Value
            });
        }

        internal static bool Shut(Entity prisoner)
        {
            World w = prisoner.Owner;
            if (w == null) return false;
            var rooms = w as ISpecPenCells;
            if (rooms != null) return rooms.Caged(prisoner);
            foreach (var e in w.Enemies.Values)
                if (e.ObjectDesc?.ObjectId == SwitchId && !CellSwitch.Opened(e) && e.Dist(prisoner) <= RoomTiles) return true;
            return false;
        }

        internal static void Condition(Entity host, ConditionEffectIndex effect, bool on)
        {
            if (host.HasConditionEffect(ConditionEffect.Flag(effect)) == on) return;
            host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = on ? -1 : 0 });
        }

        internal static void Flash(Entity host, float period, float cycles, uint argb)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, PosA = new Position { X = period, Y = cycles }, TargetId = host.Id, Color = new ARGB(argb)
            }, null);
        }

        internal static void Guard(Entity host, ConditionEffectIndex guard)
        {
            bool near = Near(host, NearTiles);
            bool guarded = host.HasConditionEffect(ConditionEffect.Flag(guard));
            if (near && guarded) { Condition(host, guard, false); Flash(host, 0.2f, 1, 0xffffffff); }
            else if (!near && !guarded) Condition(host, guard, true);
        }
    }

    internal class CellSwitch : Behavior
    {
        private sealed class SwitchState { public bool Off, Open; public long OpenTick; }
        private static readonly object Key = new object();

        internal static bool Opened(Entity e)
        {
            object s;
            return e.StateStorage.TryGetValue(Key, out s) && ((SwitchState)s).Open;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (!host.StateStorage.ContainsKey(Key)) host.StateStorage[Key] = new SwitchState();
            SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, !SpecPenCells.Near(host, SpecPenCells.NearTiles));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            SpecPenCells.Tick(host, time);
            var s = (SwitchState)host.StateStorage[Key];
            if (s.Off)
            {
                if (!s.Open && time.tickCount >= s.OpenTick) s.Open = true;
                return;
            }
            var me = host as Enemy;
            if (me != null && me.HP <= 1)
            {
                s.Off = true;
                s.OpenTick = SpecPenCells.After(host, time, SpecPenCells.OpenMs);
                SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, true);
                host.SetPresentationStyle("SetOff", time);
                (host.Owner as ISpecPenCells)?.OpenCells(host);
                return;
            }
            SpecPenCells.Guard(host, ConditionEffectIndex.Invincible);
        }
    }

    internal class CellSoul : Behavior
    {
        private sealed class SoulState { public bool Started, Free; public long GoneTick = -1; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new SoulState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as SoulState;
            if (s == null || host.Owner == null) return;
            SpecPenCells.Tick(host, time);
            if (s.GoneTick >= 0)
            {
                if (time.tickCount < s.GoneTick) return;
                s.GoneTick = -1;
                var dead = host as Enemy;
                if (dead != null) dead.Death(time); else host.Owner.LeaveWorld(host);
                return;
            }
            if (s.Free) return;
            bool shut = SpecPenCells.Shut(host);
            if (shut || !s.Started)
            {
                s.Started = true;
                SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, shut);
                SpecPenCells.Condition(host, ConditionEffectIndex.Invulnerable, !shut);
                if (shut) return;
            }
            if (host.HasConditionEffect(ConditionEffects.Invincible)) SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, false);
            var me = host as Enemy;
            if (me != null && me.HP <= 1)
            {
                s.Free = true;
                SpecPenCells.Condition(host, ConditionEffectIndex.Invulnerable, false);
                SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, true);
                host.SetPresentationStyle("SetFree", time);
                SpecPenCells.SoulFreed(host, time);
                s.GoneTick = SpecPenCells.After(host, time, SpecPenCells.SoulGoneMs);
                return;
            }
            SpecPenCells.Guard(host, ConditionEffectIndex.Invulnerable);
        }
    }

    internal class CellTutorial : Behavior
    {
        private sealed class TutorialState { public bool Seen, Free; public long UnchainTick = -1, GoneTick = -1; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new TutorialState();
            SpecPenCells.Condition(host, ConditionEffectIndex.Invulnerable, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as TutorialState;
            if (s == null || host.Owner == null) return;
            SpecPenCells.Tick(host, time);
            if (!s.Seen && SpecPenCells.Near(host, SpecPenCells.SightTiles))
            {
                s.Seen = true;
                SpecPenCells.TutorialSeen(host, time);
                SpecPenCells.Flash(host, 1, 5, 0xffffffff);
                foreach (var e in host.Owner.Enemies.Values.Where(e => e.ObjectDesc?.ObjectId == SpecPenCells.SwitchId && e.Dist(host) <= SpecPenCells.SightTiles).ToList())
                    SpecPenCells.Flash(e, 1, 5, 0xffffffff);
            }
            if (s.Free)
            {
                if (s.UnchainTick >= 0 && time.tickCount >= s.UnchainTick)
                {
                    s.UnchainTick = -1;
                    host.SetPresentationStyle("Unchained", time);
                    SpecPenCells.Flash(host, 1, 2, 0xff000000);
                    SpecPenCells.TutorialFreed(host, time);
                    s.GoneTick = SpecPenCells.After(host, time, SpecPenCells.TutorialGoneMs);
                }
                else if (s.GoneTick >= 0 && time.tickCount >= s.GoneTick) { s.GoneTick = -1; host.Owner.LeaveWorld(host); }
                return;
            }
            var me = host as Enemy;
            if (me != null && me.HP <= 1)
            {
                s.Free = true;
                SpecPenCells.Condition(host, ConditionEffectIndex.Invulnerable, false);
                SpecPenCells.Condition(host, ConditionEffectIndex.Invincible, true);
                host.SetPresentationStyle("SetFree", time);
                s.UnchainTick = SpecPenCells.After(host, time, SpecPenCells.UnchainMs);
                return;
            }
            if (host.Owner is ISpecPenCells && SpecPenCells.Shut(host))
            {
                SpecPenCells.Condition(host, ConditionEffectIndex.Invulnerable, true);
                return;
            }
            SpecPenCells.Guard(host, ConditionEffectIndex.Invulnerable);
        }
    }

    internal class CellStrayShoot : Shoot
    {
        private readonly double spread;

        public CellStrayShoot(double radius, int projectileId, double spread, int coolDown)
            : base(radius, projectileIndex: projectileId, coolDown: new Cooldown(coolDown, 0))
        {
            this.spread = spread;
        }

        protected override Position AimAt(Entity host, Entity player)
        {
            double a = Math.Atan2(player.Y - host.Y, player.X - host.X) + (Random.NextDouble() * 2 - 1) * spread * Math.PI / 180;
            return new Position { X = (float)(host.X + Math.Cos(a)), Y = (float)(host.Y + Math.Sin(a)) };
        }
    }
}

namespace wServer.logic.transitions
{
    internal class CellDoor : Transition
    {
        private readonly bool shut;

        public CellDoor(bool shut, string targetState) : base(targetState) { this.shut = shut; }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return behaviors.SpecPenCells.Shut(host) == shut;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
