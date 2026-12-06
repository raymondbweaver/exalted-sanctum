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

    internal static class ManiaRoom
    {
        public static void Centre(World w, out float x, out float y)
        {
            if (w is OryxmaniaSanctuary) { x = OryxmaniaSanctuary.OryxX; y = OryxmaniaSanctuary.OryxY; }
            else OryxSanctuary.RoomCentre(w, out x, out y);
        }

        public static IEnumerable<Player> PlayersIn(World w)
        {
            float cx, cy;
            Centre(w, out cx, out cy);
            return w.Players.Values.Where(p => Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy)) <= 18);
        }
    }

    internal class ManiaRoomOrbit : CycleBehavior
    {
        private readonly double degPerSec, approach;
        private readonly double? radius;

        private class OrbitState { public double Angle, Radius; }

        public ManiaRoomOrbit(double degPerSec, double? radius = null, double approach = 8)
        {
            this.degPerSec = degPerSec;
            this.radius = radius;
            this.approach = approach;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            float cx, cy;
            ManiaRoom.Centre(host.Owner, out cx, out cy);
            double r = Math.Sqrt((host.X - cx) * (host.X - cx) + (host.Y - cy) * (host.Y - cy));
            state = new OrbitState { Angle = r < 0.1 ? 0 : Math.Atan2(host.Y - cy, host.X - cx), Radius = radius ?? r };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as OrbitState;
            if (s == null || host.HasConditionEffect(ConditionEffects.Paralyzed) || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            float cx, cy;
            ManiaRoom.Centre(host.Owner, out cx, out cy);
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

    internal class ManiaRadialShoot : CycleBehavior, IShootsProjectiles
    {
        private readonly int id, count, coolDownOffset, on, off;
        private readonly double gap, rel, turn;
        private readonly Cooldown coolDown;

        private class RadialState { public long Start; public double Turned; public int Slot = -1; }

        public ManiaRadialShoot(int id, int count, double gap, double rel, Cooldown coolDown, double turn = 0, int coolDownOffset = 0,
            int on = 0, int off = 0)
        {
            this.on = on;
            this.off = off;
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
            ManiaRoom.Centre(host.Owner, out cx, out cy);
            double turned = s.Turned;
            SanctuaryShots.Fire(host, desc, p => Math.Atan2(p.Y - cy, p.X - cx) + rel + turned, count, gap, time);
            s.Turned += turn;
            Status = CycleStatus.Completed;
        }
    }

    internal class ManiaRoomPlace : Behavior
    {
        private readonly string child, stateName;
        private readonly double radius;
        private readonly double[] angles;
        private readonly bool replace;
        private readonly int delayMs;
        private State target;

        public ManiaRoomPlace(string child, double radius, string stateName, bool replace, int delayMs, params double[] angles)
        {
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
            if (target == null && stateName != null) target = FormOrder.StateOf(w.Manager, type, stateName);
            float cx, cy;
            ManiaRoom.Centre(host.Owner, out cx, out cy);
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
    }

    internal class ManiaPortalPick : Behavior
    {
        private readonly ManiaRoomPlace[] options;

        public ManiaPortalPick(string portal, int delayMs, string prefix, string[] patterns, Func<string, double> radius)
        {
            options = new ManiaRoomPlace[patterns.Length];
            for (int i = 0; i < patterns.Length; i++)
                options[i] = new ManiaRoomPlace(portal, radius(patterns[i]), prefix + patterns[i], true, delayMs, 180, 0, -90, 90);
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

    internal class ManiaStrikeVolley : Behavior, IShootsProjectiles
    {
        private readonly int id, coolDown, coolDownOffset, count;
        private readonly double gap;
        private const double Side = 1, Turn = 15 * Math.PI / 180;

        public ManiaStrikeVolley(int id, int coolDown, int coolDownOffset, int count = 1, double gap = 0)
        {
            this.id = id;
            this.coolDown = coolDown;
            this.coolDownOffset = coolDownOffset;
            this.count = count;
            this.gap = gap * Math.PI / 180;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (!Cooldown.Elapse(ref cool, time)) { state = cool; return; }
            state = Cooldown.Rearm(cool, coolDown, time);
            if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            float cx, cy;
            ManiaRoom.Centre(host.Owner, out cx, out cy);
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage + 1));
            ShotStart.Fire(host, desc, o =>
            {
                double aim = Math.Atan2(cy - o.Y, cx - o.X);
                double px = Math.Cos(aim + Math.PI / 2), py = Math.Sin(aim + Math.PI / 2);
                Fire(host, desc, dmg, o.X, o.Y, aim, count, gap, time);
                Fire(host, desc, dmg, o.X + Side * px, o.Y + Side * py, aim - Turn, count, gap, time);
                Fire(host, desc, dmg, o.X - Side * px, o.Y - Side * py, aim + Turn, count, gap, time);
            });
        }

        private static void Fire(Entity host, ProjectileDesc desc, int dmg, double x, double y, double middle, int count, double gap, RealmTime time)
        {
            var pos = new Position { X = (float)x, Y = (float)y };
            double first = middle - gap * (count - 1) / 2;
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
        }
    }

    internal class ManiaSplendorBombs : Behavior, IShootsProjectiles
    {
        private static readonly double[] Spots =
        {
            10, 0, 8, 4, 6, -4, -10, 0, -6.5, -2, -6, -6, -5, 3, -2, 7, -2, -2, 0, 10, 0, 2.5, 0, -10, 2, -4, 4, -8, 5, 4
        };
        private static readonly string[] Rocks = { "O3 Rock Red", "O3 Rock Blue", "O3 Rock Orange", "O3 Rock Green" };
        private const double Keep = 18.15, BringIn = 19;

        private readonly int firstMs, everyMs, flightMs, damage, effectMs;
        private readonly float radius;

        private class BombState { public int Cool; public int Burst; }

        public ManiaSplendorBombs(int firstMs, int everyMs, int flightMs, double radius, int damage, int effectMs)
        {
            this.firstMs = firstMs;
            this.everyMs = everyMs;
            this.flightMs = flightMs;
            this.radius = (float)radius;
            this.damage = damage;
            this.effectMs = effectMs;
        }

        public IEnumerable<int> ProjectileIds { get { yield return 56; } }

        public static void Spot(int burst, int i, out double dx, out double dy)
        {
            double x = Spots[2 * i], y = Spots[2 * i + 1];
            switch (burst % 4)
            {
                case 1: dx = -x; dy = -y; break;
                case 2: dx = y; dy = x; break;
                case 3: dx = -y; dy = -x; break;
                default: dx = x; dy = y; break;
            }
        }

        public static int SpotCount { get { return Spots.Length / 2; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new BombState { Cool = Cooldown.OnEntry(firstMs, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as BombState;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, everyMs, time);
            var w = host.Owner;
            if (w == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            int burst = s.Burst++;
            ushort rock;
            w.Manager.GameData.IdToObjectType.TryGetValue(Rocks[burst % 4], out rock);
            float cx, cy;
            ManiaRoom.Centre(w, out cx, out cy);
            var from = new Position { X = host.X, Y = host.Y };
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(56);
            if (desc != null) SanctuaryShots.Fire(host, desc, Math.PI / 2, 1, 0, time);
            for (int i = 0; i < SpotCount; i++)
            {
                double dx, dy;
                Spot(burst, i, out dx, out dy);
                double x = from.X + dx, y = from.Y + dy, r = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (r > BringIn) continue;
                if (r > Keep)
                {
                    x += (cx - x) / r;
                    y += (cy - y) / r;
                }
                var at = new Position { X = (float)x, Y = (float)y };
                w.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.BeachBall,
                    Color = new ARGB(rock),
                    TargetId = host.Id,
                    PosA = at,
                    PosB = from,
                    Duration = flightMs / 1000f
                }, null);
                w.Timers.Add(new WorldTimer(flightMs - 1, (world, t) =>
                {
                    if (world == null || world.Players == null) return;
                    SanctuaryBlast.Burst(world, at, radius, damage, ConditionEffectIndex.Sick, effectMs, host);
                }));
            }
        }
    }

    internal class ManiaMeteorPattern : Behavior
    {
        private const int First = 1800, Every = 800;
        private const double Floor = 18.15;
        private static readonly double[][] Waves = { new[] { 4.0, 14, 0 }, new[] { 7.0, 17, 22.5 }, new[] { 10.0, 20, 45 }, new[] { 7.0, 14, 67.5 } };
        private readonly string meteor;

        private class RainState { public int Cool; public int Wave; }

        public ManiaMeteorPattern(string meteor) { this.meteor = meteor; }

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
            ManiaRoom.Centre(w, out cx, out cy);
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

    internal class ManiaHolyBeamRain : Behavior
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

        public ManiaHolyBeamRain(int restartMs = -1, bool walls = false, params string[] heldIn)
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
                    ManiaRoom.Centre(w, out cx, out cy);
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
            ManiaRoom.Centre(w, out cx, out cy);
            float x0 = (float)Math.Floor(cx) + 0.5f, y0 = (float)Math.Floor(cy) + 0.5f;
            var marks = Columns[index];
            for (int i = 0; i < marks.Length; i += 2)
                SanctuaryBeams.Strike(w, x0 + marks[i], y0 + marks[i + 1], host);
        }
    }

    internal class ManiaFadeTeleport : Behavior
    {
        private readonly int fadeAt;
        private readonly bool toCentre;

        private class FadeState { public int Ms = -1; public float X0, Y0, X1, Y1; }

        public ManiaFadeTeleport(int fadeAt, bool toCentre = false)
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
            ManiaRoom.Centre(w, out cx, out cy);
            if (toCentre) { s.X1 = cx; s.Y1 = cy; return; }
            var p = ManiaRoom.PlayersIn(w).OrderBy(q => q.Dist(host)).FirstOrDefault();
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

    internal class ManiaRoomCondition : Behavior
    {
        private readonly ConditionEffectIndex effect;
        private readonly int ms;

        public ManiaRoomCondition(ConditionEffectIndex effect, int ms)
        {
            this.effect = effect;
            this.ms = ms;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            foreach (var p in ManiaRoom.PlayersIn(host.Owner).ToList())
                p.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = ms });
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ManiaRoomOverlay : Behavior
    {
        private readonly int delayMs, durationMs, percent;
        private readonly uint rgb;

        public ManiaRoomOverlay(int delayMs, int durationMs, uint rgb, int percent)
        {
            this.delayMs = delayMs;
            this.durationMs = durationMs;
            this.rgb = rgb & 0xffffff;
            this.percent = percent;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            if (w == null) return;
            var pkt = new ShowEffectPacket
            {
                EffectType = EffectType.Overlay,
                Color = new ARGB(((uint)percent << 24) | rgb),
                Duration = durationMs / 1000f
            };
            w.Timers.Add(new WorldTimer(delayMs, (world, t) =>
            {
                if (world.Players == null || host.Owner != world) return;
                foreach (var p in ManiaRoom.PlayersIn(world).ToList())
                    p.Client.SendPacket(pkt);
            }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ManiaPanicCycle : Behavior
    {
        private const int CycleMs = 3000, DashAtMs = 2400, DashMs = 800;
        private const double DashTilesPerSec = 10;
        private static readonly int[] NormalAt = { 0, 800, 1600 }, ExaltedAt = { 0, 400, 800, 1200, 1600, 2000 };
        private static readonly bool[] NormalDiag = { false, true, false }, ExaltedDiag = { false, false, true, true, false, false };

        private readonly string child;
        private readonly int firstMs;
        private readonly int[] at;
        private readonly bool[] diagonal;

        private class PanicState { public int T, DashLeft; public double Dx, Dy; }

        public ManiaPanicCycle(string child, bool exalted, int firstMs)
        {
            this.child = child;
            this.firstMs = firstMs;
            at = exalted ? ExaltedAt : NormalAt;
            diagonal = exalted ? ExaltedDiag : NormalDiag;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new PanicState { T = -firstMs };
        }

        private static bool Crossed(int from, int to, int offset)
        {
            if (to < 0) return false;
            from = Math.Max(from, -1);
            return Math.Floor((double)(to - offset) / CycleMs) > Math.Floor((double)(from - offset) / CycleMs) && to >= offset;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as PanicState;
            if (s == null || host.Owner == null) return;
            int from = s.T;
            s.T += time.thisTickTimes;
            if (Crossed(from, s.T, DashAtMs))
            {
                var players = ManiaRoom.PlayersIn(host.Owner).ToList();
                var p = players.Count > 0 ? players[Random.Next(players.Count)] : null;
                double dx = p == null ? 0 : p.X - host.X, dy = p == null ? 0 : p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > 0.01) { s.Dx = dx / d; s.Dy = dy / d; s.DashLeft = DashMs; }
            }
            if (s.DashLeft > 0 && !host.HasConditionEffect(ConditionEffects.Paralyzed))
            {
                double step = DashTilesPerSec * time.thisTickTimes / 1000.0;
                s.DashLeft -= time.thisTickTimes;
                if (host.ValidateAndMove(host.X + (float)(s.Dx * step), host.Y + (float)(s.Dy * step))) host.UpdateCount++;
                else s.DashLeft = 0;
            }
            if (host.HasConditionEffect(ConditionEffects.Stunned)) return;
            for (int i = 0; i < at.Length; i++)
                if (Crossed(from, s.T, at[i]))
                    for (int k = 0; k < 4; k++)
                    {
                        var e = Entity.Resolve(host.Manager, child);
                        ArtifactBurst.Heading.Add(e, (diagonal[i] ? 45.0 : 0.0) + 90 * k);
                        e.Move(host.X, host.Y);
                        host.Owner.EnterWorld(e);
                    }
        }
    }

    internal class ManiaPlanetOrbit : Behavior
    {
        private readonly double radius, speed;

        public ManiaPlanetOrbit(double radius, double speed)
        {
            this.radius = radius;
            this.speed = speed;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            float rx, ry;
            ManiaRoom.Centre(host.Owner, out rx, out ry);
            double cx = rx, cy = ry, dt = time.thisTickTimes / 1000.0, step = speed * dt;
            double angle = System.Math.Atan2(host.Y - cy, host.X - cx) - step / radius;
            double dx = cx + radius * System.Math.Cos(angle) - host.X, dy = cy + radius * System.Math.Sin(angle) - host.Y;
            double d = System.Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-6) return;
            if (d > step) { dx *= step / d; dy *= step / d; }
            host.Move((float)(host.X + dx), (float)(host.Y + dy));
            host.UpdateCount++;
        }
    }

    internal class ManiaMeltCharge : Behavior, IShootsProjectiles
    {
        private const int First = 2200, LungeMs = 1000, BlastEvery = 400;
        private const double LungeSpeed = 11;
        private readonly int ringId, rings, smallCount, blastDamage, blastMs;
        private readonly int lungeAt, lungeFrom, cycle;
        private readonly double smallMiddle;
        private readonly int[] marks;

        private class MeltState { public int Clock; public double Heading; public int Done; }

        public ManiaMeltCharge(int ringId, int rings, int ringGapMs, int smallCount, int blastDamage, int blastMs)
        {
            this.ringId = ringId;
            this.rings = rings;
            this.smallCount = smallCount;
            this.blastDamage = blastDamage;
            this.blastMs = blastMs;
            lungeAt = (rings - 1) * ringGapMs + 600;
            lungeFrom = lungeAt + 150;
            cycle = lungeAt + 1400;
            marks = new int[rings + 3];
            for (int i = 0; i < rings; i++) marks[i] = i * ringGapMs;
            for (int i = 0; i < 3; i++) marks[rings + i] = lungeAt + i * BlastEvery;
            smallMiddle = smallCount > 0 ? (270 + 180.0 * (smallCount - 1) / smallCount) * Math.PI / 180 : 0;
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
            if (s.Clock < 0) return;
            if (s.Clock >= cycle) { s.Clock -= cycle; s.Done = 0; }
            bool stunned = host.HasConditionEffect(ConditionEffects.Stunned) || host.HasConditionEffect(ConditionEffects.Paralyzed);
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
                if (smallCount > 0 && desc != null)
                    SanctuaryShots.Fire(host, desc, smallMiddle, smallCount, 2 * Math.PI / smallCount, time);
            }
            if (!stunned && s.Clock >= lungeFrom && s.Clock < lungeFrom + LungeMs)
            {
                float dist = (float)(LungeSpeed * time.thisTickTimes / 1000.0);
                host.ValidateAndMove(host.X + (float)(Math.Cos(s.Heading) * dist), host.Y + (float)(Math.Sin(s.Heading) * dist));
                host.UpdateCount++;
            }
        }
    }

    internal class FormOrder : Behavior
    {
        private readonly ushort children;
        private readonly double range;
        private readonly string targetStateName;
        private State targetState;

        public FormOrder(double range, string children, string targetState)
        {
            this.range = range;
            this.children = BehaviorDb.InitGameData.IdToObjectType[children];
            targetStateName = targetState;
        }

        internal static State FindState(State state, string name)
        {
            if (state == null) return null;
            if (state.Name == name) return state;
            foreach (State i in state.States)
            {
                State ret = FindState(i, name);
                if (ret != null) return ret;
            }
            return null;
        }

        internal static State StateOf(RealmManager manager, ushort type, string name)
        {
            var form = OryxmaniaForms.For(type);
            if (form != null) return FindState(form, name);
            Tuple<State, Loot> def;
            return manager.Behaviors.Definitions.TryGetValue(type, out def) ? FindState(def.Item1, name) : null;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (targetState == null) targetState = StateOf(host.Manager, children, targetStateName);
            if (targetState == null) return;
            foreach (Entity i in host.GetNearestEntities(range, children))
                if (!i.CurrentState.Is(targetState) && Obeys(i, host))
                {
                    i.ExitState(time);
                    i.SwitchTo(targetState);
                }
        }

        private bool Obeys(Entity child, Entity host)
        {
            double mine = child.DistSqr(host);
            foreach (Entity other in child.GetNearestEntities(range, host.ObjectType))
                if (other != host && other != child && BehaviorMath.Outranks(child.DistSqr(other), other.Id, mine, host.Id))
                    return false;
            return true;
        }
    }

    internal class ManiaMessengerRearm : Behavior
    {
        private static readonly string[] Messengers = { "O3 Protector 1", "O3 Protector 2", "O3 Protector 3" };
        private readonly string up, down;

        public ManiaMessengerRearm(string up, string down)
        {
            this.up = up;
            this.down = down;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            foreach (var e in host.Owner.Enemies.Values.Where(e => e.ObjectDesc != null && Messengers.Contains(e.ObjectDesc.ObjectId)).ToList())
            {
                var target = FormOrder.StateOf(host.Manager, e.ObjectType, e.HasConditionEffect(ConditionEffects.Invincible) ? down : up);
                if (target == null || e.CurrentState.Is(target)) continue;
                e.ExitState(time);
                e.SwitchTo(target);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ManiaHealthScale : Behavior
    {
        private readonly int percent, sharePct, pastPlayers;
        private readonly bool halfUp;

        public ManiaHealthScale(int percent, int sharePct, int pastPlayers, bool halfUp)
        {
            this.percent = percent;
            this.sharePct = sharePct;
            this.pastPlayers = pastPlayers;
            this.halfUp = halfUp;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int players = Math.Max(1, host.Owner.Players.Count);
            if (state != null && (int)state == players) return;
            state = players;
            long baseHp = (long)enemy.ObjectDesc.MaxHP * percent / 100;
            long extra = baseHp * sharePct * Math.Max(0, players - pastPlayers);
            int max = (int)(baseHp + (halfUp ? (extra + 50) / 100 : extra / 100));
            if (max == enemy.MaxHP || enemy.MaxHP <= 0) return;
            enemy.HP = (int)Math.Max(1, (long)enemy.HP * max / enemy.MaxHP);
            enemy.MaxHP = max;
            enemy.UpdateCount++;
        }
    }

    internal class ManiaEvent : Behavior
    {
        private readonly string name;

        public ManiaEvent(string name)
        {
            this.name = name;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as OryxmaniaSanctuary;
            if (w != null) w.OnFightEvent(name, host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class OriginalLoot : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var enemy = e.Host as Enemy;
                Tuple<State, Loot> def;
                if (enemy != null && e.Host.Manager.Behaviors.Definitions.TryGetValue(e.Host.ObjectType, out def) && def.Item2 != null)
                    def.Item2.Handle(enemy, e.Time);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
