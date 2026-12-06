using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{

    internal class GoblinVillage : Behavior
    {
        private readonly ushort bush;
        private readonly double inner, outer;

        public GoblinVillage(string bush, double inner, double outer)
        {
            this.bush = BehaviorDb.InitGameData.IdToObjectType[bush];
            this.inner = inner;
            this.outer = outer;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null || host.Owner == null) return;
            state = true;
            World world = host.Owner;
            double cx = Math.Floor(host.X) + 0.5, cy = Math.Floor(host.Y) + 0.5;
            int reach = (int)Math.Ceiling(outer) + 1;
            for (int ty = (int)cy - reach; ty <= (int)cy + reach; ty++)
                for (int tx = (int)cx - reach; tx <= (int)cx + reach; tx++)
                {
                    double d = Math.Sqrt((tx + 0.5 - cx) * (tx + 0.5 - cx) + (ty + 0.5 - cy) * (ty + 0.5 - cy));
                    if (d < inner || d > outer) continue;
                    if (tx < 0 || ty < 0 || tx >= world.Map.Width || ty >= world.Map.Height || world.Map[tx, ty].TileId == 0xff) continue;
                    Entity e = Entity.Resolve(world.Manager, bush);
                    e.Move(tx + 0.5f, ty + 0.5f);
                    world.EnterWorld(e);
                }
        }
    }

    internal enum GoblinWalkKind
    {
        Circle,
        Home,
        Jitter
    }

    internal class GoblinWalk : CycleBehavior
    {
        private readonly GoblinWalkKind kind;
        private readonly double speed, radius;
        private readonly int afterMs;

        private sealed class Walk { public int Ms, PickMs, WX, WY; }

        public GoblinWalk(GoblinWalkKind kind, double tilesPerSecond, double radius = 0, int afterMs = 0)
        {
            this.kind = kind;
            speed = tilesPerSecond;
            this.radius = radius;
            this.afterMs = afterMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Walk();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = state as Walk ?? (Walk)(state = new Walk());
            Status = CycleStatus.NotStarted;
            int dt = time.thisTickTimes;
            w.Ms += dt;
            var enemy = host as Enemy;
            if (w.Ms < afterMs || enemy == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double step = speed * (host.HasConditionEffect(ConditionEffects.Slowed) ? 0.5 : 1) * dt / 1000.0;
            float cx = enemy.SpawnPoint.X, cy = enemy.SpawnPoint.Y;
            double dx = host.X - cx, dy = host.Y - cy, r = Math.Sqrt(dx * dx + dy * dy);
            float nx, ny;
            switch (kind)
            {
                case GoblinWalkKind.Circle:
                {
                    double a = r < 0.01 ? 0 : Math.Atan2(dy, dx);
                    double nr = r + Math.Max(-step, Math.Min(step, radius - r));
                    double na = a - step / Math.Max(0.5, nr);
                    nx = (float)(cx + nr * Math.Cos(na));
                    ny = (float)(cy + nr * Math.Sin(na));
                    break;
                }
                case GoblinWalkKind.Home:
                    if (r < 0.001) return;
                    if (r <= step) { nx = cx; ny = cy; }
                    else { nx = (float)(host.X - dx / r * step); ny = (float)(host.Y - dy / r * step); }
                    break;
                default:
                    w.PickMs -= dt;
                    if (w.PickMs <= 0)
                    {
                        w.PickMs += LogicTicker.ExaltTickMs;
                        if (w.PickMs <= 0) w.PickMs = LogicTicker.ExaltTickMs;
                        do
                        {
                            w.WX = Random.Next(-1, 2);
                            w.WY = Random.Next(-1, 2);
                        } while (w.WX == 0 && w.WY == 0);
                    }
                    nx = (float)(host.X + w.WX * step);
                    ny = (float)(host.Y + w.WY * step);
                    break;
            }
            if (host.ValidateAndMove(nx, ny)) host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }

    internal class GoblinToss : Behavior
    {
        private readonly ushort child;
        private readonly int count, flightMs, firstMs, everyMs;
        private readonly double radius, startDeg, stepDeg;

        private sealed class Progress { public int Cool, Laps; }

        public GoblinToss(string child, int count, double radius, double startDeg, double stepDeg, int flightMs, int firstMs, int everyMs)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.count = count;
            this.radius = radius;
            this.startDeg = startDeg;
            this.stepDeg = stepDeg;
            this.flightMs = flightMs;
            this.firstMs = firstMs;
            this.everyMs = everyMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Progress { Cool = firstMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = state as Progress ?? (Progress)(state = new Progress { Cool = firstMs });
            p.Cool -= time.thisTickTimes;
            while (p.Cool <= 0)
            {
                Throw(host, p.Laps++);
                p.Cool += everyMs;
            }
        }

        private void Throw(Entity host, int lap)
        {
            World world = host.Owner;
            if (world == null) return;
            var from = new Position { X = host.X, Y = host.Y };
            for (int i = 0; i < count; i++)
            {
                double a = (startDeg + stepDeg * lap + 360.0 * i / count) * Math.PI / 180;
                var at = new Position { X = host.X + (float)(radius * Math.Cos(a)), Y = host.Y + (float)(radius * Math.Sin(a)) };
                world.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw,
                    Color = new ARGB(0xffffc600),
                    TargetId = host.Id,
                    PosA = at,
                    PosB = from,
                    Duration = flightMs / 1000f
                }, null);
                var terrain = (host as Enemy)?.Terrain;
                world.Timers.Add(new WorldTimer(flightMs, (w, t) =>
                {
                    Entity e = Entity.Resolve(w.Manager, child);
                    e.Move(at.X, at.Y);
                    if (e is Enemy && terrain != null) ((Enemy)e).Terrain = terrain.Value;
                    w.EnterWorld(e);
                }));
            }
        }
    }

    internal class GoblinBurn : Behavior
    {
        private const string BurnKey = "GoblinBurning";
        private readonly ushort bush;
        private readonly double radius;
        private readonly int delayMs;

        public GoblinBurn(string bush, double radius, int delayMs)
        {
            this.bush = BehaviorDb.InitGameData.IdToObjectType[bush];
            this.radius = radius;
            this.delayMs = delayMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            World world = host.Owner;
            if (world == null) return;
            double r2 = radius * radius;
            foreach (Entity e in world.EnemiesCollision.HitTest(host.X, host.Y, radius))
            {
                if (e.ObjectType != bush || e.Owner != world || e.StateStorage.ContainsKey(BurnKey)) continue;
                double dx = e.X - host.X, dy = e.Y - host.Y;
                if (dx * dx + dy * dy > r2) continue;
                e.StateStorage[BurnKey] = true;
                Entity burnt = e;
                world.Timers.Add(new WorldTimer(delayMs, (w, t) =>
                {
                    if (burnt.Owner == w) w.LeaveWorld(burnt);
                }));
            }
        }
    }

    internal class GoblinRingVolley : Behavior, IShootsProjectiles
    {
        private readonly int id, points, count, afterMs;
        private readonly double pointRadius, pointStartDeg, gapDeg, firstDeg;

        public GoblinRingVolley(int id, int points, double pointRadius, double pointStartDeg, int count, double gapDeg, double firstDeg, int afterMs)
        {
            this.id = id;
            this.points = points;
            this.pointRadius = pointRadius;
            this.pointStartDeg = pointStartDeg;
            this.count = count;
            this.gapDeg = gapDeg;
            this.firstDeg = firstDeg;
            this.afterMs = afterMs;
        }

        public System.Collections.Generic.IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = afterMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int)) return;
            int cool = (int)state - time.thisTickTimes;
            if (cool > 0) { state = cool; return; }
            state = false;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null || host.Owner == null) return;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            double first = firstDeg * Math.PI / 180, gap = gapDeg * Math.PI / 180;
            for (int k = 0; k < points; k++)
            {
                double a = (pointStartDeg + 360.0 * k / points) * Math.PI / 180;
                var pos = new Position { X = host.X + (float)(pointRadius * Math.Cos(a)), Y = host.Y + (float)(pointRadius * Math.Sin(a)) };
                byte bullet = 0;
                for (int i = 0; i < count; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(first + gap * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) bullet = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = bullet, OwnerId = host.Id, Position = pos, Angle = (float)first, Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType, AngleIncrement = (float)gap, NumShots = (byte)count
                }, null);
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
