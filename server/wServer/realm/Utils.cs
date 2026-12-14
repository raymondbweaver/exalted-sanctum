using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer
{
    internal static class EntityUtils
    {
        public static double DistSqr(this Entity a, Entity b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return dx*dx + dy*dy;
        }

        public static double Dist(this Entity a, Entity b)
        {
            return Math.Sqrt(a.DistSqr(b));
        }

        public static bool AnyPlayerNearby(this Entity entity)
        {
            foreach (Entity i in entity.Owner.PlayersCollision.HitTest(entity.X, entity.Y, 16))
            {
                if (i.Dist(entity) < 16*16)
                    return true;
            }
            return false;
        }

        public static bool AnyPlayerNearby(this World world, double x, double y)
        {
            foreach (Entity i in world.PlayersCollision.HitTest(x, y, 16))
            {
                if (MathsUtils.Dist(i.X, i.Y, x, y) < 16*16)
                    return true;
            }
            return false;
        }

        public static Entity GetNearestEntity(this Entity entity, double dist, ushort? objType)
        {
            if (!entity.IsValid()) return null;

            Entity ret = null;
            double best = dist * dist, ex = entity.X, ey = entity.Y;
            if (objType == null)
                foreach (Entity i in entity.Owner.PlayersCollision.HitTest(ex, ey, dist))
                {
                    double dx = i.X - ex, dy = i.Y - ey, d = dx * dx + dy * dy;
                    if (d >= best || !i.IsValid() || !(i as IPlayer).IsVisibleToEnemy()) continue;
                    best = d; ret = i;
                }
            else
            {
                var map = entity.Owner.EnemiesCollision;
                List<CollisionNode<Entity>> same;
                if (FewerOfType(map, ex, ey, dist, objType.Value, out same))
                {
                    if (same == null) return null;
                    for (int k = 0; k < same.Count; k++)
                    {
                        var i = (Entity) same[k].Parent;
                        double dx = i.X - ex, dy = i.Y - ey, d = dx * dx + dy * dy;
                        if (d >= best || !i.IsValid()) continue;
                        best = d; ret = i;
                    }
                    return ret;
                }
                foreach (Entity i in map.HitTest(ex, ey, dist))
                {
                    double dx = i.X - ex, dy = i.Y - ey, d = dx * dx + dy * dy;
                    if (d >= best || !i.IsValid() || i.ObjectType != objType.Value) continue;
                    best = d; ret = i;
                }
            }
            return ret;
        }

        private static bool FewerOfType(CollisionMap<Entity> map, double x, double y, double dist, ushort objType, out List<CollisionNode<Entity>> same)
        {
            same = map.OfType(objType);
            return (same == null ? 0 : same.Count) < map.ChunksWithin(x, y, dist);
        }

        public static IEnumerable<Entity> GetNearestEntities(this Entity entity, double dist, ushort? objType)
        {
            if (!entity.IsValid()) yield break;

            if (objType == null)
                foreach (Entity i in entity.Owner.PlayersCollision.HitTest(entity.X, entity.Y, dist))
                {
                    if (!i.IsValid() || !(i as IPlayer).IsVisibleToEnemy()) continue;
                    if (i.Dist(entity) < dist)
                        yield return i;
                }
            else
                foreach (Entity i in entity.Owner.EnemiesCollision.HitTest(entity.X, entity.Y, dist))
                {
                    if (!i.IsValid() || i.ObjectType != objType.Value) continue;
                    if (i.Dist(entity) < dist)
                        yield return i;
                }
        }

        public static Entity GetNearestEntity(this Entity entity, double dist, bool players, Predicate<Entity> predicate = null)
        {
            if (entity.Owner == null) return null;
            Entity ret = null;
            if (players)
                foreach (Entity i in entity.Owner.PlayersCollision.HitTest(entity.X, entity.Y, dist))
                {
                    if (!i.IsValid() || !(i as IPlayer).IsVisibleToEnemy() || i == entity) continue;
                    double d = i.Dist(entity);
                    if (d < dist)
                    {
                        if (predicate != null && !predicate(i))
                            continue;
                        dist = d;
                        ret = i;
                    }
                }
            else
                foreach (Entity i in entity.Owner.EnemiesCollision.HitTest(entity.X, entity.Y, dist))
                {
                    if (!i.IsValid() || i == entity) continue;
                    double d = i.Dist(entity);
                    if (d < dist)
                    {
                        if (predicate != null && !predicate(i))
                            continue;
                        dist = d;
                        ret = i;
                    }
                }
            return ret;
        }
        

        public static Entity GetNearestEntityByGroup(this Entity entity, double dist, string group)
        {
            return entity.GetNearestEntitiesByGroup(dist, group).FirstOrDefault();
        }

        public static IEnumerable<Entity> GetNearestEntitiesByGroup(this Entity entity, double dist, string group)
        {
            if (!entity.IsValid()) yield break;
            foreach (Entity i in entity.Owner.EnemiesCollision.HitTest(entity.X, entity.Y, dist))
            {
                if (!i.IsValid() || i.ObjectDesc == null || i.ObjectDesc.Group != group) continue;
                if (i.Dist(entity) < dist)
                    yield return i;
            }
        }

        public static int CountEntity(this Entity entity, double dist, ushort? objType)
        {
            if (!entity.IsValid()) return 0;
            int ret = 0;
            if (objType == null)
                foreach (Entity i in entity.Owner.PlayersCollision.HitTest(entity.X, entity.Y, dist))
                {
                    if (!i.IsValid() || !(i as IPlayer).IsVisibleToEnemy()) continue;
                    if (i.Dist(entity) < dist)
                        ret++;
                }
            else
            {
                var map = entity.Owner.EnemiesCollision;
                List<CollisionNode<Entity>> same;
                if (FewerOfType(map, entity.X, entity.Y, dist, objType.Value, out same))
                {
                    if (same != null)
                        for (int k = 0; k < same.Count; k++)
                        {
                            var i = (Entity) same[k].Parent;
                            if (i.IsValid() && i.Dist(entity) < dist) ret++;
                        }
                    return ret;
                }
                foreach (Entity i in map.HitTest(entity.X, entity.Y, dist))
                {
                    if (!i.IsValid() || i.ObjectType != objType.Value) continue;
                    if (i.Dist(entity) < dist)
                        ret++;
                }
            }
            return ret;
        }

        public static int CountEntity(this Entity entity, double dist, string group)
        {
            if (!entity.IsValid()) return 0;
            int ret = 0;
            foreach (Entity i in entity.Owner.EnemiesCollision.HitTest(entity.X, entity.Y, dist))
            {
                if (!i.IsValid() || i.ObjectDesc == null || i.ObjectDesc.Group != group) continue;
                if (i.Dist(entity) < dist)
                    ret++;
            }
            return ret;
        }

        public static float GetSpeed(this Entity entity, float spd)
        {
            return 5.55f*spd + 0.74f;
        }

        public static bool ValidateAndMove(this Entity entity, float x, float y)
        {
            float ex = entity.X, ey = entity.Y, nx, ny;
            int cx = (int) ex, cy = (int) ey;
            if (StepValid(entity, x, y, cx, cy)) { nx = x; ny = y; }
            else if (StepValid(entity, ex, y, cx, cy)) { nx = ex; ny = y; }
            else if (StepValid(entity, x, ey, cx, cy)) { nx = x; ny = ey; }
            else return false;
            entity.Move(nx, ny);
            return true;
        }

        private static bool StepValid(Entity entity, float vx, float vy, int cx, int cy)
        {
            return entity.Validate(vx, vy) ||
                (int) vx == cx && (int) vy == cy && entity.IsValid() && !entity.HasConditionEffect(ConditionEffects.Paralyzed);
        }

        public static bool Validate(this Entity entity, float x, float y)
        {
            if (!entity.IsValid() || entity.HasConditionEffect(ConditionEffects.Paralyzed)) return false;
            if (x < 0 || x >= entity.Owner.Map.Width ||
                y < 0 || y >= entity.Owner.Map.Height)
                return false;
            if (!entity.Owner.IsPassable((int) x, (int) y, entity.ObjectDesc != null && entity.ObjectDesc.Enemy, moving: true)) return false;

            return true;
        }

        public static void AOE(this Entity entity, float radius, ushort? objType, Action<Entity> callback)
        {
            if (!entity.IsValid()) return;
            if (objType == null)
                foreach (Entity i in entity.Owner.PlayersCollision.HitTest(entity.X, entity.Y, radius))
                {
                    if (!i.IsValid()) continue;
                    if (i.Dist(entity) < radius)
                        callback(i);
                }
            else
                foreach (Entity i in entity.Owner.EnemiesCollision.HitTest(entity.X, entity.Y, radius))
                {
                    if (i.ObjectType != objType.Value || !i.IsValid()) continue;
                    if (i.Dist(entity) < radius)
                        callback(i);
                }
        }

        public static void AOE(this Entity entity, float radius, bool players, Action<Entity> callback)
        {
            if (players)
                foreach (Entity i in entity.Owner.PlayersCollision.HitTest(entity.X, entity.Y, radius))
                {
                    if (!i.IsValid() || !(i is Player)) continue;
                    if (i.Dist(entity) < radius)
                        callback(i);
                }
            else
                foreach (Entity i in entity.Owner.EnemiesCollision.HitTest(entity.X, entity.Y, radius))
                {

                    if (!i.IsValid() || !(i is Enemy)) continue;
                    if (i.Dist(entity) < radius)
                        callback(i);
                }
        }

        public static void AOE(this World world, Position pos, float radius, bool players, Action<Entity> callback)
        {
            if (players)
                foreach (Entity i in world.PlayersCollision.HitTest(pos.X, pos.Y, radius))
                {
                    if (!i.IsValid() || !(i is Player)) continue;
                    if (MathsUtils.Dist(i.X, i.Y, pos.X, pos.Y) < radius)
                        callback(i);
                }
            else
                foreach (Entity i in world.EnemiesCollision.HitTest(pos.X, pos.Y, radius))
                {
                    if (!i.IsValid() || !(i is Enemy)) continue;
                    if (MathsUtils.Dist(i.X, i.Y, pos.X, pos.Y) < radius)
                        callback(i);
                }
        }

        public static void FoesAOE(this World world, Position pos, float radius, Action<IPlayer> callback)
        {
            var hit = new List<IPlayer>();
            float near = radius + Player.AoeCandidateSlack;
            foreach (Entity i in world.PlayersCollision.HitTest(pos.X, pos.Y, near))
            {
                if (!i.IsValid() || !(i is IPlayer)) continue;
                double d = MathsUtils.Dist(i.X, i.Y, pos.X, pos.Y);
                if (d < near && i is Player && ((Player)i).HoldAoe(pos, radius, callback)) continue;
                if (d < radius) hit.Add((IPlayer)i);
            }
            foreach (var i in hit)
                callback(i);
        }
    }

    internal static class ItemUtils
    {
        public static bool AuditItem(this IContainer container, Item item, int slot)
        {
            return item == null || container.SlotTypes[slot] == 10 || item.SlotType == container.SlotTypes[slot];
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
