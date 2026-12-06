using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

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
            double t = BeisaAims.Angle(host, BeisaAim.AnyPlayer), px = -Math.Sin(t), py = Math.Cos(t);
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
            bool big = host.Owner.Enemies.Values.Any(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "O3B Big Buff Banner");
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

    internal class FalconToss : Behavior
    {
        public enum How { Picture, Gold, Release }

        private readonly ushort child;
        private readonly How how;
        private readonly int tossMs, coolDownOffset;
        private readonly Cooldown coolDown;

        public FalconToss(string child, How how, int tossMs, Cooldown coolDown, int coolDownOffset)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.how = how;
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
            var at = new Position { X = host.X, Y = host.Y };
            if (how == How.Picture)
            {
                var p = host.GetNearestEntity(20, null);
                if (p == null) return;
                at = new Position { X = p.X, Y = p.Y };
            }
            if (how != How.Release)
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = how == How.Picture ? EffectType.BeachBall : EffectType.Throw,
                    Color = new ARGB(how == How.Picture ? child : 0xffffc600),
                    TargetId = host.Id,
                    PosA = at,
                    PosB = new Position { X = host.X, Y = host.Y },
                    Duration = tossMs / 1000f
                }, null);
            int ms = how == How.Release ? 0 : tossMs;
            host.Owner.Timers.Add(new WorldTimer(ms, (w, t) =>
            {
                if (w.Players == null) return;
                var e = Entity.Resolve(w.Manager, child);
                e.Move(at.X, at.Y);
                w.EnterWorld(e);
            }));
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
        private readonly int count;

        public BeisaTroops(string child, int count)
        {
            this.child = child;
            this.count = count;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            ushort type;
            var w = host.Owner;
            if (w == null || !w.Manager.GameData.IdToObjectType.TryGetValue(child, out type)) return;
            for (int i = w.Enemies.Values.Count(e => e.ObjectType == type); i < count; i++)
            {
                var e = Entity.Resolve(w.Manager, type);
                e.Move(host.X + (float)(Random.NextDouble() * 0.5), host.Y + (float)(Random.NextDouble() * 0.5));
                w.EnterWorld(e);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
