using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal static class Tavern
    {
        internal static double Cx(Entity host) { return TheTavern.CentreX; }
        internal static double Cy(Entity host) { return TheTavern.CentreY; }

        internal static bool StepTo(Entity host, double x, double y, double tilesPerSec, RealmTime time)
        {
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = tilesPerSec * time.thisTickTimes / 1000.0;
            if (d <= step) { host.Move((float)x, (float)y); host.UpdateCount++; return true; }
            host.Move((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
            host.UpdateCount++;
            return false;
        }

        internal static Entity Nearest(Entity host, double range = 30)
        {
            return host.GetNearestEntity(range, null);
        }

        internal static void Effect(Entity host, EffectType kind, uint colour, double ax, double ay, double bx, double by, float duration)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = kind, TargetId = host.Id, Color = new ARGB(colour), Duration = duration,
                PosA = new Position { X = (float)ax, Y = (float)ay }, PosB = new Position { X = (float)bx, Y = (float)by }
            }, null);
        }

        internal static Entity Spawn(Entity host, string name, double x, double y)
        {
            var e = Entity.Resolve(host.Manager, name);
            e.Move((float)x, (float)y);
            host.Owner.EnterWorld(e);
            return e;
        }

        internal static void On(Entity host, ConditionEffectIndex effect, bool on)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = on ? -1 : 0 });
        }
    }

    internal class TavernWalk : Behavior
    {
        private readonly double dx, dy, speed;

        public TavernWalk(double dx, double dy, double tilesPerSec) { this.dx = dx; this.dy = dy; speed = tilesPerSec; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null) return;
            if (Tavern.StepTo(host, Tavern.Cx(host) + dx, Tavern.Cy(host) + dy, speed, time)) state = true;
        }
    }

    internal class TavernAtTransition : Transition
    {
        private readonly double dx, dy;

        public TavernAtTransition(double dx, double dy, string targetState) : base(targetState) { this.dx = dx; this.dy = dy; }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return Math.Abs(host.X - (Tavern.Cx(host) + dx)) < 0.05 && Math.Abs(host.Y - (Tavern.Cy(host) + dy)) < 0.05;
        }
    }

    internal class TavernCircle : Behavior
    {
        private readonly double radius, speed, rampTps;
        private readonly bool clockwise;
        private readonly double? startAngle;

        public TavernCircle(double radius, double tilesPerSec, bool clockwise, double rampTps = 2.5, double? startAngle = null)
        {
            this.radius = radius;
            speed = tilesPerSec;
            this.clockwise = clockwise;
            this.rampTps = rampTps;
            this.startAngle = startAngle;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (startAngle != null)
            {
                double a = startAngle.Value * Math.PI / 180;
                host.Move((float)(Tavern.Cx(host) + radius * Math.Cos(a)), (float)(Tavern.Cy(host) + radius * Math.Sin(a)));
                host.UpdateCount++;
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            double cx = Tavern.Cx(host), cy = Tavern.Cy(host), dt = time.thisTickTimes / 1000.0;
            double r = Math.Sqrt((host.X - cx) * (host.X - cx) + (host.Y - cy) * (host.Y - cy));
            double a = Math.Atan2(host.Y - cy, host.X - cx);
            r += Math.Max(-rampTps * dt, Math.Min(rampTps * dt, radius - r));
            a += (clockwise ? 1 : -1) * speed * dt / Math.Max(1, r);
            host.Move((float)(cx + r * Math.Cos(a)), (float)(cy + r * Math.Sin(a)));
            host.UpdateCount++;
        }
    }

    internal class TavernOrbitPlayer : Behavior
    {
        private readonly double radius, speed;
        private readonly bool clockwise;

        public TavernOrbitPlayer(double radius, double tilesPerSec, bool clockwise) { this.radius = radius; speed = tilesPerSec; this.clockwise = clockwise; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = Tavern.Nearest(host);
            if (p == null) return;
            double step = speed * time.thisTickTimes / 1000.0;
            double a = Math.Atan2(host.Y - p.Y, host.X - p.X) + (clockwise ? 1 : -1) * step / radius;
            Tavern.StepTo(host, p.X + radius * Math.Cos(a), p.Y + radius * Math.Sin(a), speed, time);
        }
    }

    internal class TavernChase : Behavior
    {
        private readonly double speed, stop;

        public TavernChase(double tilesPerSec, double stop) { speed = tilesPerSec; this.stop = stop; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = Tavern.Nearest(host);
            if (p == null || host.Dist(p) <= stop) return;
            Tavern.StepTo(host, p.X, p.Y, speed, time);
        }
    }

    internal enum TavernAim
    {
        Fixed,
        Player,
        PlayerFirst,
        Centre,
        Polar
    }

    internal struct TavernVolley
    {
        public readonly int AfterMs, Id, Count;
        public readonly double Gap, Angle, Turn, Jitter;
        public readonly TavernAim Aim;

        public TavernVolley(int afterMs, int id, int count, double gap, TavernAim aim, double angle = 0, double turn = 0, double jitter = 0)
        {
            AfterMs = afterMs; Id = id; Count = count; Gap = gap; Aim = aim; Angle = angle; Turn = turn; Jitter = jitter;
        }
    }

    internal class TavernVolleys : Behavior, IShootsProjectiles
    {
        private readonly TavernVolley[] volleys;
        private readonly int firstMs, loopMs;
        private readonly bool loop;

        public TavernVolleys(TavernVolley[] volleys, int firstMs = 0, int loopMs = 0, bool loop = true)
        {
            this.volleys = volleys; this.firstMs = firstMs; this.loopMs = loopMs; this.loop = loop;
        }

        public IEnumerable<int> ProjectileIds { get { foreach (var v in volleys) yield return v.Id; } }

        private sealed class Progress { public int Cool, Next, Laps; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Progress { Cool = firstMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = (Progress)state;
            p.Cool -= time.thisTickTimes;
            while (p.Cool <= 0 && p.Next < volleys.Length)
            {
                Fire(host, time, volleys[p.Next], p.Laps);
                p.Next++;
                if (p.Next < volleys.Length) p.Cool += volleys[p.Next].AfterMs;
                else if (loop) { p.Next = 0; p.Laps++; p.Cool += loopMs + volleys[0].AfterMs; }
            }
        }

        internal static void Fire(Entity host, RealmTime time, TavernVolley v, int laps)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(v.Id);
            if (desc == null || host.Owner == null) return;
            Entity player = null;
            if (v.Aim == TavernAim.Player || v.Aim == TavernAim.PlayerFirst)
            {
                player = Tavern.Nearest(host, 20);
                if (player == null) return;
            }
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            double gap = v.Gap * Math.PI / 180, add = (v.Angle + v.Turn * laps) * Math.PI / 180;
            ShotStart.Fire(host, desc, pos =>
            {
                double first;
                switch (v.Aim)
                {
                    case TavernAim.Player: first = Math.Atan2(player.Y - pos.Y, player.X - pos.X) + add - gap * (v.Count - 1) / 2; break;
                    case TavernAim.PlayerFirst: first = Math.Atan2(player.Y - pos.Y, player.X - pos.X) + add; break;
                    case TavernAim.Centre: first = Math.Atan2(Tavern.Cy(host) - pos.Y, Tavern.Cx(host) - pos.X) + add - gap * (v.Count - 1) / 2; break;
                    case TavernAim.Polar: first = Math.Atan2(pos.Y - Tavern.Cy(host), pos.X - Tavern.Cx(host)) + add; break;
                    default: first = add; break;
                }
                if (v.Jitter > 0)
                {
                    for (int i = 0; i < v.Count; i++)
                        Send(host, desc, dmg, time, pos, first + gap * i + (Random.NextDouble() * 2 - 1) * v.Jitter * Math.PI / 180, 1, 0);
                    return;
                }
                Send(host, desc, dmg, time, pos, first, v.Count, gap);
            });
        }

        private static void Send(Entity host, ProjectileDesc desc, int dmg, RealmTime time, Position pos, double first, int count, double gap)
        {
            byte id = 0;
            for (int i = 0; i < count; i++)
            {
                Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(first + gap * i));
                host.Owner.EnterWorld(prj);
                if (i == 0) id = prj.ProjectileId;
            }
            host.Owner.BroadcastPacket(new MultiShootPacket
            {
                BulletId = id, OwnerId = host.Id, Position = pos, Angle = (float)first, Damage = (short)dmg,
                BulletType = (byte)desc.BulletType, AngleIncrement = (float)gap, NumShots = (byte)count
            }, null);
        }
    }

    internal class TavernCrossThrow : Behavior
    {
        private readonly double dist;
        private readonly uint colour;
        private readonly float duration;
        private readonly bool inward;

        public TavernCrossThrow(double dist, uint colour, float duration, bool inward) { this.dist = dist; this.colour = colour; this.duration = duration; this.inward = inward; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            double cx = Tavern.Cx(host), cy = Tavern.Cy(host);
            foreach (var d in new[] { new[] { dist, 0 }, new[] { 0, dist }, new[] { -dist, 0 }, new[] { 0, -dist } })
            {
                if (inward) Tavern.Effect(host, EffectType.Throw, colour, cx + d[0], cy + d[1], cx, cy, duration);
                else Tavern.Effect(host, EffectType.Throw, colour, cx + d[0], cy + d[1], 0, 0, duration);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class TavernSpawn : Behavior
    {
        private readonly string name;
        private readonly int delayMs, repeatMs;
        private readonly double[] offsets;

        public TavernSpawn(string name, params double[] offsets) : this(name, 0, 0, offsets) { }

        public TavernSpawn(string name, int delayMs, int repeatMs, params double[] offsets)
        {
            this.name = name; this.delayMs = delayMs; this.repeatMs = repeatMs; this.offsets = offsets;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = delayMs; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (cool == int.MinValue || host.Owner == null) return;
            cool -= time.thisTickTimes;
            if (cool <= 0)
            {
                for (int i = 0; i + 1 < offsets.Length; i += 2)
                    Tavern.Spawn(host, name, Tavern.Cx(host) + offsets[i], Tavern.Cy(host) + offsets[i + 1]);
                cool = repeatMs > 0 ? cool + repeatMs : int.MinValue;
            }
            state = cool;
        }
    }

    internal class TavernInvulnerable : Behavior
    {
        private readonly int ms;

        public TavernInvulnerable(int ms) { this.ms = ms; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = ms });
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class TavernSay : Behavior
    {
        private readonly string text;

        public TavernSay(string text) { this.text = text; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { TheTavern.Say(host, text); }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class TavernInward : Behavior
    {
        private readonly double dist, speed;

        public TavernInward(double dist, double tilesPerSec) { this.dist = dist; speed = tilesPerSec; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            double dx = Tavern.Cx(host) - host.X, dy = Tavern.Cy(host) - host.Y, d = Math.Max(0.01, Math.Sqrt(dx * dx + dy * dy));
            double go = Math.Min(dist, d);
            state = new[] { host.X + dx / d * go, host.Y + dy / d * go };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var t = (double[])state;
            if (t != null && Tavern.StepTo(host, t[0], t[1], speed, time)) state = null;
        }
    }

    internal class TavernThrowPicture : Behavior
    {
        private readonly int objectType;
        private readonly float seconds;

        public TavernThrowPicture(int objectType, float seconds) { this.objectType = objectType; this.seconds = seconds; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, TargetId = host.Id, Color = new ARGB((uint)objectType), Duration = seconds,
                PosA = new Position { X = TheTavern.CentreX, Y = TheTavern.CentreY }, PosB = new Position { X = host.X, Y = host.Y }
            }, null);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class TavernBoneSpike : Behavior, IShootsProjectiles
    {
        private readonly int delay;

        public TavernBoneSpike(int delayMs) { delay = delayMs; }

        private static bool Crossed(int was, int now, int ms) { return was < ms && now >= ms; }

        public IEnumerable<int> ProjectileIds { get { yield return 0; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int was = (int)state, now = was + time.thisTickTimes;
            state = now;
            if (Crossed(was, now, delay + 200)) host.SetPresentationStyle("SetAlt1", time);
            if (Crossed(was, now, delay + 1000))
                host.Owner?.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Flashing, TargetId = host.Id, PosA = new Position { X = 0.4f, Y = 10 }, Color = new ARGB(0xffff002f)
                }, null);
            if (Crossed(was, now, delay + 1200)) host.SetPresentationStyle("SetAlt2", time);
            if (Crossed(was, now, delay + 2600))
            {
                TavernVolleys.Fire(host, time, new TavernVolley(0, 0, 6, 60, TavernAim.Fixed, 270), 0);
                host.Owner?.LeaveWorld(host);
            }
        }
    }

    internal static class TavernBombs
    {
        internal static void Throw(Entity host, double x, double y, int flightMs, uint colour, int objectPicture, float radius, int damage,
            ConditionEffectIndex effect = 0, int effectMs = 0)
        {
            var at = new Position { X = (float)x, Y = (float)y };
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = objectPicture != 0 ? EffectType.BeachBall : EffectType.Throw, TargetId = host.Id, PosA = at,
                PosB = new Position { X = host.X, Y = host.Y },
                Color = new ARGB(objectPicture != 0 ? (uint)objectPicture : colour), Duration = flightMs / 1000f
            }, null);
            ushort origin = host.ObjectType;
            host.Owner.Timers.Add(new WorldTimer(flightMs, (w, t) =>
            {
                w.BroadcastPacket(new AOEPacket
                {
                    Position = at, Radius = radius, Damage = (ushort)damage, OriginType = origin, Color = 0xff0000,
                    Effects = effect, EffectDuration = effectMs / 1000f
                }, null);
                w.FoesAOE(at, radius, p =>
                {
                    p.Damage(damage, host as Character, false);
                    if (effectMs > 0) (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = effectMs });
                });
            }));
        }
    }

    internal class TavernMageBomb : Behavior
    {
        private readonly int firstMs, periodMs;

        public TavernMageBomb(int firstMs, int periodMs) { this.firstMs = firstMs; this.periodMs = periodMs; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = firstMs; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                var p = Tavern.Nearest(host, 20);
                if (p != null) TavernBombs.Throw(host, p.X, p.Y, 1000, 0xffff0000, 0, 2.4f, 200);
                cool += periodMs;
            }
            state = cool;
        }
    }

    internal class TavernBarrel : Behavior, IShootsProjectiles
    {
        private readonly int firstMs, periodMs;

        public TavernBarrel(int firstMs, int periodMs) { this.firstMs = firstMs; this.periodMs = periodMs; }

        public IEnumerable<int> ProjectileIds { get { yield return 0; yield return 1; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new[] { firstMs, 0 }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (int[])state;
            s[0] -= time.thisTickTimes;
            if (s[0] <= 0)
            {
                host.Owner?.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.CircleTelegraph, TargetId = host.Id, PosA = new Position { X = 1.0f, Y = 1.0f }
                }, null);
                s[1] = 1000;
                s[0] += periodMs;
            }
            if (s[1] > 0 && (s[1] -= time.thisTickTimes) <= 0)
            {
                TavernVolleys.Fire(host, time, new TavernVolley(0, 0, 12, 30, TavernAim.Fixed, 270), 0);
                TavernVolleys.Fire(host, time, new TavernVolley(0, 1, 12, 30, TavernAim.Fixed, 270), 0);
            }
        }
    }

    internal class TavernBossBombs : Behavior
    {
        private readonly int firstMs;

        public TavernBossBombs(int firstMs) { this.firstMs = firstMs; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new[] { firstMs, 0 }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (int[])state;
            s[0] -= time.thisTickTimes;
            if (s[0] > 0) return;
            double turn = s[1] % 2 == 0 ? 0 : Math.PI / 4;
            for (int i = 0; i < 4; i++)
            {
                double a = turn + i * Math.PI / 2;
                TavernBombs.Throw(host, Tavern.Cx(host) + 6 * Math.Cos(a), Tavern.Cy(host) + 6 * Math.Sin(a), 1600, 0xffff0000, 0x3D67, 2.5f, 150,
                    (ConditionEffectIndex)30, 3000);
            }
            s[1]++;
            s[0] += 1600;
        }
    }

    internal class TavernDash : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new double[] { 2400, 0, 0, 0 }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (double[])state;
            s[0] -= time.thisTickTimes;
            if (s[1] > 0)
            {
                if (Tavern.StepTo(host, s[2], s[3], 6, time) || (s[1] -= time.thisTickTimes) <= 0) s[1] = 0;
                return;
            }
            var p = Tavern.Nearest(host, 20);
            if (s[0] > 0 || p == null || host.Dist(p) <= 6) return;
            double d = host.Dist(p);
            s[2] = host.X + (p.X - host.X) / d * 1.2;
            s[3] = host.Y + (p.Y - host.Y) / d * 1.2;
            s[1] = 200 + 1200 / 6.0;
            s[0] = 2400;
        }
    }

    internal class TavernPartnerGoneTransition : Transition
    {
        private readonly string partner;

        public TavernPartnerGoneTransition(string partner, string targetState) : base(targetState) { this.partner = partner; }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return false;
            foreach (var e in host.Owner.Enemies.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == partner && e.HP > 0) return false;
            return true;
        }
    }

    internal static class TavernHyupp
    {
        internal static void Throw(Entity npc)
        {
            npc.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, TargetId = npc.Id, Color = new ARGB(0x4552), Duration = 1.6f,
                PosA = new Position { X = TheTavern.CentreX, Y = TheTavern.CentreY }, PosB = new Position { X = npc.X, Y = npc.Y }
            }, null);
        }
    }

    internal class TavernDieAtOne : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e != null && e.Owner != null && e.MaxHP > 1 && e.HP <= 1) e.Death(time);
        }
    }

    internal class TavernBossDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var tavern = e.Host.Owner as TheTavern;
                if (tavern != null) tavern.BossDied(e.Host, e.Time);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
