using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class LodFeargusRam : Behavior
    {
        private const double OrbitDegreesPerSecond = 180;
        private const double ChargeSpeed = 4;
        private const double BurstRange = 2.6;

        private static readonly LodVolley Black = new LodVolley { Id = 2, PeriodMs = 400, If = w => w.Third == null };
        private static readonly LodVolley Sick = new LodVolley { Id = 1, PeriodMs = 400, If = w => w.Third == LodDragon.Limoz };

        private sealed class Ram
        {
            public double Ms, Angle = double.NaN, Radius, OrbitMs, ChargeMs, Dx, Dy, BurstAt = -1;
            public bool Charging;
            public readonly LodFight.Run Run = new LodFight.Run();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null) return;
            var r = state as Ram;
            if (r == null)
            {
                r = new Ram
                {
                    Radius = 1.2 + Random.NextDouble() * 1.8,
                    OrbitMs = 4400 + Random.NextDouble() * 800,
                    ChargeMs = 2200 + Random.NextDouble() * 400
                };
                state = r;
            }
            int dt = time.thisTickTimes;
            r.Ms += dt;
            LodFight.Volley(host, w, r.Run, Black, r.Ms, time);
            if (!r.Charging)
            {
                var f = w.CurrentDragon;
                float cx = f != null ? f.X : host.X, cy = f != null ? f.Y : host.Y;
                if (double.IsNaN(r.Angle)) r.Angle = Random.NextDouble() * 2 * Math.PI;
                r.Angle -= OrbitDegreesPerSecond * Math.PI / 180 * dt / 1000.0;
                LodFight.Toward(host, cx + (float)(Math.Cos(r.Angle) * r.Radius), cy + (float)(Math.Sin(r.Angle) * r.Radius), 8.0 * dt / 1000);
                if (r.Ms < r.OrbitMs) return;
                r.Charging = true;
                var p = host.GetNearestEntity(LodFight.RoomReach, null) as Player;
                double a = p != null ? Math.Atan2(p.Y - host.Y, p.X - host.X) : r.Angle;
                r.Dx = Math.Cos(a);
                r.Dy = Math.Sin(a);
            }
            double step = ChargeSpeed * dt / 1000;
            host.ValidateAndMove(host.X + (float)(r.Dx * step), host.Y + (float)(r.Dy * step));
            host.UpdateCount++;
            LodFight.Volley(host, w, r.Run, Sick, r.Ms, time);
            if (w.Third == LodDragon.Nikao) w.FeargusFrost(host.X, host.Y);
            if (r.BurstAt < 0 && w.Third == LodDragon.Pyyr)
            {
                var p = host.GetNearestEntity(BurstRange, null) as Player;
                if (p != null)
                {
                    r.BurstAt = r.Ms;
                    LibraryShots.Fire(host, 0, host.X, host.Y, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, time, 6, 60);
                }
            }
            if (r.BurstAt >= 0 && r.Ms >= r.BurstAt + 200 || r.Ms >= r.OrbitMs + r.ChargeMs) w.Remove(host);
        }
    }

    internal class LodFeargusShade : Behavior
    {
        private readonly double way;

        public LodFeargusShade(double way)
        {
            this.way = way;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            double ms = (state is double ? (double)state : 0) + time.thisTickTimes;
            state = ms;
            var room = LairOfDraconis.DragonOf(LodDragon.Feargus);
            double radius = Math.Min(5, 2.5 * ms / 1000);
            double angle = (way + (ms > 2000 ? 45 * (ms - 2000) / 1000 : 0)) * Math.PI / 180;
            host.Move(room.RoomX + (float)(Math.Cos(angle) * radius), room.RoomY + (float)(Math.Sin(angle) * radius));
            host.UpdateCount++;
        }
    }

    internal class LodFeargusShard : Behavior
    {
        private const double Speed = 5.65;
        private readonly LodVolley[] volleys;

        public LodFeargusShard(LodVolley[] volleys)
        {
            this.volleys = volleys;
        }

        private sealed class Shard
        {
            public double Ms, Angle = double.NaN;
            public int Leg = -1;
            public readonly LodFight.Run Run = new LodFight.Run();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null || host.HasConditionEffect(ConditionEffects.Invincible)) return;
            var s = state as Shard ?? new Shard();
            state = s;
            int dt = time.thisTickTimes;
            s.Ms += dt;
            foreach (var v in volleys) LodFight.Volley(host, w, s.Run, v, s.Ms, time);
            double local = s.Ms % 11000;
            int leg = local < 4000 ? 0 : local < 7000 ? 1 : 2;
            if (leg != s.Leg)
            {
                s.Leg = leg;
                s.Angle = double.NaN;
            }
            double step = Speed * dt / 1000;
            var room = LairOfDraconis.DragonOf(LodDragon.Feargus);
            var p = host.GetNearestEntity(LodFight.RoomReach, null) as Player;
            float cx = room.RoomX, cy = room.RoomY;
            double radius = 8.75;
            if (leg == 1)
            {
                if (p != null) LodFight.Toward(host, p.X, p.Y, step);
                return;
            }
            if (leg == 2)
            {
                if (p == null) return;
                cx = p.X;
                cy = p.Y;
                radius = 4;
            }
            if (double.IsNaN(s.Angle)) s.Angle = Math.Atan2(host.Y - cy, host.X - cx);
            s.Angle += step / radius;
            LodFight.Toward(host, cx + (float)(Math.Cos(s.Angle) * radius), cy + (float)(Math.Sin(s.Angle) * radius), Math.Max(step * 2, 0.5));
        }
    }

    internal class LodFeargusWind : Behavior
    {
        private readonly LodDragon? first;
        private readonly double angle;
        private readonly bool alongX;

        public LodFeargusWind(LodDragon? first, double angle, bool alongX)
        {
            this.first = first;
            this.angle = angle;
            this.alongX = alongX;
        }

        private sealed class Gust { public double Ms; public long Slot = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null || !w.FeargusWindOn || w.First != first)
            {
                state = null;
                return;
            }
            var g = state as Gust ?? new Gust();
            state = g;
            long slot = (long)(g.Ms / 400);
            g.Ms += time.thisTickTimes;
            if (slot == g.Slot) return;
            g.Slot = slot;
            int off = Random.Next(23) - 11;
            LibraryShots.Fire(host, 1, host.X + (alongX ? off : 0), host.Y + (alongX ? 0 : off), angle, time);
        }
    }

    internal class LodFeargusLook : Behavior
    {
        private sealed class Look { public string Phase; public double Woke = -1; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var look = state as Look;
            if (look == null)
            {
                state = look = new Look();
                host.SetPresentationStyle("SetAlt1", time);
            }
            object o;
            host.StateStorage.TryGetValue(LodFight.PhaseKey, out o);
            var phase = o as string;
            if (phase != look.Phase)
            {
                if (look.Phase == "dormant")
                {
                    host.SetPresentationStyle(phase == "dying" ? "" : "SetAlt8", time);
                    Flash(host, 0.5f, 6);
                    look.Woke = 0;
                }
                else if (phase == "t12") Flash(host, 1, 3);
                else if (phase == "t34")
                {
                    var first = (host.Owner as LairOfDraconis)?.First;
                    Flash(host, 1, 5, first == LodDragon.Pyyr ? 0xFF0000u : first == LodDragon.Nikao ? 0x0000FFu : first == LodDragon.Limoz ? 0x00FF00u : 0xFFFFFFu);
                }
                look.Phase = phase;
            }
            if (look.Woke < 0) return;
            look.Woke += time.thisTickTimes;
            if (look.Woke < 1410) return;
            look.Woke = -1;
            if (phase != "p3") host.SetPresentationStyle("", time);
        }

        internal static void Flash(Entity host, float period, int times, uint colour = 0xFFFFFF)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = host.Id, PosA = new Position { X = period, Y = times }, Color = new ARGB(colour)
            }, null);
        }
    }

    internal class LodFeargusDeathWalk : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null || !w.FeargusDying) return;
            var room = LairOfDraconis.DragonOf(LodDragon.Feargus);
            LodFight.Toward(host, room.RoomX, room.RoomY, 6.3 * time.thisTickTimes / 1000);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
