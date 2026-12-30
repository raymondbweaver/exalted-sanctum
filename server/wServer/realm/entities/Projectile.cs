using System;
using log4net;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using db;

namespace wServer.realm.entities
{
    public interface IProjectileOwner
    {
        Projectile[] Projectiles { get; }
        Entity Self { get; }
    }

    public class Projectile : Entity
    {
        private HashSet<Entity> hitted;
        private bool Hitted(Entity e) { return hitted != null && hitted.Contains(e); }
        private void AddHit(Entity e) { (hitted ?? (hitted = new HashSet<Entity>())).Add(e); }
        private CollisionMap<Entity> collisionMap;

        public Projectile(RealmManager manager, ProjectileDesc desc)
            : base(manager, manager.GameData.IdToObjectType[desc.ObjectId])
        {
            Descriptor = desc;
            Path = desc.Path;
            LifetimeMS = desc.LifetimeMS;
        }

        public ExaltedSanctum.Protocol.ProjectilePath Path { get; private set; }
        public float LifetimeMS { get; private set; }

        public void Boost(float speedMult, float lifeMult)
        {
            Path = Descriptor.Path.Boosted(speedMult, lifeMult);
            LifetimeMS = Descriptor.LifetimeMS * lifeMult;
        }

        private static readonly ILog log = LogManager.GetLogger(typeof(Projectile));
        public IProjectileOwner ProjectileOwner { get; set; }
        public byte ProjectileId { get; set; }
        public ushort Container { get; set; }
        public int Damage { get; set; }
        public int SlotId { get; set; }

        public long BeginTime { get; set; }
        internal long FlownMs;
        public Position BeginPos { get; set; }
        public float Angle { get; set; }

        public ProjectileDesc Descriptor { get; set; }

        public void Destroy(bool immediate)
        {
            if (!immediate)
                Manager.Logic.AddPendingAction(_ => Destroy(true), PendingPriority.Destruction);
            if (Owner != null)
            {
                NoteEnd();
                if (ProjectileOwner is Player)
                    (ProjectileOwner as Player).FameCounter.RemoveProjectile(this);
                if (ProjectileOwner != null && ProjectileOwner.Self is Enemy && !cancelled) Player.EnemyShotEnded(this);
                var world = Owner;
                Owner.LeaveWorld(this);
                RetireShot(this, world);
            }
        }

        private bool cancelled;
        internal void Cancel()
        {
            cancelled = true;
            NoteStop("cancelled");
            Destroy(true);
        }

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<long, string> ends = new System.Collections.Concurrent.ConcurrentDictionary<long, string>();
        private string endedBy;

        [System.Diagnostics.Conditional("EXALTEDSANCTUM_TEST")]
        private void NoteStop(string what) { endedBy = what; }

        [System.Diagnostics.Conditional("EXALTEDSANCTUM_TEST")]
        private void NoteEnd()
        {
            var by = ProjectileOwner == null ? null : ProjectileOwner.Self as Enemy;
            if (by == null) return;
            if (ends.Count > 5000) ends.Clear();
            ends[World.ShotKey(by.Id, ProjectileId)] = string.Format("{0} {1} ms into its flight, last at {2:0.0},{3:0.0}", endedBy ?? "ended", FlownMs, X, Y);
        }

        public static string EndOf(int ownerId, byte bulletId)
        {
            string how;
            return ends.TryGetValue(World.ShotKey(ownerId, bulletId), out how) ? how : null;
        }

        public Position GetPosition(long elapsedTicks)
        {
            double x, y;
            Path.Position(BeginPos.X, BeginPos.Y, Angle, ProjectileId, elapsedTicks, out x, out y);
            return new Position {X = (float) x, Y = (float) y};
        }

