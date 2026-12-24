using System;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{
    internal class CemeteryReady : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var cemetery = host.Owner as HauntedCemetery;
            if (cemetery != null) cemetery.Ready(host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class CemeteryHealthScale : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || !(host.Owner is HauntedCemetery) || enemy.ObjectDesc == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int players = Math.Max(1, host.Owner.Players.Count);
            if (state != null && (int)state == players) return;
            state = players;
            int max = BehaviorMath.ScaledMaxHp(enemy.BaseMaxHP, HeroicHealthScale.DungeonBossShare, players);
            if (max == enemy.MaxHP || enemy.MaxHP <= 0) return;
            enemy.HP = (int)Math.Max(1, (long)enemy.HP * max / enemy.MaxHP);
            enemy.MaxHP = max;
            enemy.UpdateCount++;
        }
    }

    internal class CemeteryBossDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var cemetery = e.Host.Owner as HauntedCemetery;
                if (cemetery == null) return;
                if (e.Host.ObjectDesc.ObjectId == HauntedCemetery.Skuld) cemetery.SkuldYielded();
                else cemetery.BossDied(e.Host);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class BridePossess : Behavior
    {
        private readonly string decor, statue;
        private readonly float x, y;

        public BridePossess(string decor, string statue, float x, float y)
        {
            this.decor = decor;
            this.statue = statue;
            this.x = x;
            this.y = y;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var cemetery = host.Owner as HauntedCemetery;
            if (cemetery == null) return;
            foreach (var e in cemetery.StaticObjects.Values.Concat<Entity>(cemetery.Enemies.Values)
                .Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == decor).ToList())
                cemetery.LeaveWorld(e);
            state = cemetery.Add(statue, x, y);
            host.Move(x, y);
            host.UpdateCount++;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Entity;
            if (s == null || s.Owner == null) return;
            host.Move(s.X, s.Y);
            host.UpdateCount++;
        }
    }

    internal class SkuldBlink : Behavior
    {
        private readonly float x, y;

        public SkuldBlink(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 800;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (int)state;
            if (left < 0) return;
            left -= time.thisTickTimes;
            if (left <= 0)
            {
                host.Move(x, y);
                host.UpdateCount++;
                left = -1;
            }
            state = left;
        }
    }

    internal class SkuldZombies : Behavior
    {
        private readonly int count, periodMs;
        private readonly double radius;

        public SkuldZombies(int count, double radius, int periodMs)
        {
            this.count = count;
            this.radius = radius;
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
                Holes(host, count, radius);
                left += periodMs;
            }
            state = left;
        }

        internal static void Holes(Entity host, int count, double radius)
        {
            var cemetery = host.Owner as HauntedCemetery;
            if (cemetery == null) return;
            for (int i = 0, tries = 0; i < count && tries < count * 10; tries++)
            {
                double a = Random.NextDouble() * 2 * Math.PI, r = Math.Sqrt(Random.NextDouble()) * radius;
                float x = HauntedCemetery.MausoleumX + (float)(r * Math.Cos(a)), y = HauntedCemetery.MausoleumY + (float)(r * Math.Sin(a));
                if (cemetery.Map[(int)x, (int)y].TileId == 0xff || !cemetery.IsPassable((int)x, (int)y)) continue;
                cemetery.Add("Haunted Cemetery Boss Skuld Zombie Spawn", x, y);
                i++;
            }
        }
    }

    internal class HulkDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var cemetery = e.Host.Owner as HauntedCemetery;
                if (cemetery == null) return;
                cemetery.Add("Haunted Cemetery Boss Skuld Large Skull", e.Host.X, e.Host.Y);
                SkuldZombies.Holes(e.Host, 12, 8);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class CemeteryHurtTransition : Transition
    {
        private readonly int ms;
        private readonly double share;

        public CemeteryHurtTransition(int ms, double share, string target)
            : base(target)
        {
            this.ms = ms;
            this.share = share;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = state == null ? ms : (int)state - time.thisTickTimes;
            state = left;
            var e = host as Enemy;
            return left <= host.Manager.Logic.MsPT && e != null && e.HP <= share * e.MaxHP;
        }
    }

    internal class CemeteryToss : Behavior
    {
        private readonly string child;
        private readonly float fromX, fromY, toX, toY;
        private readonly int flightMs;
        private readonly bool onlyIfNone, fromHost;

        public CemeteryToss(string child, float toX, float toY, int flightMs, float fromX = 0, float fromY = 0, bool fromHost = false, bool onlyIfNone = false)
        {
            this.child = child;
            this.toX = toX;
            this.toY = toY;
            this.fromX = fromX;
            this.fromY = fromY;
            this.fromHost = fromHost;
            this.flightMs = flightMs;
            this.onlyIfNone = onlyIfNone;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var cemetery = host.Owner as HauntedCemetery;
            if (cemetery == null) return;
            ushort type = host.Manager.GameData.IdToObjectType[child];
            if (onlyIfNone && cemetery.Enemies.Values.Concat<Entity>(cemetery.StaticObjects.Values).Any(e => e.ObjectType == type)) return;
            cemetery.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall,
                Color = new ARGB(type),
                TargetId = host.Id,
                PosA = new Position { X = toX, Y = toY },
                PosB = fromHost ? new Position { X = host.X, Y = host.Y } : new Position { X = fromX, Y = fromY },
                Duration = flightMs / 1000f
            }, null);
            cemetery.Timers.Add(new WorldTimer(flightMs, (w, t) =>
            {
                var c = w as HauntedCemetery;
                if (c != null) c.Add(child, toX, toY);
            }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class CaretakerPoints : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var cemetery = host.Owner as HauntedCemetery;
            if (cemetery == null) return;
            foreach (var p in new[] { new[] { 72f, 73f }, new[] { 72f, 57f }, new[] { 56f, 73f }, new[] { 56f, 57f } })
                cemetery.Add("Haunted Cemetery Boss Caretaker Point", p[0], p[1]);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class SkuldClear : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var cemetery = host.Owner as HauntedCemetery;
            if (cemetery != null) cemetery.ClearSkuldHelpers();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}

namespace wServer.logic.transitions
{
    internal class CemeteryArrivedTransition : Transition
    {
        private readonly float x, y;

        public CemeteryArrivedTransition(float x, float y, string targetState)
            : base(targetState)
        {
            this.x = x;
            this.y = y;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            float dx = host.X - x, dy = host.Y - y;
            return dx * dx + dy * dy < 0.0625f;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
