using System;
using System.Runtime.CompilerServices;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class TrenchEvery : Behavior
    {
        private readonly double range;
        private readonly int period;
        private readonly Action<Entity, RealmTime> act;

        public TrenchEvery(double range, int period, Action<Entity, RealmTime> act)
        {
            this.range = range;
            this.period = period;
            this.act = act;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int wait = Math.Max(0, (int) state - time.thisTickTimes);
            if (wait == 0 && !host.HasConditionEffect(ConditionEffects.Stunned) && host.GetNearestEntity(range, null) != null)
            {
                act(host, time);
                wait = period;
            }
            state = wait;
        }
    }

    internal static class RoomDeepSeaBeast
    {
        public const int Size = 150;
        public const double TurnAt = 0.5, ChaseRange = 8, ShotRange = 12, ChaseTps = 4.0, IdleTps = 1.35, DriftTps = 1.15, Ahead = 0.8;
        public const int BlastMs = 1610, RingMs = 2020, FirstRingMs = 1000, ArmourAtMs = 200, ArmourForMs = 2000;

        private sealed class Room
        {
            public int Ms, ShotWait, RingWait, TurnedAt = -1;
            public float SpotX, SpotY;
            public double ToX = double.NaN, ToY;
            public Random Random => wServer.logic.Behavior.Random;
        }

        private static readonly ConditionalWeakTable<Entity, Room> rooms = new ConditionalWeakTable<Entity, Room>();

        internal static bool Turned(Entity host)
        {
            Room r;
            return rooms.TryGetValue(host, out r) && r.TurnedAt >= 0;
        }

        internal static void Tick(Enemy host, RealmTime time)
        {
            Room r;
            if (!rooms.TryGetValue(host, out r))
            {
                r = new Room { SpotX = host.X, SpotY = host.Y };
                r.ShotWait = r.Random.Next(BlastMs);
                rooms.Add(host, r);
            }
            if (host.Size != Size) { host.Size = Size; host.UpdateCount++; }
            int dt = time.thisTickTimes, was = r.Ms;
            r.Ms += dt;
            var p = host.GetNearestEntity(ShotRange, null);

            if (r.TurnedAt < 0)
            {
                if (p != null && p.Dist(host) <= ChaseRange) Trench.Step(host, p.X, p.Y, ChaseTps, dt, 1);
                else Idle(host, r, dt, IdleTps, 1.5);
                if (p != null && (r.ShotWait -= dt) <= 0)
                {
                    r.ShotWait += BlastMs;
                    double a = Math.Atan2(p.Y - host.Y, p.X - host.X);
                    double x = host.X + Ahead * Math.Cos(a), y = host.Y + Ahead * Math.Sin(a);
                    for (int id = 0; id <= 3; id++) LibraryShots.Fire(host, id, x, y, a * 180 / Math.PI, time);
                }
                if (host.HP <= host.MaxHP * TurnAt)
                {
                    r.TurnedAt = r.Ms;
                    r.RingWait = FirstRingMs;
                    Trench.Flash(host, 1f, 2f, 0xFF0000);
                }
                return;
            }

            int since = r.Ms - r.TurnedAt, before = was - r.TurnedAt;
            if (since >= ArmourAtMs && before < ArmourAtMs)
            {
                ThessalFight.On(host, ConditionEffectIndex.Invulnerable, true);
                ThessalFight.On(host, ConditionEffectIndex.Armored, true);
            }
            if (since >= ArmourAtMs + ArmourForMs && before < ArmourAtMs + ArmourForMs)
                ThessalFight.On(host, ConditionEffectIndex.Invulnerable, false);
            if ((r.RingWait -= dt) <= 0)
            {
                r.RingWait += RingMs;
                Trench.Fan(host, time, 2, 270, 6, 30);
                Trench.Fan(host, time, 2, 90, 6, 30);
            }
            if (p != null && p.Dist(host) <= 4) Trench.Step(host, p.X, p.Y, DriftTps, dt, 1);
            else Idle(host, r, dt, DriftTps, 6);
        }

        private static void Idle(Enemy host, Room r, int dt, double tps, double reach)
        {
            if (double.IsNaN(r.ToX) || Math.Abs(host.X - r.ToX) + Math.Abs(host.Y - r.ToY) < 0.1)
            {
                double a = r.Random.NextDouble() * 2 * Math.PI, d = r.Random.NextDouble() * reach;
                r.ToX = r.SpotX + d * Math.Cos(a);
                r.ToY = r.SpotY + d * Math.Sin(a);
            }
            float bx = host.X, by = host.Y;
            Trench.Step(host, r.ToX, r.ToY, tps, dt);
            if (host.X.CompareTo(bx) == 0 && host.Y.CompareTo(by) == 0) r.ToX = double.NaN;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
