using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal sealed class IceSculptorLink
    {
        internal enum Phase { Hidden, Appear, Orbit, Finished, Rage }

        public Phase Now = Phase.Hidden;
        public int Band;
        public Entity Sculptor, Sculpture;

        internal static readonly object Key = new object();

        internal static IceSculptorLink Of(Entity host)
        {
            object o;
            return host.StateStorage.TryGetValue(Key, out o) ? o as IceSculptorLink : null;
        }
    }

    internal static class IceSculptorFire
    {
        internal const uint SculptorBlue = 0x1BA2F7;
        internal const uint Red = 0xFF0000;

        internal static bool Alive(Entity e)
        {
            return e != null && e.Owner != null;
        }

        internal static void Gone(Entity e)
        {
            if (Alive(e)) e.Owner.LeaveWorld(e);
        }

        internal static void Blast(World w, Entity source, ushort origin, double x, double y, float radius, int damage, uint color,
            ConditionEffectIndex effect = ConditionEffectIndex.Nothing)
        {
            if (w == null) return;
            var at = new Position { X = (float)x, Y = (float)y };
            w.BroadcastPacket(new AOEPacket
            {
                Position = at, Radius = radius, Damage = (ushort)damage, Effects = effect, EffectDuration = 0, OriginType = origin,
                Color = (int)(color & 0xFFFFFF)
            }, null);
            w.FoesAOE(at, radius, p => p.Damage(damage, source as Character, false));
        }

        internal static double Angle(Entity from, double x, double y)
        {
            return Math.Atan2(y - from.Y, x - from.X) * 180 / Math.PI;
        }

        internal static double Turn(double from, double to)
        {
            return ((to - from) % 360 + 540) % 360 - 180;
        }

        internal static void Log(string text)
        {
        }
    }

    internal class IceSculptorFight : Behavior
    {
        private static readonly double[] Radius = { 4, 3.5, 3, 2.5 }, Speed = { 4, 5, 6, 7 };
        private static readonly double[] Marks = { 0.875, 0.75, 0.625 };
        private static readonly string[] Breaks = { "Break1", "Break2", "Break3" };

        internal const double AppearShare = 0.8;
        internal const int RingFrom = 7800, OpenAt = 8000, NameAt = 4000;
        internal const int RageShotsAt = 1800, RageOpenAt = 2000, RageMoveAt = 2200, ThrowEvery = 600;
        internal const double RageSpeed = 4.5, TurnPerSecond = 180, ThrowBeyond = 7;

        private sealed class Fight
        {
            public IceSculptorLink Link;
            public bool Started;
            public int PhaseMs;
            public double SpawnX, SpawnY, Heading;
            public int NextThrow;
            public NestRhythm Ring, Rage;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Fight();
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var link = IceSculptorLink.Of(e.Host);
                if (link != null) IceSculptorFire.Gone(link.Sculpture);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var me = host as Enemy;
            if (f == null || me == null || host.Owner == null) return;
            if (!f.Started) Start(host, f);
            var link = f.Link;
            int dt = time.thisTickTimes;
            f.PhaseMs += dt;

            if (me.MaxHP > 1 && me.HP <= 1)
            {
                NestFire.Say(host, "The Ice Sculptor", "Curse you! I'll be back to freeze you into statues!", 4);
                IceSculptorFire.Log("dies");
                me.Death(time);
                return;
            }

            switch (link.Now)
            {
                case IceSculptorLink.Phase.Hidden:
                    if (IceSculptorFire.Alive(link.Sculpture) && NestFire.Share(link.Sculpture) <= AppearShare) Appear(host, f);
                    break;
                case IceSculptorLink.Phase.Appear:
                    int size = Math.Min(100, 60 + 10 * (f.PhaseMs / 200));
                    if (host.Size != size) { host.Size = size; host.UpdateCount++; }
                    if (f.PhaseMs > 0 && f.PhaseMs <= 1000) Step(host, time, f.SpawnX + 3, f.SpawnY, 5, f);
                    if (f.PhaseMs >= NameAt && host.Name != "The Ice Sculptor")
                    {
                        host.Name = "The Ice Sculptor";
                        host.UpdateCount++;
                        NestFire.Say(host, "The Ice Sculptor", "You need to be taught a lesson in proper technique!", 4);
                    }
                    if (f.PhaseMs >= RingFrom && f.Ring == null)
                        f.Ring = new NestRhythm(0, 1000, k => NestFire.Fan(host, time, 0, 90 + 45 * k, 4, 90, turning: true));
                    f.Ring?.Run(f.PhaseMs - RingFrom);
                    if (f.PhaseMs >= OpenAt)
                    {
                        NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
                        Enter(f, IceSculptorLink.Phase.Orbit);
                        f.PhaseMs = OpenAt;
                    }
                    break;
                case IceSculptorLink.Phase.Orbit:
                    if (Bands(host, me, f, time)) break;
                    f.Ring.Run(f.PhaseMs - RingFrom);
                    Circle(host, time, f);
                    break;
                case IceSculptorLink.Phase.Finished:
                    if (!IceSculptorFire.Alive(link.Sculpture)) StartRage(host, me, f);
                    break;
                case IceSculptorLink.Phase.Rage:
                    Charge(host, time, f);
                    break;
            }
        }

        private static void Start(Entity host, Fight f)
        {
            f.Started = true;
            f.SpawnX = host.X;
            f.SpawnY = host.Y;
            f.Heading = 0;
            host.Size = 1;
            host.Name = "???";
            host.UpdateCount++;
            NestFire.On(host, ConditionEffectIndex.Invincible, true);
            var link = new IceSculptorLink { Sculptor = host };
            f.Link = link;
            host.StateStorage[IceSculptorLink.Key] = link;
            link.Sculpture = NestFire.Make(host.Owner, "Easy Ice Sculpture", host.X, host.Y);
            link.Sculpture.StateStorage[IceSculptorLink.Key] = link;
            IceSculptorFire.Log("spawned with his Sculpture at " + host.X.ToString("0.0") + ", " + host.Y.ToString("0.0"));
        }

        private static void Enter(Fight f, IceSculptorLink.Phase phase)
        {
            f.Link.Now = phase;
            f.PhaseMs = 0;
            IceSculptorFire.Log("phase " + phase);
        }

        private static void Appear(Entity host, Fight f)
        {
            NestFire.Say(host, "???", "No no no, you're doing it all wrong!", 4);
            NestFire.On(host, ConditionEffectIndex.Invincible, false);
            NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            host.Size = 60;
            host.UpdateCount++;
            Enter(f, IceSculptorLink.Phase.Appear);
        }

        private static bool Bands(Entity host, Enemy me, Fight f, RealmTime time)
        {
            var link = f.Link;
            double share = NestFire.Share(host);
            if (share <= 0.5)
            {
                Hold(me, 0.5);
                NestFire.Say(host, "The Ice Sculptor", "Alas, my sculpture is finished. Now destroy them!", 4);
                NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
                Enter(f, IceSculptorLink.Phase.Finished);
                return true;
            }
            if (link.Band < Marks.Length && share < Marks[link.Band])
            {
                Hold(me, Marks[link.Band]);
                if (IceSculptorFire.Alive(link.Sculpture)) link.Sculpture.SetPresentationStyle(Breaks[link.Band], time);
                link.Band++;
                IceSculptorFire.Log("band " + link.Band);
            }
            return false;
        }

        private static void Hold(Enemy me, double share)
        {
            me.HP = (int)Math.Round(me.MaxHP * share);
            me.UpdateCount++;
        }

        private static void Circle(Entity host, RealmTime time, Fight f)
        {
            var link = f.Link;
            double cx = f.SpawnX, cy = f.SpawnY;
            if (IceSculptorFire.Alive(link.Sculpture)) { cx = link.Sculpture.X; cy = link.Sculpture.Y; }
            double r = Radius[link.Band], speed = Speed[link.Band];
            double a = Math.Atan2(host.Y - cy, host.X - cx) - speed * time.thisTickTimes / 1000.0 / r;
            Step(host, time, cx + r * Math.Cos(a), cy + r * Math.Sin(a), speed, f);
        }

        private static void Step(Entity host, RealmTime time, double x, double y, double speed, Fight f)
        {
            double ox = host.X, oy = host.Y;
            NestFire.Toward(host, time, x, y, speed);
            if (Math.Abs(host.X - ox) > 0.001 || Math.Abs(host.Y - oy) > 0.001) f.Heading = Math.Atan2(host.Y - oy, host.X - ox) * 180 / Math.PI;
        }

        private static void StartRage(Entity host, Enemy me, Fight f)
        {
            NestFire.Say(host, "The Ice Sculptor", "You've ruined everything with your lack of appreciation for the arts!", 4);
            NestFire.Flash(host, IceSculptorFire.Red, 0.2, 20);
            Hold(me, 0.5);
            Enter(f, IceSculptorLink.Phase.Rage);
            f.NextThrow = RageShotsAt + ThrowEvery;
            f.Rage = new NestRhythm(RageShotsAt, 200, i => RageTick(host, f, i));
        }

        private static void RageTick(Entity host, Fight f, int i)
        {
            int k = i % 14, id = k < 7 ? 1 : 2, step = k < 7 ? 6 - k : k - 7;
            int count = step == 0 ? 1 : 2;
            double gap = 15 * step;
            var time = Now(host);
            NestFire.Fan(host, time, id, f.Heading, count, gap);
            NestFire.Fan(host, time, id, f.Heading + 180, count, gap);
            int b = i % 6;
            int blocks = b == 0 ? 2 : b >= 2 && b <= 4 ? 1 : 0;
            for (int n = 0; n < blocks; n++) Block(host);
        }

        private static RealmTime Now(Entity host)
        {
            return host.Manager.Logic.globalTime;
        }

        private static void Block(Entity host)
        {
            double a = NestFire.Rand.NextDouble() * 2 * Math.PI, d = 2 + NestFire.Rand.NextDouble() * 8;
            double x = host.X + d * Math.Cos(a), y = host.Y + d * Math.Sin(a);
            if (x < 1 || y < 1 || x > host.Owner.Map.Width - 1 || y > host.Owner.Map.Height - 1) return;
            NestFire.Make(host.Owner, "Ice Sculptor Block", x, y);
        }

        private static void Charge(Entity host, RealmTime time, Fight f)
        {
            f.Rage.Run(f.PhaseMs);
            if (f.PhaseMs >= RageShotsAt)
            {
                var p = NestFire.Nearest(host, 20);
                if (p != null)
                {
                    double turn = IceSculptorFire.Turn(f.Heading, IceSculptorFire.Angle(host, p.X, p.Y));
                    double most = TurnPerSecond * time.thisTickTimes / 1000.0;
                    f.Heading += Math.Max(-most, Math.Min(most, turn));
                }
            }
            if (f.PhaseMs >= RageOpenAt && f.PhaseMs - time.thisTickTimes < RageOpenAt) NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
            if (f.PhaseMs >= RageMoveAt)
            {
                double rad = f.Heading * Math.PI / 180, step = RageSpeed * time.thisTickTimes / 1000.0;
                NestFire.Toward(host, time, host.X + Math.Cos(rad) * step, host.Y + Math.Sin(rad) * step, RageSpeed);
            }
            if (f.PhaseMs >= f.NextThrow)
            {
                var p = NestFire.Nearest(host, 20);
                if (p != null && Math.Sqrt((p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y)) > ThrowBeyond)
                {
                    Throw(host, p.X, p.Y);
                    f.NextThrow = f.PhaseMs + ThrowEvery;
                }
            }
        }

        private static void Throw(Entity host, double x, double y)
        {
            World w = host.Owner;
            var target = new Position { X = (float)x, Y = (float)y };
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, Color = new ARGB(0xff000000 | IceSculptorFire.Red), TargetId = host.Id, PosA = target,
                PosB = new Position { X = host.X, Y = host.Y }, Duration = 0.8f
            }, null);
            ushort origin = host.ObjectType;
            Entity thrower = host;
            w.Timers.Add(new WorldTimer(800, (world, t) =>
                IceSculptorFire.Blast(world, thrower, origin, x, y, 2, 100, IceSculptorFire.Red, ConditionEffectIndex.Slowed)));
        }
    }

    internal class IceSculptureFight : Behavior
    {
        internal const int DefendedMs = 20300;
        internal const int FightAt = 3000, OpenAt = 3200, MoveAt = 3400, LegMs = 800;
        internal const double LegSpeed = 5.85;

        private static readonly int[] RingWait = { 800, 600, 600, 400 }, RingSpread = { 400, 200, 200, 200 };

        private sealed class Piece
        {
            public int Ms, PhaseMs;
            public bool Open;
            public IceSculptorLink.Phase Seen = IceSculptorLink.Phase.Hidden;
            public readonly int[] NextRing = new int[3];
            public NestRhythm Cross, Aimed;
            public int LegStart = int.MinValue;
            public int Dx = -1, Dy = -1;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Piece();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Piece;
            var me = host as Enemy;
            if (s == null || me == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            if (s.Ms == 0)
            {
                NestFire.Say(host, "Ice Sculpture", "My defenses will fail in 20 seconds.", 10);
                NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
            }
            s.Ms += dt;
            s.PhaseMs += dt;
            if (me.MaxHP > 1 && me.HP <= 1)
            {
                me.Death(time);
                return;
            }
            var link = IceSculptorLink.Of(host);
            var now = link?.Now ?? IceSculptorLink.Phase.Hidden;
            if (now != s.Seen)
            {
                s.Seen = now;
                s.PhaseMs = 0;
                Changed(host, me, s, now, time);
            }
            switch (now)
            {
                case IceSculptorLink.Phase.Hidden:
                    if (!s.Open && s.Ms >= DefendedMs)
                    {
                        s.Open = true;
                        NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
                    }
                    break;
                case IceSculptorLink.Phase.Orbit:
                    for (int id = 0; id < 3; id++)
                        if (s.PhaseMs >= s.NextRing[id])
                        {
                            NestFire.Aimed(host, time, id, 3, 120);
                            int band = Math.Min(3, link.Band);
                            s.NextRing[id] = s.PhaseMs + Ticks(RingWait[band] + NestFire.Rand.Next(-RingSpread[band], RingSpread[band] + 1));
                        }
                    break;
                case IceSculptorLink.Phase.Finished:
                    if (s.PhaseMs >= OpenAt && s.PhaseMs - dt < OpenAt) NestFire.On(host, ConditionEffectIndex.Invulnerable, false);
                    if (s.PhaseMs >= FightAt)
                    {
                        if (s.Cross == null)
                        {
                            s.Cross = new NestRhythm(0, 200, i => { if (i % 5 < 3) NestFire.Fan(host, Now(host), 3, 45, 4, 90); });
                            s.Aimed = new NestRhythm(0, 600, i => NestFire.Aimed(host, Now(host), 4, 2, 20));
                        }
                        s.Cross.Run(s.PhaseMs - FightAt);
                        s.Aimed.Run(s.PhaseMs - FightAt);
                    }
                    if (s.PhaseMs >= MoveAt) Zigzag(host, time, s);
                    break;
            }
        }

        private static RealmTime Now(Entity host)
        {
            return host.Manager.Logic.globalTime;
        }

        private static int Ticks(int ms)
        {
            return Math.Max(200, (int)Math.Round(ms / 200.0) * 200);
        }

        private static void Changed(Entity host, Enemy me, Piece s, IceSculptorLink.Phase now, RealmTime time)
        {
            switch (now)
            {
                case IceSculptorLink.Phase.Appear:
                    NestFire.On(host, ConditionEffectIndex.Invulnerable, true);
                    break;
                case IceSculptorLink.Phase.Orbit:
                    for (int id = 0; id < 3; id++) s.NextRing[id] = 0;
                    break;
                case IceSculptorLink.Phase.Finished:
                    host.SetPresentationStyle("Broken", time);
                    NestFire.Flash(host, IceSculptorFire.Red, 0.2, 20);
                    me.HP = me.MaxHP;
                    me.UpdateCount++;
                    break;
            }
        }

        private static void Zigzag(Entity host, RealmTime time, Piece s)
        {
            if (s.LegStart == int.MinValue) s.LegStart = s.PhaseMs;
            else if (s.PhaseMs - s.LegStart >= LegMs)
            {
                if (NestFire.Rand.Next(2) == 0) s.Dx = -s.Dx; else s.Dy = -s.Dy;
                s.LegStart = s.PhaseMs;
            }
            double step = LegSpeed * time.thisTickTimes / 1000.0 / Math.Sqrt(2);
            double ox = host.X, oy = host.Y;
            NestFire.Toward(host, time, host.X + s.Dx * step, host.Y + s.Dy * step, LegSpeed);
            if (Math.Abs(host.X - ox) < 0.001 && Math.Abs(host.Y - oy) < 0.001)
            {
                if (NestFire.Rand.Next(2) == 0) s.Dx = -s.Dx; else s.Dy = -s.Dy;
                s.LegStart = s.PhaseMs;
            }
        }
    }

    internal class IceSculptorBlockFall : Behavior
    {
        internal const int FallMs = 2000;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = -1;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            int ms = (int)state;
            if (ms < 0)
            {
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.CircleTelegraph, TargetId = host.Id, PosA = new Position { X = 2.0f, Y = 1.0f }
                }, null);
                state = 0;
                return;
            }
            ms += time.thisTickTimes;
            state = ms;
            if (ms < FallMs) return;
            IceSculptorFire.Blast(host.Owner, host, host.ObjectType, host.X, host.Y, 2, 100, IceSculptorFire.SculptorBlue);
            IceSculptorFire.Gone(host);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
