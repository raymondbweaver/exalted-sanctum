using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal class ShootSequence : Behavior, IShootsProjectiles
    {
        private readonly int id, count, coolDown, coolDownOffset;
        private readonly double gap, start;
        private readonly double[] turns;

        private class SeqState { public int Cool; public int Step; public double Angle; }

        public ShootSequence(int id, int count, double gap, double start, double[] turns, int coolDown, int coolDownOffset)
        {
            this.id = id;
            this.count = count;
            this.gap = gap * Math.PI / 180;
            this.start = start * Math.PI / 180;
            this.turns = turns;
            this.coolDown = coolDown;
            this.coolDownOffset = coolDownOffset;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new SeqState { Cool = Cooldown.OnEntry(coolDownOffset, time), Angle = start };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as SeqState;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown, time);
            if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            SanctuaryShots.Fire(host, desc, s.Angle, count, gap, time);
            s.Angle += turns[s.Step++ % turns.Length] * Math.PI / 180;
        }
    }

    internal class GazeFans : Behavior, IShootsProjectiles
    {
        private const int Step = 600, Cycle = 4000, Fewest = 2, Most = 7;
        private readonly int id, firstMs;
        private readonly bool opposite;

        private class FanState { public int Clock; public int Done; public double Aim; }

        public GazeFans(int id, int firstMs, bool opposite = true) { this.id = id; this.firstMs = firstMs; this.opposite = opposite; }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new FanState { Clock = -firstMs - time.thisTickTimes };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as FanState;
            if (s == null || host.Owner == null) return;
            s.Clock += time.thisTickTimes;
            if (s.Clock < 0) return;
            if (s.Clock >= Cycle) { s.Clock -= Cycle; s.Done = 0; }
            if (s.Done > Most - Fewest || s.Clock < s.Done * Step) return;
            int n = Fewest + s.Done++;
            if (host.HasConditionEffect(ConditionEffects.Stunned)) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            var target = host.GetNearestEntity(30, null);
            if (target != null) s.Aim = Math.Atan2(target.Y - host.Y, target.X - host.X);
            double gap = 10 * Math.PI / 180;
            SanctuaryShots.Fire(host, desc, s.Aim, n, gap, time);
            if (opposite) SanctuaryShots.Fire(host, desc, s.Aim + Math.PI, n, gap, time);
        }
    }

    internal class SlashLines : Behavior, IShootsProjectiles
    {
        private static readonly int[] Steps = { 600, 600, 600, 1000, 600, 600, 600, 600 };
        private static readonly double[][] Along =
        {
            new double[] { -2.5, -2, -1.5, 0, 1.5, 2, 2.5 },
            new double[] { -4.5, -4, -2.5, -2, -1.5, 0, 1.5, 2, 2.5, 4, 4.5 },
            new double[] { -2, -1.75, -1.5, 0, 1.5, 1.75, 2 },
            new double[] { -2.5, -2, -1.5, -1, -0.5, 0, 0.5, 1, 1.5, 2, 2.5 },
        };
        private readonly int a, b, c, firstMs;
        private readonly bool pairs;

        private class SlashState { public int Cool; public int Volley; }

        public SlashLines(int a, int b, int c, int firstMs, bool pairs = false)
        {
            this.a = a; this.b = b; this.c = c; this.firstMs = firstMs; this.pairs = pairs;
        }

        public IEnumerable<int> ProjectileIds { get { yield return a; yield return b; yield return c; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new SlashState { Cool = Cooldown.OnEntry(firstMs, time) };
        }

        private int IdAt(int shape, double t)
        {
            if (shape == 0) return a;
            if (shape == 1) return b;
            if (shape == 2) return c;
            double d = Math.Abs(t);
            return d <= 0.5 ? c : d <= 1.5 ? b : a;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as SlashState;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            int v = s.Volley++;
            s.Cool = Cooldown.Rearm(s.Cool, Steps[v % Steps.Length], time);
            if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            var target = host.GetNearestEntity(30, null);
            double toward = target == null ? 0 : Math.Atan2(target.Y - host.Y, target.X - host.X);
            bool second = v % 2 == 1;
            int shape = v / 2 % 4;
            double side = second ? toward + Math.PI : toward, line = toward + Math.PI / 2;
            double middle = toward + (second ? -20 : 20) * Math.PI / 180;
            foreach (double t in Along[shape])
            {
                ProjectileDesc desc = host.ObjectDesc.ProjectileById(IdAt(shape, t));
                if (desc == null) continue;
                ShotStart.FireOffset(host, desc, 0.5 * Math.Cos(side) + t * Math.Cos(line), 0.5 * Math.Sin(side) + t * Math.Sin(line),
                    at => Fire(host, desc, at.X, at.Y, middle, pairs, time));
            }
        }

        private static void Fire(Entity host, ProjectileDesc desc, double x, double y, double middle, bool pairs, RealmTime time)
        {
            double gap = pairs ? Math.PI : Math.PI / 2;
            int n = pairs ? 2 : 4;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage + 1));
            var pos = new Position { X = (float)x, Y = (float)y };
            double first = pairs ? middle : middle - gap * 1.5;
            byte prjId = 0;
            for (int i = 0; i < n; i++)
            {
                Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(first + gap * i));
                host.Owner.EnterWorld(prj);
                if (i == 0) prjId = prj.ProjectileId;
            }
            host.Owner.BroadcastPacket(new MultiShootPacket
            {
                BulletId = prjId, OwnerId = host.Id, Position = pos, Angle = (float)first, Damage = (short)dmg,
                BulletType = (byte)desc.BulletType, AngleIncrement = (float)gap, NumShots = (byte)n,
            }, null);
        }
    }

    internal class MeteorPattern : Behavior
    {
        private const int First = 1800, Every = 800;
        private const double Floor = 18.15;
        private static readonly double[][] Waves = { new[] { 4.0, 14, 0 }, new[] { 7.0, 17, 22.5 }, new[] { 10.0, 20, 45 }, new[] { 7.0, 14, 67.5 } };
        private readonly string meteor;

        private class RainState { public int Cool; public int Wave; }

        public MeteorPattern(string meteor) { this.meteor = meteor; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new RainState { Cool = Cooldown.OnEntry(First, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as RainState;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, Every, time);
            var wave = Waves[s.Wave++ % Waves.Length];
            var w = host.Owner;
            ushort type;
            if (w == null || !w.Manager.GameData.IdToObjectType.TryGetValue(meteor, out type)) return;
            float cx, cy;
            OryxSanctuary.RoomCentre(w, out cx, out cy);
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 4; j++)
                {
                    double a = (wave[2] + 90 * j) * Math.PI / 180, r = wave[i];
                    float x = host.X + (float)(r * Math.Cos(a)), y = host.Y + (float)(r * Math.Sin(a));
                    if (Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) > Floor) continue;
                    var e = new Enemy(w.Manager, type);
                    e.Move(x, y);
                    w.EnterWorld(e);
                    BirthEffects.Attach(e, new ShowEffectPacket { EffectType = EffectType.CircleTelegraph, PosA = new Position { X = 1.4f, Y = 0.5f } });
                }
        }
    }

    internal class RamShot
    {
        public readonly int Id, Count, CoolDown, CoolDownOffset;
        public readonly double Gap, Rel;

        public RamShot(int id, int count, double gap, double rel, int coolDown, int coolDownOffset)
        {
            Id = id; Count = count; Gap = gap * Math.PI / 180; Rel = rel * Math.PI / 180; CoolDown = coolDown; CoolDownOffset = coolDownOffset;
        }
    }

    internal class ShieldRam : Behavior, IShootsProjectiles
    {
        private readonly double speed;
        private readonly int startMs, retargetMs;
        private readonly RamShot[] shots;

        private class RamState { public int Start; public int Line; public double Heading; public bool Going; public int[] Cools; }

        public ShieldRam(double speed, int startMs, int retargetMs, params RamShot[] shots)
        {
            this.speed = speed;
            this.startMs = startMs;
            this.retargetMs = retargetMs;
            this.shots = shots;
        }

        public IEnumerable<int> ProjectileIds { get { foreach (var s in shots) yield return s.Id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var cools = new int[shots.Length];
            for (int i = 0; i < shots.Length; i++) cools[i] = shots[i].CoolDownOffset - startMs + time.thisTickTimes;
            state = new RamState { Start = Cooldown.OnEntry(startMs, time), Cools = cools };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as RamState;
            if (s == null || host.Owner == null) return;
            if (!s.Going)
            {
                if (!Cooldown.Elapse(ref s.Start, time)) return;
                s.Going = true;
                s.Line = 0;
            }
            bool stunned = host.HasConditionEffect(ConditionEffects.Stunned) || host.HasConditionEffect(ConditionEffects.Paralyzed);
            if (s.Line <= 0)
            {
                var target = host.GetNearestEntity(30, null);
                if (target != null && (target.X != host.X || target.Y != host.Y))
                    s.Heading = Math.Atan2(target.Y - host.Y, target.X - host.X);
                s.Line = retargetMs;
            }
            if (!stunned)
            {
                float dist = (float)(speed * time.thisTickTimes / 1000.0);
                float ox = host.X, oy = host.Y;
                host.ValidateAndMove(host.X + (float)(Math.Cos(s.Heading) * dist), host.Y + (float)(Math.Sin(s.Heading) * dist));
                host.UpdateCount++;
                if (Math.Abs(host.X - ox) + Math.Abs(host.Y - oy) < dist * 0.2) s.Line = 0;
            }
            for (int i = 0; i < shots.Length; i++)
            {
                if (!Cooldown.Elapse(ref s.Cools[i], time)) continue;
                s.Cools[i] = Cooldown.Rearm(s.Cools[i], shots[i].CoolDown, time);
                if (stunned) continue;
                ProjectileDesc desc = host.ObjectDesc.ProjectileById(shots[i].Id);
                if (desc != null) SanctuaryShots.Fire(host, desc, s.Heading + shots[i].Rel, shots[i].Count, shots[i].Gap, time);
            }
            if (s.Line > 0) s.Line -= time.thisTickTimes;
        }
    }

    internal class MeltCharge : Behavior, IShootsProjectiles
    {
        private const int First = 2200, LungeMs = 1000, BlastEvery = 400, PreLungeFrom = 1600, PreLungeMs = 400;
        private const double LungeSpeed = 11;
        private readonly int ringId, rings, smallCount, blastDamage, blastMs;
        private readonly int lungeAt, lungeFrom, cycle;
        private readonly bool smallFixed, preLunge;
        private readonly int[] marks;

        private class MeltState { public int Clock; public double Heading; public int Done; }

        public MeltCharge(int ringId, int rings = 2, int smallCount = 0) : this(ringId, rings, 600, smallCount, 150, 3000, false, false) { }

        public MeltCharge(int ringId, int rings, int ringGapMs, int smallCount, int blastDamage, int blastMs, bool smallFixed, bool preLunge)
        {
            this.ringId = ringId;
            this.rings = rings;
            this.smallCount = smallCount;
            this.blastDamage = blastDamage;
            this.blastMs = blastMs;
            this.smallFixed = smallFixed;
            this.preLunge = preLunge;
            lungeAt = (rings - 1) * ringGapMs + 600;
            lungeFrom = lungeAt + 150;
            cycle = lungeAt + 1400;
            marks = new int[rings + 3];
            for (int i = 0; i < rings; i++) marks[i] = i * ringGapMs;
            for (int i = 0; i < 3; i++) marks[rings + i] = lungeAt + i * BlastEvery;
        }

        public IEnumerable<int> ProjectileIds { get { yield return ringId; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new MeltState { Clock = -First - time.thisTickTimes };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as MeltState;
            if (s == null || host.Owner == null) return;
            s.Clock += time.thisTickTimes;
            bool stunned = host.HasConditionEffect(ConditionEffects.Stunned) || host.HasConditionEffect(ConditionEffects.Paralyzed);
            if (s.Clock < 0)
            {
                int since = s.Clock + First;
                if (!preLunge || stunned || since < PreLungeFrom || since >= PreLungeFrom + PreLungeMs) return;
                if (since - time.thisTickTimes < PreLungeFrom)
                {
                    var first = host.GetNearestEntity(30, null);
                    if (first != null) s.Heading = Math.Atan2(first.Y - host.Y, first.X - host.X);
                }
                float step = (float)(LungeSpeed * time.thisTickTimes / 1000.0);
                host.ValidateAndMove(host.X + (float)(Math.Cos(s.Heading) * step), host.Y + (float)(Math.Sin(s.Heading) * step));
                host.UpdateCount++;
                return;
            }
            if (s.Clock >= cycle) { s.Clock -= cycle; s.Done = 0; }
            while (s.Done < marks.Length && s.Clock >= marks[s.Done])
            {
                int step = s.Done++;
                if (stunned) continue;
                ProjectileDesc desc = host.ObjectDesc.ProjectileById(ringId);
                if (step < rings)
                {
                    if (desc != null) SanctuaryShots.Fire(host, desc, (step % 2 == 0 ? 85 : 0) * Math.PI / 180, 36, 10 * Math.PI / 180, time);
                    continue;
                }
                if (step == rings)
                {
                    var target = host.GetNearestEntity(30, null);
                    if (target != null) s.Heading = Math.Atan2(target.Y - host.Y, target.X - host.X);
                }
                SanctuaryBlast.Burst(host.Owner, new Position { X = host.X, Y = host.Y }, 3, blastDamage, ConditionEffectIndex.Dazed, blastMs, host);
                double middle = smallFixed ? (270 + 180.0 * (smallCount - 1) / Math.Max(smallCount, 1)) * Math.PI / 180 : s.Heading;
                if (smallCount > 0 && desc != null)
                    SanctuaryShots.Fire(host, desc, middle, smallCount, 2 * Math.PI / smallCount, time);
            }
            if (!stunned && s.Clock >= lungeFrom && s.Clock < lungeFrom + LungeMs)
            {
                float dist = (float)(LungeSpeed * time.thisTickTimes / 1000.0);
                host.ValidateAndMove(host.X + (float)(Math.Cos(s.Heading) * dist), host.Y + (float)(Math.Sin(s.Heading) * dist));
                host.UpdateCount++;
            }
        }
    }

    internal class CrumpleBlasts : Behavior
    {
        private static readonly double[] Turns = { -45, 0, 45, 135, 180, 225 };
        private readonly double[] radii;
        private readonly int damage, firstMs, everyMs, throwMs;

        public CrumpleBlasts(int damage, int firstMs, int everyMs, params double[] radii) : this(damage, firstMs, everyMs, 0, radii) { }

        public CrumpleBlasts(int damage, int firstMs, int everyMs, int throwMs, double[] radii)
        {
            this.damage = damage;
            this.firstMs = firstMs;
            this.everyMs = everyMs;
            this.throwMs = throwMs;
            this.radii = radii;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(firstMs, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (!Cooldown.Elapse(ref cool, time)) { state = cool; return; }
            state = Cooldown.Rearm(cool, everyMs, time);
            if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            var target = host.GetNearestEntity(30, null);
            double aim = target == null ? 0 : Math.Atan2(target.Y - host.Y, target.X - host.X);
            foreach (double r in radii)
                foreach (double t in Turns)
                {
                    double a = aim + t * Math.PI / 180;
                    var at = new Position { X = host.X + (float)(r * Math.Cos(a)), Y = host.Y + (float)(r * Math.Sin(a)) };
                    if (throwMs <= 0)
                    {
                        SanctuaryBlast.Burst(host.Owner, at, 2.5f, damage, ConditionEffectIndex.Nothing, 0, host);
                        continue;
                    }
                    host.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Throw, TargetId = host.Id, Color = new ARGB(0xffff0000),
                        PosA = at, PosB = new Position { X = host.X, Y = host.Y }, Duration = throwMs / 1000f
                    }, null);
                    host.Owner.Timers.Add(new WorldTimer(throwMs, (w, tm) =>
                    {
                        if (w.Players != null) SanctuaryBlast.Burst(w, at, 2.5f, damage, ConditionEffectIndex.Nothing, 0, host);
                    }));
                }
        }
    }

    internal class HeldAimVolleys : Behavior, IShootsProjectiles
    {
        private readonly double radius;
        private readonly int roundMs, firstMs;
        private readonly RamShot[] shots;

        private class AimState { public int Clock; public int Round = -1; public double Aim; public int[] Cools; }

        public HeldAimVolleys(double radius, int roundMs, int firstMs, params RamShot[] shots)
        {
            this.radius = radius;
            this.roundMs = roundMs;
            this.firstMs = firstMs;
            this.shots = shots;
        }

        public IEnumerable<int> ProjectileIds { get { foreach (var s in shots) yield return s.Id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var cools = new int[shots.Length];
            for (int i = 0; i < shots.Length; i++) cools[i] = Cooldown.OnEntry(shots[i].CoolDownOffset, time);
            state = new AimState { Clock = -firstMs - time.thisTickTimes, Cools = cools };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as AimState;
            if (s == null || host.Owner == null) return;
            s.Clock += time.thisTickTimes;
            bool stunned = host.HasConditionEffect(ConditionEffects.Stunned);
            for (int i = 0; i < shots.Length; i++)
            {
                if (!Cooldown.Elapse(ref s.Cools[i], time)) continue;
                s.Cools[i] = Cooldown.Rearm(s.Cools[i], shots[i].CoolDown, time);
                if (stunned) continue;
                int round = s.Clock < -100 ? 0 : (s.Clock + 100) / roundMs;
                if (round != s.Round)
                {
                    s.Round = round;
                    var target = host.GetNearestEntity(radius, null);
                    s.Aim = target == null ? 0 : Math.Atan2(target.Y - host.Y, target.X - host.X);
                }
                ProjectileDesc desc = host.ObjectDesc.ProjectileById(shots[i].Id);
                if (desc != null) SanctuaryShots.Fire(host, desc, s.Aim + shots[i].Rel, shots[i].Count, shots[i].Gap, time);
            }
        }
    }

    internal class PortalPick : Behavior
    {
        private readonly RoomPlace[] options;

        public PortalPick(string portal, int delayMs, string prefix, string[] patterns, Func<string, double> radius)
        {
            options = new RoomPlace[patterns.Length];
            for (int i = 0; i < patterns.Length; i++)
                options[i] = new RoomPlace(SanctuaryRoom.Oryx, portal, radius(patterns[i]), prefix + patterns[i], true, delayMs, 180, 0, -90, 90);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            int pick = Random.Next(options.Length);
            state = pick;
            options[pick].OnStateEntry(host, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state is int) options[(int)state].Tick(host, time);
        }
    }

    internal class During : Behavior
    {
        private readonly int fromMs, toMs;
        private readonly Behavior[] children;

        private class Window { public int Clock; public bool In; }

        public During(int fromMs, int toMs, params Behavior[] children)
        {
            this.fromMs = fromMs;
            this.toMs = toMs;
            this.children = children;
        }

        protected internal override void Resolve(State parent)
        {
            foreach (var c in children) c.Resolve(parent);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = new Window { Clock = -time.thisTickTimes };
            if (fromMs <= 0)
            {
                foreach (var c in children) c.OnStateEntry(host, time);
                w.In = true;
            }
            state = w;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = state as Window;
            if (w == null) return;
            w.Clock += time.thisTickTimes;
            if (!w.In && w.Clock >= fromMs && (toMs <= 0 || w.Clock < toMs))
            {
                foreach (var c in children) c.OnStateEntry(host, time);
                w.In = true;
            }
            if (!w.In || (toMs > 0 && w.Clock >= toMs)) return;
            foreach (var c in children) c.Tick(host, time);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var w = state as Window;
            if (w == null || !w.In) return;
            foreach (var c in children) c.OnStateExit(host, time);
        }
    }

    internal class HeadStart : Behavior
    {
        private readonly int ms;

        public HeadStart(int ms) { this.ms = ms; }

        internal override int HeadStartMs { get { return ms; } }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class RoomThrow : Behavior
    {
        private readonly SanctuaryRoom room;
        private readonly double radius;
        private readonly int delayMs, throwMs, count;
        private readonly uint color;

        public RoomThrow(SanctuaryRoom room, double radius, int delayMs, int throwMs, uint color, int count)
        {
            this.room = room;
            this.radius = radius;
            this.delayMs = delayMs;
            this.throwMs = throwMs;
            this.color = color;
            this.count = count;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(delayMs, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int)) return;
            int cool = (int)state;
            if (!Cooldown.Elapse(ref cool, time)) { state = cool; return; }
            state = null;
            if (host.Owner == null) return;
            float cx, cy;
            SanctuaryRooms.Centre(host.Owner, room, out cx, out cy);
            for (int i = 0; i < count; i++)
            {
                double a = 2 * Math.PI * i / count;
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw, TargetId = host.Id, Color = new ARGB(color),
                    PosA = new Position { X = (float)(cx + radius * Math.Cos(a)), Y = (float)(cy + radius * Math.Sin(a)) },
                    PosB = new Position { X = cx, Y = cy }, Duration = throwMs / 1000f
                }, null);
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
