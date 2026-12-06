using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal static class SpriteArena
    {
        public const int Size = SpriteWorldPrefabs.ArenaSize, Middle = Size / 2;

        public static void Origin(Entity host, out int x, out int y)
        {
            var world = host.Owner as SpriteWorld;
            if (world != null && (world.ArenaX != 0 || world.ArenaY != 0))
            {
                x = world.ArenaX;
                y = world.ArenaY;
                return;
            }
            var enemy = host as Enemy;
            float sx = enemy != null ? enemy.SpawnPoint.X : host.X, sy = enemy != null ? enemy.SpawnPoint.Y : host.Y;
            x = (int) sx - Middle;
            y = (int) sy - Middle;
        }

        public static Position Centre(Entity host)
        {
            int x, y;
            Origin(host, out x, out y);
            return new Position { X = x + Middle, Y = y + Middle };
        }

        public static void Stamp(Entity host, Func<int, int, string> ground)
        {
            World w = host.Owner;
            if (w == null) return;
            int ox, oy;
            Origin(host, out ox, out oy);
            var ids = host.Manager.GameData.IdToTileType;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    string g = ground(x, y);
                    ushort id;
                    int mx = ox + x, my = oy + y;
                    if (string.IsNullOrEmpty(g) || !ids.TryGetValue(g, out id) || mx < 0 || my < 0 || mx >= w.Map.Width || my >= w.Map.Height) continue;
                    if (w.Map[mx, my].TileId == id) continue;
                    var tile = w.Map[mx, my].Clone();
                    tile.TileId = id;
                    w.Map[mx, my] = tile;
                }
        }
    }

    internal class ArenaFloor : Behavior
    {
        private readonly string[] rows;
        private readonly string fill;

        public ArenaFloor(string[] rows)
        {
            this.rows = rows;
        }

        public ArenaFloor(string fill)
        {
            this.fill = fill;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (rows != null)
                SpriteArena.Stamp(host, (x, y) => SpriteWorldPrefabs.ArenaGround(rows, x, y));
            else
                SpriteArena.Stamp(host, (x, y) => x > 0 && y > 0 && x < SpriteArena.Size - 1 && y < SpriteArena.Size - 1 ? fill : null);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class ShootFan : Behavior, IShootsProjectiles
    {
        private readonly double radius, gap, step;
        private readonly int projectile, count, max;
        private readonly Cooldown coolDown;

        public ShootFan(double radius, int projectile, int count, double gap, double step, int max, Cooldown coolDown)
        {
            this.radius = radius;
            this.projectile = projectile;
            this.count = count;
            this.gap = gap;
            this.step = step;
            this.max = max;
            this.coolDown = coolDown.Normalize();
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

        private class FanState
        {
            public int Cool, Volleys;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new FanState { Cool = 0, Volleys = 1 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (FanState) state;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool += coolDown.Next(Random);
            Entity player = host.GetNearestEntity(radius, null);
            if (player == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            double aim = Math.Atan2(player.Y - host.Y, player.X - host.X) * 180 / Math.PI;
            for (int v = 0; v < s.Volleys; v++)
                SpriteShots.Volley(host, projectile, host.X, host.Y, aim + (v - (s.Volleys - 1) / 2.0) * step, count, gap, time);
            s.Volleys = s.Volleys % max + 1;
        }
    }

    internal class ShootArc : Behavior, IShootsProjectiles
    {
        private readonly int projectile, count;
        private readonly double angle, half, gap, radius;
        private readonly Cooldown coolDown;

        public ShootArc(int projectile, double angle, double half, Cooldown coolDown, int count = 1, double gap = 0, double radius = 20)
        {
            this.projectile = projectile;
            this.angle = angle;
            this.half = half;
            this.coolDown = coolDown.Normalize();
            this.count = count;
            this.gap = gap;
            this.radius = radius;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                if (host.GetNearestEntity(radius, null) != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                    SpriteShots.Volley(host, projectile, host.X, host.Y, angle + (Random.NextDouble() * 2 - 1) * half, count, gap, time);
                cool += coolDown.Next(Random);
            }
            state = cool;
        }
    }

    internal class ShootRandomVolley : Behavior, IShootsProjectiles
    {
        private readonly double radius;
        private readonly int projectile;
        private readonly int[] counts;
        private readonly double[] gaps;
        private readonly Cooldown coolDown;

        public ShootRandomVolley(double radius, int projectile, int[] counts, double[] gaps, Cooldown coolDown)
        {
            this.radius = radius;
            this.projectile = projectile;
            this.counts = counts;
            this.gaps = gaps;
            this.coolDown = coolDown.Normalize();
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDown.Next(Random);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                cool += coolDown.Next(Random);
                Entity player = host.GetNearestEntity(radius, null);
                if (player != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                {
                    int k = Random.Next(counts.Length);
                    double aim = Math.Atan2(player.Y - host.Y, player.X - host.X) * 180 / Math.PI;
                    SpriteShots.Volley(host, projectile, host.X, host.Y, aim, counts[k], gaps[k], time);
                }
            }
            state = cool;
        }
    }

    internal class SpritePortalSpawn : Behavior
    {
        private static readonly string[] Small = { "Native Fire Sprite", "Native Ice Sprite", "Native Magic Sprite", "Native Nature Sprite", "Native Darkness Sprite" };
        private static readonly string[] Greater = { "Native Greater Fire Sprite", "Native Greater Ice Sprite", "Native Greater Magic Sprite", "Native Greater Nature Sprite", "Native Greater Darkness Sprite" };

        private class PortalState
        {
            public string[] Kinds;
            public int Left, Gap, Cool;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            bool greater = Random.Next(2) == 0;
            state = new PortalState { Kinds = greater ? Greater : Small, Left = greater ? 2 : Random.Next(2, 4), Gap = greater ? 800 : 400, Cool = 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (PortalState) state;
            if (s.Left <= 0) return;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool += s.Gap;
            s.Left--;
            Entity e = Entity.Resolve(host.Manager, host.Manager.GameData.IdToObjectType[s.Kinds[Random.Next(s.Kinds.Length)]]);
            e.Move(host.X, host.Y);
            host.Owner.EnterWorld(e);
        }
    }

    internal class LimonDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                Entity host = e.Host;
                if (host.Owner == null) return;
                SpriteArena.Stamp(host, (x, y) => SpriteWorldPrefabs.ArenaGround(SpriteWorldPrefabs.ArenaDead, x, y));
                Position c = SpriteArena.Centre(host);
                Entity portal = Entity.Resolve(host.Manager, host.Manager.GameData.IdToObjectType["Realm Portal"]);
                portal.Move(c.X, c.Y);
                host.Owner.EnterWorld(portal);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class IceWall : Behavior, IShootsProjectiles
    {
        private static readonly int[][] Patterns =
        {
            new[] { 1, 2, 3, 4, 5, 6, 10, 11, 12, 13, 14, 15, 16, 19, 20 },
            new[] { 1, 2, 7, 8, 9, 10, 11, 12, 13, 14, 17, 18, 19, 20 },
            new[] { 1, 2, 3, 4, 8, 9, 10, 11, 12, 13, 17, 18, 19, 20 },
            new[] { 1, 3, 5, 7, 9, 11, 13, 15, 17, 19 },
            new[] { 1, 4, 5, 6, 7, 10, 11, 14, 15, 16, 17, 20 },
            new[] { 3, 4, 5, 7, 8, 9, 12, 13, 14, 16, 17, 18 },
        };

        private readonly int projectile;

        public IceWall(int projectile)
        {
            this.projectile = projectile;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

        private class WallState
        {
            public int Cool, Again = -1;
            public int[] Pattern;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new WallState { Cool = 1200 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (WallState) state;
            s.Cool -= time.thisTickTimes;
            if (s.Again >= 0)
            {
                s.Again -= time.thisTickTimes;
                if (s.Again <= 0)
                {
                    Fire(host, s.Pattern, time);
                    s.Again = -1;
                }
            }
            if (s.Cool > 0) return;
            s.Cool += 1600;
            s.Pattern = Patterns[Random.Next(Patterns.Length)];
            Fire(host, s.Pattern, time);
            s.Again = 400;
        }

        private void Fire(Entity host, int[] pattern, RealmTime time)
        {
            int ox, oy;
            SpriteArena.Origin(host, out ox, out oy);
            foreach (int x in pattern)
                SpriteShots.Volley(host, projectile, ox + x + 0.5f, oy + SpriteArena.Size - 0.5f, 270, 1, 0, time);
        }
    }

    internal class OrderOneOf : Behavior
    {
        private readonly double range;
        private readonly ushort[] children;
        private readonly string targetStateName;
        private readonly Cooldown coolDown;
        private readonly Dictionary<ushort, State> targets = new Dictionary<ushort, State>();

        public OrderOneOf(double range, string[] children, string targetState, Cooldown coolDown)
        {
            this.range = range;
            this.children = children.Select(c => BehaviorDb.InitGameData.IdToObjectType[c]).ToArray();
            targetStateName = targetState;
            this.coolDown = coolDown.Normalize();
        }

        private static State Find(State state, string name)
        {
            if (state.Name == name) return state;
            foreach (State s in state.States)
            {
                State found = Find(s, name);
                if (found != null) return found;
            }
            return null;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDown.Next(Random);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                cool += coolDown.Next(Random);
                var near = children.SelectMany(c => host.GetNearestEntities(range, c)).ToList();
                if (near.Count > 0)
                {
                    Entity e = near[Random.Next(near.Count)];
                    State target;
                    if (!targets.TryGetValue(e.ObjectType, out target))
                        targets[e.ObjectType] = target = Find(host.Manager.Behaviors.Definitions[e.ObjectType].Item1, targetStateName);
                    if (target != null)
                    {
                        e.ExitState(time);
                        e.SwitchTo(target);
                    }
                }
            }
            state = cool;
        }
    }

    internal class ArenaSpot : CycleBehavior
    {
        private readonly double[][] spots;
        private readonly double speed;
        private readonly bool instant, otherQuarter;

        public ArenaSpot(double speed, bool instant, params double[][] spots) : this(speed, instant, false, spots)
        {
        }

        public ArenaSpot(double speed, bool instant, bool otherQuarter, params double[][] spots)
        {
            this.speed = speed;
            this.instant = instant;
            this.otherQuarter = otherQuarter;
            this.spots = spots;
        }

        internal static int Quarter(double dx, double dy)
        {
            return Math.Abs(dx) >= Math.Abs(dy) ? (dx >= 0 ? 0 : 1) : (dy >= 0 ? 2 : 3);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Position c = SpriteArena.Centre(host);
            var choice = spots;
            if (otherQuarter)
            {
                int now = Quarter(host.X - c.X, host.Y - c.Y);
                var away = spots.Where(p => Quarter(p[0], p[1]) != now).ToArray();
                if (away.Length > 0) choice = away;
            }
            double[] s = choice[Random.Next(choice.Length)];
            var to = new Position { X = c.X + (float) s[0], Y = c.Y + (float) s[1] };
            if (instant)
            {
                host.Move(to.X, to.Y);
                host.UpdateCount++;
            }
            state = to;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            if (instant || !(state is Position) || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            var to = (Position) state;
            float dx = to.X - host.X, dy = to.Y - host.Y, d = (float) Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.05f)
            {
                Status = CycleStatus.Completed;
                return;
            }
            Status = CycleStatus.InProgress;
            float step = Math.Min(d, host.GetSpeed((float) speed) * time.thisTickTimes / 1000f);
            host.Move(host.X + dx / d * step, host.Y + dy / d * step);
            host.UpdateCount++;
        }
    }

    internal static class SpriteShots
    {
        [ThreadStatic] private static Random rng;
        private static Random Rng { get { return rng ?? (rng = new Random()); } }

        public static void Volley(Entity host, int projectile, float x, float y, double angle, int count, double gap, RealmTime time)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectile);
            if (desc == null || host.Owner == null) return;
            int dmg = Rng.Next(desc.MinDamage, desc.MaxDamage);
            double rad = angle * Math.PI / 180, step = gap * Math.PI / 180;
            double start = rad - step * (count - 1) / 2;
            ShotStart.Fire(host, desc, x, y, pos =>
            {
                byte first = 0;
                for (int i = 0; i < count; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float) (start + step * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) first = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = first,
                    OwnerId = host.Id,
                    Position = pos,
                    Angle = (float) start,
                    Damage = (short) dmg,
                    BulletType = (byte) desc.BulletType,
                    AngleIncrement = (float) step,
                    NumShots = (byte) count,
                }, null);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
