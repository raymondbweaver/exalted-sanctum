using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{

    internal enum BehemothAim
    {
        Random,
        Spin,
        Player,
        Toward
    }

    internal class BehemothVolley : Behavior, IShootsProjectiles
    {
        private readonly double radius, gap, turn;
        private readonly int[] ids;
        private readonly int count, coolDownOffset;
        private readonly BehemothAim aim;
        private readonly ushort? target;
        private readonly double[] offsets;
        private readonly bool bothWays, unseen;
        private readonly Cooldown coolDown;

        private class S { public int Cool; public double Start, Turned; }

        public BehemothVolley(double radius, int[] ids, int count, double gap, BehemothAim aim, int coolDownMs, string target = null,
            double[] offsets = null, double turn = 0, bool bothWays = false, int coolDownOffset = 0, bool unseen = false, int variance = 0)
        {
            this.radius = radius;
            this.ids = ids;
            this.count = count;
            this.gap = gap;
            this.aim = aim;
            this.target = target == null ? null : (ushort?)BehaviorDb.InitGameData.IdToObjectType[target];
            this.offsets = offsets ?? new[] { 0.0 };
            this.turn = turn;
            this.bothWays = bothWays;
            this.unseen = unseen;
            this.coolDownOffset = coolDownOffset;
            coolDown = new Cooldown(coolDownMs, variance);
        }

        public IEnumerable<int> ProjectileIds { get { return ids; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Cool = Cooldown.OnEntry(coolDownOffset, time), Start = Random.NextDouble() * 360 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            double turned = s.Turned;
            s.Turned += turn;
            if (host.HasConditionEffect(ConditionEffects.Stunned) || (!unseen && host.GetNearestEntity(radius, null) == null)) return;
            Func<Position, double> along;
            switch (aim)
            {
                case BehemothAim.Random:
                {
                    double a = Random.NextDouble() * 360;
                    along = p => a;
                    break;
                }
                case BehemothAim.Spin:
                    along = p => s.Start + turned;
                    break;
                default:
                {
                    Entity at = aim == BehemothAim.Player ? host.GetNearestEntity(radius, null) : host.GetNearestEntity(40, target);
                    if (at == null) return;
                    double extra = aim == BehemothAim.Toward ? turned : 0;
                    along = p => Math.Atan2(at.Y - p.Y, at.X - p.X) * 180 / Math.PI + extra;
                    break;
                }
            }
            bool aimedAt = aim != BehemothAim.Random && aim != BehemothAim.Spin;
            foreach (double off in offsets)
                foreach (int id in ids)
                {
                    double o = off;
                    ShootVolleys.Fire(host, time, p => (along(p) + o) * Math.PI / 180, id, count, gap, aimed: aimedAt);
                    if (bothWays) ShootVolleys.Fire(host, time, p => (along(p) + o + 180) * Math.PI / 180, id, count, gap, aimed: aimedAt);
                }
        }
    }

    internal class BehemothThorns : Behavior, IShootsProjectiles
    {
        private readonly double radius, spread;
        private readonly int warnId, delayMs, coolDownMs, coolDownOffset;
        private readonly int[] plus, minus;

        private class S { public int Cool, Pending = -1; public double Angle; }

        public BehemothThorns(double radius, int warnId, int[] plus, int[] minus, double spread, int delayMs, int coolDownMs, int coolDownOffset = 0)
        {
            this.radius = radius;
            this.warnId = warnId;
            this.plus = plus;
            this.minus = minus;
            this.spread = spread;
            this.delayMs = delayMs;
            this.coolDownMs = coolDownMs;
            this.coolDownOffset = coolDownOffset;
        }

        public IEnumerable<int> ProjectileIds
        {
            get
            {
                yield return warnId;
                foreach (int id in plus) yield return id;
                foreach (int id in minus) yield return id;
            }
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Cool = Cooldown.OnEntry(coolDownOffset, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            if (s.Pending >= 0)
            {
                s.Pending -= time.thisTickTimes;
                if (s.Pending <= 0)
                {
                    s.Pending = -1;
                    Thorns(host, time, s.Angle);
                }
            }
            if (!Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDownMs, time);
            Entity at = host.GetNearestEntity(radius, null);
            if (at == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            s.Angle = Math.Atan2(at.Y - host.Y, at.X - host.X) * 180 / Math.PI;
            double a = s.Angle;
            ShootVolleys.Fire(host, time, p => a * Math.PI / 180, warnId, 1, 0);
            if (delayMs <= 0) Thorns(host, time, a);
            else s.Pending = delayMs;
        }

        private void Thorns(Entity host, RealmTime time, double angle)
        {
            foreach (int id in plus) ShootVolleys.Fire(host, time, p => (angle + spread) * Math.PI / 180, id, 1, 0);
            foreach (int id in minus) ShootVolleys.Fire(host, time, p => (angle - spread) * Math.PI / 180, id, 1, 0);
        }
    }

    internal enum BehemothWalkKind
    {
        Circle,
        Dash,
        Roam,
        Hop
    }

    internal class BehemothWalk : CycleBehavior
    {
        private readonly BehemothWalkKind kind;
        private readonly double speed, radius;
        private readonly ushort? anchor;
        private readonly bool clockwise, aroundEntry;
        private readonly int restMs, periodMs;

        private const int HopMs = 200;
        private const double DriftStart = 2.5;

        private class Walk { public float EX, EY; public double TX, TY, DX, DY; public bool Target; public int Rest, Ms; }

        public BehemothWalk(BehemothWalkKind kind, double tilesPerSecond, double radius = 0, string anchor = null, bool clockwise = true,
            bool aroundEntry = false, int restMs = 0, int periodMs = 1200)
        {
            this.kind = kind;
            speed = tilesPerSecond;
            this.radius = radius;
            this.anchor = anchor == null ? null : (ushort?)BehaviorDb.InitGameData.IdToObjectType[anchor];
            this.clockwise = clockwise;
            this.aroundEntry = aroundEntry;
            this.restMs = restMs;
            this.periodMs = periodMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Walk { EX = host.X, EY = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = state as Walk ?? (Walk)(state = new Walk { EX = host.X, EY = host.Y });
            Status = CycleStatus.NotStarted;
            int dt = time.thisTickTimes;
            var enemy = host as Enemy;
            if (enemy == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double slow = host.HasConditionEffect(ConditionEffects.Slowed) ? 0.5 : 1;
            double step = speed * slow * dt / 1000.0;
            Entity a = anchor == null ? null : host.GetNearestEntity(40, anchor);
            double cx = a != null ? a.X : enemy.SpawnPoint.X, cy = a != null ? a.Y : enemy.SpawnPoint.Y;
            double dx = host.X - cx, dy = host.Y - cy, r = Math.Sqrt(dx * dx + dy * dy);
            double nx, ny;
            switch (kind)
            {
                case BehemothWalkKind.Circle:
                {
                    double ang = r < 0.01 ? 0 : Math.Atan2(dy, dx);
                    double nr = r + Math.Max(-step, Math.Min(step, radius - r));
                    double na = ang + (clockwise ? 1 : -1) * step / Math.Max(0.5, nr);
                    nx = cx + nr * Math.Cos(na);
                    ny = cy + nr * Math.Sin(na);
                    break;
                }
                case BehemothWalkKind.Dash:
                    if (r <= 0.5) return;
                    double go = Math.Min(step, r - 0.5);
                    nx = host.X - dx / r * go;
                    ny = host.Y - dy / r * go;
                    break;
                case BehemothWalkKind.Roam:
                {
                    if (w.Rest > 0)
                    {
                        w.Rest -= dt;
                        return;
                    }
                    double ax = aroundEntry ? w.EX : cx, ay = aroundEntry ? w.EY : cy;
                    if (!w.Target)
                    {
                        double ra = Random.NextDouble() * Math.PI * 2, rr = radius * Math.Sqrt(Random.NextDouble());
                        w.TX = ax + rr * Math.Cos(ra);
                        w.TY = ay + rr * Math.Sin(ra);
                        w.Target = true;
                    }
                    double tx = w.TX - host.X, ty = w.TY - host.Y, td = Math.Sqrt(tx * tx + ty * ty);
                    if (td <= step)
                    {
                        nx = w.TX;
                        ny = w.TY;
                        w.Target = false;
                        w.Rest = restMs;
                    }
                    else
                    {
                        nx = host.X + tx / td * step;
                        ny = host.Y + ty / td * step;
                    }
                    break;
                }
                default:
                {
                    int at = w.Ms % periodMs;
                    w.Ms += dt;
                    if (at < 2 * HopMs)
                    {
                        if (at < dt || w.DX == 0 && w.DY == 0)
                        {
                            w.DX = r < 0.01 ? 1 : -dx / r;
                            w.DY = r < 0.01 ? 0 : -dy / r;
                        }
                        double sign = at < HopMs ? 1 : -1;
                        nx = host.X + w.DX * step * sign;
                        ny = host.Y + w.DY * step * sign;
                        break;
                    }
                    if (at - dt < 2 * HopMs)
                    {
                        double ux = r < 0.01 ? 1 : dx / r, uy = r < 0.01 ? 0 : dy / r;
                        double side = Random.Next(2) == 0 ? 1 : -1;
                        w.DX = r > radius ? -ux : -uy * side;
                        w.DY = r > radius ? -uy : ux * side;
                    }
                    double left = 1 - (at - 2 * HopMs) / (double)(periodMs - 2 * HopMs);
                    double drift = DriftStart * Math.Max(0, left) * slow * dt / 1000.0;
                    nx = host.X + w.DX * drift;
                    ny = host.Y + w.DY * drift;
                    break;
                }
            }
            if (host.ValidateAndMove((float)nx, (float)ny))
            {
                host.UpdateCount++;
                Status = CycleStatus.InProgress;
            }
        }
    }

    internal class EggBombs : Behavior
    {
        private readonly double[] distances;
        private readonly float radius;
        private readonly int damage, effectMs, minFlightMs, maxFlightMs, first, coolDownMs, coolDownOffset;
        private readonly ConditionEffectIndex effect;
        private readonly int color;

        private class S { public int Cool; public bool Started; }

        public EggBombs(double[] distances, double radius, int damage, ConditionEffectIndex effect, int effectMs, int color,
            int minFlightMs, int maxFlightMs, int first, int coolDownMs, int coolDownOffset = 0)
        {
            this.distances = distances;
            this.radius = (float)radius;
            this.damage = damage;
            this.effect = effect;
            this.effectMs = effectMs;
            this.color = color;
            this.minFlightMs = minFlightMs;
            this.maxFlightMs = maxFlightMs;
            this.first = first;
            this.coolDownMs = coolDownMs;
            this.coolDownOffset = coolDownOffset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Cool = Cooldown.OnEntry(coolDownOffset, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDownMs, time);
            int n = s.Started ? 1 : first;
            s.Started = true;
            if (host.Owner == null || host.GetNearestEntity(30, null) == null) return;
            for (int i = 0; i < n; i++) Throw(host);
        }

        private void Throw(Entity host)
        {
            double a = Random.NextDouble() * Math.PI * 2, d = distances[Random.Next(distances.Length)];
            var at = new Position { X = host.X + (float)(d * Math.Cos(a)), Y = host.Y + (float)(d * Math.Sin(a)) };
            int flight = Random.Next(minFlightMs, maxFlightMs + 1);
            var look = Tuple.Create(color, true);
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xff000000 | (uint)color),
                TargetId = host.Id,
                PosA = at,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = flight / 1000f
            }, null);
            host.Owner.Timers.Add(new WorldTimer(flight, (w, t) =>
            {
                if (w == null || w.Players == null) return;
                SanctuaryBlast.Burst(w, at, radius, damage, effect, effectMs, host, 0, look);
            }));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
