using System;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class Spin : Behavior
    {
        private readonly int projectile, count, period, burst, pause, offset;
        private readonly double gap, first, turn;
        private readonly bool random;

        public Spin(int projectile, int count, double gap, double first, double turn, int period, int burst = 0, int pause = 0,
            int offset = 0, bool random = false)
        {
            this.projectile = projectile;
            this.count = count;
            this.gap = gap;
            this.first = first;
            this.turn = turn;
            this.period = period;
            this.burst = burst;
            this.pause = pause;
            this.offset = offset;
            this.random = random;
        }

        private sealed class SpinState
        {
            public int Cool, Fired;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new SpinState { Cool = offset };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as SpinState;
            if (s == null) return;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0 || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            if (host.GetNearestEntity(20, null) == null)
            {
                s.Cool = 200;
                return;
            }
            double deg = random ? Random.NextDouble() * 360 : first + turn * s.Fired;
            double middle = (deg + gap * (count - 1) / 2) * Math.PI / 180;
            ShootVolleys.Fire(host, time, new Position { X = host.X, Y = host.Y }, middle, projectile, count, gap);
            s.Fired++;
            int next = burst > 0 && s.Fired % burst == 0 ? pause : period;
            s.Cool += next;
            if (s.Cool < -time.thisTickTimes) s.Cool = 0;
        }
    }

    internal class HeroicOrbit : Behavior
    {
        private readonly double radius, speed;
        private readonly string target;
        private readonly bool reverse, home;

        public HeroicOrbit(double radius, double speed, string target, bool reverse = false, bool home = false)
        {
            this.radius = radius;
            this.speed = speed;
            this.target = target;
            this.reverse = reverse;
            this.home = home;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            ushort type;
            if (!host.Manager.GameData.IdToObjectType.TryGetValue(target, out type)) return;
            Entity found = host.GetNearestEntity(40, type);
            if (found == null) return;
            var enemy = found as Enemy;
            double cx = home && enemy != null ? enemy.SpawnPoint.X : found.X, cy = home && enemy != null ? enemy.SpawnPoint.Y : found.Y;
            double dx = host.X - cx, dy = host.Y - cy;
            double r = Math.Sqrt(dx * dx + dy * dy), a = Math.Atan2(dy, dx);
            double step = speed * time.thisTickTimes / 1000.0;
            if (r < radius - 0.01) r = Math.Min(radius, r + step);
            else a += (reverse ? -1 : 1) * step / radius;
            host.Move((float)(cx + Math.Cos(a) * r), (float)(cy + Math.Sin(a) * r));
            host.UpdateCount++;
        }
    }

    internal class HeroicHealthScale : Behavior
    {
        internal const string Key = "HeroicHealthScale";

        internal const double DungeonBossShare = 0.5;

        private readonly double share;

        public HeroicHealthScale(double sharePerPlayer)
        {
            share = sharePerPlayer;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            host.StateStorage[Key] = true;
            int players = Math.Max(1, host.Owner.Players.Count);
            if (state != null && (int)state == players) return;
            state = players;
            Scale(enemy, share, players);
        }

        internal static void Scale(Enemy enemy, double share, int players)
        {
            int max = BehaviorMath.ScaledMaxHp(enemy.BaseMaxHP, share, players);
            if (max == enemy.MaxHP || enemy.MaxHP <= 0) return;
            enemy.HP = (int)Math.Max(1, (long)enemy.HP * max / enemy.MaxHP);
            enemy.MaxHP = max;
            enemy.UpdateCount++;
        }
    }

    internal class CloseHeroicArena : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var lair = host.Owner as HeroicUndeadLair;
            if (lair != null) lair.CloseArena();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class OpenHeroicArenaOnDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var lair = e.Host.Owner as HeroicUndeadLair;
                if (lair != null) lair.OpenArena();
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class SpawnAtHomeOnDeath : Behavior
    {
        private readonly string child;

        public SpawnAtHomeOnDeath(string child)
        {
            this.child = child;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var enemy = e.Host as Enemy;
                if (enemy == null || enemy.Owner == null) return;
                Entity made = Entity.Resolve(enemy.Manager, child);
                made.Move(enemy.SpawnPoint.X, enemy.SpawnPoint.Y);
                enemy.Owner.EnterWorld(made);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
