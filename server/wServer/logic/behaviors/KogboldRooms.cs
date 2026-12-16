using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class KswAoeSpot : Behavior
    {
        private readonly float radius;
        private readonly int damage, everyMs, effectMs;
        private readonly double range;
        private readonly ConditionEffectIndex effect;

        public KswAoeSpot(double radius, int damage, int everyMs, double range, ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0)
        {
            this.radius = (float)radius;
            this.damage = damage;
            this.everyMs = everyMs;
            this.range = range;
            this.effect = effect;
            this.effectMs = effectMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = state == null ? 0 : (int)state;
            cool -= time.thisTickTimes;
            if (cool > 0) { state = cool; return; }
            if (host.GetNearestEntity(range, null) == null) { state = 0; return; }
            cool += everyMs;
            if (cool < 0) cool = 0;
            state = cool;
            SanctuaryBlast.Burst(host.Owner, new Position { X = host.X, Y = host.Y }, radius, damage, effect, effectMs, host);
        }
    }

    internal class KswWelder : Behavior
    {
        private const int EveryMs = 2010;
        private readonly double range;

        public KswWelder(double range)
        {
            this.range = range;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = state == null ? 0 : (int)state;
            cool -= time.thisTickTimes;
            if (cool > 0) { state = cool; return; }
            var p = host.GetNearestEntity(range, null);
            if (p == null) { state = 0; return; }
            state = Math.Max(0, cool + EveryMs);
            double aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, rad = aim * Math.PI / 180;
            double ox = -Math.Sin(rad) * 0.5, oy = Math.Cos(rad) * 0.5;
            for (int k = -1; k <= 1; k++)
            {
                LibraryShots.Fire(host, 0, host.X + ox * k, host.Y + oy * k, aim, time);
                LibraryShots.Fire(host, 0, host.X + ox * k, host.Y + oy * k, aim, time, 2, 80);
            }
        }
    }

    internal class KswSupervisor : Behavior
    {
        internal const int CycleMs = 8200, Beat = 200;
        private static readonly int[] RingAngles = { 210, 240, 240, 270, 270 };
        private readonly double range;

        public KswSupervisor(double range)
        {
            this.range = range;
        }

        private sealed class Cycle { public int Clock; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Cycle();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Cycle ?? new Cycle();
            state = c;
            int from = c.Clock, to = c.Clock + time.thisTickTimes;
            c.Clock = to % CycleMs;
            var p = host.GetNearestEntity(range, null);
            if (p == null) return;
            double aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            for (int at = 0; at < CycleMs * 2; at += Beat)
            {
                if (at < from || at >= to) continue;
                int t = at % CycleMs;
                if (t <= 4000 && t % 1000 == 0) LibraryShots.Fire(host, 1, host.X, host.Y, RingAngles[t / 1000], time, 6, 60);
                if (t >= 4000 && t <= 8000 && t % 400 == 0)
                    LibraryShots.Fire(host, 0, host.X, host.Y, aim, time, (t - 4000) / 400 % 2 == 0 ? 2 : 1, 20, true);
            }
        }
    }

    internal class KswSerpentHead : Behavior
    {
        internal const string SegmentsKey = "KswSegments";
        private const double FarAngle = 260;

        private sealed class Run { public int Clock; public int Volley = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Run ?? new Run();
            state = r;
            object o;
            var segs = host.StateStorage.TryGetValue(SegmentsKey, out o) ? o as List<Entity> : null;
            bool chain = segs != null && segs.Any(s => s.Owner == host.Owner && s.Owner != null);
            KogboldSteamworks.Hold(host, ConditionEffectIndex.Invulnerable, chain);
            if (segs == null) return;
            var p = host.GetNearestEntity(30, null);
            r.Clock += time.thisTickTimes;
            if (chain)
            {
                if (r.Clock < 1210) return;
                if (p == null) { r.Clock = 1210; return; }
                r.Clock -= 1210;
                double aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
                bool near = Math.Sqrt((p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y)) <= 20;
                LibraryShots.Fire(host, 1, host.X, host.Y, near ? aim : FarAngle, time, 5, 50);
                return;
            }
            if (r.Clock < 400) return;
            r.Clock -= 400;
            if (p == null) return;
            r.Volley++;
            double bearing = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI + 15 * (r.Volley + 1);
            LibraryShots.Fire(host, 1, host.X, host.Y, bearing, time, 4, 90, true);
            if (r.Volley > 0) LibraryShots.Fire(host, 0, host.X, host.Y, bearing + 30, time, 4, 90, true);
        }
    }
}
// Last modified by raymond at 7:34 PM EST December 15th, 2026
