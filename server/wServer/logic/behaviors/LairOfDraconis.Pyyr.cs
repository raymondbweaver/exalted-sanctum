using System;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class LodWakeLook : Behavior
    {
        private readonly int plainMs;
        private readonly float period;
        private readonly int times;
        private readonly uint argb;

        public LodWakeLook(int plainMs, float period = 0, int times = 0, uint argb = 0)
        {
            this.plainMs = plainMs;
            this.period = period;
            this.times = times;
            this.argb = argb;
        }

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
                    host.SetPresentationStyle(phase == "dying" ? "" : "SetAlt2", time);
                    look.Woke = 0;
                }
                look.Phase = phase;
            }
            if (look.Woke < 0) return;
            look.Woke += time.thisTickTimes;
            if (look.Woke < plainMs) return;
            look.Woke = -1;
            host.SetPresentationStyle("", time);
            if (times > 0) LibraryShots.Flash(host, period, times, argb);
        }
    }

    internal class PyyrShard : Behavior
    {
        private sealed class Orbit
        {
            public bool OnPlayer;
            public double Angle = double.NaN, DegPerSec;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as LairOfDraconis;
            if (w == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            var o = state as Orbit;
            if (o == null)
            {
                o = new Orbit { OnPlayer = Random.Next(2) == 0 };
                o.DegPerSec = o.OnPlayer ? (25 + Random.NextDouble() * 30) * (Random.Next(2) == 0 ? 1 : -1) : 45;
                state = o;
            }
            Entity centre = o.OnPlayer ? host.GetNearestEntity(LodFight.RoomReach, null) as Player : w.CurrentDragon;
            if (centre == null || centre.Owner != w) return;
            double radius = o.OnPlayer ? 4 : 5;
            if (double.IsNaN(o.Angle)) o.Angle = Math.Atan2(host.Y - centre.Y, host.X - centre.X);
            o.Angle += o.DegPerSec * Math.PI / 180 * time.thisTickTimes / 1000.0;
            LodFight.Toward(host, centre.X + (float)(Math.Cos(o.Angle) * radius), centre.Y + (float)(Math.Sin(o.Angle) * radius),
                4.0 * time.thisTickTimes / 1000.0);
        }
    }

    internal class PyyrDiamond : Behavior
    {
        private static readonly float[] SpotX = { 9, 0, -9, 0 }, SpotY = { 0, 9, 0, -9 };
        private const double Speed = 2.7;
        private const int StopMs = 8000;
        private const double LeaveShare = 0.15;

        private readonly LodVolley[] moving, stopped;

        public PyyrDiamond(LodVolley[] moving, LodVolley[] stopped)
        {
            this.moving = moving;
            this.stopped = stopped;
        }

        private sealed class Walk
        {
            public int Spot = -1, To;
            public bool Stopped;
            public double Clock;
            public int HpAtStop;
            public readonly LodFight.Run Run = new LodFight.Run();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            var w = host.Owner as LairOfDraconis;
            if (e == null || w == null) return;
            if (!w.PyyrDiamondOn)
            {
                state = null;
                return;
            }
            var s = state as Walk;
            if (s == null)
            {
                s = new Walk { To = Random.Next(2) == 0 ? 0 : 2 };
                state = s;
                Leg(e, s);
            }
            s.Clock += time.thisTickTimes;
            var room = LairOfDraconis.DragonOf(LodDragon.Pyyr);
            if (!s.Stopped)
            {
                float tx = room.RoomX + SpotX[s.To], ty = room.RoomY + SpotY[s.To];
                double dx = tx - e.X, dy = ty - e.Y, len = Math.Sqrt(dx * dx + dy * dy);
                double step = Speed * time.thisTickTimes / 1000.0;
                if (len <= step) e.Move(tx, ty);
                else e.Move(e.X + (float)(dx / len * step), e.Y + (float)(dy / len * step));
                e.UpdateCount++;
                foreach (var v in moving) LodFight.Volley(e, w, s.Run, v, s.Clock, time);
                if (len <= step)
                {
                    s.Spot = s.To;
                    s.Stopped = true;
                    s.Clock = 0;
                    s.HpAtStop = e.HP;
                    s.Run.Slots.Clear();
                    e.ForceConditionEffect(ConditionEffectIndex.Armored, false);
                }
                return;
            }
            foreach (var v in stopped) LodFight.Volley(e, w, s.Run, v, s.Clock, time);
            if (s.Clock >= StopMs || s.HpAtStop - e.HP >= e.MaxHP * LeaveShare)
            {
                s.To = (s.Spot + (Random.Next(2) == 0 ? 1 : 3)) % 4;
                Leg(e, s);
            }
        }

        private static void Leg(Enemy e, Walk s)
        {
            s.Stopped = false;
            s.Clock = 0;
            s.Run.Slots.Clear();
            e.ForceConditionEffect(ConditionEffectIndex.Armored, true);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
