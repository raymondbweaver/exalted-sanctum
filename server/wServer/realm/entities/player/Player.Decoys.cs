using System;
using db;
using Mono.Game;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        private const ushort TricksterDecoy = 0x0715;

        private const float DecoyTilesPerSecond = 5, DecoyTiles = 8;

        private Vector2 decoyWay;
        private int decoyWayAt = Environment.TickCount - 1000;

        internal Vector2 DecoyWay()
        {
            if (unchecked(Environment.TickCount - decoyWayAt) < 50) return decoyWay;
            Position? history = TryGetHistory(100);
            var way = history == null ? new Vector2() : new Vector2(X - history.Value.X, Y - history.Value.Y);
            if (way.LengthSquared() > 0) way.Normalize();
            else
            {
                double angle = logic.Behavior.Random.NextDouble() * 2 * Math.PI;
                way = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
            }
            decoyWay = way;
            decoyWayAt = Environment.TickCount;
            return way;
        }

        internal void SpawnDecoy(string objectId, int durationMS, float speed, Item nova, int shots, float distance = 0, float angleOffset = 0)
        {
            ushort type = TricksterDecoy;
            if (objectId != null && !Manager.GameData.IdToObjectType.TryGetValue(objectId, out type))
            {
                lock (procMissing)
                    if (procMissing.Add("Decoy " + objectId))
                        procLog.WarnFormat("Decoy object \"{0}\" is not in the game data; the Trickster's decoy is used", objectId);
                type = TricksterDecoy;
            }
            float tps = (speed < 0 ? 1 : speed) * DecoyTilesPerSecond;
            if (nova == null || nova.Projectiles.Length == 0) shots = 0;
            var decoy = new Decoy(this, type, durationMS, tps, distance > 0 ? distance : DecoyTiles, angleOffset, nova, shots);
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
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
