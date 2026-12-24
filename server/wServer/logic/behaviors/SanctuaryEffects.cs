using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal class MeteorFall : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Meteor,
                TargetId = host.Id,
                PosA = new Position { X = 0.6f, Y = 1f },
                Color = new ARGB(0xffffffff)
            }, null);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class PlanetOrbit : Behavior
    {
        private readonly double radius, speed;

        public PlanetOrbit(double radius, double speed)
        {
            this.radius = radius;
            this.speed = speed;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            float rx, ry;
            SanctuaryRooms.Centre(host.Owner, SanctuaryRoom.Oryx, out rx, out ry);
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

    internal class RoomOverlay : Behavior
    {
        private readonly int delayMs, durationMs, percent;
        private readonly uint rgb;

        public RoomOverlay(int delayMs, int durationMs, uint rgb, int percent)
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
                foreach (var p in SanctuaryRooms.PlayersIn(world, SanctuaryRoom.Oryx).ToList())
                    p.Client.SendPacket(pkt);
            }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
