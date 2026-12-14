using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal static class LodWyvern
    {
        internal const double DeathBelow = 0.035;

        internal static double Share(LairOfDraconis w)
        {
            var e = w.Wyvern as Enemy;
            if (e == null || e.Owner != w || e.MaxHP <= 0) return -1;
            return (double)e.HP / e.MaxHP;
        }

        internal static void Throw(LairOfDraconis w, Entity by, string name, float fromX, float fromY, float toX, float toY, EffectType effect)
        {
            uint colour = effect == EffectType.Throw ? 0xFFFFFFu : w.Type(name);
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = effect, TargetId = by.Id, PosA = new Position { X = toX, Y = toY }, PosB = new Position { X = fromX, Y = fromY },
                Color = new ARGB(colour), Duration = 1.6f
            }, null);
            if (name != null) w.Later(1600, () => w.Add(name, toX, toY));
        }

        internal static void ThrowPicture(LairOfDraconis w, Entity by, string name, float toX, float toY)
        {
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = (EffectType)16, TargetId = by.Id, PosA = new Position { X = toX, Y = toY }, PosB = new Position { X = by.X, Y = by.Y },
                Color = new ARGB(w.Type(name)), Duration = 1.6f
            }, null);
        }
    }

    internal class LodIvoryOrbit : Behavior
    {
        private const double Radius = 1.0, Speed = 2.5;

        private sealed class S { public float X, Y; public double Ms; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) state = s = new S { X = host.X, Y = host.Y };
            s.Ms += time.thisTickTimes;
            double t = s.Ms / 1000.0, r = Math.Min(Radius, Speed * t), a = -Speed / Radius * t;
            host.Move(s.X + (float)(Math.Cos(a) * r), s.Y + (float)(Math.Sin(a) * r));
            host.UpdateCount++;
        }
    }

    internal class LodWyvernLook : Behavior
    {
        private const int GoldFromMs = 5500;

        private sealed class S { public double Born; public double Dying = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S ?? new S();
            state = s;
            int dt = time.thisTickTimes;
            if (s.Born < 1000)
            {
                s.Born += dt;
                int step = (int)(s.Born / 200);
                host.SetPresentationStyle(step < 4 ? "SetAlt" + (step + 1) : "", time);
            }
            object o;
            if (s.Dying < 0 && host.StateStorage.TryGetValue(LodFight.PhaseKey, out o) && "dying".Equals(o)) s.Dying = 0;
            if (s.Dying < 0) return;
            s.Dying += dt;
            if (s.Dying >= GoldFromMs) host.SetPresentationStyle("SetAlt" + (5 + Math.Min(3, (int)((s.Dying - GoldFromMs) / 200))), time);
        }
    }

    internal class LodIvoryGuard : Behavior
    {
        private static readonly LodVolley Shot = new LodVolley { Id = 0, Count = 5, Gap = 25, PeriodMs = 1400 };

        private sealed class S { public double Clock; public LodFight.Run Run = new LodFight.Run(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.Owner as LairOfDraconis;
            if (e == null || w == null) return;
            var s = state as S;
            if (s == null)
            {
                state = s = new S();
                e.HpFloor = 1;
            }
            if (e.HasConditionEffect(ConditionEffects.Invincible))
            {
                s.Clock = 0;
                s.Run = new LodFight.Run();
                return;
            }
            if (e.HP < e.MaxHP * 0.4)
            {
                w.GuardDown(e);
                return;
            }
            s.Clock += time.thisTickTimes;
            LodFight.Volley(host, w, s.Run, Shot, s.Clock, time);
        }
    }

    internal class LodIvorySupport : Behavior
    {
        private readonly LodVolley[] volleys;

        public LodIvorySupport(params LodVolley[] volleys)
        {
            this.volleys = volleys;
        }

        private sealed class S { public double Ms; public LodFight.Run Run = new LodFight.Run(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null) return;
            var s = state as S ?? new S();
            state = s;
            s.Ms += time.thisTickTimes;
            if (s.Ms < 6000) return;
            double share = LodWyvern.Share(w);
            if (share <= LodWyvern.DeathBelow) return;
            foreach (var v in volleys) LodFight.Volley(host, w, s.Run, v, s.Ms - 6000, time);
        }
    }

    internal class LodMirrorWyvern : Behavior
    {
        private const string Line = "Run little hero, as fast as you can!";
        private static readonly LodVolley Stand = new LodVolley { Id = 0, PeriodMs = 600 };
        private static readonly LodVolley Wander = new LodVolley { Id = 0, Count = 3, Gap = 20, PeriodMs = 2000 };

        private sealed class S
        {
            public int Band = -1;
            public double Clock, Angle = double.NaN;
            public LodFight.Run Run = new LodFight.Run();
            public LodVolley Blast;
            public float ToX, ToY;
            public bool Said;
        }

        private static Random random => Random;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null) return;
            var s = state as S;
            if (s == null)
            {
                state = s = new S();
                host.ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                int sx = Math.Sign(host.X - LairOfDraconis.AltarX), sy = Math.Sign(host.Y - LairOfDraconis.AltarY);
                double dir = sx > 0 ? (sy > 0 ? 90 : 0) : (sy > 0 ? 180 : 270);
                s.Blast = new LodVolley { Id = 1, PeriodMs = 200, Aim = LodAim.Fixed, Angle = dir };
            }
            double share = LodWyvern.Share(w);
            int band = share > 0.6 ? 4 : share > 0.5 ? 5 : share > 0.4 ? 6 : 0;
            if (band != s.Band)
            {
                s.Band = band;
                s.Clock = 0;
                s.Run = new LodFight.Run();
                s.Angle = double.NaN;
                Pick(s);
            }
            int dt = time.thisTickTimes;
            s.Clock += dt;
            switch (band)
            {
                case 4:
                    LodFight.Volley(host, w, s.Run, Stand, s.Clock, time);
                    break;
                case 5:
                    if (s.Clock < 3000)
                    {
                        LodFight.Volley(host, w, s.Run, Stand, s.Clock, time);
                        break;
                    }
                    if (double.IsNaN(s.Angle)) s.Angle = Math.Atan2(host.Y - LairOfDraconis.AltarY, host.X - LairOfDraconis.AltarX);
                    s.Angle += 46 * Math.PI / 180 * dt / 1000.0;
                    LodFight.Toward(host, LairOfDraconis.AltarX + (float)(Math.Cos(s.Angle) * 5), LairOfDraconis.AltarY + (float)(Math.Sin(s.Angle) * 5),
                        8.0 * dt / 1000.0);
                    LodFight.Volley(host, w, s.Run, s.Blast, s.Clock, time);
                    break;
                case 6:
                    if (!s.Said && s.Clock >= 1000)
                    {
                        s.Said = true;
                        w.Say(host, w.NameOf(host), Line);
                    }
                    double dx = s.ToX - host.X, dy = s.ToY - host.Y;
                    if (dx * dx + dy * dy < 0.25) Pick(s);
                    LodFight.Toward(host, s.ToX, s.ToY, 3.0 * dt / 1000.0);
                    LodFight.Volley(host, w, s.Run, Wander, s.Clock, time);
                    break;
            }
        }

        private static void Pick(S s)
        {
            double a = random.NextDouble() * 2 * Math.PI, r = 4 + random.NextDouble() * 12;
            s.ToX = LairOfDraconis.AltarX + (float)(Math.Cos(a) * r);
            s.ToY = LairOfDraconis.AltarY + (float)(Math.Sin(a) * r);
        }
    }

    internal class LodWyvernParallel : Behavior
    {
        private sealed class S { public double Clock = -1, Next; }

        private static Random random => Random;

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.Owner as LairOfDraconis;
            if (e == null || w == null) return;
            var s = state as S ?? new S();
            state = s;
            double share = e.MaxHP > 0 ? (double)e.HP / e.MaxHP : 0;
            if (w.Second != LodDragon.Limoz || share <= 0.8 || share > 0.9)
            {
                s.Clock = -1;
                return;
            }
            if (s.Clock < 0)
            {
                s.Clock = 0;
                s.Next = 200;
            }
            s.Clock += time.thisTickTimes;
            if (s.Clock < s.Next) return;
            s.Next += 800;
            var p = host.GetNearestEntity(15, null) as Player;
            if (p == null) return;
            double a = Math.Atan2(p.Y - host.Y, p.X - host.X);
            float ox = (float)(-Math.Sin(a) * 1.8), oy = (float)(Math.Cos(a) * 1.8);
            foreach (double dir in new[] { a, a + Math.PI })
                for (int k = -1; k <= 1; k++)
                    LibraryShots.Fire(host, 11, host.X + ox * k, host.Y + oy * k, dir * 180 / Math.PI, time);
            double fan = random.Next(360);
            LibraryShots.Fire(host, 11, host.X, host.Y, fan, time, 3, 15);
            LibraryShots.Fire(host, 11, host.X, host.Y, fan + 180, time, 3, 15);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
