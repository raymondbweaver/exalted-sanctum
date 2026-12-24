using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.logic.behaviors
{
    internal static class DeityShots
    {
        internal static void Ring(Entity host, int id, double x, double y, double first, int count, double gap, RealmTime time,
            bool turning = false)
        {
            LibraryShots.Fire(host, id, x, y, first + gap * (count - 1) / 2, time, count, gap, turning: turning);
        }

        internal static double AimAt(Entity host, Entity target)
        {
            return Math.Atan2(target.Y - host.Y, target.X - host.X) * 180 / Math.PI;
        }
    }

    internal class DeitySpinner : Behavior
    {
        private readonly bool rage;

        public DeitySpinner(bool rage) { this.rage = rage; }

        private sealed class Cross { public int Cool, Done; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Cross { Cool = Cooldown.OnEntry(0, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Cross;
            if (s == null || s.Done >= 4 || !Cooldown.Elapse(ref s.Cool, time)) return;
            double a = 315 + 45 * s.Done;
            Emitters(host, 2, a, a + 45, Math.Sqrt(2), time);
            if (rage) Emitters(host, 4, a, a, 2, time);
            s.Done++;
            s.Cool = Cooldown.Rearm(s.Cool, 1000, time);
        }

        private static void Emitters(Entity host, int id, double angle, double at, double r, RealmTime time)
        {
            for (int k = 0; k < 4; k++)
            {
                double o = (at + 90 * k) * Math.PI / 180;
                DeityShots.Ring(host, id, host.X + r * Math.Cos(o), host.Y + r * Math.Sin(o), angle, 4, 90, time);
            }
        }
    }

    internal class DeitySpray : Behavior
    {
        private readonly bool rage;

        public DeitySpray(bool rage) { this.rage = rage; }

        private sealed class Burst { public int Cool, Done; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Burst { Cool = Cooldown.OnEntry(0, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Burst;
            if (s == null || s.Done >= 7 || !Cooldown.Elapse(ref s.Cool, time)) return;
            Entity target = host.GetNearestEntity(14, null);
            if (target != null)
            {
                double aim = DeityShots.AimAt(host, target);
                DeityShots.Ring(host, 0, host.X, host.Y, aim - 135, 4, 90, time);
                DeityShots.Ring(host, 1, host.X, host.Y, aim, 2, 180, time);
                if (rage)
                {
                    DeityShots.Ring(host, 3, host.X, host.Y, aim - 22.5, 2, 180, time);
                    DeityShots.Ring(host, 13, host.X, host.Y, aim + 22.5, 2, 180, time);
                }
            }
            s.Done++;
            s.Cool = Cooldown.Rearm(s.Cool, 400, time);
        }
    }

    internal class DeityDiamonds : Behavior
    {
        private static readonly int[] Ids = { 5, 6, 7, 8, 9 }, Counts = { 1, 2, 2, 2, 1 };
        private static readonly int[] PiercingIds = { 10, 11, 12 }, PiercingCounts = { 1, 2, 1 };
        private readonly bool rage;

        public DeityDiamonds(bool rage) { this.rage = rage; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = false;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state is bool && (bool)state) return;
            Entity target = host.GetNearestEntity(14, null);
            if (target == null) return;
            state = true;
            bool piercing = rage && Random.Next(2) == 0;
            int[] ids = piercing ? PiercingIds : Ids, counts = piercing ? PiercingCounts : Counts;
            double aim = DeityShots.AimAt(host, target);
            for (int lane = 0; lane < 3; lane++)
                for (int i = 0; i < ids.Length; i++)
                    DeityShots.Ring(host, ids[i], host.X, host.Y, aim + 120 * lane, counts[i], 0, time);
        }
    }

    internal class DeitySquares : Behavior
    {
        private readonly int offset;

        public DeitySquares(int offset) { this.offset = offset; }

        private sealed class Turn { public int Cool; public double Angle = 285; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Turn { Cool = Cooldown.OnEntry(offset, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Turn;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            for (int id = 14; id <= 17; id++) DeityShots.Ring(host, id, host.X, host.Y, s.Angle, 4, 90, time, turning: true);
            s.Angle = (s.Angle + 15) % 360;
            s.Cool = Cooldown.Rearm(s.Cool, 600, time);
        }
    }

    internal class DeityBolts : Behavior
    {
        private readonly int offset;

        public DeityBolts(int offset) { this.offset = offset; }

        private sealed class Volley { public int Cool; public bool Late; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Volley { Cool = Cooldown.OnEntry(offset, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Volley;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            int way = Random.Next(2) == 0 ? 0 : 1;
            if (!s.Late)
            {
                DeityShots.Ring(host, 18 + 2 * way, host.X, host.Y, 225, 4, 90, time);
                DeityShots.Ring(host, 19 + 2 * way, host.X, host.Y, 180, 4, 90, time);
            }
            else
            {
                int b = 22 + 3 * way;
                DeityShots.Ring(host, b, host.X, host.Y, 225, 4, 90, time);
                DeityShots.Ring(host, b + 1, host.X, host.Y, 202.5, 4, 90, time);
                DeityShots.Ring(host, b + 1, host.X, host.Y, 247.5, 4, 90, time);
                DeityShots.Ring(host, b + 2, host.X, host.Y, 180, 4, 90, time);
            }
            s.Late = !s.Late;
            s.Cool = Cooldown.Rearm(s.Cool, 2000, time);
        }
    }

    internal class DeityBombs : Behavior
    {
        private const float Radius = 2.5f;
        private const int Damage = 100, Flight = 800, SilenceMs = 1000;
        private readonly int offset;

        public DeityBombs(int offset) { this.offset = offset; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(offset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                Entity target = host.GetNearestEntity(16, null);
                if (target != null && target.Dist(host) >= 9)
                {
                    double dx = target.X - host.X, dy = target.Y - host.Y;
                    for (int k = 0; k < 4; k++)
                    {
                        double rx = k == 0 ? dx : k == 1 ? -dy : k == 2 ? -dx : dy;
                        double ry = k == 0 ? dy : k == 1 ? dx : k == 2 ? -dy : -dx;
                        Throw(host, new Position { X = (float)(host.X + rx), Y = (float)(host.Y + ry) });
                    }
                }
                cool = Cooldown.Rearm(cool, 1000, time);
            }
            state = cool;
        }

        private static void Throw(Entity host, Position at)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, Color = new ARGB(0xffff0000), TargetId = host.Id, PosA = at,
                PosB = new Position { X = host.X, Y = host.Y }, Duration = Flight / 1000f
            }, null);
            host.Owner.Timers.Add(new WorldTimer(Flight, (world, t) =>
            {
                if (world == null || world.Players == null) return;
                world.BroadcastPacket(new AOEPacket
                {
                    Position = at, Radius = Radius, Damage = Damage, Effects = ConditionEffectIndex.Silenced,
                    EffectDuration = SilenceMs / 1000f, OriginType = host.ObjectType
                }, null);
                world.FoesAOE(at, Radius, p =>
                {
                    p.Damage(Damage, host as Character, false);
                    (p as Player)?.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Silenced, DurationMS = SilenceMs });
                });
            }));
        }
    }

    internal class DeityHome : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null) return;
            host.Move(e.SpawnPoint.X, e.SpawnPoint.Y);
            host.UpdateCount++;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class DeityGrowIn : Behavior
    {
        private readonly int[] sizes;

        public DeityGrowIn(params int[] sizes) { this.sizes = sizes; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.Size = sizes[0];
            host.UpdateCount++;
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int)state + time.thisTickTimes;
            state = ms;
            int step = Math.Min(sizes.Length - 1, ms / LogicTicker.ExaltTickMs);
            if (host.Size != sizes[step]) { host.Size = sizes[step]; host.UpdateCount++; }
        }
    }

    internal class DeitySpawn : Behavior
    {
        private readonly ushort child;
        private readonly ushort? countAround;
        private readonly double radius, near, far;
        private readonly int max, period, first, initial;

        public DeitySpawn(string child, double radius, int max, int period, int first = -1, double near = 0, double far = 3, int initial = 0, string countAround = null)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            if (countAround != null) this.countAround = BehaviorDb.InitGameData.IdToObjectType[countAround];
            this.radius = radius;
            this.max = max;
            this.period = period;
            this.first = first < 0 ? period : first;
            this.near = near;
            this.far = far;
            this.initial = initial;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            for (int i = 0; i < initial; i++) Make(host);
            state = Cooldown.OnEntry(first, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                var centre = countAround != null ? host.GetNearestEntity(60, countAround) ?? host : host;
                if (centre.CountEntity(radius, child) < max) Make(host);
                cool = Cooldown.Rearm(cool, period, time);
            }
            state = cool;
        }

        private void Make(Entity host)
        {
            var parent = host as Enemy;
            var home = parent != null && parent.Terrain != WmapTerrain.None
                ? parent.Terrain : host.Owner.Map[(int)host.X, (int)host.Y].Terrain;
            double x = host.X, y = host.Y;
            for (int i = 0; i < 10; i++)
            {
                double a = Random.NextDouble() * 2 * Math.PI, d = near + Random.NextDouble() * (far - near);
                double tx = host.X + d * Math.Cos(a), ty = host.Y + d * Math.Sin(a);
                if (tx < 0 || ty < 0 || tx >= host.Owner.Map.Width || ty >= host.Owner.Map.Height) continue;
                if (!host.Owner.IsPassable((int)tx, (int)ty) || host.Owner.Map[(int)tx, (int)ty].Terrain != home) continue;
                x = tx; y = ty;
                break;
            }
            Entity e = Entity.Resolve(host.Manager, child);
            e.Move((float)x, (float)y);
            var enemy = e as Enemy;
            if (enemy != null && parent != null) enemy.Terrain = parent.Terrain;
            host.Owner.EnterWorld(e);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
