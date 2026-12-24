using System;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class KswTurret : Behavior
    {
        private readonly int periodMs, fireMs;
        private readonly bool pairs;

        public KswTurret(int periodMs, int fireMs, bool pairs = false)
        {
            this.periodMs = periodMs;
            this.fireMs = fireMs;
            this.pairs = pairs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as KogboldSteamworks;
            var aim = w != null ? w.AimOf(host) : null;
            if (aim == null) return;
            double t = w.Clock - aim.Phase;
            long slot = (long)Math.Floor(t / 200);
            if (state != null && (long)state == slot) return;
            state = slot;
            if (((t % periodMs) + periodMs) % periodMs >= fireMs) return;
            if (!pairs || slot % 2 == 0)
            {
                LibraryShots.Fire(host, 0, host.X, host.Y, aim.Angle, time);
                return;
            }
            double rad = aim.Angle * Math.PI / 180, ox = -Math.Sin(rad) * 0.5, oy = Math.Cos(rad) * 0.5;
            LibraryShots.Fire(host, 0, host.X + ox, host.Y + oy, aim.Angle, time);
            LibraryShots.Fire(host, 0, host.X - ox, host.Y - oy, aim.Angle, time);
        }
    }

    internal class KswBoomerangTurret : Behavior
    {
        internal const int PeriodMs = 3020;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as KogboldSteamworks;
            var aim = w != null ? w.AimOf(host) : null;
            if (aim == null) return;
            long slot = (long)Math.Floor((w.Clock - aim.Phase) / PeriodMs);
            if (state == null) { state = slot; return; }
            if ((long)state == slot) return;
            state = slot;
            LibraryShots.Fire(host, 0, host.X, host.Y, aim.Angle, time);
        }
    }

    internal class KswCrusher : Behavior
    {
        internal const int PeriodMs = 3000, RiseMs = 1000;

        private sealed class Beat { public long Slam = -1; public bool Risen; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as KogboldSteamworks;
            var aim = w != null ? w.AimOf(host) : null;
            if (aim == null) return;
            double into = w.Clock - aim.Phase;
            long slam = (long)Math.Floor(into / PeriodMs);
            var b = state as Beat;
            if (b == null)
            {
                state = new Beat { Slam = slam, Risen = true };
                host.SetPresentationStyle("SetAlt1", time);
                return;
            }
            if (b.Slam != slam)
            {
                b.Slam = slam;
                b.Risen = false;
                host.SetPresentationStyle("SetAlt0", time);
                IceSculptorFire.Blast(w, host, host.ObjectType, host.X, host.Y, 2.0f, 100, 0x808080);
                return;
            }
            if (b.Risen || into - slam * (double)PeriodMs < RiseMs) return;
            b.Risen = true;
            host.SetPresentationStyle("SetAlt1", time);
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.CircleTelegraph, TargetId = host.Id, PosA = new Position { X = 1.8f, Y = 1.0f }
            }, null);
        }
    }

    internal class KswBurst : Behavior
    {
        private readonly int id, count;
        private readonly double gap;

        public KswBurst(int id, int count, double gap)
        {
            this.id = id;
            this.count = count;
            this.gap = gap;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null || host.Owner == null) return;
            state = true;
            LibraryShots.Fire(host, id, host.X, host.Y, 0, time, count, gap);
        }
    }

    internal class KswStemwalkerBurst : Behavior
    {
        private sealed class Burst { public double Clock = -1, Aim; public long Slot = -1, Beat = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var b = state as Burst ?? new Burst();
            state = b;
            var p = host.GetNearestEntity(12, null) as Player;
            if (b.Clock < 0)
            {
                if (p == null) return;
                b.Clock = 0;
                b.Slot = -1;
                b.Aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
                var w = host.Owner as KogboldSteamworks;
                if (Random.NextDouble() < (w != null ? w.LungeChance : KswStemwalkerLunge.Chance)) KswStemwalkerLunge.Begin(host, p);
            }
            b.Clock += time.thisTickTimes;
            if (b.Clock >= 6100) { b.Clock = -1; return; }
            if (b.Clock > 3000)
            {
                long beat = (long)((b.Clock - 3000) / 400);
                if (beat != b.Beat && b.Clock <= 5800)
                {
                    b.Beat = beat;
                    SanctuaryBlast.Burst(host.Owner, new Position { X = host.X, Y = host.Y }, 2, 120, ConditionEffectIndex.Nothing, 0, host);
                }
                return;
            }
            b.Beat = -1;
            if (b.Clock < KswStemwalkerLunge.Ms || b.Clock > 2800) return;
            long slot = (long)((b.Clock - KswStemwalkerLunge.Ms) / 200);
            if (slot == b.Slot) return;
            if (b.Slot < 0 && p != null) b.Aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            b.Slot = slot;
            LibraryShots.Fire(host, 0, host.X, host.Y, b.Aim + 25, time, 1, 0);
            LibraryShots.Fire(host, 1, host.X, host.Y, b.Aim - 25, time, 1, 0);
            if (slot % 2 == 0) LibraryShots.Fire(host, 4, host.X, host.Y, b.Aim + 180, time, 6, 30);
        }
    }

    internal class KswStemwalkerLunge : CycleBehavior
    {
        internal const double Chance = 0.45, Speed = 10.5, StopAt = 2.5;
        internal const int Ms = 400;
        private const string Key = "KswLunge";

        private sealed class Lunge { public double Dx, Dy, Left, X0, Y0, From, TX0, TY0; public bool Blocked; public Entity Target; }

        internal static void Begin(Entity host, Entity target)
        {
            double dx = target.X - host.X, dy = target.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= StopAt)
            {
                Note(host, d.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ":skip");
                return;
            }
            host.StateStorage[Key] = new Lunge { Dx = dx / d, Dy = dy / d, Left = Ms, X0 = host.X, Y0 = host.Y, From = d, TX0 = target.X, TY0 = target.Y, Target = target };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            if (!host.StateStorage.TryGetValue(Key, out object o) || !(o is Lunge l)) return;
            if (l.Left <= 0 || host.HasConditionEffect(ConditionEffects.Paralyzed))
            {
                End(host, l);
                return;
            }
            double step = Speed * (host.HasConditionEffect(ConditionEffects.Slowed) ? 0.5 : 1) * Math.Min(time.thisTickTimes, l.Left) / 1000.0;
            l.Left -= time.thisTickTimes;
            double tx = l.Target.X - host.X, ty = l.Target.Y - host.Y;
            step = Math.Min(step, tx * l.Dx + ty * l.Dy - StopAt);
            if (l.Target.Owner != host.Owner || step <= 0)
            {
                End(host, l);
                return;
            }
            float gx = host.X + (float)(l.Dx * step), gy = host.Y + (float)(l.Dy * step);
            if (!host.ValidateAndMove(gx, gy) || Math.Abs(host.X - gx) > 0.001f || Math.Abs(host.Y - gy) > 0.001f) l.Blocked = true;
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }

        private static void End(Entity host, Lunge l)
        {
            host.StateStorage.Remove(Key);
            var c = System.Globalization.CultureInfo.InvariantCulture;
            Note(host, l.From.ToString("0.0", c) + ":" + Math.Sqrt((host.X - l.X0) * (host.X - l.X0) + (host.Y - l.Y0) * (host.Y - l.Y0)).ToString("0.0", c) + ":" + (Ms - Math.Max(0, l.Left)).ToString("0", c) + (l.Blocked ? ":blocked" : "")
                + (Math.Abs(l.Target.X - l.TX0) + Math.Abs(l.Target.Y - l.TY0) > 1 ? ":moved" : ""));
        }

        private static void Note(Entity host, string what)
        {
        }

        internal static bool Lunging(Entity host) { return host.StateStorage.ContainsKey(Key); }

        internal sealed class Unless : Behavior
        {
            private readonly Behavior child;

            public Unless(Behavior child) { this.child = child; }

            protected internal override void Resolve(State parent) { child.Resolve(parent); }

            protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { child.OnStateEntry(host, time); }

            protected override void OnStateExit(Entity host, RealmTime time, ref object state) { child.OnStateExit(host, time); }

            protected override void TickCore(Entity host, RealmTime time, ref object state)
            {
                if (!Lunging(host)) child.Tick(host, time);
            }
        }
    }

    internal class KswSerpentChain : Behavior
    {
        internal const string LeaderKey = "KswLeader";
        internal const double Spacing = 1.2;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null || host.Owner == null) return;
            state = true;
            var segments = new System.Collections.Generic.List<Entity>();
            host.StateStorage[KswSerpentHead.SegmentsKey] = segments;
            for (int i = 0; i < 6; i++)
            {
                var e = Entity.Resolve(host.Manager, i < 5 ? "KSW Steam Serpent Body 1" : "KSW Steam Serpent Tail");
                if (e == null) return;
                e.Move(host.X, host.Y);
                ChainLink.Join(host, e, LeaderKey);
                host.Owner.EnterWorld(e);
                segments.Add(e);
            }
        }
    }

    internal class KswSerpentSegment : Behavior
    {
        private readonly bool tail;
        private readonly int everyMs;

        public KswSerpentSegment(bool tail, int everyMs)
        {
            this.tail = tail;
            this.everyMs = everyMs;
        }

        internal const double CatchUp = 2.5;

        internal const double MinGap = 0.2, Close = 4.0;

        private sealed class Seg { public readonly ChainLink Link = new ChainLink(); public int Cool = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Seg ?? new Seg();
            state = s;
            var ahead = ChainLink.Ahead(host, KswSerpentChain.LeaderKey);
            if (ahead != null)
            {
                s.Link.Keep(host, ahead, KswSerpentChain.Spacing, CatchUp, time);
                double dx = ahead.X - host.X, dy = ahead.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d > MinGap + 0.01)
                {
                    double step = Math.Min(d - MinGap, Close * time.thisTickTimes / 1000.0);
                    host.ValidateAndMove(host.X + (float)(dx / d * step), host.Y + (float)(dy / d * step));
                    host.UpdateCount++;
                }
            }
            if (s.Cool < 0) s.Cool = Random.Next(everyMs);
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            s.Cool = everyMs;
            if (host.GetNearestEntity(30, null) == null) return;
            double middle = tail ? Random.Next(12) * 30 : s.Link.Heading + 90;
            LibraryShots.Fire(host, 0, host.X, host.Y, middle, time, 2, 180);
        }
    }

    internal class KswRoomHealth : Behavior
    {
        internal const double Share = 0.33;
        internal const int FromPlayers = 8;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int players = Math.Max(1, host.Owner.Players.Count);
            if (state != null && (int)state == players) return;
            state = players;
            HeroicHealthScale.Scale(enemy, Share, Math.Max(1, players - (FromPlayers - 1)));
        }
    }

    internal class KswBattlesmith : Behavior
    {
        internal const int RingsFromMs = 800, RingEveryMs = 1610, GuardMs = 1000;
        internal const double RingsAt = 0.33, AimRange = 6;
        private static readonly int[][] Diagonals = { new[] { 3, 158 }, new[] { 3, 202 }, new[] { 4, 149 }, new[] { 4, 211 }, new[] { 5, 141 }, new[] { 5, 219 }, new[] { 6, 225 } };
        private static readonly int[][] Axes = { new[] { 7, 203 }, new[] { 7, 247 }, new[] { 8, 194 }, new[] { 8, 256 }, new[] { 9, 186 }, new[] { 9, 264 }, new[] { 10, 270 } };

        private sealed class Run { public int Aimed1, Aimed0 = 200, Ringing = -1, NextRing = RingsFromMs, Ring; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Run ?? new Run();
            state = r;
            var enemy = host as Enemy;
            if (r.Ringing < 0 && enemy != null && enemy.MaxHP > 0 && (double)enemy.HP / enemy.MaxHP <= RingsAt)
            {
                r.Ringing = 0;
                KogboldSteamworks.Hold(host, ConditionEffectIndex.Invulnerable, true);
            }
            int dt = time.thisTickTimes;
            if (r.Ringing >= 0)
            {
                int was = r.Ringing;
                r.Ringing += dt;
                if (was < GuardMs && r.Ringing >= GuardMs) KogboldSteamworks.Hold(host, ConditionEffectIndex.Invulnerable, false);
                while (r.Ringing >= r.NextRing)
                {
                    foreach (var v in r.Ring++ % 2 == 1 ? Axes : Diagonals) LibraryShots.Fire(host, v[0], host.X, host.Y, v[1], time, 4, 90);
                    r.NextRing += RingEveryMs;
                }
                return;
            }
            var p = host.GetNearestEntity(AimRange, null);
            r.Aimed1 -= dt;
            r.Aimed0 -= dt;
            double aim = p == null ? 0 : Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            if (r.Aimed1 <= 0)
            {
                r.Aimed1 += 400;
                if (p != null) LibraryShots.Fire(host, 1, host.X, host.Y, aim, time, 1, 0, true);
            }
            if (r.Aimed0 <= 0)
            {
                r.Aimed0 += 600;
                if (p != null) LibraryShots.Fire(host, 0, host.X, host.Y, aim, time, 2, 15, true);
            }
            if (r.Aimed1 < 0) r.Aimed1 = 0;
            if (r.Aimed0 < 0) r.Aimed0 = 0;
        }
    }

    internal class KswWorker : Behavior
    {
        internal const int SprayEveryMs = 400, ShootMs = 4800;
        internal const double LineShare = 0.10, Range = 10;

        private sealed class Run { public int Spray = -1, Left = -1, Shoot; public bool Lined, Started; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Run ?? new Run();
            state = r;
            var p = host.GetNearestEntity(Range, null) as Player;
            if (p == null) return;
            double aim = Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI;
            var enemy = host as Enemy;
            if (!r.Lined && enemy != null && enemy.MaxHP > 0 && enemy.HP < LineShare * enemy.MaxHP)
            {
                r.Lined = true;
                KogboldSteamworks.Hold(host, ConditionEffectIndex.Armored, true);
                KogboldSteamworks.Hold(host, ConditionEffectIndex.Speedy, true);
                for (int id = 1; id <= 7; id++) LibraryShots.Fire(host, id, host.X, host.Y, aim, time, 1, 0, true);
            }
            int dt = time.thisTickTimes;
            if (!r.Started)
            {
                r.Started = true;
                r.Left = 1 + Random.Next(9);
                r.Spray = 0;
                KogboldSteamworks.Hold(host, ConditionEffectIndex.Dazed, true);
            }
            if (r.Left > 0)
            {
                r.Spray -= dt;
                while (r.Spray <= 0 && r.Left > 0)
                {
                    r.Spray += SprayEveryMs;
                    r.Left--;
                    for (int id = 9; id <= 12; id++) LibraryShots.Fire(host, id, host.X, host.Y, Random.NextDouble() * 360, time);
                }
                if (r.Left == 0)
                {
                    KogboldSteamworks.Hold(host, ConditionEffectIndex.Dazed, false);
                    r.Shoot = 0;
                }
                return;
            }
            int was = r.Shoot;
            r.Shoot += dt;
            if (was / 200 != r.Shoot / 200 || was == 0) LibraryShots.Fire(host, 0, host.X, host.Y, aim, time, 1, 0, true);
            if (r.Shoot >= ShootMs)
            {
                r.Left = 1 + Random.Next(9);
                r.Spray = 0;
                KogboldSteamworks.Hold(host, ConditionEffectIndex.Dazed, true);
            }
        }
    }

    internal class KswMachine : Behavior
    {
        internal const int PhaseMs = 12300;
        internal const string Intro = "I will not let you reach the core!";
        internal static readonly string[] Lines = { "You think you can keep up with me?", "I'll run you down!", "Evasive Manuevers!", "Bot Barrage!", "Spray and Pray!" };
        internal const int IntroMs = 1210, WakeMs = 6440;
        internal const int LineGuardMs = 200, MarkGuardMs = 4000;
        private static readonly double[] HealthMarks = { 0.8, 0.6, 0.4, 0.2 };
        internal const int ArmorMs = 600, FirstMissileMs = 400;
        private static readonly int[] StartMs = { 1400, 800, 600, 600, 800 };
        private const double SpotRadius = 10, ChaseRadius = 11;
        private const int CornerMs = 600;
        internal const int SprayMs = 4400;
        private static readonly int[][] SprayPairs = { new[] { 180, 270 }, new[] { 90, 270 }, new[] { 0, 180 } };

        private sealed class Run
        {
            public bool Awake, IntroSaid;
            public double Entered = -1, GuardUntil = double.MaxValue;
            public int Marks;
            public int Mode;
            public double Clock, Corner, Radius;
            public long Slot = -1;
            public int Volley, Missiles;
            public double NextMissile, NextRing;
            public int[] Spots;
            public int Spot;
            public double Stood = -1;
        }

        private static int Pick(KogboldSteamworks w, int now)
        {
            if (w.MachinePhases.Count > 0) return w.MachinePhases.Dequeue();
            if (now < 0) return Random.Next(Lines.Length);
            int next = Random.Next(Lines.Length - 1);
            return next >= now ? next + 1 : next;
        }

        private static void Begin(Run r, int mode)
        {
            r.Mode = mode;
            r.Slot = -1;
            r.Missiles = 0;
            r.NextMissile = r.NextRing = FirstMissileMs;
            r.Stood = -1;
            r.Volley = 0;
            r.Corner = Random.Next(4) == 0 ? 180 : 270;
            r.Radius = Random.Next(4) == 0 ? 6.8 : 3.6;
            r.Spots = SprayPairs[Random.Next(SprayPairs.Length)];
            r.Spot = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as KogboldSteamworks;
            if (w == null) return;
            var r = state as Run ?? new Run();
            state = r;
            var p = host.GetNearestEntity(30, null) as Player;
            if (!r.Awake)
            {
                KogboldSteamworks.Hold(host, ConditionEffectIndex.Invulnerable, true);
                if (r.Entered < 0 && w.Players.Values.Any(q => q.Owner == w && q.X >= w.RoomLeft && q.X <= w.RoomRight &&
                    q.Y >= w.RoomTop && q.Y <= w.RoomBottom))
                    r.Entered = w.Clock;
                if (r.Entered < 0) return;
                if (!r.IntroSaid && w.Clock >= r.Entered + IntroMs)
                {
                    r.IntroSaid = true;
                    w.Say(host, Intro);
                }
                if (w.Clock < r.Entered + WakeMs) return;
                r.Awake = true;
                r.GuardUntil = w.Clock + LineGuardMs;
                Begin(r, Pick(w, -1));
                w.Say(host, Lines[r.Mode]);
            }
            int dt = time.thisTickTimes;
            r.Clock += dt;
            if (r.Clock >= PhaseMs)
            {
                r.Clock -= PhaseMs;
                Begin(r, Pick(w, r.Mode));
                r.GuardUntil = w.Clock + LineGuardMs;
                w.Say(host, Lines[r.Mode]);
            }
            var enemy = host as Enemy;
            if (enemy != null && r.Marks < HealthMarks.Length && enemy.HP < HealthMarks[r.Marks] * enemy.MaxHP)
            {
                while (r.Marks < HealthMarks.Length && enemy.HP < HealthMarks[r.Marks] * enemy.MaxHP) r.Marks++;
                r.GuardUntil = w.Clock + MarkGuardMs;
            }
            KogboldSteamworks.Hold(host, ConditionEffectIndex.Invulnerable, w.Clock < r.GuardUntil);
            KogboldSteamworks.Hold(host, ConditionEffectIndex.Armored, r.Mode == 3 && r.Clock >= ArmorMs);
            int mode = r.Mode;
            float cx = w.MiddleX, cy = w.MiddleY;
            float hx = host.X, hy = host.Y;
            double aim = p != null ? Math.Atan2(p.Y - hy, p.X - hx) * 180 / Math.PI : 0, inward = Math.Atan2(cy - hy, cx - hx) * 180 / Math.PI;
            long slot = (long)(r.Clock / 200);
            bool beat = slot != r.Slot;
            r.Slot = slot;
            if (r.Clock >= StartMs[mode] && (mode == 2 || mode == 3))
            {
                double radius = mode == 2 ? 9 : r.Radius, speed = mode == 2 ? -6.4 : 5.3;
                double at = Math.Atan2(host.Y - cy, host.X - cx) + speed * dt / 1000 / radius;
                MoveToward(host, cx + radius * Math.Cos(at), cy + radius * Math.Sin(at), Math.Abs(speed) * dt / 1000);
            }
            switch (mode)
            {
                case 0:
                {
                    if (r.Clock < StartMs[mode]) break;
                    if (r.Stood >= 0)
                    {
                        if (r.Clock - r.Stood < CornerMs) break;
                        r.Stood = -1;
                        r.Corner += 135;
                    }
                    double tx = cx + SpotRadius * Math.Cos(r.Corner * Math.PI / 180), ty = cy + SpotRadius * Math.Sin(r.Corner * Math.PI / 180);
                    double heading = Math.Atan2(ty - hy, tx - hx) * 180 / Math.PI;
                    if (MoveToward(host, tx, ty, 7.0 * dt / 1000)) r.Stood = r.Clock;
                    if (!beat) break;
                    LibraryShots.Fire(host, 0, host.X, host.Y, heading + 90, time, 2, 180);
                    if (slot % 2 == 0)
                    {
                        LibraryShots.Fire(host, 5, host.X, host.Y, heading + 90, time, 2, 30);
                        LibraryShots.Fire(host, 5, host.X, host.Y, heading - 90, time, 2, 30);
                    }
                    w.Add("KSW Mini Flame", host.X, host.Y);
                    break;
                }
                case 1:
                {
                    if (r.Clock < StartMs[mode] || p == null) break;
                    double px = p.X - cx, py = p.Y - cy, far = Math.Sqrt(px * px + py * py), held = far > ChaseRadius ? ChaseRadius / far : 1;
                    MoveToward(host, cx + px * held, cy + py * held, 6.0 * dt / 1000);
                    if (!beat) break;
                    if (slot % 2 == 0)
                    {
                        double ox = -Math.Sin(aim * Math.PI / 180) / 2, oy = Math.Cos(aim * Math.PI / 180) / 2;
                        LibraryShots.Fire(host, 3, hx + ox, hy + oy, aim, time, 1, 0);
                        LibraryShots.Fire(host, 3, hx - ox, hy - oy, aim, time, 1, 0);
                    }
                    if (slot >= 6 && slot % 5 == 1)
                    {
                        LibraryShots.Fire(host, 4, host.X, host.Y, aim + 90, time, 5, 20);
                        LibraryShots.Fire(host, 4, host.X, host.Y, aim - 90, time, 5, 20);
                    }
                    break;
                }
                case 2:
                {
                    if (!beat || slot < 5 || slot % 5 != 0) break;
                    bool odd = r.Volley++ % 2 == 1;
                    LibraryShots.Fire(host, 1, host.X, host.Y, inward, time, odd ? 6 : 7, 45);
                    LibraryShots.Fire(host, 7, host.X, host.Y, inward, time, odd ? 5 : 6, 23);
                    break;
                }
                case 3:
                {
                    if (r.Clock >= r.NextRing)
                    {
                        bool odd = r.Volley++ % 2 == 1;
                        LibraryShots.Fire(host, 8, host.X, host.Y, (odd ? -30 : -60) + 157.5, time, 8, 45);
                        r.NextRing += odd ? 610 : 1210;
                    }
                    if (r.Clock >= r.NextMissile)
                    {
                        double off = r.Missiles == 0 ? 0 : 1.05, a = Random.NextDouble() * Math.PI * 2;
                        w.Add("KSW Mini Missile", host.X + (float)(off * Math.Cos(a)), host.Y + (float)(off * Math.Sin(a)));
                        r.NextMissile += r.Missiles++ % 2 == 0 ? 1000 : 800;
                    }
                    break;
                }
                default:
                {
                    if (r.Clock < StartMs[mode]) break;
                    if (r.Stood < 0)
                    {
                        double to = r.Spots[r.Spot] * Math.PI / 180;
                        if (MoveToward(host, cx + SpotRadius * Math.Cos(to), cy + SpotRadius * Math.Sin(to), 8.0 * dt / 1000)) { r.Stood = r.Clock; r.Volley = 0; }
                        break;
                    }
                    double into = r.Clock - r.Stood;
                    if (into >= SprayMs && r.Spot == 0) { r.Stood = -1; r.Spot = 1; break; }
                    if (!beat) break;
                    double d2 = Swing(into, 0, 86, 72), d6 = Swing(into, 8, 94, 86);
                    if (r.Volley++ % 3 == 0) LibraryShots.Fire(host, 0, host.X, host.Y, inward + 180, time, 5, 36);
                    LibraryShots.Fire(host, 2, host.X, host.Y, inward + d2, time, 1, 0);
                    LibraryShots.Fire(host, 2, host.X, host.Y, inward - d2, time, 1, 0);
                    if (slot % 2 == 0)
                    {
                        LibraryShots.Fire(host, 6, host.X, host.Y, inward + d6, time, 1, 0);
                        LibraryShots.Fire(host, 6, host.X, host.Y, inward - d6, time, 1, 0);
                    }
                    break;
                }
            }
        }

        private static double Swing(double ms, double lo, double hi, double pace)
        {
            double span = hi - lo, at = ms / 1000 * pace % (2 * span);
            return at < span ? hi - at : lo + (at - span);
        }

        private static bool MoveToward(Entity host, double x, double y, double step)
        {
            double ddx = x - host.X, ddy = y - host.Y, d = Math.Sqrt(ddx * ddx + ddy * ddy);
            bool there = d <= step;
            if (!there) { ddx *= step / d; ddy *= step / d; }
            host.Move(host.X + (float)ddx, host.Y + (float)ddy);
            host.UpdateCount++;
            return there;
        }
    }

    internal class KswMiniMissile : Behavior
    {
        internal const double Speed = 8.0, TurnPerSecond = 165;
        internal const int RingMs = 3620, LifeMs = 4020;

        private sealed class Flight { public double Heading = double.NaN, Age; public bool Rang; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Flight ?? new Flight();
            state = f;
            int dt = time.thisTickTimes;
            f.Age += dt;
            var p = host.GetNearestEntity(20, null) as Player;
            if (double.IsNaN(f.Heading)) f.Heading = p != null ? Math.Atan2(p.Y - host.Y, p.X - host.X) : Random.NextDouble() * Math.PI * 2;
            if (p != null)
            {
                double want = Math.Atan2(p.Y - host.Y, p.X - host.X), diff = Math.IEEERemainder(want - f.Heading, 2 * Math.PI);
                double most = TurnPerSecond * Math.PI / 180 * dt / 1000;
                f.Heading += Math.Max(-most, Math.Min(most, diff));
            }
            double step = Speed * dt / 1000, nx = host.X + step * Math.Cos(f.Heading), ny = host.Y + step * Math.Sin(f.Heading);
            if (host.Owner != null && host.Owner.IsPassable((int)nx, (int)ny, true, true)) host.Move((float)nx, (float)ny);
            host.UpdateCount++;
            if (!f.Rang && f.Age >= RingMs)
            {
                f.Rang = true;
                LibraryShots.Fire(host, 0, host.X, host.Y, f.Heading * 180 / Math.PI, time, 10, 36);
            }
            if (f.Age >= LifeMs && host.Owner != null) host.Owner.LeaveWorld(host);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
