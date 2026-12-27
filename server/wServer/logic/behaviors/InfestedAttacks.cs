using System;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class RollingBarrel : Behavior
    {
        private const float TouchRange = 1.1f, Blast = 3.5f;
        private const int MinDamage = 900, MaxDamage = 1100, BreakMs = 3000;
        private readonly float Range, Speed;
        private readonly int RespawnMs, readyMs, flashMs, boomMs;
        private readonly string boomId;
        private readonly bool breaksPlayers, lateBlast;

        public RollingBarrel(float speed = 9.4f, float range = 7.5f, int respawnMs = 5000, int readyMs = 0, int flashMs = -1,
            string boom = "pD Barrel Explosion No PvP", int boomMs = 1000, bool breaksPlayers = false, bool lateBlast = false)
        {
            Speed = speed;
            Range = range;
            RespawnMs = respawnMs;
            this.readyMs = readyMs;
            this.flashMs = flashMs;
            boomId = boom;
            this.boomMs = boomMs;
            this.breaksPlayers = breaksPlayers;
            this.lateBlast = lateBlast;
        }

        private sealed class Roll
        {
            public float SpawnX, SpawnY, Dx, Dy, Rolled;
            public bool Rolling, Flashed, Stopped;
            public int Ms;
            public Player By;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Roll { SpawnX = host.X, SpawnY = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Roll;
            if (r == null || host.Owner == null) return;
            r.Ms += time.thisTickTimes;
            if (flashMs >= 0 && !r.Flashed && r.Ms >= flashMs)
            {
                r.Flashed = true;
                NestFire.Flash(host, 0x00ff00, 0.2, 1);
            }
            if (r.Stopped) { Explode(host, r, time); return; }
            if (!r.Rolling)
            {
                if (r.Ms < readyMs) return;
                var p = host.Owner.Players.Values.Where(pl => pl.Dist(host) < TouchRange).OrderBy(pl => pl.Dist(host)).FirstOrDefault();
                if (p == null) return;
                float dx = host.X - p.X, dy = host.Y - p.Y, len = (float) Math.Sqrt(dx * dx + dy * dy);
                if (len < 0.01f) { double a = Random.NextDouble() * Math.PI * 2; dx = (float) Math.Cos(a); dy = (float) Math.Sin(a); len = 1; }
                r.Dx = dx / len; r.Dy = dy / len; r.Rolling = true; r.By = p; r.Rolled = 0;
                return;
            }
            float step = Math.Min(Speed * time.thisTickTimes / 1000f, Range - r.Rolled);
            float hit = -1;
            foreach (var e in host.Owner.Enemies.Values)
            {
                if (!Hittable(host, e)) continue;
                float at = BehaviorMath.SweepHit(host.X, host.Y, r.Dx, r.Dy, step, e.X, e.Y, 1.0f);
                if (at >= 0 && (hit < 0 || at < hit)) hit = at;
            }
            if (hit >= 0)
            {
                if (hit > 0.01f && host.ValidateAndMove(host.X + r.Dx * hit, host.Y + r.Dy * hit)) host.UpdateCount++;
                Stop(host, r, time);
                return;
            }
            float nx = host.X + r.Dx * step, ny = host.Y + r.Dy * step;
            if (!host.ValidateAndMove(nx, ny)) { Stop(host, r, time); return; }
            host.UpdateCount++;
            r.Rolled += step;
            if (r.Rolled >= Range - 0.01f) Stop(host, r, time);
        }

        private static bool IsBarrel(Entity e)
        {
            return e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("pD Barrel");
        }

        private static bool Hittable(Entity host, Entity e)
        {
            return e != host && !IsBarrel(e) && (e.ObjectDesc == null || !e.ObjectDesc.Invincible);
        }

        private static float Dist(Entity e, float x, float y)
        {
            float dx = e.X - x, dy = e.Y - y;
            return (float) Math.Sqrt(dx * dx + dy * dy);
        }

        private void Stop(Entity host, Roll r, RealmTime time)
        {
            if (lateBlast) r.Stopped = true;
            else Explode(host, r, time);
        }

        private void Explode(Entity host, Roll r, RealmTime time)
        {
            var world = host.Owner;
            float x = host.X, y = host.Y;
            var boom = Entity.Resolve(world.Manager, boomId);
            boom.Move(x, y);
            world.EnterWorld(boom);
            world.Timers.Add(new WorldTimer(boomMs, (w, t) => { if (boom.Owner != null) w.LeaveWorld(boom); }));
            if (breaksPlayers)
            {
                var at = new Position { X = x, Y = y };
                world.BroadcastPacket(new AOEPacket
                {
                    Position = at, Radius = Blast, Damage = 0, Effects = ConditionEffectIndex.ArmorBroken, EffectDuration = BreakMs / 1000f,
                    OriginType = boom.ObjectType, Color = 0xffffff
                }, null);
                world.FoesAOE(at, Blast, p => (p as Entity)?.ApplyConditionEffect(new ConditionEffect
                {
                    Effect = ConditionEffectIndex.ArmorBroken, DurationMS = BreakMs
                }));
            }
            int damage = MinDamage + Random.Next(MaxDamage - MinDamage + 1);
            foreach (var e in world.Enemies.Values.Where(e => Hittable(host, e) && Dist(e, x, y) < Blast).ToList())
            {
                e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = 0 });
                if (r.By != null && r.By.Owner == world)
                    e.Damage(r.By, time, damage, true, false, null);
                if (e.Owner != null)
                    e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.ArmorBroken, DurationMS = BreakMs });
            }
            ushort type = host.ObjectType;
            float sx = r.SpawnX, sy = r.SpawnY;
            world.LeaveWorld(host);
            world.Timers.Add(new WorldTimer(RespawnMs, (w, t) =>
            {
                if (w == null || w.Players == null || w.Enemies == null) return;
                var again = Entity.Resolve(w.Manager, type);
                again.Move(sx, sy);
                w.EnterWorld(again);
            }));
        }
    }
    internal abstract class InvulnerableClock : Behavior
    {
        private sealed class Clock
        {
            public long Ms;
            public bool On;
        }

        protected abstract bool ShutAt(long ms);

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var c = new Clock { On = ShutAt(0) };
            state = c;
            Set(host, c.On);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Clock;
            if (c == null) return;
            c.Ms += time.thisTickTimes;
            bool on = ShutAt(c.Ms);
            if (on == c.On) return;
            c.On = on;
            Set(host, on);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            Set(host, false);
        }

        private static void Set(Entity host, bool on)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = on ? -1 : 0 });
        }
    }

    internal class InvulnerableSpells : InvulnerableClock
    {
        private readonly int first, open, shut;

        public InvulnerableSpells(int first, int open = int.MaxValue, int shut = 0)
        {
            this.first = first;
            this.open = open;
            this.shut = shut;
        }

        protected override bool ShutAt(long ms)
        {
            if (ms < first) return true;
            if (shut <= 0) return false;
            return (ms - first) % ((long) open + shut) >= open;
        }
    }

    internal class TangentChase : CycleBehavior
    {
        private readonly float speed, acquireRange, radius, farSpeed, farRange;

        private sealed class Chase
        {
            public int Target = -1, Side = 1;
        }

        public TangentChase(double speed, double acquireRange, double radius, double farSpeed = 0, double farRange = 0)
        {
            this.speed = (float) speed;
            this.acquireRange = (float) acquireRange;
            this.radius = (float) radius;
            this.farSpeed = (float) farSpeed;
            this.farRange = (float) Math.Max(farRange, acquireRange);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Chase ?? new Chase();
            state = s;
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            var player = host.GetNearestEntity(farSpeed > 0 ? farRange : acquireRange, null);
            if (player == null) { s.Target = -1; return; }
            if (player.Id != s.Target) { s.Target = player.Id; s.Side = Random.Next(2) == 0 ? -1 : 1; }
            double dx = player.X - host.X, dy = player.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.01) return;
            bool far = d > acquireRange;
            double off = far ? 0 : d > radius ? Math.Asin(radius / d) : Math.PI / 2;
            double angle = Math.Atan2(dy, dx) + s.Side * off;
            float step = host.GetSpeed(far ? farSpeed : speed) * (time.thisTickTimes / 1000f);
            host.ValidateAndMove(host.X + (float) Math.Cos(angle) * step, host.Y + (float) Math.Sin(angle) * step);
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }

    internal class BlastLeaving : Behavior
    {
        private readonly float radius;
        private readonly int damage, leaveMs;
        private readonly string leave;

        public BlastLeaving(double radius, int damage, string leave, int leaveMs)
        {
            this.radius = (float) radius;
            this.damage = damage;
            this.leave = leave;
            this.leaveMs = leaveMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var world = host.Owner;
            if (world == null) return;
            var at = new Position { X = host.X, Y = host.Y };
            SanctuaryBlast.Burst(world, at, radius, damage, ConditionEffectIndex.Nothing, 0, host);
            var mark = Entity.Resolve(world.Manager, leave);
            mark.Move(at.X, at.Y);
            world.EnterWorld(mark);
            world.Timers.Add(new WorldTimer(leaveMs, (w, t) => { if (mark.Owner != null) w.LeaveWorld(mark); }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class CircleInPlace : CycleBehavior
    {
        private readonly float speed, radius;

        private sealed class Loop
        {
            public float X, Y;
            public double Angle;
        }

        public CircleInPlace(double speed, double radius)
        {
            this.speed = (float) speed;
            this.radius = (float) radius;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            double start = Random.NextDouble() * Math.PI * 2;
            state = new Loop
            {
                X = host.X - (float) (Math.Cos(start) * radius),
                Y = host.Y - (float) (Math.Sin(start) * radius),
                Angle = start
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (Loop) state;
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            float step = host.GetSpeed(speed) * (time.thisTickTimes / 1000f);
            s.Angle += step / radius;
            host.ValidateAndMove(s.X + (float) (Math.Cos(s.Angle) * radius), s.Y + (float) (Math.Sin(s.Angle) * radius));
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }
    internal class DropObject : Behavior
    {
        private readonly ushort child;
        private readonly double range;
        private readonly Cooldown coolDown;

        public DropObject(string child, double range, Cooldown coolDown)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.range = range;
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
                if (host.GetNearestEntity(range, null) != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                {
                    var entity = Entity.Resolve(host.Manager, child);
                    entity.Move(host.X, host.Y);
                    host.Owner.EnterWorld(entity);
                }
                cool += coolDown.Next(Random);
            }
            state = cool;
        }
    }
    internal class ColonyPairs : Behavior
    {
        private readonly ushort[] children;
        private readonly int coolDown, cap;
        private readonly double range, capRange;

        public ColonyPairs(int coolDown, int cap, double capRange, double range, params string[] children)
        {
            this.capRange = capRange;
            this.children = children.Select(c => BehaviorDb.InitGameData.IdToObjectType[c]).ToArray();
            this.coolDown = coolDown;
            this.cap = cap;
            this.range = range;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.GetNearestEntity(range, null) == null) return;
            int cool = (state as int? ?? coolDown) - time.thisTickTimes;
            if (cool <= 0)
            {
                foreach (var child in children)
                {
                    if (host.CountEntity(capRange, child) >= cap) continue;
                    var entity = Entity.Resolve(host.Manager, child);
                    entity.Move(host.X, host.Y);
                    if (entity is Enemy && host is Enemy) ((Enemy) entity).Terrain = ((Enemy) host).Terrain;
                    host.Owner.EnterWorld(entity);
                }
                cool += coolDown;
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
