using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal class SewerTrail : Behavior
    {
        private readonly string child;
        private readonly int periodMs;

        public SewerTrail(string child, int periodMs)
        {
            this.child = child;
            this.periodMs = periodMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = periodMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (int)state - time.thisTickTimes;
            if (left <= 0)
            {
                left += periodMs;
                if (host.Owner != null && host.GetNearestEntity(20, null) != null)
                {
                    Bring.By(host, child, (float)Math.Round(host.X * 2) / 2, (float)Math.Round(host.Y * 2) / 2);
                }
            }
            state = left;
        }
    }

    internal class SewerPuddle : Behavior
    {
        private readonly float radius;
        private readonly int damage, periodMs, lifeMs, effectMs;
        private readonly ConditionEffectIndex? effect;

        public SewerPuddle(double radius, int damage, int periodMs, int lifeMs, ConditionEffectIndex? effect = null, int effectMs = 0)
        {
            this.radius = (float)radius;
            this.damage = damage;
            this.periodMs = periodMs;
            this.lifeMs = lifeMs;
            this.effect = effect;
            this.effectMs = effectMs;
        }

        private sealed class Clock
        {
            public int Next, Age;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Clock();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = (Clock)state;
            c.Age += time.thisTickTimes;
            if (c.Age > lifeMs + 200)
            {
                host.Owner?.LeaveWorld(host);
                return;
            }
            c.Next -= time.thisTickTimes;
            if (c.Next > 0 || c.Age > lifeMs) return;
            c.Next += periodMs;
            World world = host.Owner;
            if (world == null) return;
            var at = new Position { X = host.X, Y = host.Y };
            Fx.Blast(world, at, radius, damage, host, host.ObjectType, effect ?? ConditionEffectIndex.Nothing, effectMs, -1);
        }
    }

    internal class SewersDeath : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var sewers = e.Host.Owner as ToxicSewers;
                sewers?.GulpordDied(e.Host);
            };
        }
    }

    internal static class SewerPlace
    {
        public static Position Centre(Entity host, bool treasure)
        {
            var sewers = host.Owner as ToxicSewers;
            if (sewers != null && sewers.Layout != null && (!treasure || sewers.Layout.HasTreasure))
                return treasure
                    ? new Position { X = sewers.Layout.TreasureX + 0.5f, Y = sewers.Layout.TreasureY + 0.5f }
                    : new Position { X = sewers.Layout.BossX + 0.5f, Y = sewers.Layout.BossY + 0.5f };
            var enemy = host as Enemy;
            return enemy != null ? enemy.SpawnPoint : new Position { X = host.X, Y = host.Y };
        }
    }

    internal class SewerCircle : Behavior
    {
        private readonly float radius, tilesPerSecond, startDeg;
        private readonly bool treasure;

        public SewerCircle(double radius, double tilesPerSecond, double startDeg, bool treasure = false)
        {
            this.radius = (float)radius;
            this.tilesPerSecond = (float)tilesPerSecond;
            this.startDeg = (float)startDeg;
            this.treasure = treasure;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Position c = SewerPlace.Centre(host, treasure);
            state = float.IsNaN(startDeg) ? Math.Atan2(host.Y - c.Y, host.X - c.X) : startDeg * Math.PI / 180;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double angle = (double)state - tilesPerSecond / radius * time.thisTickTimes / 1000.0;
            state = angle;
            Position c = SewerPlace.Centre(host, treasure);
            float tx = c.X + radius * (float)Math.Cos(angle), ty = c.Y + radius * (float)Math.Sin(angle);
            Steps.By(host, tx, ty, tilesPerSecond * 1.5f * time.thisTickTimes / 1000f);
        }
    }

    internal class SewerGoTo : Behavior
    {
        private readonly float dx, dy, tilesPerSecond;
        private readonly bool treasure;

        public SewerGoTo(double dx, double dy, double tilesPerSecond, bool treasure = false)
        {
            this.dx = (float)dx;
            this.dy = (float)dy;
            this.tilesPerSecond = (float)tilesPerSecond;
            this.treasure = treasure;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Position c = SewerPlace.Centre(host, treasure);
            Steps.By(host, c.X + dx, c.Y + dy, tilesPerSecond * time.thisTickTimes / 1000f);
        }
    }

    internal class SewerSway : Behavior
    {
        private readonly float dx, dy, reach, tilesPerSecond;
        private readonly bool across;
        private readonly int delayMs;

        public SewerSway(double dx, double dy, bool across, double reach, double tilesPerSecond, int delayMs = 0)
        {
            this.dx = (float)dx;
            this.dy = (float)dy;
            this.across = across;
            this.reach = (float)reach;
            this.tilesPerSecond = (float)tilesPerSecond;
            this.delayMs = delayMs;
        }

        private sealed class Sway
        {
            public int Wait;
            public int Sign = -1;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Sway { Wait = delayMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (Sway)state;
            if (s.Wait > 0) { s.Wait -= time.thisTickTimes; return; }
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            Position c = SewerPlace.Centre(host, false);
            float px = c.X + dx + (across ? s.Sign * reach : 0), py = c.Y + dy + (across ? 0 : s.Sign * reach);
            Steps.By(host, px, py, tilesPerSecond * time.thisTickTimes / 1000f);
            if (Math.Abs(host.X - px) < 0.01f && Math.Abs(host.Y - py) < 0.01f) s.Sign = -s.Sign;
        }
    }

    internal class SewerShootFromCentre : Behavior
    {
        private readonly int projectileId, coolDownMs;
        private readonly double offsetDeg;

        public SewerShootFromCentre(int projectileId, double offsetDeg, int coolDownMs)
        {
            this.projectileId = projectileId;
            this.offsetDeg = offsetDeg;
            this.coolDownMs = coolDownMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (int)state - time.thisTickTimes;
            if (left <= 0)
            {
                left += coolDownMs;
                if (!host.HasConditionEffect(ConditionEffects.Stunned) && host.GetNearestEntity(20, null) != null)
                {
                    Position c = SewerPlace.Centre(host, false);
                    double angle = Shots.Angle(c, host) + offsetDeg;
                    Shots.Fan(host, time, projectileId, angle);
                }
            }
            state = left;
        }
    }

    internal class SewerSpawnHere : Behavior
    {
        private readonly string[] children;

        public SewerSpawnHere(params string[] children)
        {
            this.children = children;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            foreach (string c in children)
            {
                Bring.By(host, c, host.X, host.Y);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class SewerBoxOnCentre : Behavior
    {
        private readonly string child;

        public SewerBoxOnCentre(string child)
        {
            this.child = child;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            Position c = SewerPlace.Centre(host, true);
            Bring.By(host, child, c.X, c.Y);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
