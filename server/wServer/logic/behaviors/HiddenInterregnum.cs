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

    internal static class Interregnum
    {
        public static Position Centre(Entity host)
        {
            if (host.Owner is HiddenInterregnum) return new Position { X = HiddenInterregnum.CentreX, Y = HiddenInterregnum.CentreY };
            var e = host as Enemy;
            return e != null ? e.SpawnPoint : new Position { X = host.X, Y = host.Y };
        }

        public static Position At(Entity host, double dx, double dy)
        {
            var c = Centre(host);
            return new Position { X = c.X + (float)dx, Y = c.Y + (float)dy };
        }

        public static double Polar(Entity host)
        {
            var c = Centre(host);
            return Math.Atan2(host.Y - c.Y, host.X - c.X) * 180 / Math.PI;
        }

        public static HiddenInterregnum World(Entity host)
        {
            return host.Owner as HiddenInterregnum;
        }

        public static void Volley(Entity host, RealmTime time, int id, int count, double gap, double first, Position? from = null,
            bool turning = false)
        {
            var desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null || host.Owner == null) return;
            int dmg = Enemy.ScaleShot(host, host is Character ? (host as Character).Random.Next(desc.MinDamage, desc.MaxDamage) : desc.MinDamage);
            Action<Position> fire = at =>
            {
                if (host.Owner == null) return;
                double a = first * Math.PI / 180, g = gap * Math.PI / 180;
                int shots = DazedVolley.Cut(host, count, g, turning, ref a);
                byte bullet = 0;
                for (int i = 0; i < shots; i++)
                {
                    var prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, at, (float)(a + g * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) bullet = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = bullet, OwnerId = host.Id, Position = at, Angle = (float)a, Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType, AngleIncrement = (float)g, NumShots = (byte)shots
                }, null);
            };
            if (from.HasValue) fire(from.Value);
            else ShotStart.Fire(host, desc, fire);
        }

        public static void VolleyHere(Entity host, RealmTime time, int id, int count, double gap, double first, bool turning = false)
        {
            Volley(host, time, id, count, gap, first, new Position { X = host.X, Y = host.Y }, turning: turning);
        }

        public static double AngleTo(Entity from, Entity to)
        {
            return Math.Atan2(to.Y - from.Y, to.X - from.X) * 180 / Math.PI;
        }

        public static Player RandomPlayer(Entity host, double range = 30)
        {
            if (host.Owner == null) return null;
            var all = host.Owner.Players.Values.Where(p => !p.HasConditionEffect(ConditionEffects.Invisible) && p.Dist(host) <= range).ToList();
            return all.Count == 0 ? null : all[Rand.Next(all.Count)];
        }

        public static Entity NearestPlayer(Entity host)
        {
            return Machine.Target(host);
        }

        [ThreadStatic] private static Random rand;
        public static Random Rand { get { return rand ?? (rand = new Random()); } }

        public static void Say(Entity host, string text, int bubble)
        {
            if (host.Owner == null) return;
            host.Owner.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = (byte)bubble,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        public static void Style(Entity host, string style, RealmTime time)
        {
            host.SetPresentationStyle(style, time);
        }

        public static void Flash(Entity host, float period, float cycles)
        {
            if (host.Owner == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = host.Id, PosA = new Position { X = period, Y = cycles }, Color = new ARGB(0xFFFFFFFF)
            }, null);
        }

        public static void Throw(Entity host, Position at, uint rgb, int flightMs)
        {
            if (host.Owner == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, TargetId = host.Id, PosA = at, PosB = new Position { X = host.X, Y = host.Y },
                Color = new ARGB(0xFF000000 | rgb), Duration = flightMs / 1000f
            }, null);
        }

        public static void ThrowObject(Entity host, Position at, string objectId, int flightMs)
        {
            ushort type;
            if (host.Owner == null || !host.Manager.GameData.IdToObjectType.TryGetValue(objectId, out type)) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall, TargetId = host.Id, PosA = at, PosB = new Position { X = host.X, Y = host.Y },
                Color = new ARGB(type), Duration = flightMs / 1000f
            }, null);
        }

        public static void Effect(Entity host, EffectType kind, float x, float y)
        {
            if (host.Owner == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = kind, TargetId = host.Id, PosA = new Position { X = x, Y = y }, Color = new ARGB(0xFFFFFFFF)
            }, null);
        }

        public static void Aoe(Entity host, Position at, float radius, int damage, ConditionEffectIndex cond, int condMs, int rgb, bool pierce)
        {
            if (host.Owner == null) return;
            SanctuaryBlast.Burst(host.Owner, at, radius, damage, cond, condMs, host, 0, Tuple.Create(rgb, pierce));
        }

        public static void QuietRing(Entity host)
        {
            Aoe(host, new Position { X = host.X, Y = host.Y }, 1f, 0, ConditionEffectIndex.Quiet, 1500, 0xFF0000, false);
        }

        public static Entity Spawn(Entity host, string id, double dx, double dy)
        {
            if (host.Owner == null) return null;
            var at = At(host, dx, dy);
            var e = Entity.Resolve(host.Manager, id);
            if (e == null) return null;
            e.Move(at.X, at.Y);
            host.Owner.EnterWorld(e);
            return e;
        }

        public static Entity SpawnAt(Entity host, string id, float x, float y)
        {
            if (host.Owner == null) return null;
            var e = Entity.Resolve(host.Manager, id);
            if (e == null) return null;
            e.Move(x, y);
            host.Owner.EnterWorld(e);
            return e;
        }

        public static Entity SpawnMerc(Entity host, string id, float x, float y, RealmTime time)
        {
            if (host.Owner == null) return null;
            var e = Entity.Resolve(host.Manager, id);
            if (e == null) return null;
            e.Move(x, y);
            e.SetPresentationStyle("SpawnAnim", time);
            host.Owner.EnterWorld(e);
            return e;
        }

        public static IEnumerable<Enemy> Alive(Entity host, string id)
        {
            ushort type;
            if (host.Owner == null || !host.Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return Enumerable.Empty<Enemy>();
            return host.Owner.Enemies.Values.Where(e => e.ObjectType == type && e.Owner != null).ToList();
        }

        public static void SetShare(Entity host, double share)
        {
            var e = host as Enemy;
            if (e == null || e.MaxHP <= 0) return;
            e.HP = Math.Max(1, (int)Math.Round(e.MaxHP * share));
            e.UpdateCount++;
        }

        public static double HpShare(Entity host)
        {
            var e = host as Enemy;
            return e == null || e.MaxHP <= 0 ? 1 : (double)e.HP / e.MaxHP;
        }

        public static bool StepTo(Entity host, RealmTime time, float tx, float ty, double tilesPerSecond)
        {
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = Speed(host, tilesPerSecond) * time.thisTickTimes / 1000.0;
            if (d <= step || d < 1e-4)
            {
                if (d > 0) { host.Move(tx, ty); host.UpdateCount++; }
                return true;
            }
            host.Move((float)(host.X + dx / d * step), (float)(host.Y + dy / d * step));
            host.UpdateCount++;
            return false;
        }

        public static double Speed(Entity host, double tilesPerSecond)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed) || host.HasConditionEffect(ConditionEffects.Stasis)) return 0;
            return host.HasConditionEffect(ConditionEffects.Slowed) ? tilesPerSecond / 2 : tilesPerSecond;
        }

        public static double OrbitStep(Entity host, RealmTime time, double cx, double cy, double radius, double tilesPerSecond, int dir)
        {
            double step = Speed(host, tilesPerSecond) * time.thisTickTimes / 1000.0;
            if (step <= 0) return double.NaN;
            double ang = Math.Atan2(host.Y - cy, host.X - cx) + dir * step / radius;
            double tx = cx + radius * Math.Cos(ang), ty = cy + radius * Math.Sin(ang);
            double vx = tx - host.X, vy = ty - host.Y, d = Math.Sqrt(vx * vx + vy * vy);
            if (d > step) { vx = vx / d * step; vy = vy / d * step; }
            host.Move((float)(host.X + vx), (float)(host.Y + vy));
            host.UpdateCount++;
            return Math.Atan2(vy, vx) * 180 / Math.PI;
        }

        public static void SetCond(Entity host, ConditionEffectIndex effect, bool on)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = on ? -1 : 0 });
        }

        public static State Find(Entity e, string name)
        {
            Tuple<State, wServer.logic.loot.Loot> def;
            if (!e.Manager.Behaviors.Definitions.TryGetValue(e.ObjectType, out def)) return null;
            return Find(def.Item1, name);
        }

        private static State Find(State s, string name)
        {
            if (s.Name == name) return s;
            foreach (var i in s.States)
            {
                var r = Find(i, name);
                if (r != null) return r;
            }
            return null;
        }

        public static void SwitchFresh(Entity e, string name)
        {
            var s = Find(e, name);
            if (s != null && e.Owner != null) e.SwitchTo(s);
        }

        public static void Switch(Entity e, string name, RealmTime time)
        {
            var s = Find(e, name);
            if (s == null || e.Owner == null) return;
            e.ExitState(time);
            e.SwitchTo(s);
        }
    }

    internal class IntStep
    {
        public readonly int Ms;
        public readonly Action<Entity, RealmTime> Do;

        public IntStep(int ms, Action<Entity, RealmTime> act)
        {
            Ms = ms;
            Do = act;
        }

        public static IEnumerable<IntStep> At(int ms, Action<Entity, RealmTime> act)
        {
            yield return new IntStep(ms, act);
        }

        public static IEnumerable<IntStep> Every(int first, int period, int count, Action<Entity, RealmTime, int> act)
        {
            for (int k = 0; k < count; k++)
            {
                int n = k;
                yield return new IntStep(first + period * k, (h, t) => act(h, t, n));
            }
        }
    }

    internal class IntTimeline : Behavior, IShootsProjectiles
    {
        private readonly IntStep[] steps;
        private readonly int loopMs;
        private readonly int[] ids;

        private class S { public int Ms; public int Next; }

        public IntTimeline(int loopMs, int[] ids, params IEnumerable<IntStep>[] parts)
        {
            this.loopMs = loopMs;
            this.ids = ids ?? new int[0];
            steps = parts.SelectMany(p => p).OrderBy(s => s.Ms).ToArray();
        }

        public IEnumerable<int> ProjectileIds { get { return ids; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var s = new S();
            state = s;
            Run(host, time, s);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            Run(host, time, s);
            if (loopMs > 0 && s.Ms >= loopMs)
            {
                s.Ms -= loopMs;
                s.Next = 0;
                Run(host, time, s);
            }
        }

        private void Run(Entity host, RealmTime time, S s)
        {
            while (s.Next < steps.Length && steps[s.Next].Ms <= s.Ms && host.Owner != null)
                steps[s.Next++].Do(host, time);
        }
    }

    internal class IntEvery : Behavior, IShootsProjectiles
    {
        private readonly int firstMs, periodMs;
        private readonly Action<Entity, RealmTime, int> act;
        private readonly int[] ids;

        private class S { public int Ms, Done; }

        public IntEvery(int firstMs, int periodMs, int[] ids, Action<Entity, RealmTime, int> act)
        {
            this.firstMs = firstMs;
            this.periodMs = periodMs;
            this.ids = ids ?? new int[0];
            this.act = act;
        }

        public IEnumerable<int> ProjectileIds { get { return ids; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var s = new S();
            state = s;
            Run(host, time, s);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            Run(host, time, s);
        }

        private void Run(Entity host, RealmTime time, S s)
        {
            while (s.Ms >= firstMs + periodMs * s.Done && host.Owner != null)
                act(host, time, s.Done++);
        }
    }

    internal class IntGuard : Behavior
    {
        private readonly ConditionEffectIndex effect;
        private readonly Func<Entity, bool> test;

        public IntGuard(ConditionEffectIndex effect, Func<Entity, bool> test)
        {
            this.effect = effect;
            this.test = test;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            bool on = test(host);
            if (state is bool && (bool)state == on) return;
            state = on;
            Interregnum.SetCond(host, effect, on);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            if (state is bool && (bool)state) Interregnum.SetCond(host, effect, false);
            state = null;
        }
    }

    internal class IntStageTransition : Transition
    {
        private readonly HiddenInterregnum.Stage stage;

        public IntStageTransition(HiddenInterregnum.Stage stage, string targetState) : base(targetState)
        {
            this.stage = stage;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = Interregnum.World(host);
            return w != null && w.Fight >= stage;
        }
    }

    internal class IntWhen : Transition
    {
        private readonly Func<Entity, bool> test;
        private readonly int afterMs;

        public IntWhen(Func<Entity, bool> test, string targetState, int afterMs = 0) : base(targetState)
        {
            this.test = test;
            this.afterMs = afterMs;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (state is int ? (int)state : 0) + time.thisTickTimes;
            state = ms;
            return host.Owner != null && ms > afterMs && test(host);
        }
    }

    internal class IntMoveTo : Behavior
    {
        private readonly float dx, dy;
        private readonly double speed;
        private readonly int delayMs;

        public IntMoveTo(double dx, double dy, double tilesPerSecond, int delayMs = 0)
        {
            this.dx = (float)dx;
            this.dy = (float)dy;
            speed = tilesPerSecond;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = state is int ? (int)state : 0;
            if (ms < 0) return;
            ms += time.thisTickTimes;
            state = ms;
            if (ms <= delayMs) return;
            var to = Interregnum.At(host, dx, dy);
            if (Interregnum.StepTo(host, time, to.X, to.Y, speed)) state = -1;
        }
    }

    internal class IntOrbit : Behavior
    {
        private readonly double radius, speed;
        private readonly int dir, delayMs;
        private readonly Position? around;

        private class S { public int Ms; public float Cx, Cy; }

        public IntOrbit(double radius, double tilesPerSecond, int dir, int delayMs = 0, Position? around = null)
        {
            this.radius = radius;
            speed = tilesPerSecond;
            this.dir = dir;
            this.delayMs = delayMs;
            this.around = around;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var c = around.HasValue ? new Position { X = host.X + around.Value.X, Y = host.Y + around.Value.Y } : Interregnum.Centre(host);
            state = new S { Cx = c.X, Cy = c.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            if (s.Ms <= delayMs) return;
            Interregnum.OrbitStep(host, time, s.Cx, s.Cy, radius, speed, dir);
        }
    }

    internal class IntRotationSpin : Behavior, IShootsProjectiles
    {
        private readonly int id, swordMs, moveMs;

        private class S { public int Ms, Volleys; }

        public IntRotationSpin(int id, int swordMs, int moveMs)
        {
            this.id = id;
            this.swordMs = swordMs;
            this.moveMs = moveMs;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            if (s.Ms > moveMs)
            {
                int into = (s.Ms - moveMs) % 5000;
                if (into <= 2800)
                {
                    int cycle = (s.Ms - moveMs) / 5000;
                    var c = Interregnum.Centre(host);
                    Interregnum.OrbitStep(host, time, c.X, c.Y, cycle % 2 == 0 ? 8 : 12, 5, 1);
                }
            }
            if (s.Ms >= swordMs && (s.Ms - swordMs) / 200 >= s.Volleys)
            {
                Interregnum.VolleyHere(host, time, id, 4, 90, Interregnum.Polar(host) + 50 + 5 * s.Volleys, turning: true);
                s.Volleys++;
            }
        }
    }

    internal class IzelCircle : Behavior, IShootsProjectiles
    {
        private class S { public int Ms, Start = -1, Volleys; public double Facing; }

        public IEnumerable<int> ProjectileIds { get { yield return 2; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            if (s.Ms > 200)
            {
                var c = Interregnum.Centre(host);
                double dir = Interregnum.OrbitStep(host, time, c.X, c.Y, 2.5, 5, -1);
                if (!double.IsNaN(dir)) s.Facing = dir;
            }
            if (s.Start < 0) s.Start = s.Ms;
            if (s.Ms - s.Start < 200 * s.Volleys) return;
            s.Volleys = (s.Ms - s.Start) / 200 + 1;
            Interregnum.VolleyHere(host, time, 2, 2, 180, s.Facing);
            Interregnum.VolleyHere(host, time, 2, 2, 180, s.Facing - 45);
        }
    }

    internal class IzelLightning : Behavior
    {
        internal static readonly int[][] Rings =
        {
            new[] { -12,-2, -12,0, -12,2, -10,6, -8,8, -6,10, -2,12, 0,12, 2,12, 6,10, 8,8, 10,6, 12,-2, 12,0, 12,2, 10,-6, 8,-8, 2,-12,
                    6,-10, 0,-12, -10,-6, -8,-8, -6,-10, -2,-12 },
            new[] { -10,-4, -10,-2, -10,0, -10,2, -10,4, -8,-6, -8,6, -6,-8, -6,8, -4,-10, -4,10, -2,-10, -2,10, 0,10, 2,10, 4,10, 6,8,
                    8,6, 10,2, 10,4, 10,0, 10,-2, 10,-4, 8,-6, 4,-10, 0,-10, 2,-10, 6,-8 },
            new[] { -8,-4, -8,-2, -8,0, -8,2, -8,4, -6,6, -4,8, -2,8, 0,8, 2,8, 4,8, 6,6, 8,-4, 8,-2, 8,0, 8,2, 8,4, 6,-6, 4,-8, 2,-8,
                    0,-8, -4,-8, -6,-6, -2,-8 },
            new[] { -6,-4, -6,-2, -6,0, -6,2, -6,4, -4,-6, -4,6, -2,-6, -2,6, 0,-6, 0,6, 2,-6, 2,6, 4,-6, 4,6, 6,-4, 6,-2, 6,0, 6,2, 6,4 },
            new[] { -4,-4, -4,-2, -4,0, -4,2, -4,4, -2,-4, -2,4, 0,-4, 0,4, 2,-4, 2,4, 4,-4, 4,-2, 4,0, 4,2, 4,4 },
            new[] { -2,-2, -2,0, -2,2, 0,-2, 0,2, 2,-2, 2,0, 2,2 }
        };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            Ring(host, 0);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int)state;
            int before = ms / 1600;
            ms += time.thisTickTimes;
            state = ms;
            if (ms / 1600 > before) Ring(host, ms / 1600);
        }

        private static void Ring(Entity host, int n)
        {
            var ring = Rings[n % Rings.Length];
            for (int i = 0; i < ring.Length; i += 2)
                Interregnum.Spawn(host, "INT Lightning Beam 2", ring[i], ring[i + 1]);
        }
    }

    internal class RammBombs : Behavior
    {
        private static readonly double[] Out = { 2.5, 7.5, 12.5 };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            Throw(host, 0);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int)state;
            int before = ms / 1800;
            ms += time.thisTickTimes;
            state = ms;
            if (ms / 1800 > before) Throw(host, ms / 1800);
        }

        private static void Throw(Entity host, int k)
        {
            for (int w = k / 2; w >= Math.Max(0, k / 2 - 1); w--)
            {
                int step = k - 2 * w;
                if (step > 2) continue;
                double r = Out[step], base0 = 30 * w;
                foreach (var off in new[] { 0.0, 180, 90, 270 })
                {
                    double a = (base0 + off) * Math.PI / 180;
                    var c = Interregnum.Centre(host);
                    var at = new Position { X = c.X + (float)(r * Math.Cos(a)), Y = c.Y + (float)(r * Math.Sin(a)) };
                    Interregnum.Throw(host, at, 0xFF0000, 1400);
                    host.Owner.Timers.Add(new WorldTimer(1400, (wd, t) =>
                    {
                        if (wd.Players != null && host.Owner == wd)
                            Interregnum.Aoe(host, at, 2.5f, 150, ConditionEffectIndex.Nothing, 0, 0xFF0000, false);
                    }));
                }
            }
        }
    }

    internal class IntAnchorWalk : Behavior
    {
        private static readonly Position[] Outer = { new Position { X = 0, Y = -8 }, new Position { X = -5, Y = 6 }, new Position { X = 5, Y = 6 } };
        private static readonly Position[] Inner = { new Position { X = 0, Y = -2 }, new Position { X = -2, Y = 2 }, new Position { X = 2, Y = 2 } };
        private readonly int first, delayMs;

        private class S { public int Slot, Leg, Wait; }

        public IntAnchorWalk(int first, int delayMs)
        {
            this.first = first;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Slot = first, Wait = delayMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            if (s.Wait > 0) { s.Wait -= time.thisTickTimes; return; }
            int next = (s.Slot + 1) % 3;
            Position to;
            switch (s.Leg)
            {
                case 0: to = Inner[s.Slot]; break;
                case 1: to = Inner[next]; break;
                default: to = Outer[next]; break;
            }
            var at = Interregnum.At(host, to.X, to.Y);
            if (!Interregnum.StepTo(host, time, at.X, at.Y, 4)) return;
            switch (s.Leg)
            {
                case 0: s.Leg = 1; break;
                case 1: s.Leg = 2; s.Wait = 4000; break;
                default: s.Leg = 0; s.Slot = next; s.Wait = 3800; break;
            }
        }
    }

    internal class WandererCharge : Behavior, IShootsProjectiles
    {
        private class S { public int Ms; public Player Target; }

        public IEnumerable<int> ProjectileIds { get { return new[] { 21, 30, 31, 32 }; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Target = Interregnum.RandomPlayer(host) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            int before = s.Ms;
            s.Ms += time.thisTickTimes;
            if (s.Ms / 1000 > before / 1000) s.Target = Interregnum.RandomPlayer(host);
            if (s.Target != null && s.Target.Owner == host.Owner) Interregnum.StepTo(host, time, s.Target.X, s.Target.Y, 6);
            if ((s.Ms - 400) / 1000 > (before - 400) / 1000 && s.Ms >= 400)
            {
                double a = Interregnum.Rand.NextDouble() * 360;
                for (int i = 0; i < 4; i++)
                    foreach (var id in new[] { 21, 30, 31 }) Interregnum.VolleyHere(host, time, id, 1, 0, a);
                Interregnum.VolleyHere(host, time, 32, 10, 36, Interregnum.Rand.NextDouble() * 360);
            }
        }
    }

    internal class WandererStalk : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = Interregnum.NearestPlayer(host);
            if (p != null && p.Dist(host) > 1) Interregnum.StepTo(host, time, p.X, p.Y, 4);
        }
    }

    internal class ShadowDash : Behavior, IShootsProjectiles
    {
        private class S { public int Ms; public double Angle = double.NaN; }

        public IEnumerable<int> ProjectileIds { get { yield return 21; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            if (s.Ms >= 400 && double.IsNaN(s.Angle))
            {
                var p = Interregnum.RandomPlayer(host);
                s.Angle = p != null ? Interregnum.AngleTo(host, p) : Interregnum.Polar(host) + 180;
                for (int i = 0; i < 7; i++) Interregnum.Volley(host, time, 21, 1, 0, s.Angle);
            }
            if (!double.IsNaN(s.Angle))
            {
                double step = 6 * time.thisTickTimes / 1000.0, a = s.Angle * Math.PI / 180;
                host.Move((float)(host.X + step * Math.Cos(a)), (float)(host.Y + step * Math.Sin(a)));
                host.UpdateCount++;
            }
            if (s.Ms >= 2810 && host.Owner != null) host.Owner.LeaveWorld(host);
        }
    }

    internal class ShadowFan : Behavior, IShootsProjectiles
    {
        private readonly int lifeMs;

        public ShadowFan(int lifeMs)
        {
            this.lifeMs = lifeMs;
        }

        public IEnumerable<int> ProjectileIds { get { return Enumerable.Range(8, 11); } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int)state;
            int before = ms;
            ms += time.thisTickTimes;
            state = ms;
            if (before < 200 && ms >= 200)
            {
                double inward = Interregnum.Polar(host) + 180;
                for (int i = 0; i < 11; i++)
                {
                    double o = (inward + 90 - 18 * i) * Math.PI / 180;
                    Interregnum.Volley(host, time, 8 + i, 1, 0, inward + 70 - 14 * i,
                        new Position { X = host.X + (float)(0.5 * Math.Cos(o)), Y = host.Y + (float)(0.5 * Math.Sin(o)) });
                }
            }
            if (ms >= lifeMs && host.Owner != null) host.Owner.LeaveWorld(host);
        }
    }

    internal class WandererSwordLanded : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
            Interregnum.Flash(host, 0.2f, 4);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int ms = (int)state;
            int before = ms;
            ms += time.thisTickTimes;
            state = ms;
            for (int k = 0; k < 4; k++)
            {
                int at = 600 + 1000 * k;
                if (before < at && ms >= at)
                    Interregnum.Aoe(host, new Position { X = host.X, Y = host.Y }, 2.25f, 150, ConditionEffectIndex.Nothing, 0, 0xFF0000, false);
            }
            if (ms >= 4010 && host.Owner != null) host.Owner.LeaveWorld(host);
        }
    }

    internal class FinaleRingShots : Behavior, IShootsProjectiles
    {
        private readonly int firstMs;
        private readonly double start;
        private readonly bool atMiddle;

        private class S { public int Ms, Volleys; }

        public FinaleRingShots(int firstMs, double start, bool atMiddle)
        {
            this.firstMs = firstMs;
            this.start = start;
            this.atMiddle = atMiddle;
        }

        public IEnumerable<int> ProjectileIds { get { return atMiddle ? new[] { 1, 3 } : new[] { 1 }; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            int before = s.Ms;
            s.Ms += time.thisTickTimes;
            int flash = firstMs - 400 + 2800 * s.Volleys, shot = firstMs + 2800 * s.Volleys;
            if (before < flash && s.Ms >= flash) Interregnum.Flash(host, 0.2f, 2);
            if (s.Ms >= shot)
            {
                Interregnum.VolleyHere(host, time, 1, 4, 90, start + 45 * s.Volleys, turning: true);
                if (atMiddle) Interregnum.VolleyHere(host, time, 3, 1, 0, Interregnum.Polar(host) + 180);
                s.Volleys++;
            }
        }
    }

    internal class PortalArrows : Behavior, IShootsProjectiles
    {
        private static readonly double[][] Turns =
        {
            new double[] { 2, 18, 171, 2, 115, 122.5 }, new double[] { 2, 54, 153, 2, 90, 135 },
            new double[] { 1, 0, 180, 2, 135, 112.5 }, new double[] { 2, 36, 162, 2, 78, 141 }
        };
        private readonly int firstMs, lastMs;

        private class S { public int Ms, Volleys; }

        public PortalArrows(int firstMs, int lastMs)
        {
            this.firstMs = firstMs;
            this.lastMs = lastMs;
        }

        public IEnumerable<int> ProjectileIds { get { yield return 1; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Ms += time.thisTickTimes;
            int at = firstMs + 1200 * s.Volleys;
            if (s.Ms < at || at > lastMs) return;
            var t = Turns[s.Volleys % 4];
            double polar = Interregnum.Polar(host);
            Interregnum.VolleyHere(host, time, 1, (int)t[0], t[1], polar + t[2]);
            Interregnum.VolleyHere(host, time, 1, (int)t[3], t[4], polar + t[5]);
            s.Volleys++;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