        public bool BlockedBefore(float x, float y)
        {
            var world = Owner ?? lastWorld;
            if (world == null || world.Map == null) return false;
            if (float.IsNaN(x) || float.IsNaN(y)) return Blocked("nowhere", x, y);
            float dx = x - BeginPos.X, dy = y - BeginPos.Y;
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy) / SweepStep));
            for (int i = 1; i < steps; i++)
            {
                float px = BeginPos.X + dx * i / steps, py = BeginPos.Y + dy * i / steps;
                if ((int)px == (int)BeginPos.X && (int)py == (int)BeginPos.Y) continue;
                var what = StopperAt(world, px, py);
                if (what != null) return Blocked(what, px, py);
            }
            return false;
        }

        private string StopperAt(World world, float px, float py)
        {
            if (px < 0 || py < 0 || px >= world.Map.Width || py >= world.Map.Height) return "the map's edge";
            int x = (int)px, y = (int)py;
            var tile = world.Map[x, y];
            if (!Descriptor.IgnoresNoGround && ShotCover.GroundStops(tile.TileId != 0xff)) return "no tile";
            if (!ShotCover.AtObject(px, py, x + 0.5, y + 0.5, 0.5 * Descriptor.CollisionMult)) return null;
            bool players = !(ProjectileOwner != null && ProjectileOwner.Self is Enemy), cover = Descriptor.PassesCover;
            ObjectDesc desc;
            if (Descriptor.Cover != null && Descriptor.Cover != "normal")
                return tile.ObjType != 0 && world.Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out desc)
                    && ShotCover.ProfileStops(Descriptor.Cover, Descriptor.CoverOnly.Contains(desc.ObjectId), false) ? desc.ObjectId : null;
            if (tile.ObjType != 0 && world.Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out desc) && desc.ShotStops(players, cover)) return desc.ObjectId;
            if (world.Blockers.StopsShot(x, y, players, cover)) return "a wall";
            return null;
        }

        internal bool SeenAt(float x, float y)
        {
            if (Descriptor.SeenOver == null) return true;
            var world = Owner ?? lastWorld;
            if (world == null || world.Map == null || x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height) return false;
            string ground;
            return world.Manager.GameData.TileTypeToId.TryGetValue(world.Map[(int)x, (int)y].TileId, out ground) && Descriptor.SeenOver.Contains(ground);
        }

        private float SweepStep { get { return Math.Max(0.05f, Math.Min(0.25f, 0.5f * Descriptor.CollisionMult)); } }

        public bool WallBeforeReaching(float x, float y)
        {
            var world = Owner ?? lastWorld;
            if (world == null || world.Map == null) return false;
            const int StepMs = 25;
            long nearestAt = 0; double nearest = double.MaxValue;
            for (long t = 0; t <= LifetimeMS; t += StepMs)
            {
                var p = GetPosition(t);
                double d = Math.Max(Math.Abs(p.X - x), Math.Abs(p.Y - y));
                if (d < nearest) { nearest = d; nearestAt = t; }
            }
            var last = BeginPos;
            for (long t = StepMs; t < nearestAt; t += StepMs)
            {
                var p = GetPosition(t);
                float dx = p.X - last.X, dy = p.Y - last.Y;
                int steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy) / SweepStep));
                for (int i = 1; i <= steps; i++)
                {
                    float px = last.X + dx * i / steps, py = last.Y + dy * i / steps;
                    if ((int)px == (int)BeginPos.X && (int)py == (int)BeginPos.Y) continue;
                    var what = StopperAt(world, px, py);
                    if (what != null) return Blocked(what, px, py);
                }
                last = p;
            }
            return false;
        }

        private World lastWorld;
        private float lastX = float.NaN, lastY;

        private bool BlockedBetween(float x0, float y0, float x1, float y1)
        {
            if (Owner == null || Owner.Map == null) return false;
            if (float.IsNaN(x0)) { x0 = BeginPos.X; y0 = BeginPos.Y; }
            if (float.IsNaN(x1) || float.IsNaN(y1)) return true;
            float dx = x1 - x0, dy = y1 - y0;
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy) / SweepStep));
            for (int i = 1; i <= steps; i++)
            {
                TickProfile.ShotSweeps++;
                float px = x0 + dx * i / steps, py = y0 + dy * i / steps;
                var what = StopperAt(Owner, px, py);
                if (what == null) continue;
                NoteStop(what);
                if (ProjectileOwner is Player && what != "no tile" && what != "the map's edge" && log.IsDebugEnabled) log.DebugFormat("Shot {0} of {1} stopped by {2} at ({3:0.0}, {4:0.0}) on its way from ({5:0.0}, {6:0.0}) to ({7:0.0}, {8:0.0})", ProjectileId, ((Entity)ProjectileOwner).Name, what, px, py, x0, y0, x1, y1);
                return true;
            }
            return false;
        }

        private bool Blocked(string what, float x, float y)
        {
            var e = ProjectileOwner as Entity;
            log.InfoFormat("Hit refused for {0}: {1} at ({2:0.0}, {3:0.0}) between the shot and the target", e != null ? e.Name : "?", what, x, y);
            return true;
        }

        public override void Tick(RealmTime time)
        {
            if (collisionMap == null)
                collisionMap = ProjectileOwner is Player
                    ? Owner.EnemiesCollision
                    : Owner.PlayersCollision;

            lastWorld = Owner;
            long elapsedTicks = Math.Max(0, time.tickTimes - BeginTime);
            if (elapsedTicks > LifetimeMS)
            {
                FlownMs = (long)LifetimeMS;
                Destroy(true);
                return;
            }
            int step = Math.Min(Manager.Logic.MsPT, LogicTicker.UpdateMs);
            bool flying = true;
            for (long counter = time.thisTickTimes - step; flying && counter > 0 && elapsedTicks - counter > 0; counter -= step)
                flying = TickCore(elapsedTicks - counter, time);
            if (flying && Owner != null)
                TickCore(elapsedTicks, time);

            base.Tick(time);
        }

        private bool TickCore(long elapsedTicks, RealmTime time)
        {
            TickProfile.ShotSteps++;
            Position pos = GetPosition(elapsedTicks);
            if (BlockedBetween(lastX, lastY, pos.X, pos.Y)) { Destroy(true); return false; }
            lastX = pos.X; lastY = pos.Y;
            Move(pos.X, pos.Y);

            if (pos.X < 0 || pos.X > Owner.Map.Width)
            {
                Destroy(true);
                return false;
            }
            if (pos.Y < 0 || pos.Y > Owner.Map.Height)
            {
                Destroy(true);
                return false;
            }
            if (Owner.Map[(int) pos.X, (int) pos.Y].TileId == 0xff && !Descriptor.IgnoresNoGround)
            {
                Destroy(true);
                return false;
            }
            FlownMs = elapsedTicks;
            bool penetrateObsta = Descriptor.PassesCover;
            bool penetrateEnemy = Descriptor.MultiHit;

            var self = ProjectileOwner.Self;
            if (!(self is Enemy)) return true;
            if (collisionMap.NotPlayers == 0) return true;
            double nearestRadius = double.MaxValue;
            Entity entity = null;
            double shotHalf = 0.5 * Descriptor.CollisionMult;
            foreach (Entity i in collisionMap.HitTest(pos.X, pos.Y, 2))
            {
                TickProfile.ShotCandidates++;
                if (i == self) continue;
                double xSide = (i.X - pos.X)*(i.X - pos.X);
                double ySide = (i.Y - pos.Y)*(i.Y - pos.Y);
                double half = shotHalf * (i.ObjectDesc != null ? i.ObjectDesc.HitboxScale : 1f);
                if (xSide <= half*half && ySide <= half*half && xSide + ySide <= nearestRadius && !(i is Container) && !Hitted(i))
                {
                    nearestRadius = xSide + ySide;
                    entity = i;
                }
            }
            if (entity != null && entity.HitByProjectile(this, time))
            {
                if ((entity is Enemy && penetrateEnemy) ||
                    (entity is StaticObject && (entity as StaticObject).Static && !(entity is Wall) && penetrateObsta))
                    AddHit(entity);
                else
                {
                    NoteStop(entity.Name ?? entity.GetType().Name);
                    Destroy(true);
                    return false;
                }
                ProjectileOwner.Self.ProjectileHit(this, entity);
            }
            return true;
        }

        public bool HasHit(Entity entity) { return Hitted(entity); }

        public const float HitPathSlack = 0.5f;
        private const int HitLagMs = 1500;

        [ThreadStatic] private static List<Position> pathSpots;
        public double PathMiss(Entity target, long nowTicks)
        {
            double half = 0.5 * Descriptor.CollisionMult * (target.ObjectDesc != null ? target.ObjectDesc.HitboxScale : 1f);
            var spots = pathSpots ?? (pathSpots = new List<Position>(64));
            spots.Clear();
            spots.Add(new Position { X = target.X, Y = target.Y });
            int msPT = Math.Max(1, (Manager ?? target.Manager).Logic.MsPT);
            long back = Math.Max(0, nowTicks - BeginTime) + HitLagMs;
            var last = spots[0];
            for (long ago = msPT; ago <= back; ago += msPT)
            {
                var h = target.TryGetHistory(ago);
                if (h == null) break;
                var p = h.Value;
                float dx = p.X - last.X, dy = p.Y - last.Y;
                int n = Math.Min(16, (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy)) / 0.25f));
                for (int i = 1; i < n; i++) spots.Add(new Position { X = last.X + dx * i / n, Y = last.Y + dy * i / n });
                spots.Add(p);
                last = p;
            }
            double best = double.MaxValue;
            Func<double, double, bool> near = (x, y) =>
            {
                foreach (var s in spots)
                {
                    double d = Math.Max(Math.Abs(s.X - x), Math.Abs(s.Y - y)) - half;
                    if (d < best) best = d;
                }
                return best <= HitPathSlack;
            };
            if (Descriptor.LaserDistance > 0)
            {
                double cos = Math.Cos(Angle), sin = Math.Sin(Angle);
                for (double along = 0; along <= Descriptor.LaserDistance + 0.125; along += 0.25)
                    if (near(BeginPos.X + cos * along, BeginPos.Y + sin * along)) return best;
            }
            var prev = BeginPos;
            if (near(prev.X, prev.Y)) return best;
            const int StepMs = 25;
            for (long t = StepMs; t < LifetimeMS + StepMs; t += StepMs)
            {
                var p = GetPosition(Math.Min(t, (long)LifetimeMS));
                if (float.IsNaN(p.X) || float.IsNaN(p.Y)) break;
                float dx = p.X - prev.X, dy = p.Y - prev.Y;
                int n = Math.Max(1, Math.Min(64, (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy)) / 0.25f)));
                for (int i = 1; i <= n; i++)
                    if (near(prev.X + dx * i / n, prev.Y + dy * i / n)) return best;
                prev = p;
            }
            return best;
        }

        internal bool Spent;

        public void ForceHit(Entity entity, RealmTime time)
        {
            bool penetrateObsta = Descriptor.PassesCover;
            bool penetrateEnemy = Descriptor.MultiHit;
            Move(entity.X, entity.Y);
            if (entity.HitByProjectile(this, time))
            {
                if ((entity is Enemy && penetrateEnemy) ||
                    (entity is StaticObject && (entity as StaticObject).Static && !(entity is Wall) && penetrateObsta))
                    AddHit(entity);
                else
                {
                    Spent = true;
                    Destroy(true);
                }
                ProjectileOwner.Self.ProjectileHit(this, entity);
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
