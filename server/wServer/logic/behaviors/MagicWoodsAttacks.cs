using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class MwConeShoot : Shoot
    {
        public MwConeShoot(double radius, int count, double shootAngle, int projectileIndex, Cooldown coolDown)
            : base(radius, count, shootAngle, projectileIndex, coolDown: coolDown) { }

        protected override void Fired(Entity host, Entity player)
        {
            if (player == null || host.Owner == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BlastWave,
                TargetId = host.Id,
                PosA = new Position { X = player.X, Y = player.Y },
                PosB = new Position { X = 1.5f, Y = 0 }
            }, null);
        }
    }

    internal class MwLob : Behavior
    {
        private readonly float radius;
        private readonly int damage, flightMs, coolDownOffset;
        private readonly double range;
        private readonly uint color;
        private readonly Cooldown coolDown;

        public MwLob(double radius, int damage, int flightMs, double range, uint color, Cooldown coolDown, int coolDownOffset = 0)
        {
            this.radius = (float) radius;
            this.damage = damage;
            this.flightMs = flightMs;
            this.range = range;
            this.color = color;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDownOffset;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            Entity player = host.GetNearestEntity(range, null);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || player == null)
            {
                state = 0;
                return;
            }
            Throw(host, new Position { X = player.X, Y = player.Y }, flightMs, radius, damage, color);
            state = cool + coolDown.Next(Random);
        }

        internal static void Throw(Entity host, Position target, int flightMs, float radius, int damage, uint color)
        {
            World w = host.Owner;
            if (w == null) return;
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xff000000 | color),
                TargetId = host.Id,
                PosA = target,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = flightMs / 1000f,
            }, null);
            ushort origin = host.ObjectType;
            Entity thrower = host;
            w.Timers.Add(new WorldTimer(flightMs, (world, t) => Lob.Blast(world, thrower, target, radius, damage, origin)));
        }
    }

    internal class MwStarLob : Behavior
    {
        private readonly float radius, distance;
        private readonly int damage, flightMs, period;
        private readonly double sight;

        public MwStarLob(double distance, double radius, int damage, int flightMs, int period, double sight)
        {
            this.distance = (float) distance;
            this.radius = (float) radius;
            this.damage = damage;
            this.flightMs = flightMs;
            this.period = period;
            this.sight = sight;
        }

        private sealed class Clock
        {
            public int Left;
            public bool Diagonal;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Clock();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = (Clock) state;
            c.Left -= time.thisTickTimes;
            if (c.Left > 0 || host.GetNearestEntity(sight, null) == null) return;
            for (int i = 0; i < 4; i++)
            {
                double a = (i * 90 + (c.Diagonal ? 45 : 0)) * Math.PI / 180;
                var at = new Position { X = host.X + distance * (float) Math.Cos(a), Y = host.Y + distance * (float) Math.Sin(a) };
                MwLob.Throw(host, at, flightMs, radius, damage, 0x0000ff);
            }
            c.Diagonal = !c.Diagonal;
            c.Left += period;
        }
    }

    internal class MwHeal : Behavior
    {
        private readonly int amount;
        private readonly double range;
        private readonly ushort[] targets;
        private readonly Cooldown coolDown;

        public MwHeal(int amount, Cooldown coolDown, double range = 0, params string[] targets)
        {
            this.amount = amount;
            this.coolDown = coolDown.Normalize();
            this.range = range;
            this.targets = targets.Select(t => BehaviorDb.InitGameData.IdToObjectType[t]).ToArray();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDown.Next(Random);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            state = cool + coolDown.Next(Random);
            IEnumerable<Entity> whom = targets.Length == 0 ? new[] { host } : targets.SelectMany(t => host.GetNearestEntities(range, t));
            foreach (Enemy e in whom.OfType<Enemy>())
            {
                int max = (int) e.ObjectDesc.MaxHP;
                if (e.MaxHP > max) max = e.MaxHP;
                int n = Math.Min(amount, max - e.HP);
                if (n <= 0) continue;
                e.HP += n;
                e.UpdateCount++;
                e.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Trail, TargetId = e.Id, PosA = new Position { X = e.X, Y = e.Y }, Color = new ARGB(0xffffffff)
                }, null);
                e.Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = e.Id, Color = new ARGB(0xffffffff) }, null);
                e.Owner.BroadcastPacket(new NotificationPacket
                {
                    ObjectId = e.Id,
                    Text = "{\"key\":\"blank\",\"tokens\":{\"data\":\"+" + n + "\"}}",
                    Color = new ARGB(0xff00ff00)
                }, null);
            }
        }
    }

    internal class MwGrow : Behavior
    {
        private readonly int from, step, everyMs, to;

        public MwGrow(int from, int step, int everyMs, int to)
        {
            this.from = from;
            this.step = step;
            this.everyMs = everyMs;
            this.to = to;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.Size = from;
            host.UpdateCount++;
            state = everyMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (int) state - time.thisTickTimes;
            if (left <= 0 && host.Size < to)
            {
                host.Size = Math.Min(to, host.Size + step);
                host.UpdateCount++;
                left += everyMs;
            }
            state = left;
        }
    }

    internal class MwClearTiles : Behavior
    {
        private readonly int radius;
        private readonly HashSet<ushort> kinds;

        public MwClearTiles(int radius, params string[] kinds)
        {
            this.radius = radius;
            this.kinds = new HashSet<ushort>(kinds.Select(k => BehaviorDb.InitGameData.IdToObjectType[k]));
        }

        public static string[] Named(params string[] prefixes)
        {
            return BehaviorDb.InitGameData.IdToObjectType.Keys.Where(k => prefixes.Any(k.StartsWith)).ToArray();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World w = host.Owner;
            if (w == null) return;
            int cx = (int) host.X, cy = (int) host.Y;
            for (int y = cy - radius; y <= cy + radius; y++)
                for (int x = cx - radius; x <= cx + radius; x++)
                {
                    if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) continue;
                    var tile = w.Map[x, y];
                    if (tile.ObjType == 0 || !kinds.Contains(tile.ObjType)) continue;
                    var clone = tile.Clone();
                    clone.ObjType = 0;
                    w.Map[x, y] = clone;
                }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class MwFountainSpawns : Behavior
    {
        private static readonly string[] Pool =
        {
            "MW Gharr", "MW Iatho", "MW Ril", "MW Zhiar", "MW Orothi", "MW Uoro", "MW Drac", "MW Seus", "MW Serl", "MW Sek", "MW Lorz",
            "MW Tiar", "MW SayIt", "MW Laen", "MW Rilr", "MW Risrr", "MW Ehoni", "MW Odaru", "MW Yimi", "MW Scheev", "MW Iawa", "MW Eati",
            "MW Itani", "MW Eendi", "MW Oeti", "MW Queq", "MW Rayr", "MW Darq", "MW Idrae", "MW Oshyu"
        };
        private static readonly int[][] Corners = { new[] { -12, 12 }, new[] { -12, -12 }, new[] { 12, -12 }, new[] { 12, 12 } };
        private readonly Cooldown coolDown;
        private readonly int most, cap;

        public MwFountainSpawns(Cooldown coolDown, int most, int cap)
        {
            this.coolDown = coolDown.Normalize();
            this.most = most;
            this.cap = cap;
        }

        private sealed class Turn
        {
            public int Left, Next;
            public bool First = true;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Turn();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (Turn) state;
            s.Left -= time.thisTickTimes;
            if (s.Left > 0) return;
            s.Left += coolDown.Next(Random);
            int about = host.Owner.Enemies.Values.Count(e => e.Dist(host) < 20 && Pool.Contains(e.ObjectDesc.ObjectId));
            int fountains = s.First ? 2 : 1;
            s.First = false;
            for (int f = 0; f < fountains; f++)
            {
                int[] c = Corners[s.Next];
                s.Next = (s.Next + 1) % Corners.Length;
                int count = fountains == 2 ? 3 : 1 + Random.Next(most);
                for (int i = 0; i < count && about < cap; i++, about++)
                {
                    Entity e = Entity.Resolve(host.Manager, Pool[Random.Next(Pool.Length)]);
                    e.Move(host.X + c[0], host.Y + c[1]);
                    host.Owner.EnterWorld(e);
                }
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
