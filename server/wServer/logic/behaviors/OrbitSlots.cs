using System;
using System.Collections.Generic;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class OrbitSlots : CycleBehavior
    {
        private const string SlotKey = "OrbitSlot";
        private const double RadialShare = 0.6;

        private readonly float speed, radius, acquireRange;
        private readonly int slots;
        private readonly ushort target;
        private readonly bool reverse;

        public OrbitSlots(double speed, double radius, int slots, string target, double acquireRange = 40, bool reverse = false)
        {
            this.speed = (float)speed;
            this.radius = (float)radius;
            this.slots = Math.Max(1, slots);
            this.acquireRange = (float)acquireRange;
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.reverse = reverse;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            Entity centre = host.GetNearestEntity(acquireRange, target);
            if (centre == null) return;

            int slot = Slot(host, centre);
            var ring = Ring(host, centre, time, host.GetSpeed(speed));
            double angle = ring[1] + (reverse ? -1 : 1) * 2 * Math.PI * slot / slots;
            float x = (float)(ring[2] + Math.Cos(angle) * ring[4]), y = (float)(ring[3] + Math.Sin(angle) * ring[4]);
            if (x.CompareTo(host.X) != 0 || y.CompareTo(host.Y) != 0)
            {
                host.ValidateAndMove(x, y);
                host.UpdateCount++;
            }
            Status = CycleStatus.InProgress;
        }

        private int Slot(Entity host, Entity centre)
        {
            object held;
            if (host.StateStorage.TryGetValue(SlotKey, out held)) return (int)held % slots;
            var taken = new HashSet<int>();
            foreach (var kv in host.Owner.Enemies)
            {
                var e = kv.Value;
                if (e == host || e.ObjectType != host.ObjectType || e.HP <= 0 || !e.StateStorage.TryGetValue(SlotKey, out held)) continue;
                float dx = e.X - centre.X, dy = e.Y - centre.Y;
                if (dx * dx + dy * dy <= acquireRange * acquireRange) taken.Add((int)held);
            }
            int slot = 0;
            while (slot < slots - 1 && taken.Contains(slot)) slot++;
            host.StateStorage[SlotKey] = slot;
            return slot;
        }

        private double[] Ring(Entity host, Entity centre, RealmTime time, float tilesPerSec)
        {
            string key = "OrbitSlots:" + host.ObjectType;
            object o;
            double[] ring = centre.StateStorage.TryGetValue(key, out o) ? o as double[] : null;
            if (ring == null)
            {
                double dx = host.X - centre.X, dy = host.Y - centre.Y;
                ring = new[] { time.tickCount, dx == 0 && dy == 0 ? Random.NextDouble() * 2 * Math.PI : Math.Atan2(dy, dx), centre.X, centre.Y,
                    Math.Sqrt(dx * dx + dy * dy) };
                centre.StateStorage[key] = ring;
                return ring;
            }
            if (ring[0].CompareTo((double)time.tickCount) == 0) return ring;
            ring[0] = time.tickCount;
            double dt = time.thisTickTimes / 1000.0, step = tilesPerSec * dt;
            ring[1] += (reverse ? -1 : 1) * tilesPerSec / radius * dt;
            double mx = centre.X - ring[2], my = centre.Y - ring[3], m = Math.Sqrt(mx * mx + my * my);
            if (m <= step) { ring[2] = centre.X; ring[3] = centre.Y; }
            else { ring[2] += mx / m * step; ring[3] += my / m * step; }
            double open = RadialShare * step;
            ring[4] = ring[4] < radius ? Math.Min(radius, ring[4] + open) : Math.Max(radius, ring[4] - open);
            return ring;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
