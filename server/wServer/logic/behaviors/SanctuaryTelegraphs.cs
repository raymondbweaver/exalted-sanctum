using System;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class BirthEffect : Behavior
    {
        private readonly EffectType type;
        private readonly float x, y;

        public BirthEffect(EffectType type, double x, double y = 0)
        {
            this.type = type;
            this.x = (float)x;
            this.y = (float)y;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            BirthEffects.Send(host, new ShowEffectPacket { EffectType = type, PosA = new Position { X = x, Y = y } });
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class BeisaBombs : Behavior
    {
        private readonly Cooldown coolDown;
        private const int Flight = 1130, Life = 1400;
        private static readonly int[] Out = { 7, 12, 17 };

        private sealed class Track { public int Cool; public float X, Y; public double Heading = double.NaN; }

        public BeisaBombs(Cooldown coolDown)
        {
            this.coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Track { X = host.X, Y = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Track ?? new Track { X = host.X, Y = host.Y };
            double dx = host.X - s.X, dy = host.Y - s.Y;
            if (dx * dx + dy * dy > 0.0001) s.Heading = Math.Atan2(dy, dx);
            s.X = host.X; s.Y = host.Y;
            s.Cool -= time.thisTickTimes;
            if (s.Cool <= 0 && host.Owner != null && !host.HasConditionEffect(ConditionEffects.Stunned))
            {
                double aim = s.Heading;
                if (double.IsNaN(aim))
                {
                    var p = host.GetNearestEntity(30, true);
                    if (p == null) { state = s; return; }
                    aim = Math.Atan2(p.Y - host.Y, p.X - host.X);
                }
                foreach (int side in new[] { -1, 1 })
                    foreach (int r in Out)
                        Throw(host, aim + side * 15 * Math.PI / 180, r);
                s.Cool = coolDown.Next(Random);
            }
            state = s;
        }

        private static void Throw(Entity host, double angle, double dist)
        {
            var w = host.Owner;
            float tx = host.X + (float)(dist * Math.Cos(angle)), ty = host.Y + (float)(dist * Math.Sin(angle));
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall,
                TargetId = host.Id,
                PosA = new Position { X = tx, Y = ty },
                PosB = new Position { X = host.X, Y = host.Y },
                Color = new ARGB(0x00006dea),
                Duration = 1.2f
            }, null);
            var mark = SanctuaryBeams.Place(w, "O3B P3A1 Telegraph", tx, ty);
            BirthEffects.Attach(mark, new ShowEffectPacket { EffectType = EffectType.CircleTelegraph, PosA = new Position { X = 1.2f, Y = 1.125f } });
            w.Timers.Add(new WorldTimer(Flight, (world, t) =>
            {
                if (world == null || world.Players == null || host.Owner == null) return;
                SanctuaryBlast.Burst(world, new Position { X = tx, Y = ty }, 2.2f, 180, ConditionEffectIndex.Nothing, 0, host);
            }));
            w.Timers.Add(new WorldTimer(Life, (world, t) => { if (world != null && mark != null && mark.Owner != null) world.LeaveWorld(mark); }));
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
