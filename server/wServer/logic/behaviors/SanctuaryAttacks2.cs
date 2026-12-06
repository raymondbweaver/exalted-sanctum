using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.logic.loot;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal enum SanctuaryRoom { Beisa, Oryx }

    internal static class SanctuaryRooms
    {
        public static void Centre(World w, SanctuaryRoom room, out float x, out float y)
        {
            if (room == SanctuaryRoom.Beisa) { x = OryxSanctuary.ArenaX; y = OryxSanctuary.ArenaY; }
            else OryxSanctuary.RoomCentre(w, out x, out y);
        }

        public static IEnumerable<Player> PlayersIn(World w, SanctuaryRoom room)
        {
            float cx, cy;
            Centre(w, room, out cx, out cy);
            return w.Players.Values.Where(p => room == SanctuaryRoom.Oryx
                ? Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy)) <= 18
                : Math.Abs(p.X - cx) <= 16 && Math.Abs(p.Y - cy) <= 16);
        }
    }

    internal class RoomOrbit : CycleBehavior
    {
        private readonly SanctuaryRoom room;
        private readonly double degPerSec, approach;
        private readonly double? radius;

        private class OrbitState { public double Angle, Radius; }

        public RoomOrbit(SanctuaryRoom room, double degPerSec, double? radius = null, double approach = 8)
        {
            this.room = room;
            this.degPerSec = degPerSec;
            this.radius = radius;
            this.approach = approach;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            float cx, cy;
            SanctuaryRooms.Centre(host.Owner, room, out cx, out cy);
            double r = Math.Sqrt((host.X - cx) * (host.X - cx) + (host.Y - cy) * (host.Y - cy));
            state = new OrbitState { Angle = r < 0.1 ? 0 : Math.Atan2(host.Y - cy, host.X - cx), Radius = radius ?? r };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as OrbitState;
            if (s == null || host.HasConditionEffect(ConditionEffects.Paralyzed) || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            float cx, cy;
            SanctuaryRooms.Centre(host.Owner, room, out cx, out cy);
            double dt = time.thisTickTimes / 1000.0;
            s.Angle += degPerSec * Math.PI / 180 * dt;
            double tx = cx + s.Radius * Math.Cos(s.Angle), ty = cy + s.Radius * Math.Sin(s.Angle);
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = Math.Max(approach, Math.Abs(degPerSec) * Math.PI / 180 * s.Radius) * dt;
            if (d > step && d > 0.01) { dx *= step / d; dy *= step / d; }
            host.Move((float)(host.X + dx), (float)(host.Y + dy));
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }

    internal class RadialShoot : CycleBehavior, IShootsProjectiles
    {
        private readonly SanctuaryRoom room;
        private readonly int id, count, coolDownOffset, on, off;
        private readonly double gap, rel, turn;
        private readonly Cooldown coolDown;

        private class RadialState { public long Start; public double Turned; public int Slot = -1; }

        public RadialShoot(SanctuaryRoom room, int id, int count, double gap, double rel, Cooldown coolDown, double turn = 0, int coolDownOffset = 0,
            int on = 0, int off = 0)
        {
            this.on = on;
            this.off = off;
            this.room = room;
            this.id = id;
            this.count = count;
            this.gap = gap * Math.PI / 180;
            this.rel = rel * Math.PI / 180;
            this.turn = turn * Math.PI / 180;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            long? made = SpawnClock.Of(host);
            int msPT = host.Manager.Logic.MsPT;
            state = new RadialState { Start = made.HasValue && time.tickTimes - made.Value <= 3 * msPT ? made.Value + msPT : time.tickTimes };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as RadialState;
            if (s == null) return;
            long clock = time.tickTimes - s.Start - coolDownOffset + host.Manager.Logic.MsPT / 2;
            if (clock < 0) return;
            int slot = (int)(clock / Math.Max(1, coolDown.CoolDown));
            if (slot <= s.Slot) return;
            if (s.Slot >= 0 && on == 0) s.Turned += turn * (slot - s.Slot - 1);
            s.Slot = slot;
            if (on > 0 && slot % (on + off) >= on) return;
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.Owner == null) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            float cx, cy;
            SanctuaryRooms.Centre(host.Owner, room, out cx, out cy);
            double turned = s.Turned;
            SanctuaryShots.Fire(host, desc, p => Math.Atan2(p.Y - cy, p.X - cx) + rel + turned, count, gap, time);
            s.Turned += turn;
            Status = CycleStatus.Completed;
        }
    }

    internal static class SpawnClock
    {
        private sealed class Made { public long At; }
        private static readonly ConditionalWeakTable<Entity, Made> made = new ConditionalWeakTable<Entity, Made>();

        public static void Mark(Entity e, long at)
        {
            made.Remove(e);
            made.Add(e, new Made { At = at });
        }

        public static long? Of(Entity e)
        {
            Made m;
            return made.TryGetValue(e, out m) ? m.At : (long?)null;
        }
    }

    internal class MadeTransition : Transition
    {
        private readonly int ms;

        public MadeTransition(int ms, string targetState) : base(targetState)
        {
            this.ms = ms;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            long? made = SpawnClock.Of(host);
            int msPT = host.Manager.Logic.MsPT;
            if (made.HasValue) return time.tickTimes - made.Value + msPT / 2 >= ms;
            int cool = state == null ? ms : (int)state - time.thisTickTimes;
            bool ret = cool <= msPT;
            state = ret ? (object)null : cool;
            return ret;
        }
    }

    internal static class SanctuaryShots
    {
        [ThreadStatic] private static Random rand;

        public static void Fire(Entity host, ProjectileDesc desc, double angle, int count, double gap, RealmTime time)
        {
            Fire(host, desc, p => angle, count, gap, time);
        }

        public static void Fire(Entity host, ProjectileDesc desc, Func<Position, double> angleFrom, int count, double gap, RealmTime time,
            double dx = 0, double dy = 0)
        {
            if (rand == null) rand = new Random();
            int dmg = Enemy.ScaleShot(host, rand.Next(desc.MinDamage, desc.MaxDamage + 1));
            ShotStart.Fire(host, desc, pos =>
            {
                pos = new Position { X = pos.X + (float)dx, Y = pos.Y + (float)dy };
                double first = angleFrom(pos) - gap * (count - 1) / 2;
                byte prjId = 0;
                for (int i = 0; i < count; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(first + gap * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) prjId = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = prjId, OwnerId = host.Id, Position = pos, Angle = (float)first, Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType, AngleIncrement = (float)gap, NumShots = (byte)count,
                }, null);
            });
        }
    }

    internal class RoomPath : CycleBehavior
    {
        private readonly SanctuaryRoom room;
        private readonly double speed;
        private readonly double[] xy;

        public RoomPath(SanctuaryRoom room, double tilesPerSec, params double[] xy)
        {
            this.room = room;
            speed = tilesPerSec;
            this.xy = xy;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            float cx, cy;
            SanctuaryRooms.Centre(host.Owner, room, out cx, out cy);
            int best = 0;
            double bestD = double.MaxValue;
            for (int i = 0; i < xy.Length / 2; i++)
            {
                double d = Math.Pow(cx + xy[2 * i] - host.X, 2) + Math.Pow(cy + xy[2 * i + 1] - host.Y, 2);
                if (d < bestD) { bestD = d; best = i; }
            }
            state = best;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!(state is int) || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            int i = (int)state;
            float cx, cy;
            SanctuaryRooms.Centre(host.Owner, room, out cx, out cy);
            double tx = cx + xy[2 * i], ty = cy + xy[2 * i + 1];
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = speed * time.thisTickTimes / 1000.0;
            if (d <= step)
            {
                host.Move((float)tx, (float)ty);
                host.UpdateCount++;
                state = (i + 1) % (xy.Length / 2);
                Status = CycleStatus.Completed;
                return;
            }
            host.Move((float)(host.X + dx * step / d), (float)(host.Y + dy * step / d));
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }
    }

    internal class SelfBlast : Behavior
    {
        private readonly float radius;
        private readonly int damage, delayMs, effectMs;
        private readonly ConditionEffectIndex effect;
        private readonly Cooldown coolDown;
        private readonly Tuple<int, bool> look;
        private readonly bool drawn;

        public SelfBlast(double radius, int damage, Cooldown coolDown, int delayMs = 0, ConditionEffectIndex effect = ConditionEffectIndex.Nothing, int effectMs = 0,
            int color = -1, bool armorPierce = false, bool drawn = true)
        {
            look = color >= 0 ? Tuple.Create(color, armorPierce) : null;
            this.drawn = drawn;
            this.radius = (float)radius;
            this.damage = damage;
            this.coolDown = coolDown.Normalize();
            this.delayMs = delayMs;
            this.effect = effect;
            this.effectMs = effectMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(delayMs, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = state is int ? (int)state : 0;
            if (Cooldown.Elapse(ref cool, time))
            {
                if (host.Owner != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                    SanctuaryBlast.Burst(host.Owner, new Position { X = host.X, Y = host.Y }, radius, damage, effect, effectMs, host, 0, look, drawn);
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            }
            state = cool;
        }
    }

    internal class ArtifactBurst : Behavior
    {
        internal static readonly ConditionalWeakTable<Entity, object> Heading = new ConditionalWeakTable<Entity, object>();
        private readonly string child;
        private readonly Cooldown coolDown;
        private readonly int delayMs;

        private class BurstState { public int Cool; public bool Diagonal; }

        public ArtifactBurst(string child, Cooldown coolDown, int delayMs = 0)
        {
            this.child = child;
            this.coolDown = coolDown.Normalize();
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new BurstState { Cool = Cooldown.OnEntry(delayMs, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as BurstState;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            for (int i = 0; i < 4; i++)
            {
                var e = Entity.Resolve(host.Manager, child);
                Heading.Add(e, (s.Diagonal ? 45.0 : 0.0) + 90 * i);
                e.Move(host.X, host.Y);
                host.Owner.EnterWorld(e);
            }
            s.Diagonal = !s.Diagonal;
        }
    }

    internal class FlyOut : Behavior
    {
        private readonly double speed, range;
        private readonly int lingerMs;

        private class FlyState { public double Flown; public int Linger = -1; }

        public FlyOut(double tilesPerSec, double range, int lingerMs)
        {
            speed = tilesPerSec;
            this.range = range;
            this.lingerMs = lingerMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new FlyState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as FlyState;
            if (s == null || host.Owner == null) return;
            if (s.Linger >= 0)
            {
                s.Linger -= time.thisTickTimes;
                if (s.Linger <= 0) host.Owner.LeaveWorld(host);
                return;
            }
            object h;
            double heading = ArtifactBurst.Heading.TryGetValue(host, out h) ? (double)h : 0;
            double step = speed * time.thisTickTimes / 1000.0;
            float nx = (float)(host.X + step * Math.Cos(heading * Math.PI / 180)), ny = (float)(host.Y + step * Math.Sin(heading * Math.PI / 180));
            if (s.Flown + step > range || !host.ValidateAndMove(nx, ny)) s.Linger = lingerMs;
            else { s.Flown += step; host.UpdateCount++; }
        }
    }

    internal class HolyBeamRain : Behavior
    {
        private const int Every = 3200;
        private static readonly int[][] Layouts =
        {
            new[] { -16,6, -15,3, -12,-11, -12,-6, -11,7, -9,12, -8,-13, -8,-3, -5,3, -3,0, -2,6, 0,-4, 0,0, 2,3, 5,11, 6,-8, 6,-1,
                7,-13, 9,10, 11,-11, 11,-6, 11,8, 11,13, 12,0, 14,0, 15,-9 },
            new[] { -16,-2, -14,-10, -14,3, -13,-5, -13,11, -10,-11, -7,14, -6,9, -5,7, -4,-1, -3,-12, -2,3, -1,-5, -1,5, 1,-15, 1,0,
                3,-2, 3,6, 5,6, 5,15, 6,-11, 8,-15, 9,-6, 9,11, 10,-12, 13,2, 14,-5, 14,11 },
            new[] { -16,3, -13,-8, -13,-6, -10,-9, -10,9, -9,-2, -7,-13, -7,5, -6,-8, -6,10, -6,13, -5,-15, -4,0, -3,-12, -3,8, -1,-3,
                0,-15, 0,4, 5,-13, 5,-9, 5,0, 6,10, 8,-10, 9,5, 10,4, 10,12, 12,-4, 13,-4, 13,7 },
            new[] { -13,-2, -13,9, -11,-6, -10,2, -9,-11, -9,5, -8,-6, -6,10, -5,-11, -4,-1, -3,-5, -3,9, -3,14, -2,-9, 0,0, 0,12, 1,-2,
                2,8, 5,-8, 5,0, 5,13, 7,-10, 7,4, 8,8, 9,-5, 9,13, 11,3, 12,-6, 14,8, 16,-3 },
        };
        private static readonly string[] ColumnMarks =
        {
            "17.5/-4 17.5/-2 17.5/0 17.5/2 17.5/3.5",
            "15.5/-9 15.5/7 15.5/8.5 16/-7 16/-5 16/-3 16/-1 16/1 16/3 16/5",
            "13.5/-11 13.5/10.5 14/-9 14/-7 14/-5 14/-3 14/-1 14/1 14/3 14/5 14/7 14/9",
            "11.5/-13 11.5/12.5 12/-11 12/-9 12/-7 12/-5 12/-3 12/-1 12/1 12/3 12/5 12/7 12/9 12/11",
            "9.5/-15 9.5/14.5 10/-13 10/-11 10/-9 10/-7 10/-5 10/-3 10/-1 10/1 10/3 10/5 10/7 10/9 10/11 10/13",
            "8/-16 8/-14 8/-12 8/-10 8/-8 8/-6 8/-4 8/-2 8/0 8/2 8/4 8/6 8/8 8/10 8/12 8/14 8/15.5",
            "6/-17 6/-15 6/-13 6/-11 6/-9 6/-7 6/-5 6/-3 6/-1 6/1 6/3 6/5 6/7 6/9 6/11 6/13 6/15 6/16.5",
            "3.5/-18 3.5/17.5 4/-16 4/-14 4/-12 4/-10 4/-8 4/-6 4/-4 4/-2 4/0 4/2 4/4 4/6 4/8 4/10 4/12 4/14 4/16",
            "2/-18 2/-16 2/-14 2/-12 2/-10 2/-8 2/-6 2/-4 2/-2 2/0 2/2 2/4 2/6 2/8 2/10 2/12 2/14 2/16 2/17.5",
            "0/-18 0/-16 0/-14 0/-12 0/-10 0/-8 0/-6 0/-4 0/-2 0/2 0/4 0/6 0/8 0/8 0/10 0/12 0/14 0/16 0/17.5",
            "-2/-18 -2/-16 -2/-14 -2/-12 -2/-10 -2/-8 -2/-6 -2/-4 -2/-2 -2/0 -2/2 -2/4 -2/6 -2/8 -2/10 -2/12 -2/14 -2/16 -2/17.5",
            "-4/-18 -4/-16 -4/-14 -4/-12 -4/-10 -4/-8 -4/-6 -4/-4 -4/-2 -4/0 -4/2 -4/4 -4/6 -4/8 -4/10 -4/12 -4/14 -4/16 -4/17.5",
            "-6/-17 -6/-15 -6/-13 -6/-11 -6/-9 -6/-7 -6/-5 -6/-3 -6/-1 -6/1 -6/3 -6/5 -6/7 -6/9 -6/11 -6/13 -6/15 -6/16.5",
            "-8/-16 -8/-14 -8/-12 -8/-10 -8/-8 -8/-6 -8/-4 -8/-2 -8/0 -8/2 -8/4 -8/6 -8/8 -8/10 -8/12 -8/14 -8/15.5",
            "-10/-15 -10/-13 -10/-11 -10/-9 -10/-7 -10/-5 -10/-3 -10/-1 -10/1 -10/3 -10/5 -10/7 -10/9 -10/11 -10/13 -10/14.5",
            "-12/-13 -12/-11 -12/-9 -12/-7 -12/-5 -12/-3 -12/-1 -12/1 -12/3 -12/5 -12/7 -12/9 -12/11 -12/12.5",
            "-14/-11 -14/-9 -14/-7 -14/-5 -14/-3 -14/-1 -14/1 -14/3 -14/5 -14/7 -14/9 -14/10.5",
            "-16/-9 -16/-7 -16/-5 -16/-3 -16/-1 -16/1 -16/3 -16/5 -16/7 -16/8.5",
            "-18/-4 -18/-2 -18/0 -18/2 -18/3.5",
        };
        private static readonly float[][] Columns = ColumnMarks.Select(c => c.Split(' ').SelectMany(m => m.Split('/'))
            .Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToArray();
        private static readonly ConditionalWeakTable<Entity, Clock> Clocks = new ConditionalWeakTable<Entity, Clock>();

        private class Clock { public long Next = -1; }
        private class RainState { public int Layouts = 3; public bool Started, Over; }

        private readonly int restartMs;
        private readonly bool walls;
        private readonly string[] heldIn;

        public HolyBeamRain(int restartMs = -1, bool walls = false, params string[] heldIn)
        {
            this.restartMs = restartMs;
            this.walls = walls;
            this.heldIn = heldIn;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var c = Clocks.GetOrCreateValue(host);
            if (restartMs >= 0) c.Next = time.tickTimes + restartMs;
            else if (c.Next < 0) c.Next = time.tickTimes + Every;
            state = new RainState();
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var s = state as RainState;
            if (s != null) s.Over = true;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as RainState;
            Clock c;
            if (s == null || !Clocks.TryGetValue(host, out c) || c.Next < 0 || time.tickTimes < c.Next) return;
            bool first = walls && !s.Started;
            for (var st = host.CurrentState; st != null && heldIn.Length > 0 && !first; st = st.Parent)
                if (Array.IndexOf(heldIn, st.Name) >= 0) return;
            s.Started = true;
            var w = host.Owner;
            int gap = Every;
            if (walls && s.Layouts >= 3)
            {
                gap = w != null ? Wall(w, host, s) : Every;
                s.Layouts = 0;
            }
            else
            {
                if (walls && ++s.Layouts == 3) gap = 2600;
                if (w != null)
                {
                    float cx, cy;
                    OryxSanctuary.RoomCentre(w, out cx, out cy);
                    int[] layout = Layouts[Random.Next(Layouts.Length)];
                    for (int i = 0; i < layout.Length; i += 2)
                        SanctuaryBeams.Strike(w, (float)Math.Floor(cx) + 0.5f + layout[i], (float)Math.Floor(cy) + 0.5f + layout[i + 1], host);
                }
            }
            c.Next += gap;
            if (c.Next <= time.tickTimes) c.Next = time.tickTimes + gap;
        }

        private static int Wall(World w, Entity host, RainState s)
        {
            int kind = Random.Next(3);
            bool east = Random.Next(2) == 0;
            int last = Columns.Length - 1, mid = last / 2, every = kind == 0 ? 600 : 800;
            int steps = kind == 0 ? Columns.Length : mid + 1;
            for (int k = 0; k < steps; k++)
            {
                var cols = new List<int>();
                if (kind == 0) cols.Add(east ? k : last - k);
                else
                {
                    int off = kind == 1 ? k : mid - k;
                    cols.Add(mid - off);
                    if (off != 0) cols.Add(mid + off);
                }
                foreach (int col in cols)
                {
                    int c = col;
                    w.Timers.Add(new WorldTimer(k * every, (world, t) => { if (!s.Over) Column(world, c, host); }));
                }
            }
            return (steps - 1) * every + (kind == 0 ? 3600 : 3800);
        }

        private static void Column(World w, int index, Entity host)
        {
            if (w == null || w.Players == null) return;
            float cx, cy;
            OryxSanctuary.RoomCentre(w, out cx, out cy);
            float x0 = (float)Math.Floor(cx) + 0.5f, y0 = (float)Math.Floor(cy) + 0.5f;
            var marks = Columns[index];
            for (int i = 0; i < marks.Length; i += 2)
                SanctuaryBeams.Strike(w, x0 + marks[i], y0 + marks[i + 1], host);
        }
    }

    internal static class SanctuaryBeams
    {
        public static void Strike(World w, float x, float y, Entity by, int delayMs = 1000)
        {
            var mark = Place(w, "O3 Holy Beam", x, y);
            BirthEffects.Attach(mark, new ShowEffectPacket { EffectType = EffectType.CircleTelegraph, PosA = new Position { X = delayMs / 1000f, Y = 0.7f } });
            ushort origin = by != null ? by.ObjectType : (ushort)0;
            w.Timers.Add(new WorldTimer(delayMs, (world, t) =>
            {
                if (world == null || world.Players == null) return;
                if (mark != null && mark.Owner != null) world.LeaveWorld(mark);
                var strike = Place(world, "O3 Holy Beam Strike", x, y);
                BirthEffects.Attach(strike, new ShowEffectPacket { EffectType = EffectType.HolyBeam, PosA = new Position { X = 1f } });
                SanctuaryBlast.Burst(world, new Position { X = x, Y = y }, 1.4f, 200, ConditionEffectIndex.Silenced, 4000, null, strike != null ? strike.ObjectType : origin);
                world.Timers.Add(new WorldTimer(1000, (w2, t2) => { if (strike != null && strike.Owner != null) w2.LeaveWorld(strike); }));
            }));
        }

        public static Entity Place(World w, string id, float x, float y)
        {
            ushort type;
            if (!w.Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return null;
            var e = Entity.Resolve(w.Manager, type);
            e.Move(x, y);
            w.EnterWorld(e);
            return e;
        }
    }

    internal class MeteorRain : Behavior
    {
        private readonly string meteor;
        private readonly int perWave;
        private readonly Cooldown coolDown;

        public MeteorRain(string meteor, int perWave, Cooldown coolDown)
        {
            this.meteor = meteor;
            this.perWave = perWave;
            this.coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(1200, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = state is int ? (int)state : 0;
            if (Cooldown.Elapse(ref cool, time))
            {
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
                var w = host.Owner;
                ushort type;
                if (w != null && w.Manager.GameData.IdToObjectType.TryGetValue(meteor, out type))
                {
                    var spots = SanctuaryRooms.PlayersIn(w, SanctuaryRoom.Oryx).Select(p => new Position { X = p.X, Y = p.Y }).ToList();
                    float cx, cy;
                    OryxSanctuary.RoomCentre(w, out cx, out cy);
                    while (spots.Count < perWave)
                    {
                        double a = Random.NextDouble() * Math.PI * 2, r = 16 * Math.Sqrt(Random.NextDouble());
                        spots.Add(new Position { X = (float)(cx + r * Math.Cos(a)), Y = (float)(cy + r * Math.Sin(a)) });
                    }
                    foreach (var at in spots.Take(perWave))
                    {
                        var e = new Enemy(w.Manager, type);
                        e.Move(at.X, at.Y);
                        w.EnterWorld(e);
                        BirthEffects.Attach(e, new ShowEffectPacket { EffectType = EffectType.CircleTelegraph, PosA = new Position { X = 1.4f, Y = 0.5f } });
                    }
                }
            }
            state = cool;
        }
    }

    internal class FadeTeleport : Behavior
    {
        private readonly int fadeAt;
        private readonly bool toCentre;

        private class FadeState { public int Ms = -1; public float X0, Y0, X1, Y1; }

        public FadeTeleport(int fadeAt, bool toCentre = false)
        {
            this.fadeAt = fadeAt;
            this.toCentre = toCentre;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new FadeState { X0 = host.X, Y0 = host.Y, X1 = host.X, Y1 = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as FadeState;
            if (s == null || host.Owner == null) return;
            int was = s.Ms - fadeAt;
            s.Ms = s.Ms < 0 ? 0 : s.Ms + time.thisTickTimes;
            int t = s.Ms - fadeAt;
            if (was >= 1000) return;
            if (was < 0 && t >= 0)
            {
                host.SetPresentationStyle("SetAlt10", time);
                host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invincible, DurationMS = 1000 });
            }
            if (was < 200 && t >= 200) host.SetPresentationStyle("SetAlt11", time);
            if (was < 400 && t >= 400)
            {
                host.SetPresentationStyle("SetAlt12", time);
                Aim(host, s);
            }
            if (was < 800 && t >= 800) host.SetPresentationStyle("SetAlt11", time);
            float x = s.X0, y = s.Y0;
            if (t >= 400)
            {
                double f = toCentre ? (t >= 600 ? 1 : 0) : Math.Min(1, (t - 400) / 400.0);
                x = (float)(s.X0 + (s.X1 - s.X0) * f);
                y = (float)(s.Y0 + (s.Y1 - s.Y0) * f);
            }
            if (Math.Abs(host.X - x) > 0.001 || Math.Abs(host.Y - y) > 0.001)
            {
                host.Move(x, y);
                host.UpdateCount++;
            }
        }

        private void Aim(Entity host, FadeState s)
        {
            var w = host.Owner;
            float cx, cy;
            OryxSanctuary.RoomCentre(w, out cx, out cy);
            if (toCentre) { s.X1 = cx; s.Y1 = cy; return; }
            var p = SanctuaryRooms.PlayersIn(w, SanctuaryRoom.Oryx).OrderBy(q => q.Dist(host)).FirstOrDefault();
            if (p == null) return;
            double dx = p.X - s.X0, dy = p.Y - s.Y0, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.1) return;
            double go = 0;
            for (double step = 0.25; step <= 12; step += 0.25)
            {
                if (!host.Validate((float)(s.X0 + dx / d * step), (float)(s.Y0 + dy / d * step))) break;
                go = step;
            }
            s.X1 = (float)(s.X0 + dx / d * go);
            s.Y1 = (float)(s.Y0 + dy / d * go);
        }
    }

    internal class RoomCondition : Behavior
    {
        private readonly ConditionEffectIndex effect;
        private readonly int ms;

        public RoomCondition(ConditionEffectIndex effect, int ms)
        {
            this.effect = effect;
            this.ms = ms;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            foreach (var p in SanctuaryRooms.PlayersIn(host.Owner, SanctuaryRoom.Oryx).ToList())
                p.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = ms });
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class EliteGhost : Behavior
    {
        private readonly double share;

        public EliteGhost(double share = 0.1)
        {
            this.share = share;
        }

        public static bool IsGhost(Entity e)
        {
            var en = e as Enemy;
            return en != null && en.AltTextureIndex == 1;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null) return;
            if (e.AltTextureIndex != 1 && e.HP <= share * e.MaxHP)
            {
                e.AltTextureIndex = 1;
                e.UpdateCount++;
            }
            if (e.AltTextureIndex == 1)
                e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = 400 },
                    new ConditionEffect { Effect = ConditionEffectIndex.Stunned, DurationMS = 400 });
        }

        public static void Revive(Enemy e)
        {
            e.AltTextureIndex = 0;
            e.HP = e.MaxHP;
            e.UpdateCount++;
        }
    }

    internal class InvulnerableBelow : Behavior
    {
        private readonly double share;

        public InvulnerableBelow(double share)
        {
            this.share = share;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e != null && e.HP < share * e.MaxHP)
                e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = 400 });
        }
    }

    internal class SanctuaryEvent : Behavior
    {
        private readonly string name;

        public SanctuaryEvent(string name)
        {
            this.name = name;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as OryxSanctuary;
            if (w != null) w.OnFightEvent(name, host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class MessengerRearm : Behavior
    {
        private static readonly string[] Messengers = { "O3 Protector 1", "O3 Protector 2", "O3 Protector 3" };
        private readonly string up, down;

        public MessengerRearm(string up, string down)
        {
            this.up = up;
            this.down = down;
        }

        private static State Find(State s, string name)
        {
            if (s.Name == name) return s;
            foreach (var c in s.States)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            foreach (var e in host.Owner.Enemies.Values.Where(e => e.ObjectDesc != null && Messengers.Contains(e.ObjectDesc.ObjectId)).ToList())
            {
                Tuple<State, Loot> def;
                if (!host.Manager.Behaviors.Definitions.TryGetValue(e.ObjectType, out def)) continue;
                var target = Find(def.Item1, e.HasConditionEffect(ConditionEffects.Invincible) ? down : up);
                if (target == null || e.CurrentState.Is(target)) continue;
                e.ExitState(time);
                e.SwitchTo(target);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class FullHp : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null || e.HP >= e.MaxHP) return;
            e.HP = e.MaxHP;
            e.UpdateCount++;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ChainRestart : Behavior
    {
        private readonly bool keepLast;

        public ChainRestart(bool keepLast = false)
        {
            this.keepLast = keepLast;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            transitions.ChainTransition.Restart(host, keepLast);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ChainMark : Behavior
    {
        private readonly string attack;
        private readonly bool count;

        public ChainMark(string attack, bool count = false)
        {
            this.attack = attack;
            this.count = count;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            transitions.ChainTransition.Mark(host, attack, count);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ChainGuarded : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            transitions.ChainTransition.Guarded(host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class RoomPlace : Behavior
    {
        private readonly SanctuaryRoom room;
        private readonly string child, stateName;
        private readonly double radius;
        private readonly double[] angles;
        private readonly bool replace;
        private readonly int delayMs;
        private State target;

        public RoomPlace(SanctuaryRoom room, string child, double radius, string stateName, bool replace, int delayMs, params double[] angles)
        {
            this.room = room;
            this.child = child;
            this.radius = radius;
            this.stateName = stateName;
            this.replace = replace;
            this.delayMs = delayMs;
            this.angles = angles;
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
            var w = host.Owner;
            ushort type;
            if (w == null || !w.Manager.GameData.IdToObjectType.TryGetValue(child, out type)) return;
            if (replace)
                foreach (var old in w.Enemies.Values.Where(e => e.ObjectType == type).ToList())
                    w.LeaveWorld(old);
            if (target == null && stateName != null)
            {
                Tuple<State, Loot> def;
                if (w.Manager.Behaviors.Definitions.TryGetValue(type, out def)) target = Find(def.Item1, stateName);
            }
            float cx, cy;
            SanctuaryRooms.Centre(host.Owner, room, out cx, out cy);
            foreach (double a in angles)
            {
                var e = Entity.Resolve(w.Manager, type);
                e.Move((float)(cx + radius * Math.Cos(a * Math.PI / 180)), (float)(cy + radius * Math.Sin(a * Math.PI / 180)));
                w.EnterWorld(e);
                SpawnClock.Mark(e, time.tickTimes);
                if (target != null && e.CurrentState != null && !e.CurrentState.Is(target))
                {
                    e.ExitState(time);
                    e.SwitchTo(target);
                }
            }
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
    }

    internal class EliteShoot : CycleBehavior, IShootsProjectiles
    {
        private readonly int id, boostedId, count, coolDownOffset;
        private readonly double gap, angleOffset;
        private readonly bool spin;
        private readonly Cooldown coolDown;

        private class EliteState { public int Cool; public double Spun; }

        public EliteShoot(int id, int boostedId, int count, double gap, Cooldown coolDown, int coolDownOffset = 0, double angleOffset = 0, bool spin = false)
        {
            this.id = id;
            this.boostedId = boostedId;
            this.count = count;
            this.gap = gap * Math.PI / 180;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            this.angleOffset = angleOffset * Math.PI / 180;
            this.spin = spin;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; yield return boostedId; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new EliteState { Cool = Cooldown.OnEntry(coolDownOffset, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as EliteState;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.Owner == null) return;
            var target = host.GetNearestEntity(20, null);
            if (target == null) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(host.HasConditionEffect(ConditionEffects.Berserk) ? boostedId : id);
            if (desc == null) return;
            double aim = spin ? s.Spun : Math.Atan2(target.Y - host.Y, target.X - host.X);
            if (spin) s.Spun += 15 * Math.PI / 180;
            SanctuaryShots.Fire(host, desc, aim + angleOffset, count, gap, time);
            Status = CycleStatus.Completed;
        }
    }
}

namespace wServer.logic.transitions
{
    using wServer.realm;

    internal class ChainTransition : Transition
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, ChainCount> counts =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, ChainCount>();
        [ThreadStatic] private static State pending;

        private readonly string prefix, reset, celestial;
        private readonly string[] names;
        private readonly System.Collections.Generic.IDictionary<string, string[]> next, guarded;
        private readonly int min, max;
        private System.Collections.Generic.IDictionary<string, State> all;
        private State resetState, celestialState;

        private class ChainCount { public int Done, Length; public string Last; public bool Guarded; }

        public ChainTransition(string prefix, string reset, int min, int max, string celestial, string[] names,
            System.Collections.Generic.IDictionary<string, string[]> next, System.Collections.Generic.IDictionary<string, string[]> guarded)
            : base(reset)
        {
            this.prefix = prefix;
            this.reset = reset;
            this.min = min;
            this.max = max;
            this.celestial = celestial;
            this.names = names;
            this.next = next;
            this.guarded = guarded;
        }

        internal override void Resolve(System.Collections.Generic.IDictionary<string, State> states)
        {
            base.Resolve(states);
            all = states;
            resetState = states[reset];
            celestialState = celestial != null ? states[celestial] : null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = counts.GetValue(host, h => new ChainCount());
            if (c.Length == 0) c.Length = min + Random.Next(max - min + 1);
            if (c.Last != null && c.Done >= c.Length)
            {
                Restart(host, false);
                pending = resetState;
                return true;
            }
            string name;
            string[] followers;
            if (c.Last == null)
            {
                if (celestialState != null && Random.NextDouble() < 0.15)
                {
                    pending = celestialState;
                    return true;
                }
                name = names[Random.Next(names.Length)];
            }
            else if ((c.Guarded && guarded.TryGetValue(c.Last, out followers)) || next.TryGetValue(c.Last, out followers))
                name = followers[Random.Next(followers.Length)];
            else
                name = names[Random.Next(names.Length)];
            c.Done++;
            pending = all[prefix + name];
            return true;
        }

        protected override State Next()
        {
            return pending ?? resetState;
        }

        public static void Restart(Entity host, bool keepLast)
        {
            var c = counts.GetValue(host, h => new ChainCount());
            c.Done = 0;
            c.Length = 0;
            c.Guarded = false;
            if (!keepLast) c.Last = null;
        }

        public static void Mark(Entity host, string attack, bool count)
        {
            var c = counts.GetValue(host, h => new ChainCount());
            c.Last = attack;
            c.Guarded = false;
            if (count) c.Done++;
        }

        public static void Guarded(Entity host)
        {
            counts.GetValue(host, h => new ChainCount()).Guarded = true;
        }

        public static string Describe(Entity host)
        {
            ChainCount c;
            if (!counts.TryGetValue(host, out c)) return null;
            return string.Format("chain {0}{1} {2}/{3}", c.Last ?? "(new)", c.Guarded ? " guarded" : "", c.Done, c.Length);
        }
    }

    internal class NearSpawnTransition : Transition
    {
        private readonly double dist;

        public NearSpawnTransition(double dist, string targetState)
            : base(targetState)
        {
            this.dist = dist;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as wServer.realm.entities.Enemy;
            if (e == null) return false;
            double dx = e.X - e.SpawnPoint.X, dy = e.Y - e.SpawnPoint.Y;
            return dx * dx + dy * dy <= dist * dist;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
