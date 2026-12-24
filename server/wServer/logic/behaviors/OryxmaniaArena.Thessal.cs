using System;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class ArenaThessal : Behavior
    {
        public const double WakeRange = 8;
        private const int Swirl = 0, SuperTrident = 2, YellowWall = 3;
        private const double WalkRadius = 3;
        private const int RespawnMs = 19200;
        internal const string BigBomb = "Coral Bomb Big", SmallBomb = "Coral Bomb Small", Beast = "Deep Sea Beast";

        private enum Phase { Asleep, First, Second, Third }
        private enum Step { Tridents, Swirls, Walls }

        private sealed class Rules
        {
            public int Volleys, FirstGap, Gap, Rings, PerRing, RingGap, AimMs, DiagMs;
            public bool Alternate;
        }

        private static readonly Rules[] PhaseRules =
        {
            null,
            new Rules { Volleys = 9, FirstGap = 600, Gap = 600, Rings = 4, PerRing = 8, RingGap = 1600, AimMs = 2600, DiagMs = 6820 },
            new Rules { Volleys = 11, FirstGap = 450, Gap = 450, Rings = 4, PerRing = 16, RingGap = 1600, AimMs = 1000, DiagMs = 4000 },
            new Rules { Volleys = 13, FirstGap = 600, Gap = LogicTicker.ExaltTickMs, Alternate = true, Rings = 5, PerRing = 16, RingGap = 1280, AimMs = 1000, DiagMs = 4000 },
        };

        private sealed class Fight
        {
            public Phase Phase = Phase.Asleep;
            public int Ms;
            public Step Step;
            public int StepMs, Count;
            public bool Flag, ToMiddle;
            public int WallsFrom;
            public int InvUntil = -1;
            public int InvFrom = -1;
            public int AimWait, DiagWait, WalkWait;
            public float SpotX, SpotY;
            public bool BeastsPlaced;
            public readonly Entity[] Beasts = new Entity[4];
            public readonly int[] BeastWait = new int[4];
            public Random Random => wServer.logic.Behavior.Random;
        }

        private static readonly ConditionalWeakTable<Entity, Entity> owners = new ConditionalWeakTable<Entity, Entity>();

        internal static Entity ThessalOf(Entity beast)
        {
            Entity t;
            return owners.TryGetValue(beast, out t) ? t : null;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var h = e.Host;
                if (h.Owner == null) return;
                var room = h.Owner as IThessalRoom;
                if (room == null) { Make(h, "Realm Portal", h.X, h.Y); return; }
                Make(h, "Realm Portal", room.RoomMiddleX, room.RoomMiddleY);
                room.ThessalFell(h.X, h.Y);
            };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Fight { SpotX = host.X, SpotY = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight;
            var e = host as Enemy;
            if (f == null || e == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            KeepBeasts(host, f, dt);
            if (f.Phase == Phase.Asleep)
            {
                if (host.GetNearestEntity(WakeRange, null) == null) return;
                Go(f, Phase.First);
                f.AimWait = 0;
                f.DiagWait = 200;
                StartTridents(host, f);
                dt = 0;
            }
            double hp = e.HP / (double) e.MaxHP;
            if (f.Phase != Phase.Third && hp <= 0.2) { Switch(host, f, Phase.Third); dt = 0; }
            else if (f.Phase == Phase.First && hp <= 0.5) { Switch(host, f, Phase.Second); dt = 0; }
            f.Ms += dt;
            f.StepMs += dt;
            if (f.InvFrom >= 0 && f.Ms >= f.InvFrom)
            {
                ThessalFight.On(host, ConditionEffectIndex.Invulnerable, true);
                f.InvUntil = Math.Max(f.InvUntil, f.InvFrom + 2600);
                f.InvFrom = -1;
            }
            if (f.InvUntil >= 0 && f.Ms >= f.InvUntil)
            {
                f.InvUntil = -1;
                ThessalFight.On(host, ConditionEffectIndex.Invulnerable, false);
            }
            RunStep(host, f, time);
            Throws(host, f, dt);
            Move(host, f, dt);
        }

        private static void Go(Fight f, Phase p)
        {
            f.Phase = p;
            f.Ms = 0;
        }

        private static void Switch(Entity host, Fight f, Phase p)
        {
            Go(f, p);
            f.InvFrom = -1;
            LibraryShots.Flash(host, 0.2f, 10f, 0x888800);
            ThessalFight.On(host, ConditionEffectIndex.StunImmune, false);
            if (p == Phase.Third)
            {
                ThessalFight.On(host, ConditionEffectIndex.Invulnerable, true);
                f.InvUntil = 8400;
            }
            else
            {
                if (f.InvUntil >= 0) ThessalFight.On(host, ConditionEffectIndex.Invulnerable, false);
                f.InvUntil = -1;
            }
            Rules r = PhaseRules[(int) p];
            f.AimWait = Math.Min(f.AimWait, r.AimMs);
            f.DiagWait = Math.Min(f.DiagWait, r.DiagMs);
            StartWalls(f, true);
        }

        private static void StartTridents(Entity host, Fight f)
        {
            f.Step = Step.Tridents;
            f.StepMs = 0;
            f.Count = 0;
            f.Flag = false;
            ThessalFight.On(host, ConditionEffectIndex.StunImmune, false);
            f.InvFrom = f.Ms + 200;
        }

        private static void StartSwirls(Fight f)
        {
            f.Step = Step.Swirls;
            f.StepMs = 0;
            f.Count = 0;
            f.Flag = false;
        }

        private static void StartWalls(Fight f, bool toMiddle)
        {
            f.Step = Step.Walls;
            f.StepMs = 0;
            f.Count = 0;
            f.Flag = false;
            f.ToMiddle = toMiddle;
            f.WallsFrom = toMiddle ? 2000 : 0;
        }

        private static int VolleyAt(Rules r, int n)
        {
            if (r.Alternate) return (n + 1) / 2 * r.FirstGap + n / 2 * r.Gap;
            return n == 0 ? 0 : r.FirstGap + (n - 1) * r.Gap;
        }

        private static void RunStep(Entity host, Fight f, RealmTime time)
        {
            Rules r = PhaseRules[(int) f.Phase];
            bool stunned = host.HasConditionEffect(ConditionEffects.Stunned);
            switch (f.Step)
            {
                case Step.Tridents:
                {
                    int last = VolleyAt(r, r.Volleys - 1);
                    if (!f.Flag && f.StepMs >= last - 600)
                    {
                        f.Flag = true;
                        LibraryShots.Flash(host, 0.5f, 2f, 0xAA00AA);
                    }
                    while (f.Count < r.Volleys && f.StepMs >= VolleyAt(r, f.Count))
                    {
                        if (!stunned)
                        {
                            double a = f.Count % 2 == 0 ? 215 : 170;
                            ThessalFight.Fan(host, time, SuperTrident, a + 20, 4, 90);
                            ThessalFight.Fan(host, time, SuperTrident, a, 4, 90);
                        }
                        f.Count++;
                    }
                    if (f.StepMs >= last + 600) StartSwirls(f);
                    return;
                }
                case Step.Swirls:
                    if (!f.Flag && f.StepMs >= 200)
                    {
                        f.Flag = true;
                        ThessalFight.On(host, ConditionEffectIndex.StunImmune, true);
                    }
                    while (f.Count < r.Rings && f.StepMs >= f.Count * r.RingGap)
                    {
                        if (!stunned) ThessalFight.Fan(host, time, Swirl, 235, r.PerRing, 360.0 / r.PerRing);
                        f.Count++;
                    }
                    if (f.StepMs >= (r.Rings - 1) * r.RingGap + (f.Phase == Phase.First ? 810 : 1600))
                    {
                        if (f.Phase == Phase.First) StartTridents(host, f);
                        else StartWalls(f, false);
                    }
                    return;
                case Step.Walls:
                    if (!f.Flag && f.StepMs >= 200)
                    {
                        f.Flag = true;
                        ThessalFight.On(host, ConditionEffectIndex.StunImmune, true);
                    }
                    while (f.Count < 3 && f.StepMs >= f.WallsFrom + 1400 * f.Count)
                    {
                        if (!stunned) ThessalFight.Fan(host, time, YellowWall, 235, 30, 12);
                        f.Count++;
                    }
                    if (f.StepMs >= f.WallsFrom + 2800 + 810) StartTridents(host, f);
                    return;
            }
        }

        private static void Throws(Entity host, Fight f, int dt)
        {
            Rules r = PhaseRules[(int) f.Phase];
            if ((f.AimWait -= dt) <= 0)
            {
                f.AimWait += r.AimMs;
                var p = host.GetNearestEntity(10, null);
                if (p != null) Toss(host, BigBomb, p.X, p.Y);
            }
            if ((f.DiagWait -= dt) <= 0)
            {
                f.DiagWait += r.DiagMs;
                foreach (int a in new[] { 45, 135, 225, 315 })
                {
                    double d = 14.1 + f.Random.NextDouble() * 1.8, rad = a * Math.PI / 180;
                    Toss(host, BigBomb, host.X + d * Math.Cos(rad), host.Y + d * Math.Sin(rad));
                }
            }
        }

        internal static void Toss(Entity host, string name, double x, double y)
        {
            var world = host.Owner;
            if (world == null) return;
            world.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, TargetId = host.Id, PosA = new Position { X = (float) x, Y = (float) y },
                PosB = new Position { X = host.X, Y = host.Y }, Color = new ARGB(0xFFC600), Duration = 1.6f
            }, null);
            world.Timers.Add(new WorldTimer(1610, (w, t) =>
            {
                Entity b = Entity.Resolve(w.Manager, name);
                if (b == null) return;
                b.Move((float) x, (float) y);
                w.EnterWorld(b);
            }));
        }

        private static void Move(Entity host, Fight f, int dt)
        {
            if (f.Step == Step.Walls && f.ToMiddle && f.StepMs < 2400)
            {
                if (f.StepMs < 200) return;
                var room = host.Owner as IThessalRoom;
                float mx = room != null ? room.RoomMiddleX : f.SpotX, my = room != null ? room.RoomMiddleY : f.SpotY;
                double dx = mx - host.X, dy = my - host.Y, d = Math.Sqrt(dx * dx + dy * dy), step = 10.0 * dt / 1000;
                if (d < 0.01) return;
                if (d <= step) host.ValidateAndMove(mx, my);
                else host.ValidateAndMove(host.X + (float) (dx / d * step), host.Y + (float) (dy / d * step));
                host.UpdateCount++;
                return;
            }
            Walk(host, f, dt);
        }

        private static void Walk(Entity host, Fight f, int dt)
        {
            if ((f.WalkWait -= dt) > 0) return;
            f.WalkWait += LogicTicker.ExaltTickMs;
            if (f.WalkWait <= 0) f.WalkWait = LogicTicker.ExaltTickMs;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double step = host.HasConditionEffect(ConditionEffects.Slowed) ? 0.15 : 0.3;
            int ix, iy;
            do { ix = f.Random.Next(3) - 1; iy = f.Random.Next(3) - 1; } while (ix == 0 && iy == 0);
            double nx = host.X + ix * step, ny = host.Y + iy * step;
            if ((nx - f.SpotX) * (nx - f.SpotX) + (ny - f.SpotY) * (ny - f.SpotY) > WalkRadius * WalkRadius)
            {
                ix = Math.Sign(f.SpotX - host.X);
                iy = Math.Sign(f.SpotY - host.Y);
                nx = host.X + ix * step;
                ny = host.Y + iy * step;
            }
            host.ValidateAndMove((float) nx, (float) ny);
            host.UpdateCount++;
        }

        private static void KeepBeasts(Entity host, Fight f, int dt)
        {
            var room = host.Owner as IThessalRoom;
            if (room == null) return;
            for (int i = 0; i < f.Beasts.Length; i++)
            {
                var b = f.Beasts[i];
                if (b != null && b.Owner == host.Owner) continue;
                if (b != null) { f.Beasts[i] = null; f.BeastWait[i] = RespawnMs; }
                if (f.BeastsPlaced && (f.BeastWait[i] -= dt) > 0) continue;
                float[] s = room.Beasts[i];
                var made = Make(host, Beast, s[0], s[1]);
                if (made == null) continue;
                owners.Add(made, host);
                f.Beasts[i] = made;
            }
            f.BeastsPlaced = true;
        }

        private static Entity Make(Entity host, string name, float x, float y)
        {
            Entity e = Entity.Resolve(host.Manager, name);
            if (e == null) return null;
            e.Move(x, y);
            host.Owner.EnterWorld(e);
            return e;
        }
    }

    internal class ArenaDeepSeaBeast : Behavior
    {
        private sealed class Beast { public int Ms; public bool Sized; public int GoneAt = -1; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Beast();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var b = state as Beast;
            if (b == null || host.Owner == null) return;
            b.Ms += time.thisTickTimes;
            if (!b.Sized && b.Ms >= 400)
            {
                b.Sized = true;
                host.Size = 120;
                host.UpdateCount++;
            }
            if (b.GoneAt >= 0)
            {
                if (b.Ms >= b.GoneAt) host.Owner.LeaveWorld(host);
                return;
            }
            var thessal = ArenaThessal.ThessalOf(host);
            if (thessal != null && thessal.Owner == null)
            {
                ThessalFight.Fan(host, time, 2, 0, 8, 45);
                b.GoneAt = b.Ms + 200;
            }
        }
    }

    internal class ArenaCoralBomb : Behavior
    {
        private readonly bool big;

        public ArenaCoralBomb(bool big)
        {
            this.big = big;
        }

        private sealed class Fuse { public int Ms; public bool Landed, Burst; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Fuse();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fuse;
            if (f == null || host.Owner == null) return;
            if (!f.Landed)
            {
                f.Landed = true;
                var e = host as Enemy;
                if (e != null && e.MaxHP != 100) { e.MaxHP = e.HP = 100; host.UpdateCount++; }
                if (big)
                    for (int k = 0; k < 6; k++)
                    {
                        double a = k * 60 * Math.PI / 180;
                        ArenaThessal.Toss(host, ArenaThessal.SmallBomb, host.X + 1.5 * Math.Cos(a), host.Y + 1.5 * Math.Sin(a));
                    }
            }
            else f.Ms += time.thisTickTimes;
            if (!f.Burst && f.Ms >= (big ? 800 : 400))
            {
                f.Burst = true;
                ThessalFight.Fan(host, time, 0, 0, 5, 72);
            }
            if (f.Ms >= (big ? 1000 : 600)) host.Owner.LeaveWorld(host);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
