using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class RuinsPulse : Behavior
    {
        private readonly float radius;
        private readonly int damage, effectMs;
        private readonly ConditionEffectIndex effect;
        private readonly double sight;
        private readonly Cooldown coolDown;

        public RuinsPulse(double radius, int damage, ConditionEffectIndex effect, int effectMs, Cooldown coolDown, double sight = 15)
        {
            this.radius = (float) radius;
            this.damage = damage;
            this.effect = effect;
            this.effectMs = effectMs;
            this.sight = sight;
            this.coolDown = coolDown.Normalize();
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
                if (!host.HasConditionEffect(ConditionEffects.Stunned) && host.GetNearestEntity(sight, null) != null)
                    Blast(host.Owner, host, new Position { X = host.X, Y = host.Y }, radius, damage, effect, effectMs);
                cool += coolDown.Next(Random);
            }
            state = cool;
        }

        internal static void Blast(World world, Entity host, Position at, float radius, int damage, ConditionEffectIndex effect, int effectMs)
        {
            if (world == null) return;
            world.BroadcastPacket(new AOEPacket
            {
                Position = at,
                Radius = radius,
                Damage = (ushort) damage,
                Effects = effect,
                EffectDuration = effectMs / 1000f,
                OriginType = host.ObjectType
            }, null);
            world.FoesAOE(at, radius, p =>
            {
                if (damage > 0) p.Damage(damage, host as Character, false);
                (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
            });
        }
    }

    internal class CactusBurst : Behavior
    {
        private const double Reach = 6.8, Width = 0.9;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World w = host.Owner;
            if (w == null) return;
            Entity burst = Entity.Resolve(host.Manager, "Ruins Cactus Burst");
            burst.Move(host.X, host.Y);
            w.EnterWorld(burst);
            foreach (Enemy e in w.EnemiesCollision.HitTest(host.X, host.Y, Reach).OfType<Enemy>())
            {
                if (e == host || e.ObjectType != host.ObjectType || !e.IsValid() || e.HP < e.MaxHP) continue;
                double dx = e.X - host.X, dy = e.Y - host.Y, dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist > Reach) continue;
                for (int k = 0; k < 10; k++)
                {
                    double a = (270 + 36 * k) * Math.PI / 180;
                    double along = dx * Math.Cos(a) + dy * Math.Sin(a);
                    double off = Math.Abs(-dx * Math.Sin(a) + dy * Math.Cos(a));
                    if (along > 0 && off <= Width)
                    {
                        e.HP -= 1;
                        e.UpdateCount++;
                        break;
                    }
                }
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class QuicksandTrail : Behavior
    {
        public const string Quicksand = "Ancient Ruins Quicksand";

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            World w = host.Owner;
            if (w == null) return;
            int x = (int) host.X, y = (int) host.Y;
            if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) return;
            ushort sand = host.Manager.GameData.IdToTileType[Quicksand];
            var tile = w.Map[x, y];
            if (tile.TileId == sand || tile.TileId == 0xff) return;
            if (tile.ObjType != 0 && (tile.ObjectDesc == null || tile.ObjectDesc.ObjectId != "Ancient Ruins Rock Cover")) return;
            string ground;
            if (!host.Manager.GameData.Tiles.ContainsKey(tile.TileId) || !host.Manager.GameData.TileTypeToId.TryGetValue(tile.TileId, out ground) ||
                !ground.StartsWith("Ancient Ruins")) return;
            var clone = tile.Clone();
            clone.TileId = sand;
            clone.ObjType = 0;
            clone.ObjectDesc = null;
            w.Map[x, y] = clone;
        }
    }

    internal static class TitanSpirits
    {
        public const string Spirit = "Ruins Boss Spirit";
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, Box> counts =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, Box>();

        private sealed class Box
        {
            public int Left = 9;
            public bool Ready;
            public bool NoneKilled;
        }

        public static int Left(Entity titan) { return counts.GetOrCreateValue(titan).Left; }
        public static bool Ready(Entity titan) { return counts.GetOrCreateValue(titan).Ready; }
        public static bool Exposed(Entity titan) { return counts.GetOrCreateValue(titan).NoneKilled; }
        internal static void Set(Entity titan, int left, bool ready, bool noneKilled)
        {
            var b = counts.GetOrCreateValue(titan);
            b.Left = left;
            b.Ready = ready;
            b.NoneKilled = noneKilled;
        }

        public static List<Entity> Alive(Entity titan)
        {
            var list = new List<Entity>();
            if (titan.Owner == null) return list;
            ushort type = titan.Manager.GameData.IdToObjectType[Spirit];
            foreach (Enemy e in titan.Owner.Enemies.Values)
                if (e.ObjectType == type && e.IsValid() && e.Owner == titan.Owner) list.Add(e);
            return list;
        }

        public static double Threshold(Entity titan)
        {
            return 0.5 - 0.05 * (9 - Left(titan));
        }

        public static int Floor(int left)
        {
            return left >= 7 ? 4 : left >= 4 ? 1 : 0;
        }
    }

    internal class TitanSpiritPhase : Behavior
    {
        private sealed class Run
        {
            public int Started, Elapsed;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            TitanSpirits.Set(host, TitanSpirits.Left(host), false, TitanSpirits.Exposed(host));
            state = new Run { Started = TitanSpirits.Alive(host).Count };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var run = state as Run;
            if (run == null || TitanSpirits.Ready(host)) return;
            run.Elapsed += time.thisTickTimes;
            int alive = TitanSpirits.Alive(host).Count, kills = run.Started - alive;
            int floor = TitanSpirits.Floor(TitanSpirits.Left(host));
            if (alive > floor && run.Elapsed < 12000 - 1000 * kills) return;
            var titan = host as Enemy;
            bool noneKilled = kills == 0;
            TitanSpirits.Set(host, alive, true, noneKilled || TitanSpirits.Exposed(host) && kills == 0);
            if (titan != null && titan.MaxHP > 0)
            {
                titan.HP = Math.Max(1, (int) (titan.MaxHP * (0.1 + 0.1 * alive)));
                titan.UpdateCount++;
            }
        }
    }

    internal class TitanSpiritsTransition : Transition
    {
        private readonly int left;

        public TitanSpiritsTransition(int left, string targetState) : base(targetState)
        {
            this.left = left;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return TitanSpirits.Left(host) == left;
        }
    }

    internal class TitanThresholdTransition : Transition
    {
        public TitanThresholdTransition(string targetState) : base(targetState)
        {
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            return enemy != null && enemy.MaxHP > 0 && (double) enemy.HP / enemy.MaxHP <= TitanSpirits.Threshold(host);
        }
    }

    internal class TitanPhaseOverTransition : Transition
    {
        public TitanPhaseOverTransition(string targetState) : base(targetState)
        {
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return TitanSpirits.Ready(host);
        }
    }

    internal class TitanExposed : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (TitanSpirits.Exposed(host) && !host.HasConditionEffect(ConditionEffects.Exposed))
                host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Exposed, DurationMS = 1000 });
        }
    }

    internal class LampBurst : Behavior
    {
        private readonly int half, step, flightMs;
        private readonly bool aimed;
        private readonly Cooldown coolDown;

        public LampBurst(int half, int step, bool aimed, Cooldown coolDown, int flightMs = 1600)
        {
            this.half = half;
            this.step = step;
            this.aimed = aimed;
            this.flightMs = flightMs;
            this.coolDown = coolDown.Normalize();
        }

        private sealed class Run
        {
            public int Cool, Shift;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Run();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var run = state as Run;
            if (run == null) return;
            run.Cool -= time.thisTickTimes;
            if (run.Cool > 0) return;
            run.Cool += coolDown.Next(Random);
            if (host.GetNearestEntity(20, null) == null) return;
            var points = new List<Position>();
            int perimeter = half * 8;
            for (int k = 0; k < 4; k++)
            {
                int along = (run.Shift + k * half * 2) % Math.Max(1, perimeter);
                points.Add(OnSquare(host, along));
            }
            run.Shift += step;
            if (aimed)
            {
                Entity player = host.GetNearestEntity(20, null);
                if (player != null) points.Add(new Position { X = player.X, Y = player.Y });
            }
            foreach (Position p in points)
                Throw(host, p, flightMs);
        }

        private Position OnSquare(Entity host, int along)
        {
            int side = half * 2;
            int s = along / side, t = along % side;
            float x, y;
            switch (s)
            {
                case 0: x = half - t; y = half; break;
                case 1: x = -half; y = half - t; break;
                case 2: x = -half + t; y = -half; break;
                default: x = half; y = -half + t; break;
            }
            return new Position { X = (float) Math.Floor(host.X) + 0.5f + x, Y = (float) Math.Floor(host.Y) + 0.5f + y };
        }

        private static void Throw(Entity host, Position target, int flightMs)
        {
            World w = host.Owner;
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xffa61e1e),
                TargetId = host.Id,
                PosA = target,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = flightMs / 1000f,
            }, null);
            Entity lamp = host;
            w.Timers.Add(new WorldTimer(flightMs, (world, t) =>
                RuinsPulse.Blast(world, lamp, target, 2.5f, 40, ConditionEffectIndex.Exposed, 2000)));
        }
    }

    internal class RuinsLob : Behavior
    {
        private readonly float radius;
        private readonly int damage, effectMs, flightMs;
        private readonly ConditionEffectIndex effect;
        private readonly double range;
        private readonly Cooldown coolDown;

        public RuinsLob(double radius, int damage, ConditionEffectIndex effect, int effectMs, double range, Cooldown coolDown, int flightMs = 1600)
        {
            this.radius = (float) radius;
            this.damage = damage;
            this.effect = effect;
            this.effectMs = effectMs;
            this.range = range;
            this.flightMs = flightMs;
            this.coolDown = coolDown.Normalize();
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
            Entity player = host.GetNearestEntity(range, null);
            if (player == null || host.HasConditionEffect(ConditionEffects.Stunned))
            {
                state = 0;
                return;
            }
            var target = new Position { X = player.X, Y = player.Y };
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xffb5884f),
                TargetId = host.Id,
                PosA = target,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = flightMs / 1000f,
            }, null);
            Entity thrower = host;
            host.Owner.Timers.Add(new WorldTimer(flightMs, (world, t) =>
                RuinsPulse.Blast(world, thrower, target, radius, damage, effect, effectMs)));
            state = cool + coolDown.Next(Random);
        }
    }

    internal class CircleHome : CycleBehavior
    {
        private readonly float speed, radius;
        private readonly bool reverse;

        public CircleHome(double tilesPerSecond, double radius, bool reverse = false)
        {
            speed = (float) tilesPerSecond;
            this.radius = (float) radius;
            this.reverse = reverse;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            var enemy = host as Enemy;
            if (enemy == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            float cx = enemy.SpawnPoint.X, cy = enemy.SpawnPoint.Y;
            double a = Math.Atan2(host.Y - cy, host.X - cx);
            double r = Math.Sqrt((host.X - cx) * (host.X - cx) + (host.Y - cy) * (host.Y - cy));
            double step = speed * time.thisTickTimes / 1000.0;
            double nr = r + Math.Max(-step, Math.Min(step, radius - r));
            double na = a + (reverse ? -1 : 1) * step / Math.Max(0.5, nr);
            host.ValidateAndMove((float) (cx + nr * Math.Cos(na)), (float) (cy + nr * Math.Sin(na)));
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
