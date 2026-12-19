using wServer.logic.behaviors;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ SpecPenGraves = () => Behav()
            .Init("SpecPen GardenBranch Tutorial Object 1", new State(new SpecPenGrave(1, true)))
            .Init("SpecPen GardenBranch Tutorial Object 2", new State(new SpecPenGrave(8, true)))
            .Init("SpecPen Garden Gravestone", new State(new SpecPenGrave(1, false)))
            .Init("SpecPen Garden Gravestone L", new State(new SpecPenGrave(8, false)));
    }
}

namespace wServer.logic.behaviors
{
    using System;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using db;
    using wServer.networking.svrPackets;
    using wServer.realm;
    using wServer.realm.entities;

    internal interface ISpecPenGarden
    {
        void GardenTutorialDone(RealmTime time);
        void GardenCleared(RealmTime time);
    }

    internal class SpecPenGrave : Behavior
    {
        internal const double Reach = 6;
        private readonly int points;
        private readonly bool tutorial;

        public SpecPenGrave(int points, bool tutorial)
        {
            this.points = points;
            this.tutorial = tutorial;
        }

        internal int Points { get { return points; } }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => SpecPenGraves.Dug(e.Host, points, tutorial, e.Time);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = -1 });
            state = false;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            SpecPenGraves.Tick(host.Owner, time);
            bool open;
            if (tutorial) open = SpecPenGraves.TutorialOpen(host.Owner, time);
            else
            {
                open = false;
                foreach (var p in host.Owner.Players.Values)
                    if ((p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) < Reach * Reach) open = true;
            }
            if (state is bool && (bool)state == open) return;
            state = open;
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = open ? 0 : -1 });
        }
    }

    internal static class SpecPenGraves
    {
        internal const string Title = "Objective: Dig Up Graves!";
        internal const int TutorialSteps = 20, BranchSteps = 60;
        internal const int TutorialBarMs = 2390, TutorialOpenMs = 2130, BranchBarMs = 1800;

        private sealed class Bar
        {
            public long LastTick = -1, OpenTick = -1;
            public bool Arrived, TutorialDone, Cleared, BranchDue;
            public int Max, Value, Tutorial, Dug;
            public readonly System.Collections.Generic.HashSet<int> Told = new System.Collections.Generic.HashSet<int>();
        }

        private static readonly ConditionalWeakTable<World, Bar> bars = new ConditionalWeakTable<World, Bar>();

        private static Bar Of(World w) { return bars.GetValue(w, _ => new Bar()); }

        internal static int MaxOf(World w) { return w == null ? 0 : Of(w).Max; }
        internal static int ValueOf(World w) { return w == null ? 0 : Of(w).Value; }
        internal static bool ClearedIn(World w) { return w != null && Of(w).Cleared; }

        internal static void Arrived(World w)
        {
            Bar b = Of(w);
            if (b.Arrived) return;
            b.Arrived = true;
            w.Timers.Add(new WorldTimer(TutorialBarMs, (ww, t) => { if (b.Max == 0) ShowTutorial(ww, b, t); }));
        }

        private static void ShowTutorial(World w, Bar b, RealmTime t)
        {
            Show(w, b, TutorialSteps);
            b.OpenTick = t.tickCount + w.Manager.Logic.TicksFor(TutorialOpenMs);
        }

        internal static bool TutorialOpen(World w, RealmTime time)
        {
            Bar b = Of(w);
            if (!b.Arrived) return true;
            return b.OpenTick >= 0 && time.tickCount >= b.OpenTick;
        }

        internal static void Tick(World w, RealmTime time)
        {
            Bar b = Of(w);
            if (b.LastTick == time.tickCount || b.Max == 0 || b.Cleared) return;
            b.LastTick = time.tickCount;
            foreach (var p in w.Players.Values)
                if (b.Told.Add(p.Id)) Send(p, b, true);
        }

        internal static void Dug(Entity host, int points, bool tutorial, RealmTime time)
        {
            World w = host.Owner;
            if (w == null) return;
            Bar b = Of(w);
            if (tutorial)
            {
                if (b.TutorialDone) return;
                if (b.Max != TutorialSteps) ShowTutorial(w, b, time);
                b.Tutorial += points;
                Step(w, b, Math.Min(b.Tutorial, TutorialSteps));
                if (b.Tutorial < TutorialSteps && Left(w, host, true)) return;
                b.TutorialDone = true;
                (w as ISpecPenGarden)?.GardenTutorialDone(time);
                if (b.BranchDue) return;
                b.BranchDue = true;
                w.Timers.Add(new WorldTimer(BranchBarMs, (ww, t) => { if (b.Max != BranchSteps && !b.Cleared) Show(ww, b, BranchSteps); }));
                return;
            }
            if (b.Cleared) return;
            if (b.Max != BranchSteps) Show(w, b, BranchSteps);
            b.Dug += points;
            bool last = !Left(w, host, false);
            Step(w, b, last ? BranchSteps : Math.Min(b.Dug, BranchSteps));
            if (b.Value < BranchSteps) return;
            b.Cleared = true;
            (w as ISpecPenGarden)?.GardenCleared(time);
        }

        private static bool Left(World w, Entity dying, bool tutorial)
        {
            return w.Enemies.Values.Any(e => e != dying && e.ObjectDesc != null && IsGrave(e.ObjectDesc.ObjectId, tutorial));
        }

        internal static bool IsGrave(string id, bool tutorial)
        {
            return tutorial ? id.StartsWith("SpecPen GardenBranch Tutorial Object ", StringComparison.Ordinal)
                : id == "SpecPen Garden Gravestone" || id == "SpecPen Garden Gravestone L";
        }

        internal static int Standing(World w, bool tutorial)
        {
            return w.Enemies.Values.Count(e => e.ObjectDesc != null && IsGrave(e.ObjectDesc.ObjectId, tutorial));
        }

        private static void Show(World w, Bar b, int max)
        {
            b.Max = max;
            b.Value = 0;
            b.Told.Clear();
            foreach (var p in w.Players.Values) { b.Told.Add(p.Id); Send(p, b, true); }
        }

        private static void Step(World w, Bar b, int value)
        {
            while (b.Value < value)
            {
                b.Value++;
                foreach (var p in w.Players.Values) Send(p, b, false);
            }
        }

        private static void Send(Player p, Bar b, bool fresh)
        {
            if (p.Client == null) return;
            p.Client.SendPacket(new TypedNotificationPacket
            {
                Type = NoticeType.ProgressBar, Flag = (byte)(fresh ? 0x2a : 0x28), Text = fresh ? Title : "", A = b.Max, B = b.Value
            });
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
