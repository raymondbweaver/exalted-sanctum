using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal static class Halls
    {
        internal static Entity Bring(Entity host, string name, double x, double y)
        {
            Entity e = Entity.Resolve(host.Manager, name);
            e.Move((float)x, (float)y);
            host.Owner.EnterWorld(e);
            return e;
        }

        internal static void Ring(Entity host, int id, double first, RealmTime time, int count, double gap, bool turning = false)
        {
            LibraryShots.Fire(host, id, host.X, host.Y, first + gap * (count - 1) / 2, time, count, gap, turning: turning);
        }
    }

    internal class HallsHealthScale : Behavior
    {
        private readonly double share;

        public HallsHealthScale(double share)
        {
            this.share = share;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int players = Math.Max(1, host.Owner.Players.Count);
            if (state != null && (int)state == players) return;
            state = players;
            HeroicHealthScale.Scale(enemy, share, players);
        }
    }

    internal class HallsDeath : Behavior
    {
        private readonly Action<LostHalls, Entity, RealmTime> onDeath;

        public HallsDeath(Action<LostHalls, Entity, RealmTime> onDeath)
        {
            this.onDeath = onDeath;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var halls = e.Host.Owner as LostHalls;
                if (halls != null) onDeath(halls, e.Host, e.Time);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class SpawnPillarGuard : Behavior
    {
        private const double Near = 7;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
            state = true;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            bool shut = state is bool && (bool)state;
            bool near = host.GetNearestEntity(Near, null) != null;
            if (near == !shut) return;
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, !near);
            state = !near;
        }
    }

    internal class FlameCircle : Behavior
    {
        private const double Speed = 2;

        private sealed class Circle
        {
            public double CX, CY, R, Angle;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var halls = host.Owner as LostHalls;
            if (halls == null || halls.Layout == null) return;
            var c = state as Circle;
            if (c == null)
            {
                double r;
                if (!halls.FlameOrbits.TryGetValue(host.Id, out r)) r = LostHalls.FlameRadius[0];
                state = c = new Circle { CX = halls.Layout.TitanX + .5, CY = halls.Layout.TitanY + .5, R = r };
            }
            double d = Math.Sqrt((host.X - c.CX) * (host.X - c.CX) + (host.Y - c.CY) * (host.Y - c.CY));
            double step = Speed * time.thisTickTimes / 1000.0;
            if (d < c.R - 0.05)
            {
                double a = d < 0.01 ? c.Angle : Math.Atan2(host.Y - c.CY, host.X - c.CX);
                c.Angle = a;
                double nd = Math.Min(c.R, d + step);
                host.Move((float)(c.CX + Math.Cos(a) * nd), (float)(c.CY + Math.Sin(a) * nd));
            }
            else
            {
                c.Angle += step / c.R;
                host.Move((float)(c.CX + Math.Cos(c.Angle) * c.R), (float)(c.CY + Math.Sin(c.Angle) * c.R));
            }
            host.UpdateCount++;
        }
    }

    internal class TitanFight : Behavior
    {
        private const int FireAt = 48000, VulnerableAt = LostHalls.AbsorbMs, RingMs = 400;
        private const int Bullet = 0, Rings = 8, Steps = 9, StatusAt = 4, StatusShots = 12;
        private const double First = 180, Turn = 5, StatusGap = 30, SpiritsBelow = 0.40;
        private const int GuardFromMs = 0, GuardMs = 2400, AfterSpiritsMs = 1000;

        private sealed class Fight
        {
            public long NextRing, LastRing, GuardOn = -1, GuardOff;
            public int Volley;
            public bool Firing, Open, Spirits, Guarded;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
            state = new Fight();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var halls = host.Owner as LostHalls;
            var enemy = host as Enemy;
            if (f == null || halls == null || enemy == null || halls.ThirdFlameAt < 0) return;
            long now = time.tickTimes, since = now - halls.ThirdFlameAt;
            if (!f.Firing && since >= FireAt)
            {
                f.Firing = true;
                f.NextRing = now;
            }
            if (!f.Open && since >= VulnerableAt)
            {
                f.Open = true;
                LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
            }
            if (!f.Firing) return;
            if (f.Open && !f.Spirits && enemy.HP < enemy.MaxHP * SpiritsBelow)
            {
                f.Spirits = true;
                for (int i = 0; i < 3; i++) Halls.Bring(host, "LH Evil Spirit 1", host.X, host.Y);
                f.GuardOn = now + GuardFromMs;
                f.GuardOff = f.GuardOn + GuardMs;
                f.Volley = 0;
                f.NextRing = Math.Max(now, f.LastRing + AfterSpiritsMs);
            }
            if (f.GuardOn >= 0 && !f.Guarded && now >= f.GuardOn)
            {
                f.Guarded = true;
                LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
            }
            if (f.Guarded && now >= f.GuardOff)
            {
                f.Guarded = false;
                f.GuardOn = -1;
                LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
            }
            if (now >= f.NextRing)
            {
                Halls.Ring(host, Bullet, First + Turn * (f.Volley % Steps), time, Rings, 360.0 / Rings, true);
                if (f.Volley % Steps == StatusAt)
                    Halls.Ring(host, 1 + Random.Next(7), First, time, StatusShots, StatusGap);
                f.Volley++;
                f.LastRing = now;
                f.NextRing = now + RingMs;
            }
        }
    }

    internal class SpectralSentry : Behavior
    {
        private const int Full = 140, FirstShotMs = 1600, VolleyMs = 800, ShrinkStepMs = 200, ShrinkBy = 21, NextAtMs = 800, GoneAtMs = 1000;
        private const int DyingVolleys = 6, GrowStepMs = 200;
        private const double Speed = 5.4, Reach = 20, Stop = 1, NextOff = 3.85;
        private static readonly int[] Grow = { 0, 60, 80, 100, 120, 140 };
        private static readonly int[][] Volleys = { new[] { 0, 9, 40, 290 }, new[] { 1, 12, 30, 270 }, new[] { 2, 18, 20, 270 } };
        private readonly string next;
        private readonly int stayMs;
        private readonly bool grows, dying;

        public SpectralSentry(string next, int stayMs, bool grows)
        {
            this.next = next;
            this.stayMs = stayMs;
            this.grows = grows;
            dying = next == null;
        }

        private sealed class Body
        {
            public long Born, NextShot, ShrinkAt = -1;
            public int Volley;
            public bool Passed;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Body { Born = time.tickTimes, NextShot = time.tickTimes + FirstShotMs };
            SetSize(host, grows ? Grow[0] : Full);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var b = state as Body;
            if (b == null || host.Owner == null) return;
            long now = time.tickTimes, age = now - b.Born;
            if (grows && age < GrowStepMs * Grow.Length) SetSize(host, Grow[Math.Min(Grow.Length - 1, (int)(age / GrowStepMs))]);
            if (!dying && b.ShrinkAt < 0 && age >= stayMs) b.ShrinkAt = now;
            if (b.ShrinkAt >= 0)
            {
                long k = now - b.ShrinkAt;
                SetSize(host, Math.Max(0, Full - ShrinkBy * (1 + (int)(k / ShrinkStepMs))));
                if (!b.Passed && k >= NextAtMs)
                {
                    b.Passed = true;
                    Entity target = host.GetNearestEntity(60, null) ?? host;
                    double a = Random.NextDouble() * Math.PI * 2;
                    double x = target.X + Math.Cos(a) * NextOff, y = target.Y + Math.Sin(a) * NextOff;
                    if (!host.Owner.IsPassable((int)x, (int)y)) { x = target.X; y = target.Y; }
                    LibraryShots.Spawn(host, next, x, y);
                }
                if (k >= GoneAtMs) host.Owner.LeaveWorld(host);
                return;
            }
            Entity player = host.GetNearestEntity(Reach, null);
            if (player != null)
            {
                double dx = player.X - host.X, dy = player.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > Stop)
                {
                    double step = Math.Min(d - Stop, Speed * time.thisTickTimes / 1000.0);
                    host.ValidateAndMove((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
                    host.UpdateCount++;
                }
            }
            if (now >= b.NextShot)
            {
                int[] v = Volleys[b.Volley % Volleys.Length];
                Halls.Ring(host, v[0], v[3], time, v[1], v[2]);
                b.Volley++;
                b.NextShot += VolleyMs;
                if (dying && b.Volley >= DyingVolleys)
                {
                    var enemy = host as Enemy;
                    var near = host.Owner.Players.Values.Where(p => p.DistSqr(host) <= host.Owner.SightRadius * host.Owner.SightRadius).ToList();
                    if (enemy != null) enemy.DeathWithoutDrops(time, near);
                    else host.Owner.LeaveWorld(host);
                }
            }
        }

        private static void SetSize(Entity host, int size)
        {
            if (host.Size == size) return;
            host.Size = size;
            host.UpdateCount++;
        }
    }

    internal class BlobBrood : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
            if (host.Owner == null) return;
            for (int i = 0; i < 3; i++)
            {
                double a = Random.NextDouble() * Math.PI * 2;
                Halls.Bring(host, "LH Grotto Slime", host.X + Math.Cos(a), host.Y + Math.Sin(a));
            }
            Halls.Bring(host, "LH Grotto Bat", host.X, host.Y);
            Halls.Bring(host, "LH Grotto Rat", host.X, host.Y);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class ArmorbearerBursts : Behavior
    {
        private static readonly int[] Counts = { 4, 3, 2 };
        private const int StepMs = 400, CycleMs = 1600;
        private const double Reach = 10;

        private sealed class Burst
        {
            public long Next, CycleStart;
            public int Step;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var b = state as Burst;
            if (b == null) state = b = new Burst { Next = time.tickTimes, CycleStart = time.tickTimes };
            if (time.tickTimes < b.Next) return;
            Entity target = host.GetNearestEntity(Reach, null);
            if (target == null) return;
            if (b.Step == 0) b.CycleStart = time.tickTimes;
            double a = Math.Atan2(target.Y - host.Y, target.X - host.X) * 180 / Math.PI;
            LibraryShots.Fire(host, 0, host.X, host.Y, a, time, Counts[b.Step], 10);
            LibraryShots.Fire(host, 0, host.X, host.Y, a + 180, time, Counts[b.Step], 10);
            b.Step = (b.Step + 1) % Counts.Length;
            b.Next = b.Step == 0 ? b.CycleStart + CycleMs : time.tickTimes + StepMs;
        }
    }

    internal class SelfArmorBreak : Behavior
    {
        private const int Every = 7000, For = 1000;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            long next = state == null ? time.tickTimes + Every : (long)state;
            if (time.tickTimes < next)
            {
                state = next;
                return;
            }
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.ArmorBroken, DurationMS = For });
            state = time.tickTimes + Every;
        }
    }

    internal class MarbleEyeAura : Behavior
    {
        private const double Reach = 4.5;
        private const int Every = 500, For = 1000;
        private static readonly Dictionary<string, ConditionEffectIndex> Hostile = new Dictionary<string, ConditionEffectIndex>
        {
            { "", ConditionEffectIndex.Slowed }, { "SetAlt1", ConditionEffectIndex.Weak }, { "SetAlt2", ConditionEffectIndex.Dazed },
            { "SetAlt4", ConditionEffectIndex.Curse }, { "SetAlt5", ConditionEffectIndex.Bleeding }
        };
        private static readonly Dictionary<string, ConditionEffectIndex> Friendly = new Dictionary<string, ConditionEffectIndex>
        {
            { "", ConditionEffectIndex.Speedy }, { "SetAlt1", ConditionEffectIndex.Damaging }, { "SetAlt2", ConditionEffectIndex.Berserk },
            { "SetAlt3", ConditionEffectIndex.Healing }
        };
        private readonly Dictionary<string, ConditionEffectIndex> effects;

        public MarbleEyeAura(bool friendly)
        {
            effects = friendly ? Friendly : Hostile;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            long next = state == null ? 0 : (long)state;
            if (time.tickTimes < next || host.Owner == null) return;
            state = time.tickTimes + Every;
            ConditionEffectIndex effect;
            if (!effects.TryGetValue(host.PresentationStyle ?? "", out effect)) return;
            foreach (var p in host.Owner.Players.Values)
                if ((p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) <= Reach * Reach)
                    p.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = For });
        }
    }

    internal class HallsPillar : Behavior
    {
        private const double Reach = 7;
        private const int Every = 400;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            long next = state == null ? 0 : (long)state;
            if (time.tickTimes < next || host.Owner == null) return;
            Entity target = host.GetNearestEntity(Reach, null);
            if (target == null) return;
            string style = host.PresentationStyle ?? "";
            int id = style.StartsWith("SetAlt") ? int.Parse(style.Substring(6)) : 0;
            LibraryShots.Fire(host, id, host.X, host.Y, Math.Atan2(target.Y - host.Y, target.X - host.X) * 180 / Math.PI, time, 1, 0);
            state = next > 0 && time.tickTimes - next < Every ? next + Every : time.tickTimes + Every;
        }
    }

    internal class ArmoredAtHalf : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (state != null || e == null || e.HP > e.MaxHP / 2) return;
            state = true;
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Armored, DurationMS = -1 });
        }
    }

    internal class HallsBring : Behavior
    {
        private readonly string[] names;
        private readonly int[] counts;

        public HallsBring(string[] names, int[] counts)
        {
            this.names = names;
            this.counts = counts;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            for (int k = 0; k < names.Length; k++)
                for (int i = 0; i < counts[k]; i++)
                {
                    double a = Random.NextDouble() * Math.PI * 2, r = Random.NextDouble() * 2;
                    Halls.Bring(host, names[k], host.X + Math.Cos(a) * r, host.Y + Math.Sin(a) * r);
                }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
    internal class CrusadeFormation : Behavior
    {
        private const string Leader = "LH Commander of the Crusade";
        private const double Room = 14, Chase = 12, Leash = 12, SlotMin = 3, SlotMax = 6, StopSpread = 1.5;
        private readonly float speed;
        private readonly double stop;
        private readonly ushort leaderType;

        public CrusadeFormation(double speed, double stop)
        {
            this.speed = (float)speed;
            this.stop = stop;
            leaderType = BehaviorDb.InitGameData.IdToObjectType[Leader];
        }

        private sealed class Place
        {
            public double Angle, Radius, Stand;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed) || host.Owner == null) return;
            var p = state as Place;
            if (p == null)
                state = p = new Place
                {
                    Angle = Random.NextDouble() * Math.PI * 2, Radius = SlotMin + Random.NextDouble() * (SlotMax - SlotMin),
                    Stand = stop + Random.NextDouble() * StopSpread
                };
            Entity leader = host.GetNearestEntity(Room, leaderType);
            if (leader == null) return;
            double tx = leader.X + Math.Cos(p.Angle) * p.Radius, ty = leader.Y + Math.Sin(p.Angle) * p.Radius;
            Entity player = host.GetNearestEntity(Chase, null);
            if (player != null)
            {
                double dx = host.X - player.X, dy = host.Y - player.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 0.01) { dx = Math.Cos(p.Angle); dy = Math.Sin(p.Angle); d = 1; }
                tx = player.X + dx / d * p.Stand;
                ty = player.Y + dy / d * p.Stand;
            }
            double lx = tx - leader.X, ly = ty - leader.Y, ld = Math.Sqrt(lx * lx + ly * ly);
            if (ld > Leash)
            {
                tx = leader.X + lx / ld * Leash;
                ty = leader.Y + ly / ld * Leash;
            }
            double mx = tx - host.X, my = ty - host.Y, md = Math.Sqrt(mx * mx + my * my);
            if (md < 0.3) return;
            double step = Math.Min(md, host.GetSpeed(speed) * time.thisTickTimes / 1000.0);
            host.ValidateAndMove((float)(host.X + mx / md * step), (float)(host.Y + my / md * step));
            host.UpdateCount++;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
