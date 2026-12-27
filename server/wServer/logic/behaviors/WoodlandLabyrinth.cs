using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.logic.transitions;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.logic.behaviors
{

    internal class LarvaPuke : Behavior
    {
        internal const string Puke = "Puke Water";
        private const int Landing = 1800;
        private static readonly uint ThrowColour = 0xffebf725;

        private static readonly string[] Shapes =
        {
            "-1,-2 -1,-4 -1,4 -1,5 -2,-1 -2,-4 -2,2 -2,3 -3,1 -3,2 -4,0 -4,4 -5,4 0,-5 0,5 1,-1 1,-4 1,3 2,-5 2,0 2,3 2,5 3,1 3,4 5,3 5,4",
            "-1,-1 -1,3 -1,6 -2,-4 -2,1 -2,3 -3,-2 -3,2 -3,3 -3,6 -4,-2 -5,-5 -5,0 -6,-1 0,-1 0,-5 0,-7 0,5 1,-2 1,1 1,2 1,3 1,4 2,2 3,1 3,3 5,-5 5,1 6,1"
        };

        private static readonly ConditionalWeakTable<World, List<Tuple<int, int, ushort>>> Laid = new ConditionalWeakTable<World, List<Tuple<int, int, ushort>>>();

        private sealed class PukeState
        {
            public List<int[]> Left;
            public int Cool;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var tiles = Shapes[Random.Next(Shapes.Length)].Split(' ').Select(t => t.Split(',').Select(int.Parse).ToArray()).ToList();
            state = new PukeState { Left = tiles.OrderBy(t => Random.Next()).ToList(), Cool = 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as PukeState;
            if (s == null || s.Left.Count == 0 || host.Owner == null) return;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool = 200;
            int batch = Math.Min(s.Left.Count, 2);
            for (int i = 0; i < batch; i++)
            {
                int[] t = s.Left[0];
                s.Left.RemoveAt(0);
                int x = (int) host.X + t[0], y = (int) host.Y + t[1];
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw,
                    Color = new ARGB(ThrowColour),
                    TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y },
                    PosA = new Position { X = x + 0.5f, Y = y + 0.5f },
                    Duration = Landing / 1000f
                }, null);
                var owner = host.Owner;
                owner.Timers.Add(new WorldTimer(Landing, (world, rt) => Lay(world, x, y)));
            }
        }

        private static void Lay(World world, int x, int y)
        {
            ushort puke;
            if (x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height || !world.Manager.GameData.IdToTileType.TryGetValue(Puke, out puke)) return;
            WmapTile tile = world.Map[x, y];
            if (tile.TileId == puke || tile.ObjType != 0) return;
            Laid.GetOrCreateValue(world).Add(Tuple.Create(x, y, tile.TileId));
            WmapTile changed = tile.Clone();
            changed.TileId = puke;
            world.Map[x, y] = changed;
        }

        internal static void Clear(World world)
        {
            List<Tuple<int, int, ushort>> laid;
            if (world == null || !Laid.TryGetValue(world, out laid)) return;
            Laid.Remove(world);
            foreach (var t in laid)
            {
                WmapTile tile = world.Map[t.Item1, t.Item2].Clone();
                tile.TileId = t.Item3;
                world.Map[t.Item1, t.Item2] = tile;
            }
        }
    }

    internal class ClearPukeOnDeath : Behavior
    {
        private static readonly string[] Minions = { "Mini Larva", "Woodland Mini Megamoth", "Woodland Guardian Megamoth" };

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                World w = e.Host.Owner;
                if (w == null) return;
                LarvaPuke.Clear(w);
                foreach (var enemy in w.Enemies.Values.ToArray())
                    if (enemy != e.Host && enemy.ObjectDesc != null && Minions.Contains(enemy.ObjectDesc.ObjectId) && enemy.Dist(e.Host) < 20)
                        w.LeaveWorld(enemy);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class LastHitPointTransition : Transition
    {
        public LastHitPointTransition(string targetState) : base(targetState)
        {
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            return enemy != null && enemy.HP <= 1;
        }
    }

    internal class HpRandomLessTransition : Transition
    {
        private readonly double low, high;

        public HpRandomLessTransition(double low, double high, string targetState) : base(targetState)
        {
            this.low = low;
            this.high = high;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = low + Random.NextDouble() * (high - low);
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (!(state is double)) state = low + Random.NextDouble() * (high - low);
            return enemy != null && enemy.MaxHP > 0 && (double) enemy.HP / enemy.MaxHP < (double) state;
        }
    }

    internal class EvolveOnDeath : Behavior
    {
        private readonly string target;
        private readonly string[] under;

        public EvolveOnDeath(string target, params string[] under)
        {
            this.target = target;
            this.under = under;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                World w = e.Host.Owner;
                if (w == null) return;
                bool near = w.Enemies.Values.Any(x => x.ObjectDesc != null && under.Contains(x.ObjectDesc.ObjectId) && x.Dist(e.Host) < 25);
                if (!near) return;
                float px = e.Host.X, py = e.Host.Y;
                w.Timers.Add(new WorldTimer(200, (world, t) =>
                {
                    Entity next = Entity.Resolve(world.Manager, target);
                    next.Move(px, py);
                    world.EnterWorld(next);
                }));
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class SwarmStars : Behavior
    {
        private static readonly int[][][] Rings = { Offsets("-4,-1 -4,0 -4,1 -3,-3 -3,-2 -3,-1 -3,0 -3,1 -3,2 -3,3 -2,-3 -2,-2 -2,-1 -2,1 -2,2 -2,3 -1,-4 -1,-3 -1,-2 -1,2 -1,3 -1,4 0,-4 0,-3 0,3 0,4 1,-4 1,-3 1,-2 1,2 1,3 1,4 2,-3 2,-2 2,-1 2,1 2,2 2,3 3,-3 3,-2 3,-1 3,0 3,1 3,2 3,3 4,-1 4,0 4,1"),
            Offsets("-6,-2 -6,-1 -6,0 -6,1 -6,2 -5,-4 -5,-3 -5,-2 -5,-1 -5,0 -5,1 -5,2 -5,3 -5,4 -4,-5 -4,-4 -4,-3 -4,-2 -4,2 -4,3 -4,4 -4,5 -3,-5 -3,-4 -3,4 -3,5 -2,-6 -2,-5 -2,-4 -2,4 -2,5 -2,6 -1,-6 -1,-5 -1,5 -1,6 0,-6 0,-5 0,5 0,6 1,-6 1,-5 1,5 1,6 2,-6 2,-5 2,-4 2,4 2,5 2,6 3,-5 3,-4 3,4 3,5 4,-5 4,-4 4,-3 4,-2 4,2 4,3 4,4 4,5 5,-4 5,-3 5,-2 5,-1 5,0 5,1 5,2 5,3 5,4 6,-2 6,-1 6,0 6,1 6,2") };

        private static int[][] Offsets(string text)
        {
            return text.Split(' ').Select(t => t.Split(',').Select(int.Parse).ToArray()).ToArray();
        }

        private sealed class StarState
        {
            public int Cool = 1000;
            public int[][] Pending;
            public int PinkIn;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new StarState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as StarState;
            if (s == null) state = s = new StarState();
            if (s.Pending != null)
            {
                s.PinkIn -= time.thisTickTimes;
                if (s.PinkIn <= 0)
                {
                    Stars(host, s.Pending, 1, time);
                    s.Pending = null;
                }
            }
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool = 2200;
            s.Pending = Rings[Random.Next(Rings.Length)];
            s.PinkIn = 1000;
            Stars(host, s.Pending, 0, time);
        }

        private static void Stars(Entity host, int[][] ring, int id, RealmTime time)
        {
            int cx = (int) host.X, cy = (int) host.Y;
            foreach (int[] t in ring)
                LibraryShots.Fire(host, id, cx + t[0] + 0.5, cy + t[1] + 0.5, 0, time);
        }
    }

    internal class SwarmBombs : Behavior
    {
        private const int Flight = 600;
        private readonly double range;

        private sealed class BombState
        {
            public int Cool;
        }

        public SwarmBombs(double range)
        {
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new BombState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as BombState;
            if (s == null) state = s = new BombState();
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool = 1000;
            Entity player = host.GetNearestEntity(range, null);
            if (player == null) return;
            double d = Math.Max(2, Math.Min(9, player.Dist(host)));
            double a = Math.Atan2(player.Y - host.Y, player.X - host.X);
            for (int i = 0; i < 3; i++)
            {
                double b = a + i * 2 * Math.PI / 3;
                Bomb(host, new Position { X = host.X + (float) (d * Math.Cos(b)), Y = host.Y + (float) (d * Math.Sin(b)) });
            }
        }

        private static void Bomb(Entity host, Position target)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xff008000),
                TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y },
                PosA = target,
                Duration = Flight / 1000f
            }, null);
            host.Owner.Timers.Add(new WorldTimer(Flight, (world, t) =>
            {
                if (host.Owner == null) return;
                world.BroadcastPacket(new AOEPacket
                {
                    Position = target,
                    Radius = 2,
                    Damage = 200,
                    OriginType = host.ObjectType,
                    Color = 0x008000
                }, null);
                world.FoesAOE(target, 2, p => p.Damage(200, host as Character, false));
            }));
        }
    }

    internal class MammothFans : Behavior
    {
        private sealed class FanState
        {
            public int Cool, Volley, Elapsed;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new FanState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as FanState;
            if (s == null) state = s = new FanState();
            s.Elapsed += time.thisTickTimes;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool = 200;
            int n = s.Volley < 6 ? s.Volley + 1 : (s.Volley % 2 == 0 ? 5 : 6);
            s.Volley++;
            double turn = (s.Elapsed / 2400) % 2 == 0 ? 0 : 45;
            double first = -7.5 * (n / 2);
            double middle = first + 7.5 * (n - 1) / 2;
            for (int k = 0; k < 4; k++)
                LibraryShots.Fire(host, 8, host.X, host.Y, turn + 90 * k + middle, time, n, 7.5);
        }
    }

    internal class SpawnCorners : CycleBehavior
    {
        private readonly float speed, half;

        private sealed class HopState { public int Corner = -1; }

        public SpawnCorners(double tilesPerSecond, double half)
        {
            speed = (float) tilesPerSecond;
            this.half = (float) half;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new HopState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as HopState;
            var e = host as Enemy;
            Status = CycleStatus.NotStarted;
            if (s == null || e == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            if (s.Corner < 0) s.Corner = Random.Next(4);
            float tx = e.SpawnPoint.X + (s.Corner == 1 || s.Corner == 2 ? half : -half), ty = e.SpawnPoint.Y + (s.Corner >= 2 ? half : -half);
            float dx = tx - host.X, dy = ty - host.Y, dist = (float) Math.Sqrt(dx * dx + dy * dy);
            float step = speed * time.thisTickTimes / 1000f;
            if (dist <= step)
            {
                host.ValidateAndMove(tx, ty);
                s.Corner = (s.Corner + 1 + Random.Next(3)) % 4;
            }
            else
                host.ValidateAndMove(host.X + dx / dist * step, host.Y + dy / dist * step);
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }

    internal class CircleSpawn : CycleBehavior
    {
        private readonly float speed, radius;
        private readonly int sign;
        private readonly bool flies;

        public CircleSpawn(double tilesPerSecond, double radius, bool clockwise, bool flies = false)
        {
            this.flies = flies;
            speed = (float) tilesPerSecond;
            this.radius = (float) radius;
            sign = clockwise ? 1 : -1;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            Status = CycleStatus.NotStarted;
            if (e == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            float step = speed * time.thisTickTimes / 1000f;
            double a = Math.Atan2(host.Y - e.SpawnPoint.Y, host.X - e.SpawnPoint.X) + sign * step / radius;
            float tx = e.SpawnPoint.X + (float) (radius * Math.Cos(a)), ty = e.SpawnPoint.Y + (float) (radius * Math.Sin(a));
            float dx = tx - host.X, dy = ty - host.Y, dist = (float) Math.Sqrt(dx * dx + dy * dy);
            float nx = dist <= step ? tx : host.X + dx / dist * step, ny = dist <= step ? ty : host.Y + dy / dist * step;
            if (!flies) host.ValidateAndMove(nx, ny);
            else if (nx >= 0 && ny >= 0 && nx < host.Owner.Map.Width && ny < host.Owner.Map.Height) host.Move(nx, ny);
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
