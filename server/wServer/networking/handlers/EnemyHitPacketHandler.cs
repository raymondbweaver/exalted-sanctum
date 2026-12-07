using wServer.networking.cliPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class EnemyHitPacketHandler : PacketHandlerBase<EnemyHitPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.EnemyHit; }
        }

        protected override void HandlePacket(Client client, EnemyHitPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
                Handle(client.Player, t, packet.TargetId, packet.BulletId, packet.Killed, packet.Damage));
        }

        private void Handle(Player player, RealmTime time, int targetId, byte bulletId, bool killed, int damage)
        {
            if (player.Owner == null) return;
            Entity entity = player.Owner.GetEntity(targetId);
            if (entity != null)
            {
                Projectile prj = (player as IProjectileOwner).Projectiles[bulletId];
                if (prj == null) { player.ResendHp(entity); return; }
                if (prj.HasHit(entity)) return;
                if (prj.Spent) { player.ResendHp(entity); return; }
                int serverDamage = prj.Damage;
                float reach = (float)prj.Path.Reach + 8f;
                reach += prj.Descriptor.LaserDistance + 0.5f * prj.Descriptor.CollisionMult * (entity.ObjectDesc != null ? entity.ObjectDesc.HitboxScale : 1f);
                if (player.Dist(entity) > reach) { player.ResendHp(entity); return; }
                if (prj.BlockedBefore(entity.X, entity.Y)) { player.ResendHp(entity); return; }
                prj.Damage = 0;
                if (entity is Wall || (entity as StaticObject)?.Shootable == true)
                    prj.Damage = serverDamage;
                prj.ForceHit(entity, time);
                if (prj.Descriptor.MultiHit) prj.Damage = serverDamage;
                var enemy = entity as Enemy;
                if (enemy != null)
                {
                    float lsFlat, lsPerc;
                    player.LethalStrike(prj, out lsFlat, out lsPerc);
                    enemy.Damage(player, time, serverDamage, prj.Descriptor.ArmorPiercing, prj.Descriptor, prj, System.Array.Empty<ConditionEffect>(), 0,
                        lsFlat, lsPerc);
                    player.EnemyHitProcs(time, enemy, prj);
                }
            }
        }
    }
}
// Last modified by raymond at 9:47 PM EST December 6th, 2026
