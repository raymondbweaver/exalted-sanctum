using System;
using db;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        private const ushort TricksterDecoy = 0x0715;

        internal void SpawnDecoy(string objectId, int durationMS, float speed, Item nova, int shots)
        {
            ushort type = TricksterDecoy;
            if (objectId != null && !Manager.GameData.IdToObjectType.TryGetValue(objectId, out type))
            {
                lock (procMissing)
                    if (procMissing.Add("Decoy " + objectId))
                        procLog.WarnFormat("Decoy object \"{0}\" is not in the game data; the Trickster's decoy is used", objectId);
                type = TricksterDecoy;
            }
            float tps = (speed < 0 ? 1 : speed) * statsMgr.GetSpeed();
            if (nova == null || nova.Projectiles.Length == 0) shots = 0;
            var decoy = new Decoy(this, type, durationMS, tps, nova, shots);
            decoy.Move(X, Y);
            Owner.EnterWorld(decoy);
        }

        internal void DecoyNova(RealmTime time, Item nova, Position at, int shots)
        {
            ProjectileDesc desc = nova.Projectiles[0];
            double step = Math.PI * 2 / shots;
            var batch = new Packet[shots];
            for (int i = 0; i < shots; i++)
            {
                projectileId = (byte)(224 + abilityShotCounter++ % 32);
                Projectile proj = CreateProjectile(desc, nova.ObjectType,
                    (int)statsMgr.GetAttackDamage(desc.MinDamage, desc.MaxDamage), time.tickTimes, at, (float)(i * step));
                Owner.EnterWorld(proj);
                fames.Shoot(proj);
                batch[i] = new ShootPacket
                {
                    BulletId = proj.ProjectileId,
                    OwnerId = Id,
                    ContainerType = nova.ObjectType,
                    Position = at,
                    Angle = proj.Angle,
                    Damage = (short)proj.Damage
                };
            }
            BroadcastSync(batch, p => this.Dist(p) < 25);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
