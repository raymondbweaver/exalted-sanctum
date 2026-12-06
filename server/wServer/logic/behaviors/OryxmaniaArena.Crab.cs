using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal class RaverSkulls : Behavior
    {
        private const int CycleMs = 1000, SecondMs = 400;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int before = (int)state, now = before + time.thisTickTimes;
            state = now;
            if (before == 0 || before % CycleMs > now % CycleMs || (before % CycleMs < SecondMs && now % CycleMs >= SecondMs))
                Fire(host, time);
        }

        private static void Fire(Entity host, RealmTime time)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(11);
            if (desc == null || host.Owner == null) return;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            double first = Random.NextDouble() * Math.PI / 2, gap = Math.PI / 2;
            ShotStart.Fire(host, desc, pos =>
            {
                byte id = 0;
                for (int i = 0; i < 4; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(first + gap * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) id = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = id,
                    OwnerId = host.Id,
                    Position = pos,
                    Angle = (float)first,
                    Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType,
                    AngleIncrement = (float)gap,
                    NumShots = 4
                }, null);
            });
        }
    }

    internal class RaverDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var host = e.Host;
                if (host.Owner is OryxmaniaArenaWorld) OryxmaniaRumble.Place(host.Owner, "Realm Portal", host.X, host.Y);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
