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

    internal static class LimozFx
    {
        internal const string Shield = "LOD Abundant Shield", Shield2 = "LOD Abundant Shield 2", Shot = "LOD Abundant Shield Projectile",
            Shard = "LOD Viridian Soul Shard", Spawner = "LOD Limoz Shot Spawner";

        internal static void FlashShards(LairOfDraconis w)
        {
            ushort type = w.Type(Shard);
            foreach (var s in w.Enemies.Values.Where(x => x.ObjectType == type).ToList()) LibraryShots.Flash(s, 0.5f, 2, 0xFFFFFFFF);
        }

        internal static void Throw(Entity from, float toX, float toY, float fromX, float fromY, float seconds, ushort type)
        {
            from.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = (EffectType) 16, TargetId = from.Id, PosA = new Position { X = toX, Y = toY },
                PosB = new Position { X = fromX, Y = fromY }, Color = new ARGB(type), Duration = seconds
            }, null);
        }

        internal static void Sound(Entity host, int id)
        {
            host.Owner?.BroadcastPacket(new PlaySoundPacket { OwnerId = host.Id, SoundId = (byte) id }, null);
        }

        internal static void ThrowShot(Entity dragon, LairOfDraconis w, float fromX, float fromY, float spread)
        {
            var p = dragon.GetNearestEntity(LodFight.RoomReach, null) as Player;
            if (p == null) return;
            var rnd = Behavior.Random;
            float x = p.X + (float) ((rnd.NextDouble() * 2 - 1) * spread), y = p.Y + (float) ((rnd.NextDouble() * 2 - 1) * spread);
            Throw(dragon, x, y, fromX, fromY, 1.0f, w.Type(Shot));
            w.Later(1000, () => { if (w.LimozPhase != 9) w.Add(Shot, x, y); });
        }

        internal static Player Nearest(Entity host) { return host.GetNearestEntity(LodFight.RoomReach, null) as Player; }

        internal static double AngleTo(Entity from, Entity to)
        {
            return Math.Atan2(to.Y - from.Y, to.X - from.X) * 180 / Math.PI;
        }

        internal static void Step(Entity e, float x, float y, double step)
        {
            double dx = x - e.X, dy = y - e.Y, len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01) return;
            double k = Math.Min(1, step / len);
            e.Move(e.X + (float) (dx * k), e.Y + (float) (dy * k));
            e.UpdateCount++;
        }
    }

    internal class LimozControl : Behavior
    {
        private static readonly float Cx = LairOfDraconis.DragonOf(LodDragon.Limoz).RoomX, Cy = LairOfDraconis.DragonOf(LodDragon.Limoz).RoomY;

        private const int LeaveMs = 2400;
        private const double SelfShare = 9.0 / 29;
        private const int CueAfterFourthMs = 2400;

        private static readonly LodVolley Ring = new LodVolley { Id = 1, Count = 10, Gap = 36, PeriodMs = 1210, Aim = LodAim.Turn, Angle = 282, Turn = 12, Range = LodFight.RoomReach };
        private static readonly LodVolley Arrows = new LodVolley
        {
            Id = 13, Count = 2, Gap = 26, PeriodMs = 1210, Aim = LodAim.Turn, Angle = 358, Turn = 24, Also = new double[] { 72, 144, 216, 288 }, Range = LodFight.RoomReach
        };

        private sealed class Shield
        {
            public Enemy E;
            public int Kind;
            public double Born;
            public double Angle, Radius, Goal, Spin, Radial;
            public bool Out;
            public double ChaseAt = -1;
            public double NextShot, ShotAngle, ShotTurn;
            public float LastX, LastY;
            public bool Retired;
        }

        private sealed class Run
        {
            public int Phase;
            public double At;
            public readonly List<Shield> Shields = new List<Shield>();
            public int P1Gone;
            public double CueAt = -1, NextLeave = double.MaxValue;
            public int Throws;
            public int LastShards = -1;
            public bool ShardsDone;
            public double NextThrow = double.MaxValue;
            public bool Exc, Landed;
            public double ExcAt = double.MaxValue, ExcEnd, ExcLen = 4030, SegAt, AllGoneAt = -1;
            public LodFight.Run Seg = new LodFight.Run();
            public int Clusters;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.Owner as LairOfDraconis;
            if (e == null || w == null) return;
            var r = state as Run;
            if (r == null) state = r = new Run { Phase = w.LimozPhase };
            if (r.Phase != w.LimozPhase)
            {
                r.Phase = w.LimozPhase;
                r.At = w.Clock;
                Enter(e, w, r, time);
            }
            double t = w.Clock - r.At;
            Shields(e, w, r, time);
            switch (r.Phase)
            {
                case 1: P1(e, w, r); break;
                case 2: P2(e, w, r, t, time); break;
                case 3: P3(e, w, r, t); break;
                case 4: P4(e, w, r, t, time); break;
            }
        }

        private void Enter(Enemy e, LairOfDraconis w, Run r, RealmTime time)
        {
            int phase = r.Phase;
            switch (phase)
            {
                case 1:
                    for (int i = 0; i < 8; i++)
                    {
                        int k = i;
                        w.Later(3420 + 200 * k, () => ThrowShield(e, w, r, phase, LimozFx.Shield, 1, 45 * k, 10, 2.0f - 0.2f * k));
                    }
                    r.NextLeave = w.Clock + 5420 + LeaveMs;
                    break;
                case 2:
                    LibraryShots.Flash(e, 0.5f, 4, 0x0000FF00);
                    for (int k = 1; k <= 10; k++)
                    {
                        int size = 180 + 2 * k;
                        w.Later(200 * k, () => { e.Size = size; e.UpdateCount++; });
                    }
                    w.Later(2000, () => { if (w.LimozPhase == 2 && e.Owner == w) LibraryShots.Flash(e, 1.0f, 2, 0xFFFFFFFF); });
                    r.Throws = 0;
                    break;
                case 3:
                    RetireAll(w, r, 1150);
                    LibraryShots.Flash(e, 0.5f, 4, 0x00497024);
                    LimozFx.FlashShards(w);
                    e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                    for (int i = 0; i < 8; i++)
                    {
                        int k = i;
                        w.Later(2000 + 200 * k, () => ThrowShield(e, w, r, phase, LimozFx.Shield, 3, 45 * k, 12, 2.0f - 0.2f * k));
                    }
                    r.LastShards = -1;
                    r.ShardsDone = false;
                    r.NextThrow = double.MaxValue;
                    break;
                case 4:
                    LibraryShots.Flash(e, 0.5f, 4, 0x00497024);
                    r.NextThrow = double.MaxValue;
                    w.Later(2000, () =>
                    {
                        if (w.LimozPhase != 4) return;
                        LibraryShots.Flash(e, 1.0f, 4, 0xFFFFFFFF);
                        for (int k = 0; k < 8; k++) ThrowShield(e, w, r, phase, LimozFx.Shield, 4, 45 * k, 3, 1.0f);
                    });
                    r.SegAt = w.Clock + 3000;
                    r.Seg = new LodFight.Run();
                    r.ExcAt = w.Clock + 8000;
                    r.ExcLen = 4030;
                    r.NextLeave = w.Clock + 3000 + LeaveMs;
                    break;
                case 5:
                    RetireAll(w, r, 1150);
                    w.LimozExcursion = false;
                    LibraryShots.Flash(e, 0.5f, 6, 0x00497024);
                    LimozFx.FlashShards(w);
                    w.Later(1000, () => w.RemoveAll(LimozFx.Shard));
                    w.Later(2000, () =>
                    {
                        if (w.LimozPhase != 5) return;
                        for (int k = 0; k < 8; k++) ThrowShield(e, w, r, phase, k % 2 == 0 ? LimozFx.Shield : LimozFx.Shield2, 5, 45 * k, 3, 1.0f);
                    });
                    break;
                case 9:
                    RetireAll(w, r, 1200);
                    w.LimozExcursion = false;
                    for (int k = 1; k <= 7; k++)
                    {
                        int size = 200 - (int) Math.Round(20.0 * k / 7);
                        w.Later(1200 * k / 7, () => { e.Size = size; e.UpdateCount++; });
                    }
                    break;
            }
        }

        private static void ThrowShield(Enemy e, LairOfDraconis w, Run r, int phase, string name, int kind, double angle, double radius, float seconds)
        {
            if (e.Owner != w || w.LimozPhase != phase) return;
            float x = Cx + (float) (Math.Cos(angle * Math.PI / 180) * radius), y = Cy + (float) (Math.Sin(angle * Math.PI / 180) * radius);
            LimozFx.Throw(e, x, y, e.X, e.Y, seconds, w.Type(name));
            w.Later((int) Math.Round(seconds * 1000), () =>
            {
                if (e.Owner != w || w.LimozPhase != phase) return;
                var s = new Shield { E = w.Add(name, x, y) as Enemy, Kind = kind, Born = w.Clock, Angle = angle, Radius = radius, Goal = radius };
                if (s.E == null) return;
                s.LastX = x;
                s.LastY = y;
                switch (kind)
                {
                    case 1: s.Goal = 3; s.Radial = 4.7; s.Spin = -94.5; break;
                    case 3: s.Spin = -35.5; break;
                    case 4: s.Goal = 3; s.Radial = 8.75; s.Spin = -133.5; break;
                    case 5:
                        s.Goal = 13.6;
                        s.Radial = 8.75;
                        s.NextShot = w.Clock + 2260;
                        s.ShotAngle = angle;
                        s.ShotTurn = name == LimozFx.Shield ? 15 : -15;
                        break;
                }
                if (kind == 3 || kind == 5) s.E.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                if (kind == 4)
                {
                    r.Landed = true;
                    r.AllGoneAt = -1;
                }
                r.Shields.Add(s);
            });
        }

        private static void Retire(LairOfDraconis w, Shield s, int ms)
        {
            if (s.Retired) return;
            s.Retired = true;
            s.E.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
            s.E.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            s.E.HP = s.E.MaxHP;
            s.E.UpdateCount++;
            w.Later(ms - 200, () => LimozFx.Sound(s.E, 1));
            w.Later(ms, () =>
            {
                if (s.E.Owner != w) return;
                LibraryShots.Fire(s.E, 1, s.E.X, s.E.Y, 0, w.LimozNow, 6, 60);
                w.Remove(s.E);
            });
        }

        private static void RetireAll(LairOfDraconis w, Run r, int ms)
        {
            foreach (var s in r.Shields) Retire(w, s, ms);
        }

        private void Shields(Enemy e, LairOfDraconis w, Run r, RealmTime time)
        {
            double dt = time.thisTickTimes / 1000.0;
            for (int i = r.Shields.Count - 1; i >= 0; i--)
            {
                var s = r.Shields[i];
                if (s.E.Owner != w)
                {
                    r.Shields.RemoveAt(i);
                    if (s.Kind == 1) r.P1Gone++;
                    continue;
                }
                if (s.Retired) continue;
                if (s.ChaseAt >= 0)
                {
                    Chase(w, s, time);
                    continue;
                }
                double step = s.Radial * dt;
                s.Radius += Math.Max(-step, Math.Min(step, s.Goal - s.Radius));
                s.Angle += s.Spin * dt;
                s.LastX = s.E.X;
                s.LastY = s.E.Y;
                s.E.Move(e.X + (float) (Math.Cos(s.Angle * Math.PI / 180) * s.Radius), e.Y + (float) (Math.Sin(s.Angle * Math.PI / 180) * s.Radius));
                s.E.UpdateCount++;
                if (s.Out && w.Clock >= s.NextShot)
                {
                    s.NextShot += 200;
                    double a = s.Angle + 90;
                    LibraryShots.Fire(s.E, 0, s.E.X, s.E.Y, a, time);
                    LibraryShots.Fire(s.E, 0, s.LastX, s.LastY, a, time);
                }
                if (s.Kind == 5 && w.Clock >= s.NextShot && r.Phase == 5)
                {
                    s.NextShot += 200;
                    LibraryShots.Fire(s.E, 4, s.E.X, s.E.Y, s.ShotAngle, time, 2, 180, true);
                    s.ShotAngle += s.ShotTurn;
                }
            }
        }

        private static void Chase(LairOfDraconis w, Shield s, RealmTime time)
        {
            var p = LimozFx.Nearest(s.E);
            if (w.Clock - s.ChaseAt < 1650)
            {
                if (p != null) LimozFx.Step(s.E, p.X, p.Y, 3.7 * time.thisTickTimes / 1000.0);
                return;
            }
            s.Retired = true;
            s.E.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
            s.E.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            LimozFx.Sound(s.E, 1);
            LibraryShots.Fire(s.E, 1, s.E.X, s.E.Y, 0, time, 6, 60);
            w.Add(LimozFx.Shard, s.E.X, s.E.Y);
            var gone = s.E;
            w.Later(200, () => w.Remove(gone));
        }

        private void Leave(Enemy e, LairOfDraconis w, Run r, int kind)
        {
            var free = r.Shields.Where(s => s.Kind == kind && !s.Retired && s.ChaseAt < 0 && !s.Out).ToList();
            if (free.Count == 0) return;
            var pick = free[Random.Next(free.Count)];
            if (Random.NextDouble() < SelfShare)
            {
                pick.ChaseAt = w.Clock;
                pick.E.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                pick.E.HP = pick.E.MaxHP;
                pick.E.UpdateCount++;
                LimozFx.Sound(pick.E, 0);
                return;
            }
            LimozFx.ThrowShot(e, w, pick.E.X, pick.E.Y, 1);
            w.Remove(pick.E);
        }

        private void P1(Enemy e, LairOfDraconis w, Run r)
        {
            if (w.Clock >= r.NextLeave)
            {
                r.NextLeave += LeaveMs;
                Leave(e, w, r, 1);
            }
            if (r.P1Gone >= 4 && r.CueAt < 0) r.CueAt = w.Clock + CueAfterFourthMs;
            if (r.CueAt >= 0 && w.Clock >= r.CueAt && e.HP >= e.MaxHP)
            {
                e.HP = e.MaxHP - 1;
                e.UpdateCount++;
            }
        }

        private void P2(Enemy e, LairOfDraconis w, Run r, double t, RealmTime time)
        {
            if (w.Clock >= r.NextLeave)
            {
                r.NextLeave += LeaveMs;
                Leave(e, w, r, 1);
            }
            if (t < 2000) return;
            var p = LimozFx.Nearest(e);
            if (p != null && Math.Sqrt((p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y)) > 4.8)
                LodFight.Toward(e, p.X, p.Y, 3.97 * time.thisTickTimes / 1000.0);
            double at = 7500 + 1000 * (r.Throws % 3) + 10000 * (r.Throws / 3);
            if (t < at || p == null) return;
            r.Throws++;
            LibraryShots.Flash(e, 1.0f, 1.0f, 0x0000FF00);
            for (int k = 0; k < 3; k++)
            {
                float x = p.X + (float) (Math.Cos(k * 2 * Math.PI / 3) * 3), y = p.Y + (float) (Math.Sin(k * 2 * Math.PI / 3) * 3);
                LimozFx.Throw(e, x, y, e.X, e.Y, 1.0f, w.Type(LimozFx.Shot));
                w.Later(1000, () => { if (w.LimozPhase != 9) w.Add(LimozFx.Shot, x, y); });
            }
        }

        private void P3(Enemy e, LairOfDraconis w, Run r, double t)
        {
            if (r.ShardsDone)
            {
                if (w.Clock >= r.NextThrow)
                {
                    r.NextThrow += 2600;
                    LimozFx.ThrowShot(e, w, e.X, e.Y, 1);
                }
                return;
            }
            if (t < 4900) return;
            int n = w.Count(LimozFx.Shard);
            if (n == 0 && t >= 6800)
            {
                r.ShardsDone = true;
                LibraryShots.Flash(e, 1.0f, 1, 0xFFFFFFFF);
                foreach (var s in r.Shields.Where(s => s.Kind == 3 && !s.Retired).ToList())
                {
                    LimozFx.ThrowShot(e, w, s.E.X, s.E.Y, 2);
                    w.Remove(s.E);
                }
                w.RemoveAll(LimozFx.Spawner);
                w.Later(1200, () => { if (w.LimozPhase == 3) e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false); });
                r.NextThrow = w.Clock + 2600;
            }
            else if (r.LastShards > n)
            {
                for (int k = 0; k < r.LastShards - n; k++)
                    w.Later(300, () =>
                    {
                        if (w.LimozPhase != 3 || r.ShardsDone) return;
                        var left = r.Shields.Where(s => s.Kind == 3 && !s.Retired && s.E.Owner == w).ToList();
                        if (left.Count == 0) return;
                        var s0 = left[Random.Next(left.Count)];
                        LimozFx.ThrowShot(e, w, s0.E.X, s0.E.Y, 1);
                        w.Remove(s0.E);
                    });
            }
            r.LastShards = n;
        }

        private void P4(Enemy e, LairOfDraconis w, Run r, double t, RealmTime time)
        {
            if (t < 3000) return;
            var mine = r.Shields.Where(s => s.Kind == 4 && !s.Retired && s.ChaseAt < 0).ToList();
            if (!r.Exc && w.Clock >= r.ExcAt && mine.Count > 0)
            {
                r.Exc = true;
                w.LimozExcursion = true;
                r.ExcEnd = w.Clock + r.ExcLen;
                r.SegAt = w.Clock;
                r.Seg = new LodFight.Run();
                r.Clusters = 0;
                foreach (var s in mine)
                {
                    s.Out = true;
                    s.Goal = 10;
                    s.Spin = -43;
                    s.NextShot = w.Clock + 800;
                    s.E.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                }
            }
            else if (r.Exc && w.Clock >= r.ExcEnd)
            {
                r.Exc = false;
                w.LimozExcursion = false;
                r.ExcAt = w.Clock + 5000;
                r.ExcLen = 4030;
                r.SegAt = w.Clock;
                r.Seg = new LodFight.Run();
                r.NextLeave = w.Clock + LeaveMs;
                foreach (var s in r.Shields.Where(s => s.Kind == 4 && s.Out))
                {
                    s.Out = false;
                    s.Goal = 3;
                    s.Spin = -133.5;
                    if (!s.Retired) s.E.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
                }
            }
            double seg = w.Clock - r.SegAt;
            if (r.Exc)
            {
                LodFight.Volley(e, w, r.Seg, Arrows, seg, time);
                if (seg >= 500 + 1210 * r.Clusters)
                {
                    r.Clusters++;
                    Clusters(e, time);
                }
            }
            else
            {
                LodFight.Volley(e, w, r.Seg, Ring, seg, time);
                if (w.Clock >= r.NextLeave)
                {
                    r.NextLeave += LeaveMs;
                    Leave(e, w, r, 4);
                }
            }
            if (r.Landed && !r.Shields.Any(s => s.Kind == 4) && r.AllGoneAt < 0)
            {
                r.AllGoneAt = w.Clock;
                if (r.Exc)
                {
                    r.Exc = false;
                    w.LimozExcursion = false;
                }
                w.Later(1230, () =>
                {
                    if (w.LimozPhase != 4 || e.Owner != w) return;
                    e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = 3000 });
                    LibraryShots.Flash(e, 0.5f, 2.0f, 0x00FF00FF);
                    for (int i = 0; i < 8; i++)
                    {
                        int k = i;
                        w.Later(1000 + 200 * k, () => ThrowShield(e, w, r, 4, LimozFx.Shield, 4, 45 * k, 10, 2.0f - 0.2f * k));
                    }
                    r.ExcAt = w.Clock + 3000;
                    r.ExcLen = 4060;
                });
            }
        }

        private static readonly float[] Cross = { 0, 0, 1, 0, -1, 0, 0, 1, 0, -1 };
        private static readonly float[] Diagonals = { 0.8f, 0.8f, -0.8f, 0.8f, 0.8f, -0.8f, -0.8f, -0.8f };

        private static void Clusters(Enemy e, RealmTime time)
        {
            var p = LimozFx.Nearest(e);
            if (p == null) return;
            double a = LimozFx.AngleTo(e, p);
            foreach (double d in new[] { a, a + 90, a - 90 })
            {
                for (int i = 0; i < Cross.Length; i += 2) LibraryShots.Fire(e, 3, e.X + Cross[i], e.Y + Cross[i + 1], d, time);
                for (int i = 0; i < Diagonals.Length; i += 2) LibraryShots.Fire(e, 12, e.X + Diagonals[i], e.Y + Diagonals[i + 1], d, time);
            }
        }
    }

    internal class LimozShieldShot : Behavior
    {
        private sealed class Clock { public double Ms; public bool Heard; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null) return;
            var c = state as Clock;
            if (c == null)
            {
                state = c = new Clock();
                LibraryShots.Flash(host, 0.2f, 5, 0x00FF00FF);
            }
            c.Ms += time.thisTickTimes;
            if (c.Ms >= 800 && !c.Heard)
            {
                c.Heard = true;
                LimozFx.Sound(host, 1);
            }
            if (c.Ms < 1000)
            {
                var p = LimozFx.Nearest(host);
                if (p != null) LimozFx.Step(host, p.X, p.Y, 5.0 * time.thisTickTimes / 1000.0);
                return;
            }
            LibraryShots.Fire(host, 0, host.X, host.Y, 0, time, 6, 60);
            w.Remove(host);
        }
    }

    internal class LimozSpawner : Behavior
    {
        private static readonly LodVolley Pyyr = new LodVolley { Id = 7, Count = 4, Gap = 90, PeriodMs = 1010, Aim = LodAim.Turn, Turn = 45, Range = LodFight.RoomReach };
        private static readonly LodVolley Nikao = new LodVolley { Id = 6, Count = 10, Gap = 36, PeriodMs = 1010, Aim = LodAim.Turn, Turn = 12, Range = LodFight.RoomReach };
        private static readonly LodVolley NikaoSpread = new LodVolley { Id = 4, Count = 4, Gap = 10, PeriodMs = 1010, Range = LodFight.RoomReach };

        private sealed class Clock { public double Ms, Next; public LodFight.Run Run = new LodFight.Run(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null) return;
            var c = state as Clock;
            if (c == null) state = c = new Clock();
            if (!(w.LimozPhase == 3 || w.LimozPhase == 4 && w.LimozExcursion)) return;
            c.Ms += time.thisTickTimes;
            switch (w.Second)
            {
                case LodDragon.Pyyr: LodFight.Volley(host, w, c.Run, Pyyr, c.Ms, time); break;
                case LodDragon.Nikao:
                    LodFight.Volley(host, w, c.Run, Nikao, c.Ms, time);
                    if (w.LimozPhase == 4) LodFight.Volley(host, w, c.Run, NikaoSpread, c.Ms, time);
                    break;
                case LodDragon.Feargus:
                    if (c.Ms < c.Next) break;
                    c.Next += 1000;
                    Converging(host, time);
                    break;
            }
        }

        private static void Converging(Entity host, RealmTime time)
        {
            var p = host.GetNearestEntity(LodFight.RoomReach, null) as Player;
            if (p == null) return;
            double a = LimozFx.AngleTo(host, p);
            for (int k = 0; k < 4; k++)
            {
                double d = a + 90 * k;
                for (int side = -1; side <= 1; side += 2)
                {
                    double o = (d + 45 * side) * Math.PI / 180;
                    LibraryShots.Fire(host, 5, host.X + Math.Cos(o), host.Y + Math.Sin(o), d - 5 * side, time);
                }
            }
        }
    }

    internal class LimozShard : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null) return;
            state = true;
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = 960 });
            LibraryShots.Flash(host, 0.5f, 2, 0xFFFFFFFF);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
