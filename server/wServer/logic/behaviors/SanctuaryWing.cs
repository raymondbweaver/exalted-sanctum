using System;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{

    internal class HolyRay : Behavior
    {
        private readonly float radius;
        private readonly int damage, delayMs, color;
        private readonly bool pierceShown;

        public HolyRay(double radius, int damage, int delayMs = 0, int color = 0xFF0000, bool pierceShown = false)
        {
            this.color = color;
            this.pierceShown = pierceShown;
            this.radius = (float)radius;
            this.damage = damage;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = delayMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int)) return;
            int left = (int)state - time.thisTickTimes;
            if (left > 0) { state = left; return; }
            state = null;
            var w = host.Owner;
            if (w == null) return;
            var at = new Position { X = host.X, Y = host.Y };
            w.BroadcastPacket(new AOEPacket { Position = at, Radius = radius, Damage = (ushort)damage, Effects = ConditionEffectIndex.Nothing, EffectDuration = 0, OriginType = host.ObjectType, Color = color, ArmorPierce = pierceShown }, null);
            w.FoesAOE(at, radius, p => p.Damage(damage, host as Character, true));
        }
    }

    internal class Dash : Behavior
    {
        private readonly double step, range;
        private readonly int maxSteps;

        private class S { public double Dx, Dy, Left; public bool Done; }

        internal sealed class End { public long At; }
        internal static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, End> Ends =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, End>();

        public Dash(double step, int maxSteps, double range)
        {
            this.step = step;
            this.maxSteps = maxSteps;
            this.range = range;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Ends.Remove(host);
            var p = host.GetNearestEntity(range, null);
            double dx = p == null ? 0 : p.X - host.X, dy = p == null ? 0 : p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.01) { state = null; Ends.Add(host, new End { At = time.tickTimes }); return; }
            int n = Math.Min(1 + Random.Next(maxSteps), Math.Max(1, (int)(d / step)));
            state = new S { Dx = dx / d, Dy = dy / d, Left = n * step };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || s.Done || host.Owner == null) return;
            double d = Math.Min(s.Left, step * time.thisTickTimes / 200.0);
            float x0 = host.X, y0 = host.Y;
            host.ValidateAndMove(host.X + (float)(s.Dx * d), host.Y + (float)(s.Dy * d));
            host.UpdateCount++;
            double moved = Math.Sqrt((host.X - x0) * (host.X - x0) + (host.Y - y0) * (host.Y - y0));
            s.Left -= d;
            if (s.Left > 0.001 && moved > d - 0.01) return;
            s.Done = true;
            Ends.Add(host, new End { At = time.tickTimes });
            RoomPuff.At(host.Owner, host.X, host.Y);
        }
    }

    internal class Hop : Behavior
    {
        private readonly int straight, diag;

        public Hop(int straight, int diag)
        {
            this.straight = straight;
            this.diag = diag;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            if (w == null) return;
            var open = new System.Collections.Generic.List<int>();
            for (int k = 0; k < 8; k++)
                if (Clear(w, host, k)) open.Add(k);
            if (open.Count == 0) return;
            int way = open[Random.Next(open.Count)];
            int n = way % 2 == 0 ? straight : diag;
            host.Move(host.X + Dx[way] * n, host.Y + Dy[way] * n);
            host.UpdateCount++;
            RoomPuff.At(w, host.X, host.Y);
        }

        private static readonly int[] Dx = { 1, 1, 0, -1, -1, -1, 0, 1 }, Dy = { 0, 1, 1, 1, 0, -1, -1, -1 };

        private bool Clear(World w, Entity host, int way)
        {
            int n = way % 2 == 0 ? straight : diag;
            for (int i = 1; i <= n; i++)
                if (!SlideMark.Open(w, host.X + Dx[way] * i, host.Y + Dy[way] * i)) return false;
            return true;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class RoomPuff : Behavior
    {
        public static void At(World w, float x, float y)
        {
            Vault.Place(w, "Treasurer Anchor Effect Mini", x, y, 800, (w2, e) => w2.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Smoke, TargetId = e.Id, PosA = new Position { X = 0.4f, Y = 1 }, Color = new ARGB(0xFFFFFFFF)
            }, null));
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner != null) At(host.Owner, host.X, host.Y);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class FullHeal : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null) return;
            e.HP = e.MaxHP;
            e.UpdateCount++;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
    internal class SwingShoot : Behavior, IShootsProjectiles
    {
        private readonly int id, coolDown;
        private readonly double[] centres;
        private readonly double amp, step, start;

        private class S { public int Cool; public double Off, Dir = 1; }

        public SwingShoot(int id, double[] centres, double amp, double step, double start, int coolDown)
        {
            this.id = id;
            this.centres = centres;
            this.amp = amp;
            this.step = step;
            this.start = start;
            this.coolDown = coolDown;
        }

        public System.Collections.Generic.IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Off = start };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool += coolDown;
            foreach (double c in centres)
                foreach (double side in new[] { 1, -1 })
                    LeucoryxShots.Fire(host, time, id, (c + side * s.Off) * Math.PI / 180, host.X, host.Y);
            s.Off += s.Dir * step;
            if (s.Off > amp) { s.Off = 2 * amp - s.Off; s.Dir = -1; }
            else if (s.Off < 0) { s.Off = -s.Off; s.Dir = 1; }
        }
    }

    internal class Lunge : Behavior, IShootsProjectiles
    {
        private static readonly double[] Speeds = { 3, 6, 9 };
        private readonly int id, count, volleys;
        private readonly double gap, range;

        private class S { public double Angle; public int Ms, Fired; }

        public Lunge(int id, int count, double gap, int volleys = 5, double range = 13)
        {
            this.id = id;
            this.count = count;
            this.gap = gap * Math.PI / 180;
            this.volleys = volleys;
            this.range = range;
        }

        public System.Collections.Generic.IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var p = host.GetNearestEntity(range, null);
            state = p == null ? null : new S { Angle = Math.Atan2(p.Y - host.Y, p.X - host.X) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || s.Fired >= volleys || host.Owner == null) return;
            double d = Speeds[Math.Min(Speeds.Length - 1, s.Ms / 200)] * time.thisTickTimes / 1000.0;
            s.Ms += time.thisTickTimes;
            host.ValidateAndMove(host.X + (float)(d * Math.Cos(s.Angle)), host.Y + (float)(d * Math.Sin(s.Angle)));
            host.UpdateCount++;
            while (s.Fired < volleys && (s.Fired + 1) * 200 <= s.Ms)
            {
                Volley(host, time, s.Angle);
                s.Fired++;
            }
        }

        private void Volley(Entity host, RealmTime time, double angle)
        {
            var desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, host is Character ? (host as Character).Random.Next(desc.MinDamage, desc.MaxDamage) : desc.MinDamage);
            double start = angle - gap * (count - 1) / 2;
            ShotStart.Fire(host, desc, at =>
            {
                byte first = 0;
                for (int i = 0; i < count; i++)
                {
                    var prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, at, (float)(start + gap * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) first = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = first, OwnerId = host.Id, Position = at, Angle = (float)start, Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType, AngleIncrement = (float)gap, NumShots = (byte)count
                }, null);
            });
        }
    }

    internal class TrailShoot : Behavior, IShootsProjectiles
    {
        private readonly double radius;
        private readonly int id, coolDown;
        private readonly double angle;

        private class S { public int Cool; }

        public TrailShoot(double radius, int id, double fixedAngle, int coolDown)
        {
            this.radius = radius;
            this.id = id;
            this.angle = fixedAngle * Math.PI / 180;
            this.coolDown = coolDown;
        }

        public System.Collections.Generic.IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Cool = coolDown };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0 || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            if (host.GetNearestEntity(radius, null) == null) { s.Cool = 0; return; }
            s.Cool += coolDown;
            var desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, host is Character ? (host as Character).Random.Next(desc.MinDamage, desc.MaxDamage) : desc.MinDamage);
            ShotStart.Fire(host, desc, at =>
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
    }

    internal class SlideMark : Behavior
    {
        internal sealed class End { public float X, Y; }
        internal static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, End> Ends =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, End>();

        private readonly ushort child;
        private readonly double range, angle;
        private readonly int coolDownOffset;
        private Cooldown coolDown;

        public SlideMark(string child, double range, double angle, Cooldown coolDown = new Cooldown(), int coolDownOffset = 0)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.range = range;
            this.angle = angle * Math.PI / 180;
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
            if (Cooldown.Elapse(ref cool, time))
            {
                if (!host.HasConditionEffect(ConditionEffects.Stunned) && host.Owner != null) Place(host);
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            }
            state = cool;
        }

        private void Place(Entity host)
        {
            var w = host.Owner;
            double c = Math.Cos(angle), s = Math.Sin(angle);
            int d = 0;
            while (d < range && Open(w, host.X + (d + 1) * c, host.Y + (d + 1) * s)) d++;
            var mark = Entity.Resolve(w.Manager, child);
            mark.Move(host.X, host.Y);
            Ends.Add(mark, new End { X = host.X + (float)(d * c), Y = host.Y + (float)(d * s) });
            w.EnterWorld(mark);
        }

        internal static bool Open(World w, double x, double y)
        {
            int tx = (int)Math.Floor(x), ty = (int)Math.Floor(y);
            return tx >= 0 && ty >= 0 && tx < w.Map.Width && ty < w.Map.Height && w.Map[tx, ty].TileId != 0xff && w.IsPassable(tx, ty, true, moving: true);
        }
    }

    internal class Slide : Behavior
    {
        private readonly double speed;

        private class S { public float X0, Y0, X1, Y1; public int Ms; }

        public Slide(double speed)
        {
            this.speed = speed;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null)
            {
                SlideMark.End end;
                if (!SlideMark.Ends.TryGetValue(host, out end)) return;
                SlideMark.Ends.Remove(host);
                state = s = new S { X0 = host.X, Y0 = host.Y, X1 = end.X, Y1 = end.Y };
            }
            double len = Math.Sqrt((s.X1 - s.X0) * (s.X1 - s.X0) + (s.Y1 - s.Y0) * (s.Y1 - s.Y0));
            if (len < 0.01 || (host.X == s.X1 && host.Y == s.Y1)) return;
            s.Ms += time.thisTickTimes;
            double f = Math.Min(1, s.Ms * speed / 1000.0 / len);
            host.Move(s.X0 + (float)((s.X1 - s.X0) * f), s.Y0 + (float)((s.Y1 - s.Y0) * f));
            host.UpdateCount++;
        }
    }
}

namespace wServer.logic.transitions
{
    internal class DashedTransition : Transition
    {
        private readonly int ms;

        public DashedTransition(int ms, string targetState) : base(targetState)
        {
            this.ms = ms;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            behaviors.Dash.End end;
            return behaviors.Dash.Ends.TryGetValue(host, out end) && time.tickTimes - end.At + host.Manager.Logic.MsPT >= ms;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
