using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class DormantOnDeath : Behavior
    {
        internal static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, object> Copies =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, object>();

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var host = e.Host;
                if (host.Owner == null || host.ObjectDesc == null) return;
                var copy = Entity.Resolve(host.Manager, host.ObjectType);
                var random = wServer.logic.Behavior.Random;
                double a = random.NextDouble() * 2 * Math.PI, r = random.NextDouble();
                copy.Move(host.X + (float)(Math.Cos(a) * r), host.Y + (float)(Math.Sin(a) * r));
                copy.Size = 0;
                Copies.Add(copy, null);
                var locker = host.Owner as DavyJonesLocker;
                if (locker != null) locker.CopiesMade++;
                host.Owner.EnterWorld(copy);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class DormantTransition : Transition
    {
        private readonly int size;

        public DormantTransition(int size, string targetState) : base(targetState) { this.size = size; }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            object mark;
            if (DormantOnDeath.Copies.TryGetValue(host, out mark)) return true;
            if (host.Size != size) { host.Size = size; host.UpdateCount++; }
            return false;
        }
    }

    internal class DormantWake : Transition
    {
        private readonly double range;
        private readonly int quietMs, size;

        public DormantWake(int size, string targetState, double range = 16, int quietMs = 5000) : base(targetState)
        {
            this.size = size;
            this.range = range;
            this.quietMs = quietMs;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int quiet = state == null ? 0 : (int)state;
            bool near = false;
            foreach (var p in host.Owner.Players.Values)
                if ((p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) < range * range || p.HasOnClient(host)) { near = true; break; }
            quiet = near ? 0 : quiet + time.thisTickTimes;
            state = quiet;
            if (quiet < quietMs) return false;
            DormantOnDeath.Copies.Remove(host);
            host.Size = size;
            host.UpdateCount++;
            DavyJonesLocker.CountWake(host);
            return true;
        }
    }

    internal class SleeperWake : Transition
    {
        public const double Range = 6, Near = 5, PerSecondNear = 62 / 1072.6, PerSecondFar = 4 / 344.0;

        public SleeperWake(string targetState) : base(targetState) { }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Size != 0) { host.Size = 0; host.UpdateCount++; }
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var player = host.GetNearestEntity(Range, null);
            if (player == null) return false;
            bool within5 = host.DistSqr(player) < Near * Near;
            DavyJonesLocker.CountNear(host, time.thisTickTimes, within5);
            double perSecond = within5 ? PerSecondNear : PerSecondFar;
            if (Random.NextDouble() >= 1 - Math.Pow(1 - perSecond, time.thisTickTimes / 1000.0)) return false;
            DormantOnDeath.Copies.Remove(host);
            DavyJonesLocker.CountWake(host);
            return true;
        }
    }

    internal class LockerDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var locker = e.Host.Owner as DavyJonesLocker;
                if (locker != null) locker.DavyDied(e.Host);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class LanternMend : Behavior
    {
        private sealed class Mend { public int Since; public bool Lit; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null || e.Owner == null) return;
            var m = state as Mend ?? new Mend();
            state = m;
            if (m.Lit) return;
            if (e.HP > 0 && e.HP < e.MaxHP * 0.1)
            {
                m.Lit = true;
                DavyFight.Effect(e, ConditionEffectIndex.Invincible, true);
                var on = Entity.Resolve(e.Manager, "Ghost Lanturn On");
                on.Move(e.X, e.Y);
                e.Owner.Timers.Add(new WorldTimer(0, (w, t) =>
                {
                    w.EnterWorld(on);
                    if (e.Owner != null) w.LeaveWorld(e);
                }));
                return;
            }
            m.Since += time.thisTickTimes;
            if (m.Since >= 400)
            {
                m.Since -= 400;
                if (e.HP < e.MaxHP) { e.HP = Math.Min(e.MaxHP, e.HP + 80); e.UpdateCount++; }
            }
        }
    }

    internal class DavyFight : Behavior
    {
        public const double WakeRange = 7, ChaseSpeed = 6.0, WalkSpeed = 2.75;
        public const int RiseMs = 1200, ChaseLeadMs = 200, BreathStartMs = 400, BreathMs = 2000, BreathStepMs = 400, ResetMs = 400, ChaseAgainMs = 1600;
        public const int VulnerableCapMs = 10000;
        public const int Squad = 4;
        private static readonly string[] Lines = { "On your knees ye slimy sea slurp!", "Be gone with ye!", "Avast, ye filthy mongrel!" };
        private const int Slash = 0, Spinner = 1;

        private enum Phase { Hidden, Rising, Chase, Walk, AllLit, Vulnerable, Reset }

        private sealed class Fight
        {
            public Phase Phase = Phase.Hidden;
            public int Ms;
            public int ShotA, ShotB, SecondVolley = -1, ChaseSecond = -1, PirateWait;
            public int SpinAngle, SlashStep;
            public double Line;
            public bool Taunted;
            public readonly List<Entity> Pirates = new List<Entity>();
            public Random Random => wServer.logic.Behavior.Random;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight();
            host.SetPresentationStyle("PreInvisible", time);
            host.Size = 1;
            Effect(host, ConditionEffectIndex.Invincible, true);
            state = f;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var e = host as Enemy;
            if (f == null || e == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.Pirates.RemoveAll(p => p.Owner == null);
            int lit = Count(host, "Ghost Lanturn On");
            switch (f.Phase)
            {
                case Phase.Hidden:
                    if (host.GetNearestEntity(WakeRange, null) == null) return;
                    Go(f, Phase.Rising);
                    host.SetPresentationStyle("SetAlt4", time);
                    host.Size = 60;
                    Effect(host, ConditionEffectIndex.Invincible, false);
                    Effect(host, ConditionEffectIndex.Invulnerable, true);
                    host.UpdateCount++;
                    return;
                case Phase.Rising:
                    if (f.Ms >= LogicTicker.ExaltTickMs && host.Size != 120) { host.Size = 120; host.UpdateCount++; }
                    if (f.Ms - dt < RiseMs - ChaseLeadMs && f.Ms >= RiseMs - ChaseLeadMs) ChaseVolley(host, e, f, time);
                    if (f.Ms >= RiseMs) Chase(host, f, time);
                    return;
                case Phase.Chase:
                    if (lit > 0) { Walk(host, e, f, time); return; }
                    Step(host, ChaseSpeed, dt);
                    if (f.ChaseSecond >= 0 && (f.ChaseSecond -= dt) < 0) AtNearest(host, time, Slash, 7, 20);
                    if ((f.ShotA -= dt) <= 0) ChaseVolley(host, e, f, time);
                    return;
                case Phase.Walk:
                    if (lit >= 8) { AllLit(host, f, time); return; }
                    if (lit == 0) { Chase(host, f, time); return; }
                    Step(host, WalkSpeed, dt);
                    WalkShots(host, e, f, time, dt);
                    KeepSquad(host, f, time, dt);
                    return;
                case Phase.AllLit:
                    if (f.Ms >= BreathStartMs) Breathe(host, f, time);
                    if (f.Ms >= BreathStartMs + BreathMs)
                    {
                        Go(f, Phase.Vulnerable);
                        Effect(host, ConditionEffectIndex.Invulnerable, false);
                        double q = e.MaxHP / 4.0;
                        f.Line = Math.Floor((e.HP - 1) / q) * q;
                    }
                    return;
                case Phase.Vulnerable:
                    Breathe(host, f, time);
                    if (f.Line > 0 && f.Line <= e.MaxHP * 0.25 + 1 && !f.Taunted && e.HP < f.Line + e.MaxHP * 0.05)
                    {
                        f.Taunted = true;
                        host.Owner.BroadcastPacket(new TextPacket
                        {
                            Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = 4,
                            Recipient = "", Text = Lines[f.Random.Next(Lines.Length)], CleanText = ""
                        }, null);
                    }
                    if ((f.Line > 0 && e.HP <= f.Line) || f.Ms >= VulnerableCapMs)
                    {
                        Go(f, Phase.Reset);
                        Effect(host, ConditionEffectIndex.Invulnerable, true);
                        host.SetPresentationStyle("SetAlt4", time);
                    }
                    return;
                case Phase.Reset:
                    if (f.Ms - dt < ResetMs && f.Ms >= ResetMs) PutOut(host, time);
                    if (f.Ms - dt < ChaseAgainMs - ChaseLeadMs && f.Ms >= ChaseAgainMs - ChaseLeadMs) ChaseVolley(host, e, f, time);
                    if (f.Ms >= ChaseAgainMs) Chase(host, f, time);
                    return;
            }
        }

        private static void Go(Fight f, Phase p) { f.Phase = p; f.Ms = 0; }

        private static void Chase(Entity host, Fight f, RealmTime time)
        {
            if (f.Phase == Phase.Walk) f.ShotA = 1000;
            Go(f, Phase.Chase);
            host.SetPresentationStyle("SetAlt3", time);
        }

        private static void ChaseVolley(Entity host, Enemy e, Fight f, RealmTime time)
        {
            double hp = e.HP / (double)e.MaxHP;
            if (hp > 0.75) { AtNearest(host, time, Slash, 3, 15); f.ShotA = 2000; }
            else if (hp > 0.5) { AtNearest(host, time, Slash, 5, 15); f.ShotA = 1000; }
            else if (hp > 0.25) { AtNearest(host, time, Slash, 7, 20); f.ShotA = 1000; }
            else { AtNearest(host, time, Slash, 5, 12); f.ChaseSecond = 400; f.ShotA = 1200; }
        }

        private static void Walk(Entity host, Enemy e, Fight f, RealmTime time)
        {
            Go(f, Phase.Walk);
            host.SetPresentationStyle("SetAlt2", time);
            bool low = e.HP <= e.MaxHP * 0.5;
            f.ShotA = low ? 2000 : 1000;
            f.ShotB = low ? 1600 : 800;
            f.SpinAngle = 0;
            f.SlashStep = 0;
            f.SecondVolley = f.ChaseSecond = -1;
        }

        private static void AllLit(Entity host, Fight f, RealmTime time)
        {
            Go(f, Phase.AllLit);
            foreach (var p in host.Owner.Enemies.Values)
            {
                if (p.ObjectDesc == null || p.ObjectDesc.ObjectId != "Ghost Pirate Sr" || p.DistSqr(host) > 30 * 30) continue;
                Flash(host, p);
                var gone = p;
                host.Owner.Timers.Add(new WorldTimer(0, (w, t) => { if (gone.Owner != null) w.LeaveWorld(gone); }));
            }
            f.Pirates.Clear();
        }

        private static void Breathe(Entity host, Fight f, RealmTime time)
        {
            int since = f.Phase == Phase.AllLit ? f.Ms - BreathStartMs : f.Ms + BreathMs;
            host.SetPresentationStyle(since / BreathStepMs % 2 == 0 ? "SetAlt5" : "SetAlt6", time);
        }

        private static void PutOut(Entity host, RealmTime time)
        {
            var lit = new List<Entity>();
            foreach (var l in host.Owner.Enemies.Values)
                if (l.ObjectDesc != null && l.ObjectDesc.ObjectId == "Ghost Lanturn On" && l.DistSqr(host) <= 30 * 30) lit.Add(l);
            foreach (var l in lit)
            {
                Flash(host, l);
                LibraryShots.Fire(l, 0, l.X, l.Y, 0, time, 6, 60);
                var off = Entity.Resolve(host.Manager, "Ghost Lanturn Off");
                off.Move(l.X, l.Y);
                var old = l;
                host.Owner.Timers.Add(new WorldTimer(0, (w, t) =>
                {
                    w.EnterWorld(off);
                    if (old.Owner != null) w.LeaveWorld(old);
                }));
            }
        }

        private static void WalkShots(Entity host, Enemy e, Fight f, RealmTime time, int dt)
        {
            double hp = e.HP / (double)e.MaxHP;
            f.ShotA -= dt;
            f.ShotB -= dt;
            if (hp > 0.75)
            {
                if (f.ShotA <= 0) { AtNearest(host, time, Slash, 1, 0); f.ShotA += f.SlashStep++ % 2 == 0 ? 600 : 400; }
                return;
            }
            if (f.ShotB <= 0)
            {
                LibraryShots.Fire(host, Spinner, host.X, host.Y, f.SpinAngle, time, 1, 0);
                f.SpinAngle = (f.SpinAngle + (hp > 0.5 ? 90 : 45)) % 360;
                f.ShotB += hp > 0.5 ? 1200 : 600;
            }
            if (hp > 0.5)
            {
                if (f.ShotA <= 0) { AtNearest(host, time, Slash, 3, 9); f.ShotA = 1500; }
                return;
            }
            if (f.ShotA <= 0) { AtNearest(host, time, Slash, 5, 11); f.ShotA = 2000; f.SecondVolley = 600; }
            if (f.SecondVolley >= 0 && (f.SecondVolley -= dt) < 0) AtNearest(host, time, Slash, 5, 11);
        }

        private static void KeepSquad(Entity host, Fight f, RealmTime time, int dt)
        {
            if ((f.PirateWait -= dt) > 0 || f.Pirates.Count >= Squad) return;
            var locker = host.Owner as DavyJonesLocker;
            float x = host.X, y = host.Y;
            if (locker != null && locker.Layout != null && locker.Layout.Pirates.Count > 0)
            {
                var spot = locker.Layout.Pirates[f.Random.Next(locker.Layout.Pirates.Count)];
                x = spot.X; y = spot.Y;
            }
            var p = Entity.Resolve(host.Manager, "Ghost Pirate Sr");
            p.Move(x, y);
            p.Size = 0;
            host.Owner.EnterWorld(p);
            f.Pirates.Add(p);
            f.PirateWait = 2000;
        }

        private static int Count(Entity host, string name)
        {
            int n = 0;
            foreach (var l in host.Owner.Enemies.Values)
                if (l.ObjectDesc != null && l.ObjectDesc.ObjectId == name && l.DistSqr(host) <= 30 * 30) n++;
            return n;
        }

        private static void Step(Entity host, double tilesPerSecond, int dt)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            var p = host.GetNearestEntity(30, null);
            if (p == null) return;
            double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 1) return;
            double step = Math.Min(d - 1, tilesPerSecond * dt / 1000.0);
            host.ValidateAndMove(host.X + (float)(dx / d * step), host.Y + (float)(dy / d * step));
            host.UpdateCount++;
        }

        private static void AtNearest(Entity host, RealmTime time, int id, int count, double gap)
        {
            var p = host.GetNearestEntity(16, null);
            if (p == null) return;
            double tx = p.X, ty = p.Y;
            LibraryShots.Fire(host, id, host.X, host.Y, Math.Atan2(ty - host.Y, tx - host.X) * 180 / Math.PI, time, count, gap);
        }

        private static void Flash(Entity host, Entity target)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.NovaNoAoe, TargetId = target.Id, PosA = new Position { X = 1 }, Color = new ARGB(0)
            }, null);
        }

        internal static void Effect(Entity host, ConditionEffectIndex effect, bool on)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = on ? -1 : 0 });
        }
    }

    internal class PirateRise : Behavior
    {
        private sealed class Rise { public int Ms, Wait; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Rise { Wait = 4500 + wServer.logic.Behavior.Random.Next(4001) };
            DavyFight.Effect(host, ConditionEffectIndex.Invincible, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Rise;
            if (r == null) return;
            int before = r.Ms;
            r.Ms += time.thisTickTimes;
            int t = r.Ms - r.Wait, was = before - r.Wait;
            if (was < 0 && t >= 0) { host.SetPresentationStyle("SetAlt1", time); host.Size = 60; host.UpdateCount++; }
            if (was < 200 && t >= 200) { host.Size = 90; host.UpdateCount++; }
            if (was < 400 && t >= 400) { host.Size = 100; host.UpdateCount++; }
            if (was < 1200 && t >= 1200)
            {
                host.SetPresentationStyle("", time);
                DavyFight.Effect(host, ConditionEffectIndex.Invincible, false);
            }
        }
    }

    internal class SmokeRise : Behavior
    {
        private readonly int size;

        public SmokeRise(int size) { this.size = size; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.SetPresentationStyle("SetAlt1", time);
            host.Size = 60;
            host.UpdateCount++;
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (state as int? ?? 0) + time.thisTickTimes;
            state = ms;
            if (ms >= LogicTicker.ExaltTickMs && host.Size != size) { host.Size = size; host.UpdateCount++; }
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            if (host.Size != size) host.Size = size;
            host.SetPresentationStyle("", time);
        }
    }

    internal class ChanceTransition : Transition
    {
        private readonly int time;
        private readonly double chance;

        public ChanceTransition(int time, double chance, string targetState) : base(targetState)
        {
            this.time = time;
            this.chance = chance;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = state == null ? Math.Max(this.time, LogicTicker.ExaltTickMs) : (int)state - time.thisTickTimes;
            if (cool <= host.Manager.Logic.MsPT)
            {
                state = cool + this.time;
                return Random.NextDouble() < chance;
            }
            state = cool;
            return false;
        }
    }

    internal class DavyHpLessTransition : Transition
    {
        private readonly double share;
        private readonly ushort davyType = BehaviorDb.InitGameData.IdToObjectType[DavyJonesMapGenerator.Boss];

        public DavyHpLessTransition(double share, string targetState) : base(targetState) { this.share = share; }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var davy = host.GetNearestEntity(80, davyType) as Enemy;
            return davy != null && davy.MaxHP > 0 && (double) davy.HP / davy.MaxHP < share;
        }
    }

    internal class LostSoulReachTransition : Transition
    {
        private readonly double dist, share;
        private readonly bool double_;

        public LostSoulReachTransition(double dist, double share, bool double_, string targetState) : base(targetState)
        {
            this.dist = dist;
            this.share = share;
            this.double_ = double_;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            bool two = (host.Id * 0.6180339887) % 1.0 < share;
            return two == double_ && host.GetNearestEntity(dist, null) != null;
        }
    }

    internal class RisenTransition : Transition
    {
        public RisenTransition(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return host.Size > 0 && !host.HasConditionEffect(ConditionEffects.Invincible);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
