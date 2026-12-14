using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal struct PatternShot
    {
        public int Id;
        public double Angle, Fwd, Side;
        public PatternShot(int id, double angle, double fwd = 0, double side = 0) { Id = id; Angle = angle; Fwd = fwd; Side = side; }
    }

    internal class PatternShoot : Behavior, IShootsProjectiles
    {
        private readonly PatternShot[][] volleys;
        private readonly int[] offsets;
        private readonly int periodMs, firstMs;
        private readonly double? fixedAngle;
        private readonly ushort? toward;
        private readonly double range;

        public PatternShoot(int periodMs, PatternShot[][] volleys, int[] offsets, int firstMs = 0, double? fixedAngle = null, string toward = null, double range = 25)
        {
            this.periodMs = periodMs;
            this.volleys = volleys;
            this.offsets = offsets;
            this.firstMs = firstMs;
            this.fixedAngle = fixedAngle;
            this.toward = toward == null ? null : (ushort?)BehaviorDb.InitGameData.IdToObjectType[toward];
            this.range = range;
        }

        public IEnumerable<int> ProjectileIds { get { return volleys.SelectMany(v => v.Select(s => s.Id)).Distinct(); } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = -firstMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int was = (int)state, now = was + time.thisTickTimes;
            for (int v = 0; v < volleys.Length; v++)
            {
                int at = offsets[v];
                if (now < at) continue;
                int k = (int)Math.Floor((now - at) / (double)periodMs), j = was < at ? -1 : (int)Math.Floor((was - at) / (double)periodMs);
                if (k > j) Fire(host, time, volleys[v]);
            }
            state = now;
        }

        private void Fire(Entity host, RealmTime time, PatternShot[] shots)
        {
            double a;
            if (fixedAngle != null) a = fixedAngle.Value * Math.PI / 180;
            else
            {
                Entity t = toward != null ? host.GetNearestEntity(range, toward.Value) : host.GetNearestEntity(range, null);
                if (t == null) return;
                a = Math.Atan2(t.Y - host.Y, t.X - host.X);
            }
            foreach (var s in shots) LeucoryxShots.FireOffset(host, time, s.Id, a + s.Angle * Math.PI / 180,
                s.Fwd * Math.Cos(a) - s.Side * Math.Sin(a), s.Fwd * Math.Sin(a) + s.Side * Math.Cos(a));
        }
    }

    internal static class LeucoryxShots
    {
        public static void Fire(Entity host, RealmTime time, int id, double angle, float x, float y)
        {
            var desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null || host.Owner == null) return;
            int dmg = Enemy.ScaleShot(host, host is Character ? (host as Character).Random.Next(desc.MinDamage, desc.MaxDamage) : desc.MinDamage);
            ShotStart.Fire(host, desc, x, y, at =>
            {
                var prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, at, (float)angle);
                host.Owner.EnterWorld(prj);
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = prj.ProjectileId, OwnerId = host.Id, Position = at, Angle = (float)angle, Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType, AngleIncrement = 0, NumShots = 1
                }, null);
            });
        }

        public static void FireOffset(Entity host, RealmTime time, int id, double angle, double dx, double dy)
        {
            var desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null || host.Owner == null) return;
            ShotStart.FireOffset(host, desc, dx, dy, at => Fire(host, time, id, angle, at.X, at.Y));
        }

        public static Entity Place(World w, string id, float x, float y)
        {
            ushort type;
            if (w == null || !w.Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return null;
            var e = Entity.Resolve(w.Manager, type);
            e.Move(x, y);
            w.EnterWorld(e);
            return e;
        }
    }

    internal class LeucoryxWalls : Behavior, IShootsProjectiles
    {
        private static readonly double[][] Rows =
        {
            new[] { -11.5, -7, -2.5, 2, 6.5, 11 }, new[] { -9.5, -5, -0.5, 4, 8.5 }, new[] { -10.5, -6, -1.5, 3, 7.5, 11.5 }
        };
        private readonly int[] ids;
        private readonly double dir;

        public LeucoryxWalls(int[] ids, double dir)
        {
            this.ids = ids;
            this.dir = dir;
        }

        public IEnumerable<int> ProjectileIds { get { return ids.Distinct(); } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = -1220;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int was = (int)state, now = was + time.thisTickTimes;
            state = now;
            if (now < 0) return;
            int k = now / 410, j = was < 0 ? -1 : was / 410;
            if (k == j) return;
            double[] xs = k % 2 == 0 ? Rows[(k / 2) % 3] : new[] { -11.0, 11.0 };
            double a = dir * Math.PI / 180, front = dir > 0 ? -2 : 2;
            foreach (double x in xs)
            {
                var offs = new[] { 1, 0.5, 0, -0.5, -1 };
                for (int i = 0; i < 5; i++)
                    LeucoryxShots.Fire(host, time, ids[i], a, (float)(host.X + x + offs[i]), (float)(host.Y + front));
            }
        }
    }

    internal class LeucoryxSpiral : Behavior, IShootsProjectiles
    {
        private readonly int id, arms;
        private readonly double step;
        private readonly string ray;

        public LeucoryxSpiral(int id, int arms, double step, string ray)
        {
            this.id = id;
            this.arms = arms;
            this.step = step;
            this.ray = ray;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        private class S { public int Ms, N, Dir = 1, Rings, Volley; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Ms = 3250 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            s.Ms += time.thisTickTimes;
            if (s.Ms >= 3250)
            {
                s.Ms -= 3250;
                double r = s.Rings % 2 == 0 ? 4 : 6, off = s.Rings % 2 == 0 ? 0 : 22.5;
                for (int i = 0; i < 8; i++)
                {
                    double a = (off + 45 * i) * Math.PI / 180;
                    var e = LeucoryxShots.Place(host.Owner, ray, host.X, host.Y);
                    if (e != null) SlideMark.Ends.Add(e, new SlideMark.End { X = host.X + (float)(r * Math.Cos(a)), Y = host.Y + (float)(r * Math.Sin(a)) });
                }
                if (s.Rings++ > 0) { s.Dir = -s.Dir; s.N = 0; }
            }
            s.Volley += time.thisTickTimes;
            if (s.Volley < LogicTicker.ExaltTickMs) return;
            s.Volley -= LogicTicker.ExaltTickMs;
            double baseA = s.Dir * step * (s.N + 1);
            for (int k = 0; k < arms; k++)
                LeucoryxShots.Fire(host, time, id, (baseA + k * 360.0 / arms) * Math.PI / 180, host.X, host.Y);
            s.N++;
        }
    }

    internal class LeucoryxBombs : Behavior
    {
        private static readonly double[][] Sizes = { new[] { 9.0, 14 }, new[] { 11.0, 15 }, new[] { 7.0, 13 } };
        private readonly int damage;
        private readonly string orb;
        private readonly float centreX, centreY;

        public LeucoryxBombs(int damage, string orb, float centreDx, float centreDy)
        {
            this.damage = damage;
            this.orb = orb;
            centreX = centreDx;
            centreY = centreDy;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = -1220;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int was = (int)state, now = was + time.thisTickTimes;
            state = now;
            if (now < 0) return;
            int k = now / 1220, j = was < 0 ? -1 : was / 1220;
            if (k == j) return;
            var w = host.Owner;
            if (w == null) return;
            var en = host as Enemy;
            float sx = en != null ? en.SpawnPoint.X : host.X, sy = en != null ? en.SpawnPoint.Y : host.Y;
            double fwd = Math.Atan2(sy + centreY - host.Y, sx + centreX - host.X);
            var spot = new Func<double, double, Position>((r, deg) => new Position
                { X = (float)(host.X + r * Math.Cos(fwd + deg * Math.PI / 180)), Y = (float)(host.Y + r * Math.Sin(fwd + deg * Math.PI / 180)) });
            var size = Sizes[k % 3];
            foreach (var p in new[] { spot(size[0], 0), spot(size[0], 67.5), spot(size[0], -67.5), spot(size[1], 22.5), spot(size[1], -22.5) })
            {
                var at = p;
                w.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Throw, TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y }, PosA = at, Color = new ARGB(0xFFC700C7), Duration = 1.4f }, null);
                w.Timers.Add(new WorldTimer(1420, (w2, t) => { if (w2.Players != null) SanctuaryBlast.Burst(w2, at, 3, damage, ConditionEffectIndex.Nothing, 0, null, host.ObjectType); }));
            }
            if (k % 3 != 0) return;
            foreach (var p in new[] { spot(15, 0), spot(13, 30), spot(13, -30), spot(6, 60), spot(6, -60) })
            {
                var at = p;
                w.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Throw, TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y }, PosA = at, Color = new ARGB(0xFFFFFFFF), Duration = 1.4f }, null);
                w.Timers.Add(new WorldTimer(1420, (w2, t) => { if (w2.Players != null) LeucoryxShots.Place(w2, orb, at.X, at.Y); }));
            }
        }
    }

    internal class SetHpShare : Behavior
    {
        private readonly double share;

        public SetHpShare(double share) { this.share = share; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null) return;
            e.HP = (int)(e.MaxHP * share);
            e.UpdateCount++;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class CallOrbs : Behavior
    {
        private readonly ushort orb;
        private readonly string calledState;

        public CallOrbs(string orb, string calledState)
        {
            this.orb = BehaviorDb.InitGameData.IdToObjectType[orb];
            this.calledState = calledState;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 3300;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (int)state - time.thisTickTimes;
            if (left > 0) { state = left; return; }
            state = 10000 + Random.Next(5000);
            var idle = host.GetNearestEntities(25, orb).OfType<Enemy>().Where(o => o.CurrentState == null || !o.CurrentState.Name.StartsWith(calledState)).ToList();
            int n = Math.Min(idle.Count, 1 + Random.Next(2));
            var st = Find(host.Manager.Behaviors.Definitions[orb].Item1, calledState);
            if (st == null) return;
            foreach (var o in idle.OrderBy(_ => Random.Next()).Take(n))
            {
                o.ExitState(time);
                o.SwitchTo(st);
            }
        }

        internal static State Find(State state, string name)
        {
            if (state.Name == name) return state;
            foreach (var c in state.States)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }

    internal class OrderAll : Behavior
    {
        private readonly double range;
        private readonly ushort[] kinds;
        private readonly string stateName;

        public OrderAll(double range, string[] kinds, string stateName)
        {
            this.range = range;
            this.kinds = kinds.Select(k => BehaviorDb.InitGameData.IdToObjectType[k]).ToArray();
            this.stateName = stateName;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            foreach (var kind in kinds)
            {
                var target = CallOrbs.Find(host.Manager.Behaviors.Definitions[kind].Item1, stateName);
                if (target == null) continue;
                foreach (var e in host.GetNearestEntities(range, kind))
                    if (e.CurrentState == null || !e.CurrentState.Is(target))
                    {
                        e.ExitState(time);
                        e.SwitchTo(target);
                    }
            }
        }
    }

    internal class AbsorbOrb : Behavior
    {
        internal static readonly object Key = new object();
        private readonly ushort boss;
        private readonly double range;

        public AbsorbOrb(string boss, double range)
        {
            this.boss = BehaviorDb.InitGameData.IdToObjectType[boss];
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var b = host.GetNearestEntity(range, boss);
            if (b != null) b.StateStorage[Key] = time.tickTimes;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class OrbReachedTransition : Transition
    {
        public OrbReachedTransition(string targetState) : base(targetState) { }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.StateStorage.Remove(AbsorbOrb.Key);
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            object at;
            if (!host.StateStorage.TryGetValue(AbsorbOrb.Key, out at)) return false;
            host.StateStorage.Remove(AbsorbOrb.Key);
            return time.tickTimes - (long)at <= 1000;
        }
    }

    internal class LeucoryxCounter : Behavior, IShootsProjectiles
    {
        private static readonly double[] LightGaps = { 6, 3, 6, 9, 5 }, ChaosGaps = { 6, 3, 0, 3, 6, 9, 5 };
        private readonly bool chaos, centre;

        private class S { public int Ms, Bursts, Spun; public double Spin; }

        public LeucoryxCounter(bool chaos, bool centre)
        {
            this.chaos = chaos;
            this.centre = centre;
        }

        public IEnumerable<int> ProjectileIds
        {
            get { return chaos ? new[] { 1, 39, 34, 33 } : new[] { 0, 38, 29, 27 }; }
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
            var w = host.Owner;
            if (w == null) return;
            foreach (var p in w.Players.Values.Where(p => p.Dist(host) < 25).ToList())
                p.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Silenced, DurationMS = 3000 });
            for (int i = 0; i < 12; i++) LeucoryxShots.Fire(host, time, chaos ? 1 : 0, i * Math.PI / 6, host.X, host.Y);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            var w = host.Owner;
            if (s == null || w == null) return;
            s.Ms += time.thisTickTimes;
            var en = host as Enemy;
            float sx = en != null ? en.SpawnPoint.X : host.X, sy = en != null ? en.SpawnPoint.Y : host.Y;
            float top = sy - 7.5f, bottom = sy + 26.5f;
            if (!centre)
            {
                int n = chaos ? 7 : 5, every = chaos ? 1000 : 1400;
                int dir = host.Y < sy + 11 ? 1 : -1;
                while (s.Bursts < n && s.Bursts * every < s.Ms)
                {
                    for (int k = 0; ; k++)
                    {
                        float y = host.Y + dir * (2 + s.Bursts + k * n);
                        if (y < top || y > bottom) break;
                        Row(w, host, sx, y);
                    }
                    double gap = sx + (chaos ? ChaosGaps : LightGaps)[s.Bursts];
                    for (int i = 0; i < 28; i++)
                    {
                        double x = sx - 13.5 + i;
                        if (Math.Abs(x - gap) < 1.5) continue;
                        LeucoryxShots.Fire(host, time, chaos ? 39 : 38, dir * Math.PI / 2, (float)x, host.Y + dir);
                    }
                    s.Bursts++;
                }
                return;
            }
            while (s.Bursts * 3 <= 18 && s.Bursts * 1000 < s.Ms)
            {
                var rows = new HashSet<float>();
                foreach (int side in new[] { -1, 1 })
                    foreach (float half in new[] { -0.75f, 0.75f })
                        rows.Add(host.Y + side * s.Bursts * 3 + half);
                foreach (float y in rows) if (y >= top && y <= bottom) Row(w, host, sx, y);
                s.Bursts++;
            }
            while (s.Spun * 200 < s.Ms)
            {
                LeucoryxShots.Fire(host, time, chaos ? 34 : 29, s.Spin * Math.PI / 180, host.X, host.Y);
                LeucoryxShots.Fire(host, time, chaos ? 33 : 27, (s.Spin + 180) * Math.PI / 180, host.X, host.Y);
                s.Spin += 12;
                s.Spun++;
            }
        }

        private void Row(World w, Entity host, float sx, float y)
        {
            for (int i = 0; i < 14; i++) LeucoryxBeams.Strike(w, sx - 13 + 2 * i, y, host, chaos);
        }
    }

    internal static class LeucoryxBeams
    {
        public static void Strike(World w, float x, float y, Entity by, bool chaos)
        {
            var mark = LeucoryxShots.Place(w, chaos ? "Leucoryx Chaos Beam Strike" : "Leucoryx Holy Beam Strike", x, y);
            if (mark == null) return;
            BirthEffects.Attach(mark, new ShowEffectPacket { EffectType = EffectType.CircleTelegraph, PosA = new Position { X = 1.4f, Y = 0.5f } });
            ushort origin = by.ObjectType;
            w.Timers.Add(new WorldTimer(1420, (world, t) =>
            {
                if (world == null || world.Players == null || mark.Owner == null) return;
                world.BroadcastPacket(new ShowEffectPacket { EffectType = chaos ? EffectType.ChaosRay : EffectType.HolyBeam, TargetId = mark.Id, PosA = new Position { X = 1f, Y = 1f } }, null);
                SanctuaryBlast.Burst(world, new Position { X = x, Y = y }, 1f, chaos ? 325 : 300, ConditionEffectIndex.Nothing, 0, null, origin);
                world.Timers.Add(new WorldTimer(1000, (w2, t2) => { if (mark.Owner != null) w2.LeaveWorld(mark); }));
            }));
        }
    }

    internal class AnimationObject : Behavior
    {

        private readonly ushort type;

        public AnimationObject(string type)
        {
            this.type = BehaviorDb.InitGameData.IdToObjectType[type];
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, Entity> made =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, Entity>();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            var e = Entity.Resolve(host.Manager, type);
            if (e.ObjectDesc != null && e.ObjectDesc.MinSize > 0) e.Size = e.ObjectDesc.MinSize;
            e.Move(host.X, host.Y);
            host.Owner.EnterWorld(e);
            made.Remove(host);
            made.Add(host, e);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }

        public static void End(Entity host)
        {
            Entity e;
            if (!made.TryGetValue(host, out e)) return;
            made.Remove(host);
            if (e.Owner != null) e.Owner.LeaveWorld(e);
        }
    }

    internal class EndAnimationObject : Behavior
    {

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            AnimationObject.End(host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
