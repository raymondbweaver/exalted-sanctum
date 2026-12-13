using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {
        private const float HitCell = 2f;
        private const int HitBuckets = 1024;
        private readonly List<WorldObject> hitEnemies = new List<WorldObject>();
        private readonly List<int> hitOrder = new List<int>();
        private int[] hitNext = new int[256];
        private readonly int[] hitHead = new int[HitBuckets];
        private float hitWidest;
        private bool hitIndexBuilt;

        private static int Bucket(int cx, int cy) { return (cx * 73856093 ^ cy * 19349663) & (HitBuckets - 1); }

        private void BuildHitIndex()
        {
            hitIndexBuilt = true;
            hitEnemies.Clear(); hitOrder.Clear();
            for (int i = 0; i < HitBuckets; i++) hitHead[i] = -1;
            hitWidest = 0.5f;
            var all = world.Objects;
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (e.Info == null || !e.Info.IsEnemy) continue;
                int n = hitEnemies.Count;
                if (n >= hitNext.Length) System.Array.Resize(ref hitNext, hitNext.Length * 2);
                hitEnemies.Add(e); hitOrder.Add(i);
                int h = Bucket(Mathf.FloorToInt(e.Position.x / HitCell), Mathf.FloorToInt(e.Position.y / HitCell));
                hitNext[n] = hitHead[h]; hitHead[h] = n;
                if (e.Info.Class != "Wall") hitWidest = Mathf.Max(hitWidest, HitHalf(e));
            }
        }

        private WorldObject IndexedHit(Vector2 at, ProjectileInfo shot, HashSet<int> skip)
        {
            if (!hitIndexBuilt) BuildHitIndex();
            float reach = Mathf.Max(0.5f, hitWidest * (shot != null ? shot.CollisionMult : 1f));
            WorldObject best = null;
            float bestD = float.MaxValue;
            int bestOrder = int.MaxValue;
            int x0 = Mathf.FloorToInt((at.x - reach) / HitCell), x1 = Mathf.FloorToInt((at.x + reach) / HitCell);
            int y0 = Mathf.FloorToInt((at.y - reach) / HitCell), y1 = Mathf.FloorToInt((at.y + reach) / HitCell);
            for (int cx = x0; cx <= x1; cx++)
                for (int cy = y0; cy <= y1; cy++)
                    for (int j = hitHead[Bucket(cx, cy)]; j >= 0; j = hitNext[j])
                    {
                        var e = hitEnemies[j];
                        if (e.Dead || (skip != null && skip.Contains(e.Id)) || OutOfHitList(e)) continue;
                        int hpNow;
                        if (e.Stats.TryGetValue(StatsType.HP, out hpNow) && hpNow <= 0) continue;
                        float dx = e.Position.x - at.x, dy = e.Position.y - at.y;
                        float half = e.Info.Class == "Wall" ? 0.5f : HitHalf(e, shot);
                        if (Mathf.Abs(dx) > half || Mathf.Abs(dy) > half) continue;
                        float d = dx * dx + dy * dy;
                        int order = hitOrder[j];
                        if (d < bestD || (d.CompareTo(bestD) == 0 && order < bestOrder)) { bestD = d; best = e; bestOrder = order; }
                    }
            return best;
        }

        private WorldObject IndexedLaserHit(Bullet b)
        {
            if (!hitIndexBuilt) BuildHitIndex();
            var dir = new Vector2(Mathf.Cos(b.Angle), Mathf.Sin(b.Angle));
            var end = b.Start + dir * b.Info.LaserDistance;
            float half = b.Info.SizePercent / 100f * 0.5f;
            WorldObject best = null;
            float bestD = float.MaxValue;
            int bestOrder = int.MaxValue;
            int x0 = Mathf.FloorToInt((Mathf.Min(b.Start.x, end.x) - half) / HitCell), x1 = Mathf.FloorToInt((Mathf.Max(b.Start.x, end.x) + half) / HitCell);
            int y0 = Mathf.FloorToInt((Mathf.Min(b.Start.y, end.y) - half) / HitCell), y1 = Mathf.FloorToInt((Mathf.Max(b.Start.y, end.y) + half) / HitCell);
            if ((long)(x1 - x0 + 1) * (y1 - y0 + 1) > HitBuckets) return FindLaserHit(b);
            for (int cx = x0; cx <= x1; cx++)
                for (int cy = y0; cy <= y1; cy++)
                    for (int j = hitHead[Bucket(cx, cy)]; j >= 0; j = hitNext[j])
                    {
                        var e = hitEnemies[j];
                        if (e.Dead || b.Hit.Contains(e.Id) || OutOfHitList(e)) continue;
                        int hpNow;
                        if (e.Stats.TryGetValue(StatsType.HP, out hpNow) && hpNow <= 0) continue;
                        if (!InLaser(b.Start, b.Angle, b.Info, e.Position)) continue;
                        float d = (e.Position - b.Start).sqrMagnitude;
                        int order = hitOrder[j];
                        if (d < bestD || (d.CompareTo(bestD) == 0 && order < bestOrder)) { bestD = d; best = e; bestOrder = order; }
                    }
            return best;
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
