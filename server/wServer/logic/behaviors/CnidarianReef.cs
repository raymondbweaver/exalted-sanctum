using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal interface IReefWorld
    {
        string MinionState { get; set; }
        float ReefCentreX { get; }
        float ReefCentreY { get; }
        void BossDied(float x, float y);
    }

    internal static class Reef
    {
        internal const string Boss = "CR Royal Cnidarian", Gold = "CR Gold Cnidarian", Lasers = "CR Lasers";
        internal const string KoKing = "CR K.O King";

        internal static bool IsBoss(Entity e)
        {
            return e.ObjectDesc != null && (e.ObjectDesc.ObjectId == Boss || e.ObjectDesc.ObjectId == KoKing);
        }
        internal static readonly string[] Colours = { "CR Pink Cnidarian", "CR Blue Cnidarian", "CR Green Cnidarian" };

        [ThreadStatic] private static Random rand;
        internal static Random Rand { get { return rand ?? (rand = new Random()); } }

        internal static bool IsMinion(Entity e)
        {
            return e.ObjectDesc != null && Array.IndexOf(Colours, e.ObjectDesc.ObjectId) >= 0;
        }

        internal static bool IsGold(Entity e)
        {
            return e.ObjectDesc != null && e.ObjectDesc.ObjectId == Gold;
        }

        internal static Position Centre(Entity host)
        {
            var reef = host.Owner as IReefWorld;
            if (reef != null) return new Position { X = reef.ReefCentreX, Y = reef.ReefCentreY };
            var boss = host.Owner?.Enemies.Values.FirstOrDefault(IsBoss);
            return boss != null ? new Position { X = boss.X, Y = boss.Y } : new Position { X = host.X, Y = host.Y };
        }

        internal static void FlashOff(Entity host)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, PosA = new Position { X = 0, Y = 0 }, TargetId = host.Id, Color = new ARGB(0)
            }, null);
        }
    }

    internal class ReefFlashOff : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Reef.FlashOff(host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ReefPinkRing : Behavior
    {
        private readonly int coolDown, firstMs;

        public ReefPinkRing(int coolDown, int firstMs = 0)
        {
            this.coolDown = coolDown;
            this.firstMs = firstMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = firstMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                var c = Reef.Centre(host);
                for (int k = 0; k < 8; k++)
                {
                    double a = k * Math.PI / 4;
                    double x = c.X + 9.5 * Math.Cos(a), y = c.Y + 9.5 * Math.Sin(a);
                    NestFire.Bomb(host, x, y, 0xFF4E59, 2.5f, 80, ConditionEffectIndex.Sick, 4000);
                    NestFire.Bomb(host, x, y, 0xFF4E59, 2.5f, 80, ConditionEffectIndex.Silenced, 4000);
                }
                cool += coolDown;
            }
            state = cool;
        }
    }

    internal class ReefPeachBomb : Behavior
    {
        private readonly float radius;
        private readonly int coolDown;

        public ReefPeachBomb(double radius, int coolDown)
        {
            this.radius = (float)radius;
            this.coolDown = coolDown;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                var p = host.GetNearestEntity(20, null);
                if (p != null) NestFire.Bomb(host, p.X, p.Y, 0xFFD6AD, radius, 130, ConditionEffectIndex.Weak, 2000);
                cool += coolDown;
            }
            state = cool;
        }
    }

    internal class ReefBurst : Behavior
    {
        internal const string BornKey = "ReefBorn";
        private readonly bool once;

        public ReefBurst(bool once = false)
        {
            this.once = once;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            long born = host.StateStorage.ContainsKey(BornKey) ? (long)host.StateStorage[BornKey] : time.tickTimes;
            state = (int)Math.Max(0, 3000 - (time.tickTimes - born));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state == null) return;
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                Burst(host);
                if (once) { state = null; return; }
                cool += 2000;
            }
            state = cool;
        }

        private static void Burst(Entity host)
        {
            World w = host.Owner;
            if (w == null) return;
            var at = new Position { X = host.X, Y = host.Y };
            w.BroadcastPacket(new AOEPacket
            {
                Position = at, Radius = 3.25f, Damage = 150, Effects = 0, EffectDuration = 0, OriginType = host.ObjectType, Color = 0xFF478A
            }, null);
            w.FoesAOE(at, 3.25f, p => p.Damage(150, host as Character, false));
        }
    }

    internal class ReefOrbit : Behavior
    {
        private readonly float tps, hitTps, radius;

        public ReefOrbit(double tilesPerSecond, double radius, double hitTilesPerSecond = 0)
        {
            tps = (float)tilesPerSecond;
            hitTps = (float)(hitTilesPerSecond > 0 ? hitTilesPerSecond : tilesPerSecond);
            this.radius = (float)radius;
        }

        private sealed class Track
        {
            public int Hp;
            public int SinceHit = int.MaxValue / 2;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Track { Hp = (host as Enemy)?.HP ?? 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var t = (Track)state;
            int hp = (host as Enemy)?.HP ?? 0;
            if (hp < t.Hp) t.SinceHit = 0; else t.SinceHit += time.thisTickTimes;
            t.Hp = hp;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            var boss = host.Owner?.Enemies.Values.FirstOrDefault(Reef.IsBoss);
            var mid = boss == null ? Reef.Centre(host) : default(Position);
            float cx = boss != null ? boss.X : mid.X, cy = boss != null ? boss.Y : mid.Y;
            float speed = t.SinceHit <= 1000 ? hitTps : tps;
            float dx, dy;
            BehaviorMath.OrbitStep(host.X, host.Y, cx, cy, radius, speed, time.thisTickTimes, false,
                Reef.Rand.NextDouble() * 2 - 1, Reef.Rand.NextDouble() * 2 - 1, out dx, out dy);
            host.ValidateAndMove(host.X + dx, host.Y + dy);
            host.UpdateCount++;
        }
    }

    internal class ReefShootCentre : Behavior
    {
        private readonly int id, count, coolDown;
        private readonly double gap;

        public ReefShootCentre(int id, int count, double gap, int coolDown)
        {
            this.id = id;
            this.count = count;
            this.gap = gap;
            this.coolDown = coolDown;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Reef.Rand.Next(coolDown);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                var c = Reef.Centre(host);
                double a = Math.Atan2(c.Y - host.Y, c.X - host.X) * 180 / Math.PI;
                LibraryShots.Fire(host, id, host.X, host.Y, a, time, count, gap);
                cool += coolDown;
            }
            state = cool;
        }
    }

    internal class ReefLightning : Behavior
    {
        private const string NextKey = "ReefLightningNext";
        internal const int CycleMin = 12000, CycleMax = 13700;
        private static readonly int[] Gaps = { 600, 400, 600, 400 };
        private readonly bool once;
        private readonly int firstMs;
        private readonly double chance;

        public ReefLightning(bool once = false, int firstMs = 0, double chance = 1)
        {
            this.once = once;
            this.firstMs = firstMs;
            this.chance = chance;
        }

        private sealed class Burst
        {
            public int Left, Step, Cool;
            public bool Once, Done;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (once) { state = new Burst { Left = 5, Cool = 0, Once = true, Done = Random.NextDouble() >= chance }; return; }
            if (!host.StateStorage.ContainsKey(NextKey)) host.StateStorage[NextKey] = time.tickTimes + firstMs;
            state = null;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var b = state as Burst;
            if (b != null && b.Done) return;
            if (b == null)
            {
                long next = (long)host.StateStorage[NextKey];
                if (time.tickTimes + 200 >= next && time.tickTimes + 200 - time.thisTickTimes < next)
                    host.Owner?.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Flashing, PosA = new Position { X = 1, Y = 1 }, TargetId = host.Id, Color = new ARGB(0xFFFFA172)
                    }, null);
                if (time.tickTimes < next) return;
                host.StateStorage[NextKey] = next + CycleMin + Random.Next(CycleMax - CycleMin + 1);
                state = b = new Burst { Left = 5, Cool = 0 };
            }
            b.Cool -= time.thisTickTimes;
            if (b.Cool > 0) return;
            NestFire.Aimed(host, time, 3, 1, 0);
            b.Cool += Gaps[b.Step++ % Gaps.Length];
            if (--b.Left == 0)
            {
                if (b.Once) b.Done = true;
                else state = null;
            }
        }
    }

    internal class ReefWave : Behavior
    {
        private readonly int colours, golds;
        private readonly string goldState;

        public ReefWave(int colours, int golds, string goldState = "wait")
        {
            this.colours = colours;
            this.golds = golds;
            this.goldState = goldState;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var reef = host.Owner as IReefWorld;
            for (int i = 0; i < colours; i++)
            {
                var e = Spawn(host, Reef.Colours[Reef.Rand.Next(Reef.Colours.Length)], time);
                if (e != null && reef != null) ThicketStates.Force(e, reef.MinionState, time);
            }
            for (int i = 0; i < golds; i++)
            {
                var e = Spawn(host, Reef.Gold, time);
                if (e != null) ThicketStates.Force(e, goldState, time);
            }
        }

        internal static Entity Spawn(Entity host, string name, RealmTime time)
        {
            if (host.Owner == null) return null;
            var e = Entity.Resolve(host.Manager, name);
            double a = Reef.Rand.NextDouble() * 2 * Math.PI, d = 1.1 + Reef.Rand.NextDouble() * 0.9;
            e.Move(host.X + (float)(d * Math.Cos(a)), host.Y + (float)(d * Math.Sin(a)));
            e.StateStorage[ReefBurst.BornKey] = time.tickTimes;
            host.Owner.EnterWorld(e);
            return e;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ReefOrder : Behavior
    {
        private readonly string minionState;

        public ReefOrder(string minionState)
        {
            this.minionState = minionState;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var reef = host.Owner as IReefWorld;
            if (reef != null) reef.MinionState = minionState;
            if (host.Owner == null) return;
            foreach (var e in host.Owner.Enemies.Values.Where(Reef.IsMinion).ToList())
                ThicketStates.Force(e, minionState, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ReefReinforce : Behavior
    {
        private readonly int everyMs;

        public ReefReinforce(int everyMs)
        {
            this.everyMs = everyMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                var reef = host.Owner as IReefWorld;
                for (int i = 0; i < 2; i++)
                {
                    var e = ReefWave.Spawn(host, Reef.Colours[Reef.Rand.Next(Reef.Colours.Length)], time);
                    if (e != null && reef != null) ThicketStates.Force(e, reef.MinionState, time);
                }
                cool += everyMs;
            }
            state = cool;
        }
    }

    internal class ReefLasers : Behavior
    {
        private readonly bool place;

        public ReefLasers(bool place)
        {
            this.place = place;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World w = host.Owner;
            if (w == null) return;
            var have = w.Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == Reef.Lasers).ToList();
            if (!place)
            {
                foreach (var e in have) w.LeaveWorld(e);
                return;
            }
            if (have.Count > 0) return;
            var c = Reef.Centre(host);
            var l = Entity.Resolve(host.Manager, Reef.Lasers);
            l.Move(c.X, c.Y);
            w.EnterWorld(l);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ReefClearMinions : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            World w = host.Owner;
            if (w == null) return;
            foreach (var e in w.Enemies.Values.Where(e => Reef.IsMinion(e) || Reef.IsGold(e)).ToList()) w.LeaveWorld(e);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ReefDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var host = e.Host;
                World w = host.Owner;
                if (w == null) return;
                w.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.NovaNoAoe, TargetId = host.Id, PosA = new Position { X = 1 }, Color = new ARGB(0xFFFFD6AD)
                }, null);
                (w as IReefWorld)?.BossDied(host.X, host.Y);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ReefGoldsGoneTransition : Transition
    {
        public ReefGoldsGoneTransition(string targetState) : base(targetState) { }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int age = (state is int ? (int)state : 0) + time.thisTickTimes;
            state = age;
            return age >= 1000 && host.Owner != null && !host.Owner.Enemies.Values.Any(Reef.IsGold);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
