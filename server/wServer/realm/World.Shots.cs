using System;
using System.Collections.Generic;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm
{
    public abstract partial class World
    {
        public const float ShotRadius = 30.5f;

        private void BroadcastShot(MultiShootPacket ms, Player exclude)
        {
            TickProfile.Volleys++;
            Entity owner = null;
            float reach = -1; int life = 0;
            float sx = ms.Position.X, sy = ms.Position.Y;
            foreach (var i in Players)
            {
                var p = i.Value;
                if (p == exclude) continue;
                float dx = p.X - sx, dy = p.Y - sy, d2 = dx * dx + dy * dy;
                if (d2 > ShotRadius * ShotRadius)
                {
                    if (seenEverywhere.Count == 0 || this is wServer.realm.worlds.GameWorld) { TickProfile.VolleysFar++; continue; }
                    if (owner == null) owner = GetEntity(ms.OwnerId);
                    if (owner == null || !seenEverywhere.Contains(owner)) { TickProfile.VolleysFar++; continue; }
                }
                if (owner == null) owner = GetEntity(ms.OwnerId);
                if (owner != null && !p.HasOnClient(owner))
                {
                    if (reach < 0) reach = Reach(owner, ms.BulletType, out life);
                    if ((float)Math.Sqrt(d2) - reach <= p.SightRadiusNow + 1 && p.MayBringForShot(owner)) p.BringForShot(owner, life, reach);
                }
                p.Client.SendPacket(ms);
                TickProfile.VolleysSent++;
            }
        }

        public const float AllyShotRadius = 25f;

        public void BroadcastNear(Packet pkt, float x, float y)
        {
            foreach (var i in Players)
                if (MathsUtils.DistSqr(i.Value.X, i.Value.Y, x, y) <= AllyShotRadius * AllyShotRadius)
                    i.Value.Client.SendPacket(pkt);
        }

        public void BroadcastNear(IEnumerable<Packet> pkts, float x, float y)
        {
            foreach (var i in Players)
                if (MathsUtils.DistSqr(i.Value.X, i.Value.Y, x, y) <= AllyShotRadius * AllyShotRadius)
                    i.Value.Client.SendPackets(pkts);
        }

        private static float Reach(Entity owner, byte bulletType, out int lifetimeMs)
        {
            var desc = owner.ObjectDesc?.ProjectileById(bulletType);
            lifetimeMs = desc != null ? desc.LifetimeMS : 2000;
            if (desc == null) return ExtendedSightRadius;
            float speed = Math.Max(desc.Speed, desc.Acceleration != 0 ? desc.SpeedClamp : 0);
            return speed * desc.LifetimeMS / 10000f + Math.Abs(desc.Amplitude) + Math.Abs(desc.Magnitude) + desc.LaserDistance;
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
