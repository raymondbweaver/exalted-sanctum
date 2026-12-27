using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class TrenchCycle : Behavior
    {
        public sealed class Step
        {
            public int At;
            public Action<Entity, RealmTime, int> Act;
            public Step(int at, Action<Entity, RealmTime, int> act) { At = at; Act = act; }
        }

        private sealed class Clock { public int Ms = -1; public readonly int[] Fired; public Clock(int n) { Fired = new int[n]; } }

        private readonly double range;
        private readonly int period;
        private readonly Step[] steps;

        public TrenchCycle(double range, int period, params Step[] steps)
        {
            this.range = range;
            this.period = period;
            this.steps = steps;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Clock(steps.Length);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Clock ?? (Clock) (state = new Clock(steps.Length));
            if (range > 0 && host.GetNearestEntity(range, null) == null) { c.Ms = -1; return; }
            if (host.HasConditionEffect(ConditionEffects.Stunned)) return;
            int was = c.Ms;
            c.Ms = was < 0 ? 0 : c.Ms + time.thisTickTimes;
            for (int i = 0; i < steps.Length; i++)
            {
                int at = steps[i].At;
                Func<int, int> due = t => t < at ? 0 : (t - at) / period + 1;
                if (due(c.Ms) <= due(was)) continue;
                steps[i].Act(host, time, c.Fired[i]++);
            }
        }
    }

    internal static class Trench
    {
        internal static void Fan(Entity host, RealmTime time, int id, double first, int count, double gap)
        {
            ThessalFight.Fan(host, time, id, first, count, gap);
        }

        internal const double LeadS = 0.8;

        internal static double AimAt(Entity host, Entity p, double leadS)
        {
            double tx = p.X, ty = p.Y;
            var was = leadS > 0 ? p.TryGetHistory(LogicTicker.ExaltTickMs) : null;
            if (was != null)
            {
                double k = leadS * 1000.0 / LogicTicker.ExaltTickMs;
                tx += k * (p.X - was.Value.X);
                ty += k * (p.Y - was.Value.Y);
            }
            return Math.Atan2(ty - host.Y, tx - host.X) * 180 / Math.PI;
        }

        internal static double Aimed(Entity host, RealmTime time, int id, int count, double gap, double range, double fromAhead = 0,
            double leadS = 0)
        {
            var p = host.GetNearestEntity(range, null);
            if (p == null) return double.NaN;
            double a = AimAt(host, p, leadS);
            double x = host.X + fromAhead * Math.Cos(a * Math.PI / 180), y = host.Y + fromAhead * Math.Sin(a * Math.PI / 180);
            LibraryShots.Fire(host, id, x, y, a, time, count, gap);
            return a;
        }

        internal static void Flash(Entity host, float period, float cycles, uint colour)
        {
            LibraryShots.Flash(host, period, cycles, colour);
        }

        internal static Entity NearestOf(Entity host, string name, double range)
        {
            Entity best = null;
            double d = range * range;
            foreach (var e in host.Owner.Enemies.Values)
            {
                if (e.ObjectDesc == null || e.ObjectDesc.ObjectId != name) continue;
                double dd = e.DistSqr(host);
                if (dd <= d) { d = dd; best = e; }
            }
            return best;
        }

        internal static void HelperHp(Entity host)
        {
            var e = host as Enemy;
            if (e == null || e.MaxHP == 100) return;
            e.MaxHP = e.HP = 100;
            host.UpdateCount++;
        }

        internal static void Step(Entity host, double tx, double ty, double tilesPerSecond, int dt, double stopAt = 0)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= stopAt || d < 0.01) return;
            double step = Math.Min(d - stopAt, tilesPerSecond * dt / 1000.0);
            host.ValidateAndMove(host.X + (float) (dx / d * step), host.Y + (float) (dy / d * step));
            host.UpdateCount++;
        }
    }

    internal class CoralBombFuse : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int was = (int) state, ms = was + time.thisTickTimes;
            state = ms;
            if (was == 0) Trench.HelperHp(host);
            Func<int, bool> at = t => ms >= t && was < t;
            if (at(2010))
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.CircleTelegraph, TargetId = host.Id, PosA = new Position { X = 1f, Y = 0.8f }, Color = new ARGB(0xFFFFFFFF)
                }, null);
            if (at(2820)) host.SetPresentationStyle("SetSpriteBoom", time);
            if (at(3020))
            {
                Trench.Fan(host, time, 0, 180, 4, 90);
                double[][] side = { new[] { 0.0, -1, 180 }, new[] { 1.0, 0, 270 }, new[] { 0.0, 1, 0 }, new[] { -1.0, 0, 90 },
                                    new[] { 0.0, 1, 180 }, new[] { -1.0, 0, 270 }, new[] { 0.0, -1, 0 }, new[] { 1.0, 0, 90 } };
                foreach (var s in side) LibraryShots.Fire(host, 0, host.X + s[0], host.Y + s[1], s[2], time);
            }
            if (ms >= 3220 && host.Owner != null) host.Owner.LeaveWorld(host);
        }
    }

    internal class FishTargetHunt : Behavior
    {
        private sealed class Hunt { public int Ms; public Entity Prey; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Hunt(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var hunt = (Hunt) state;
            int was = hunt.Ms, ms = was + time.thisTickTimes;
            hunt.Ms = ms;
            if (was == 0) Trench.HelperHp(host);
            if (hunt.Prey == null || hunt.Prey.Owner != host.Owner) hunt.Prey = host.GetNearestEntity(30, null);
            if (ms >= 200 && was < 200) host.SetPresentationStyle("SetSearch", time);
            if (ms >= 200 && ms < 5250)
            {
                var p = hunt.Prey;
                if (p != null) Trench.Step(host, p.X, p.Y, 5.0, time.thisTickTimes);
            }
            if (ms >= 5260 && was < 5260) host.SetPresentationStyle("SetFound", time);
            if (ms >= 8300 && host.Owner != null) host.Owner.LeaveWorld(host);
        }
    }

    internal class BubbleHelperOrbit : Behavior
    {
        private sealed class Orbit { public int Ms; public double Angle = double.NaN; public int ShotWait = 1010; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Orbit(); host.Size = 1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var o = (Orbit) state;
            int dt = time.thisTickTimes;
            if (o.Ms == 0) Trench.HelperHp(host);
            o.Ms += dt;
            ThessalFight.Role role;
            float cx, cy;
            Entity thessal;
            int index;
            if (!ThessalFight.RoleOf(host, out role, out cx, out cy, out thessal, out index)) return;
            int size = o.Ms < 200 ? 60 : o.Ms < 400 ? 85 : 100;
            if (host.Size != size) { host.Size = size; host.UpdateCount++; }
            if (double.IsNaN(o.Angle)) o.Angle = Math.Atan2(host.Y - cy, host.X - cx);
            o.Angle -= 4.0 * dt / 1000 / 12.4;
            host.Move(cx + (float) (12.4 * Math.Cos(o.Angle)), cy + (float) (12.4 * Math.Sin(o.Angle)));
            host.UpdateCount++;
            if ((o.ShotWait -= dt) <= 0)
            {
                LibraryShots.Fire(host, 0, host.X, host.Y, 90, time);
                o.ShotWait += LogicTicker.ExaltTickMs;
            }
        }
    }

    internal class DeepSeaBeast : Behavior
    {
        private sealed class Beast
        {
            public int Ms, ShotWait;
            public bool Turned;
            public int TurnedAt;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Beast(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var b = (Beast) state;
            var e = host as Enemy;
            if (e == null || host.Owner == null) return;
            int dt = time.thisTickTimes, was = b.Ms;
            b.Ms += dt;
            ThessalFight.Role role;
            float cx, cy;
            Entity thessal;
            int index;
            bool hers = ThessalFight.RoleOf(host, out role, out cx, out cy, out thessal, out index);
            if (!hers) { RoomDeepSeaBeast.Tick(e, time); return; }
            Func<int, bool> at = t => b.Ms >= t && was < t;
            if (hers && role == ThessalFight.Role.Circle)
            {
                if (was == 0) { ThessalFight.On(host, ConditionEffectIndex.Invulnerable, true); host.Size = 1; }
                Grow(host, b.Ms, 10);
                if (at(2000)) Trench.Flash(host, 0.2f, 5f, 0xFF0000);
                int c = b.Ms - 4030;
                if (c < 0) return;
                int inCycle = c % 12130;
                if (inCycle < dt) Trench.Flash(host, 0.2f, 3f, 0xFF0000);
                if (inCycle >= 400 && inCycle < 400 + 9 * 1010 && (inCycle - 400) % 1010 < dt)
                {
                    Trench.Fan(host, time, 2, 270, 6, 30);
                    Trench.Fan(host, time, 2, 90, 6, 30);
                }
                if (inCycle >= 400 + 8 * 1010 + 200)
                {
                    int[][] pts = { new[] { 0, -10 }, new[] { 10, -10 }, new[] { 10, 0 }, new[] { 10, 10 }, new[] { 0, 10 }, new[] { -10, 10 }, new[] { -10, 0 }, new[] { -10, -10 } };
                    int k = (index * 2 + 1 + 2 * (c / 12130)) % 8;
                    Trench.Step(host, cx + pts[k][0], cy + pts[k][1], inCycle < 400 + 8 * 1010 + 2200 ? 4.0 : 1.0, dt);
                }
                return;
            }
            if (hers && role == ThessalFight.Role.Final)
            {
                if (was == 0) { ThessalFight.On(host, ConditionEffectIndex.Invulnerable, true); host.Size = 1; }
                Grow(host, b.Ms, 20);
                if (at(2200)) ThessalFight.On(host, ConditionEffectIndex.Invulnerable, false);
                if (!b.Turned && b.Ms >= 2 * LogicTicker.ExaltTickMs)
                {
                    int since = b.Ms - 5440;
                    double r = since < 0 || since / 5040 % 2 == 1 ? 3 : 6;
                    double a = Math.Atan2(host.Y - cy, host.X - cx) - 4.0 * dt / 1000 / r;
                    Trench.Step(host, cx + r * Math.Cos(a), cy + r * Math.Sin(a), 4.0, dt);
                }
            }
            if (!b.Turned && e.HP <= e.MaxHP * 0.25)
            {
                b.Turned = true;
                b.TurnedAt = b.Ms;
                Blasts(host, time);
                Trench.Flash(host, 0.2f, 3f, 0xFF0000);
                ThessalFight.On(host, ConditionEffectIndex.Invulnerable, true);
                ThessalFight.On(host, ConditionEffectIndex.Armored, true);
                b.ShotWait = 1000;
            }
            if (b.Turned)
            {
                if (b.Ms - b.TurnedAt >= 1200 && b.Ms - dt - b.TurnedAt < 1200) ThessalFight.On(host, ConditionEffectIndex.Invulnerable, false);
                var p = host.GetNearestEntity(20, null);
                if (p == null) return;
                Trench.Step(host, p.X, p.Y, 2.0, dt, 1);
                if ((b.ShotWait -= dt) <= 0) { Blasts(host, time); b.ShotWait += 1010; }
            }
        }

        private static void Grow(Entity host, int ms, int step)
        {
            int k = ms / LogicTicker.ExaltTickMs;
            int size = k == 0 ? 1 : Math.Min(150, 60 + step * (k - 1));
            if (host.Size != size) { host.Size = size; host.UpdateCount++; }
        }

        private static void Blasts(Entity host, RealmTime time)
        {
            var p = host.GetNearestEntity(20, null);
            if (p == null) return;
            double a = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            for (int id = 0; id <= 3; id++) LibraryShots.Fire(host, id, host.X, host.Y, a, time);
        }
    }

    internal class SlurpHome : Behavior
    {
        public const double TurretReach = 15;
        private readonly string kindA, kindB, turret;
        private readonly uint colour;

        private sealed class Home { public int Wait = 2000, FlashWait, Unguarded = -1; public bool Armour; public Random Random => wServer.logic.Behavior.Random; }

        public SlurpHome(string kindA, string kindB, string turret, uint colour)
        {
            this.kindA = kindA;
            this.kindB = kindB;
            this.turret = turret;
            this.colour = colour;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var r = wServer.logic.Behavior.Random;
                int n = 2 + r.Next(3);
                for (int i = 0; i < n; i++) Make(e.Host, r);
            };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Home(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var h = (Home) state;
            int dt = time.thisTickTimes;
            bool guarded = Trench.NearestOf(host, turret, TurretReach) != null;
            if (guarded && !h.Armour) { h.Armour = true; ThessalFight.On(host, ConditionEffectIndex.Armored, true); h.Unguarded = -1; }
            if (!guarded && h.Armour)
            {
                if (h.Unguarded < 0) h.Unguarded = 0;
                if ((h.Unguarded += dt) >= 200) { h.Armour = false; ThessalFight.On(host, ConditionEffectIndex.Armored, false); }
            }
            if (h.Armour && (h.FlashWait -= dt) <= 0) { Trench.Flash(host, 1f, 1f, colour); h.FlashWait += 1010; }
            if (host.GetNearestEntity(17, null) == null) return;
            if ((h.Wait -= dt) > 0) return;
            h.Wait = 7800 + h.Random.Next(23000 - 7800);
            int beside = 0;
            foreach (var e in host.Owner.Enemies.Values)
                if (e.ObjectDesc != null && (e.ObjectDesc.ObjectId == kindA || e.ObjectDesc.ObjectId == kindB) && e.DistSqr(host) < 12 * 12) beside++;
            for (int i = 0; i < 3 && beside < 6; i++, beside++) Make(host, h.Random);
        }

        private void Make(Entity host, Random r)
        {
            if (host.Owner == null) return;
            ThessalFight.Make(host, r.Next(2) == 0 ? kindA : kindB, host.X, host.Y);
        }
    }

    internal class NewSlurp : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int was = (int) state, ms = was + time.thisTickTimes;
            state = ms;
            if (ms >= 200 && was < 200) ThessalFight.On(host, ConditionEffectIndex.Invulnerable, true);
            if (ms >= 800 && was < 800) ThessalFight.On(host, ConditionEffectIndex.Invulnerable, false);
        }
    }

    internal class PinkSlurpBlast : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int) state;
            if (ms < 0)
            {
                if (host.GetNearestEntity(9, null) == null) return;
                Trench.Flash(host, 0.4f, 10f, 0xFF0000);
                state = 0;
                return;
            }
            int was = ms;
            ms += time.thisTickTimes;
            state = ms;
            if (ms >= 2000 && was < 2000) Trench.Fan(host, time, 0, 0, 5, 72);
            if (ms >= 2200 && host.Owner != null) host.Owner.LeaveWorld(host);
        }
    }

    internal class LastGasp : Behavior
    {
        private readonly Action<Entity, RealmTime> first, second;
        private readonly int afterMs;

        public LastGasp(Action<Entity, RealmTime> first, int afterMs, Action<Entity, RealmTime> second)
        {
            this.first = first;
            this.afterMs = afterMs;
            this.second = second;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int) state;
            var e = host as Enemy;
            if (ms < 0)
            {
                if (e == null || e.HP > 1) return;
                ThessalFight.On(host, ConditionEffectIndex.Invincible, true);
                first?.Invoke(host, time);
                state = 0;
                if (afterMs > 0) return;
                ms = -afterMs - 1;
            }
            int was = ms;
            ms += time.thisTickTimes;
            state = ms;
            if (ms >= afterMs && was < afterMs)
            {
                second?.Invoke(host, time);
                ThessalFight.On(host, ConditionEffectIndex.Invincible, false);
                e?.Death(time);
            }
        }
    }

    internal class InkThrow : Behavior
    {
        private sealed class Throws { public int Wait = 2000, Left, Gap; public Random Random => wServer.logic.Behavior.Random; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Throws(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var t = (Throws) state;
            int dt = time.thisTickTimes;
            var p = host.GetNearestEntity(10, null);
            if (p == null) return;
            if (t.Left == 0 && (t.Wait -= dt) <= 0) { t.Left = 1 + t.Random.Next(5); t.Gap = 0; t.Wait = 5500 + t.Random.Next(1800); }
            if (t.Left > 0 && (t.Gap -= dt) <= 0)
            {
                t.Left--;
                t.Gap = 400;
                float x = p.X, y = p.Y;
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw, TargetId = host.Id, PosA = new Position { X = x, Y = y }, PosB = new Position { X = host.X, Y = host.Y },
                    Color = new ARGB(0), Duration = 1.6f
                }, null);
                var owner = host.Owner;
                owner.Timers.Add(new WorldTimer(1600, (w, tt) =>
                {
                    if (w != owner) return;
                    Entity bubble = Entity.Resolve(w.Manager, "OT Ink Bubble");
                    bubble.Move(x, y);
                    w.EnterWorld(bubble);
                }));
            }
        }
    }

    internal class ClamWatch : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = false;
            host.SetPresentationStyle("HideHUD", time);
            ThessalFight.On(host, ConditionEffectIndex.Invincible, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            bool near = host.GetNearestEntity(4.5, null) != null;
            if (near && !(bool) state)
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw, TargetId = host.Id, PosA = new Position { X = host.X, Y = host.Y + 2 }, PosB = new Position { X = host.X, Y = host.Y },
                    Color = new ARGB(0x4E46C1), Duration = 1f
                }, null);
            state = near;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
