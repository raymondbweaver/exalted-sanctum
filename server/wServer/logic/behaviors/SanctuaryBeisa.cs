using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class BeisaTrack : Behavior
    {
        private class Way { public float X, Y; public double Angle; public bool Set; }

        private static readonly ConditionalWeakTable<Entity, Way> ways = new ConditionalWeakTable<Entity, Way>();

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = ways.GetOrCreateValue(host);
            if (!w.Set) { w.X = host.X; w.Y = host.Y; w.Set = true; return; }
            double dx = host.X - w.X, dy = host.Y - w.Y;
            if (dx * dx + dy * dy < 0.0025) return;
            w.Angle = Math.Atan2(dy, dx);
            w.X = host.X;
            w.Y = host.Y;
        }

        public static double Of(Entity host)
        {
            Way w;
            return ways.TryGetValue(host, out w) ? w.Angle : 0;
        }
    }

    internal enum BeisaAim { Nearest, Heading, Centre, Fixed, Turning, AnyPlayer, Random }

    internal static class BeisaAims
    {
        [ThreadStatic] private static Random rand;

        private static readonly HashSet<int> Boosted = new HashSet<int> { 2, 3, 4, 5, 6, 7, 8, 9, 13, 16, 17, 18, 19 };

        public static int Id(Entity host, int id)
        {
            return Boosted.Contains(id) && host.HasConditionEffect(ConditionEffects.Berserk) ? id + 30 : id;
        }

        public static IEnumerable<int> Ids(int id)
        {
            yield return id;
            if (Boosted.Contains(id)) yield return id + 30;
        }

        public static double Angle(Entity host, BeisaAim aim)
        {
            switch (aim)
            {
                case BeisaAim.Heading:
                    return BeisaTrack.Of(host);
                case BeisaAim.Centre:
                    float cx, cy;
                    SanctuaryRooms.Centre(host.Owner, SanctuaryRoom.Beisa, out cx, out cy);
                    return Math.Atan2(cy - host.Y, cx - host.X);
                case BeisaAim.Fixed:
                    return 0;
                case BeisaAim.Random:
                    if (rand == null) rand = new Random();
                    return rand.NextDouble() * 2 * Math.PI;
                case BeisaAim.AnyPlayer:
                    if (rand == null) rand = new Random();
                    var all = SanctuaryRooms.PlayersIn(host.Owner, SanctuaryRoom.Beisa).ToList();
                    if (all.Count > 0)
                    {
                        var p = all[rand.Next(all.Count)];
                        return Math.Atan2(p.Y - host.Y, p.X - host.X);
                    }
                    goto default;
                default:
                    var target = host.GetNearestEntity(30, null);
                    return target != null ? Math.Atan2(target.Y - host.Y, target.X - host.X) : BeisaTrack.Of(host);
            }
        }
    }

    internal class BeisaShoot : CycleBehavior, IShootsProjectiles
    {
        private readonly int id, count, coolDownOffset, rows;
        private readonly double gap, angleOffset, turn, rowGap;
        private readonly BeisaAim aim;
        private readonly Cooldown coolDown;
        private readonly bool once;

        private class ShotState { public int Cool; public double Turned; public double? Base; public bool Done; }

        public BeisaShoot(int id, int count, double gap, BeisaAim aim, Cooldown coolDown, int coolDownOffset = 0, double angleOffset = 0,
            double turn = 0, int rows = 1, double rowGap = 0.5, bool once = false)
        {
            this.id = id;
            this.count = count;
            this.gap = gap * Math.PI / 180;
            this.aim = aim;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            this.angleOffset = angleOffset * Math.PI / 180;
            this.turn = turn * Math.PI / 180;
            this.rows = rows;
            this.rowGap = rowGap;
            this.once = once;
        }

        public IEnumerable<int> ProjectileIds { get { return BeisaAims.Ids(id); } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new ShotState { Cool = Cooldown.OnEntry(coolDownOffset, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as ShotState;
            if (s == null || s.Done || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.Owner == null) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(BeisaAims.Id(host, id));
            if (desc == null) return;
            double a;
            if (aim == BeisaAim.Turning)
            {
                if (s.Base == null) s.Base = BeisaAims.Angle(host, BeisaAim.Nearest);
                a = s.Base.Value + s.Turned;
            }
            else a = BeisaAims.Angle(host, aim) + s.Turned;
            a += angleOffset;
            s.Turned += turn;
            for (int r = 0; r < rows; r++)
            {
                double off = (r - (rows - 1) / 2.0) * rowGap;
                double shot = a;
                SanctuaryShots.Fire(host, desc, p => shot, count, gap, time, -Math.Sin(a) * off, Math.Cos(a) * off);
            }
            if (once) s.Done = true;
            Status = CycleStatus.Completed;
        }
    }

    internal class BeisaLineShots : CycleBehavior, IShootsProjectiles
    {
        private const double Skew = 6.3 * Math.PI / 180;

        public IEnumerable<int> ProjectileIds { get { yield return 0; yield return 1; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(0, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (!Cooldown.Elapse(ref cool, time)) { state = cool; return; }
            state = Cooldown.Rearm(cool, 400, time);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.Owner == null) return;
            ProjectileDesc white = host.ObjectDesc.ProjectileById(0), black = host.ObjectDesc.ProjectileById(1);
            if (white == null || black == null) return;
            double b = BeisaTrack.Of(host), ux = 0.5 * Math.Cos(b), uy = 0.5 * Math.Sin(b);
            double minus = b - Skew + Math.PI / 2, plus = b + Skew + Math.PI / 2;
            SanctuaryShots.Fire(host, black, p => minus, 2, Math.PI, time, ux, uy);
            SanctuaryShots.Fire(host, white, p => plus, 2, Math.PI, time, ux, uy);
            SanctuaryShots.Fire(host, black, p => plus, 2, Math.PI, time, -ux, -uy);
            SanctuaryShots.Fire(host, white, p => minus, 2, Math.PI, time, -ux, -uy);
            Status = CycleStatus.Completed;
        }
    }

    internal class BeisaFanWall : CycleBehavior, IShootsProjectiles
    {
        private const double Step = 12.5 * Math.PI / 180;
        private readonly int id, coolDownOffset;
        private readonly Cooldown coolDown;
        private readonly bool bothWays;

        public BeisaFanWall(int id, Cooldown coolDown, int coolDownOffset, bool bothWays)
        {
            this.id = id;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            this.bothWays = bothWays;
        }

        public IEnumerable<int> ProjectileIds { get { return BeisaAims.Ids(id); } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (!Cooldown.Elapse(ref cool, time)) { state = cool; return; }
            state = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.Owner == null) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(BeisaAims.Id(host, id));
            if (desc == null) return;
            double t = BeisaAims.Angle(host, BeisaAim.Random), px = -Math.Sin(t), py = Math.Cos(t);
            for (int k = -2; k <= 2; k++)
            {
                double fwd = t + k * Step, back = t + Math.PI - k * Step;
                SanctuaryShots.Fire(host, desc, p => fwd, 1, 0, time, px * k, py * k);
                if (bothWays) SanctuaryShots.Fire(host, desc, p => back, 1, 0, time, px * k, py * k);
            }
            Status = CycleStatus.Completed;
        }
    }

    internal class BeisaBannerFlash : Behavior
    {
        private class FlashState { public int Next; public bool Berserk; }

        private readonly bool bigToo;

        public BeisaBannerFlash(bool big = true)
        {
            bigToo = big;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new FlashState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as FlashState;
            if (s == null || host.Owner == null) return;
            s.Next -= time.thisTickTimes;
            bool berserk = host.HasConditionEffect(ConditionEffects.Berserk);
            bool big = bigToo && host.Owner.Enemies.Values.Any(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "O3B Big Buff Banner");
            if (big)
            {
                if (s.Next <= 0) { Send(host, 0xff0000, 2.0, 2); s.Next = 200; }
            }
            else if (berserk)
            {
                if (s.Next <= 0) { Send(host, 0xff0000, 0.5, 2); s.Next = 1000; }
            }
            else if (s.Berserk)
            {
                Send(host, 0x0000a0, 0.25, 4);
                s.Next = 0;
            }
            s.Berserk = berserk;
        }

        public static void Send(Entity host, uint color, double period, int repeats)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing,
                PosA = new Position { X = (float)period, Y = repeats },
                TargetId = host.Id,
                Color = new ARGB(0xff000000 | color)
            }, null);
        }
    }

    internal class FlashAfter : Behavior
    {
        private readonly int ms, repeats;
        private readonly uint color;
        private readonly double period;

        public FlashAfter(int ms, uint color, double period, int repeats)
        {
            this.ms = ms;
            this.color = color;
            this.period = period;
            this.repeats = repeats;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = ms;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int) || host.Owner == null) return;
            int left = (int)state - time.thisTickTimes;
            state = left;
            if (left > 0 || left + time.thisTickTimes <= 0) return;
            BeisaBannerFlash.Send(host, color, period, repeats);
        }
    }

    internal class FalconToss : Behavior
    {
        public enum How { Picture, Gold, Release, NearBeisa, Inward }

        private readonly ushort child;
        private readonly How how;
        private readonly int tossMs, coolDownOffset;
        private readonly Cooldown coolDown;
        private readonly double[] reach;

        public FalconToss(string child, How how, int tossMs, Cooldown coolDown, int coolDownOffset, params double[] reach)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.how = how;
            this.reach = reach;
            this.tossMs = tossMs;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (!Cooldown.Elapse(ref cool, time)) { state = cool; return; }
            state = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned) || EliteGhost.IsGhost(host)) return;
            var lands = new List<Position>();
            if (how == How.Picture)
            {
                var p = host.GetNearestEntity(20, null);
                if (p == null) return;
                lands.Add(new Position { X = p.X, Y = p.Y });
            }
            else if (how == How.NearBeisa)
            {
                ushort boss;
                if (!host.Owner.Manager.GameData.IdToObjectType.TryGetValue("O3B Boss", out boss)) return;
                var b = host.Owner.Enemies.Values.FirstOrDefault(e => e.ObjectType == boss);
                if (b == null) return;
                double ang = Random.NextDouble() * 2 * Math.PI, r = reach[0] + Random.NextDouble() * (reach[1] - reach[0]);
                lands.Add(new Position { X = b.X + (float)(r * Math.Cos(ang)), Y = b.Y + (float)(r * Math.Sin(ang)) });
            }
            else if (how == How.Inward)
            {
                if (host.Owner.Enemies.Values.Where(e => e.ObjectType == host.ObjectType).Min(e => e.Id) != host.Id) return;
                float cx, cy;
                SanctuaryRooms.Centre(host.Owner, SanctuaryRoom.Beisa, out cx, out cy);
                double ox = host.X - cx, oy = host.Y - cy, ix = 0, iy = 0;
                if (Math.Abs(ox) >= Math.Abs(oy)) ix = -Math.Sign(ox); else iy = -Math.Sign(oy);
                foreach (var r in reach) lands.Add(new Position { X = host.X + (float)(ix * r), Y = host.Y + (float)(iy * r) });
            }
            else lands.Add(new Position { X = host.X, Y = host.Y });
            foreach (var at in lands)
            {
                bool picture = how == How.Picture || how == How.NearBeisa || how == How.Inward;
                if (how != How.Release)
                    host.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = picture ? EffectType.BeachBall : EffectType.Throw,
                        Color = new ARGB(picture ? child : 0xffffc600),
                        TargetId = host.Id,
                        PosA = at,
                        PosB = new Position { X = host.X, Y = host.Y },
                        Duration = tossMs / 1000f
                    }, null);
                int ms = how == How.Release ? 0 : tossMs;
                var spot = at;
                host.Owner.Timers.Add(new WorldTimer(ms, (w, t) =>
                {
                    if (w.Players == null) return;
                    var e = Entity.Resolve(w.Manager, child);
                    e.Move(spot.X, spot.Y);
                    w.EnterWorld(e);
                }));
            }
        }
    }

    internal class FalconFly : CycleBehavior
    {
        private readonly double speed;

        public FalconFly(double tilesPerSec)
        {
            speed = tilesPerSec;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = host.GetNearestEntity(30, null);
            if (p == null) return;
            double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = speed * time.thisTickTimes / 1000.0;
            if (d < 0.2) return;
            if (step > d) step = d;
            host.Move((float)(host.X + dx * step / d), (float)(host.Y + dy * step / d));
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }

    internal class BeisaTroops : Behavior
    {
        private readonly string child;
        private readonly int count, afterMoveFirst;

        public BeisaTroops(string child, int count, int afterMoveFirst = -1)
        {
            this.child = child;
            this.count = count;
            this.afterMoveFirst = afterMoveFirst;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            ushort type;
            var w = host.Owner;
            if (w == null || !w.Manager.GameData.IdToObjectType.TryGetValue(child, out type)) return;
            for (int i = w.Enemies.Values.Count(e => e.ObjectType == type); i < count; i++)
            {
                var e = Entity.Resolve(w.Manager, type);
                if (afterMoveFirst >= 0 && e is Enemy troop) troop.ShotsAfterMove = i < afterMoveFirst;
                e.Move(host.X + (float)(Random.NextDouble() * 0.5), host.Y + (float)(Random.NextDouble() * 0.5));
                w.EnterWorld(e);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class TroopChain : Behavior
    {
        public enum Head { Beisa, Path, Circle }

        private readonly Head head;
        private readonly double first, spacing, speed, degPerSec, radius;
        private readonly double[] xy;
        private readonly bool fromFirst;

        private class Chain
        {
            public long LastMs = -1, TickMs = -1;
            public readonly List<double[]> Trail = new List<double[]>();
            public double HeadX, HeadY, Angle;
            public int Next;
        }

        private readonly ConditionalWeakTable<World, Chain> chains = new ConditionalWeakTable<World, Chain>();

        private TroopChain(Head head, double first, double spacing, double speed, double degPerSec, double radius, bool fromFirst, double[] xy)
        {
            this.head = head; this.first = first; this.spacing = spacing; this.speed = speed;
            this.degPerSec = degPerSec; this.radius = radius; this.fromFirst = fromFirst; this.xy = xy;
        }

        public static TroopChain Behind(double first, double spacing) { return new TroopChain(Head.Beisa, first, spacing, 0, 0, 0, false, null); }

        public static TroopChain Path(double first, double spacing, double tilesPerSec, bool fromFirst, params double[] xy)
        { return new TroopChain(Head.Path, first, spacing, tilesPerSec, 0, 0, fromFirst, xy); }

        public static TroopChain Circle(double first, double spacing, double radius, double degPerSec)
        { return new TroopChain(Head.Circle, first, spacing, 0, degPerSec, radius, false, null); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            if (w == null || host.HasConditionEffect(ConditionEffects.Paralyzed) || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            var troops = w.Enemies.Values.Where(e => e.ObjectType == host.ObjectType).OrderBy(e => e.Id).ToList();
            int k = troops.IndexOf(host as Enemy);
            if (k < 0) return;
            var c = chains.GetOrCreateValue(w);
            if (c.TickMs != time.tickTimes) Advance(w, c, troops, time);
            double back = first + k * spacing;
            double[] at = PointBack(c, back);
            double dx = at[0] - host.X, dy = at[1] - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = 12 * time.thisTickTimes / 1000.0;
            if (d > step && d > 0.01) { dx *= step / d; dy *= step / d; }
            host.Move((float)(host.X + dx), (float)(host.Y + dy));
            host.UpdateCount++;
        }

        private void Advance(World w, Chain c, List<Enemy> troops, RealmTime time)
        {
            bool fresh = c.LastMs < 0 || time.tickTimes - c.LastMs > 500;
            c.TickMs = c.LastMs = time.tickTimes;
            float cx, cy;
            SanctuaryRooms.Centre(w, SanctuaryRoom.Beisa, out cx, out cy);
            if (fresh)
            {
                c.Trail.Clear();
                c.HeadX = troops.Average(e => e.X); c.HeadY = troops.Average(e => e.Y);
                if (head == Head.Beisa) c.Trail.Add(new[] { c.HeadX, c.HeadY, 0 });
                c.Angle = Math.Atan2(c.HeadY - cy, c.HeadX - cx);
                c.Next = 0;
                if (head == Head.Path && !fromFirst)
                {
                    double best = double.MaxValue;
                    for (int i = 0; i < xy.Length / 2; i++)
                    {
                        double d = Math.Pow(cx + xy[2 * i] - c.HeadX, 2) + Math.Pow(cy + xy[2 * i + 1] - c.HeadY, 2);
                        if (d < best) { best = d; c.Next = i; }
                    }
                }
            }
            double dt = time.thisTickTimes / 1000.0;
            if (head == Head.Beisa)
            {
                ushort type;
                if (!w.Manager.GameData.IdToObjectType.TryGetValue("O3B Boss", out type)) return;
                var boss = w.Enemies.Values.FirstOrDefault(e => e.ObjectType == type);
                if (boss == null) return;
                c.HeadX = boss.X; c.HeadY = boss.Y;
            }
            else if (head == Head.Path)
            {
                double step = speed * dt;
                for (int n = 0; step > 0 && n < xy.Length; n++)
                {
                    double tx = cx + xy[2 * c.Next], ty = cy + xy[2 * c.Next + 1];
                    double dx = tx - c.HeadX, dy = ty - c.HeadY, d = Math.Sqrt(dx * dx + dy * dy);
                    if (d <= step) { c.HeadX = tx; c.HeadY = ty; step -= d; c.Next = (c.Next + 1) % (xy.Length / 2); }
                    else { c.HeadX += dx * step / d; c.HeadY += dy * step / d; step = 0; }
                }
            }
            else
            {
                c.Angle += degPerSec * Math.PI / 180 * dt;
                double tx = cx + radius * Math.Cos(c.Angle), ty = cy + radius * Math.Sin(c.Angle);
                double dx = tx - c.HeadX, dy = ty - c.HeadY, d = Math.Sqrt(dx * dx + dy * dy);
                double step = Math.Max(8, Math.Abs(degPerSec) * Math.PI / 180 * radius) * dt;
                if (d > step && d > 0.01) { dx *= step / d; dy *= step / d; }
                c.HeadX += dx; c.HeadY += dy;
            }
            var last = c.Trail.Count > 0 ? c.Trail[c.Trail.Count - 1] : null;
            if (last == null) c.Trail.Add(new[] { c.HeadX, c.HeadY, 0 });
            else
            {
                double moved = Math.Sqrt(Math.Pow(c.HeadX - last[0], 2) + Math.Pow(c.HeadY - last[1], 2));
                if (moved > 0.05) c.Trail.Add(new[] { c.HeadX, c.HeadY, last[2] + moved });
            }
            double keep = c.Trail[c.Trail.Count - 1][2] - (first + 4 * spacing + 2);
            while (c.Trail.Count > 2 && c.Trail[1][2] < keep) c.Trail.RemoveAt(0);
        }

        private static double[] PointBack(Chain c, double back)
        {
            if (c.Trail.Count == 0) return new[] { c.HeadX, c.HeadY };
            double s = c.Trail[c.Trail.Count - 1][2] - back;
            if (s <= c.Trail[0][2]) return c.Trail[0];
            for (int i = c.Trail.Count - 1; i > 0; i--)
            {
                var a = c.Trail[i - 1]; var b = c.Trail[i];
                if (a[2] > s) continue;
                double f = b[2] - a[2] < 1e-6 ? 0 : (s - a[2]) / (b[2] - a[2]);
                return new[] { a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f };
            }
            return c.Trail[0];
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
