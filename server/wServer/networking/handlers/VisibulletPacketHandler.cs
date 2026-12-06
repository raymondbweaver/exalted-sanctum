using wServer.networking.cliPackets;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    class VisibulletPacketHandler : PacketHandlerBase<VisibulletPacket>
    {
        public override PacketID ID { get { return PacketID.Visibullet; } }

        protected override void HandlePacket(Client client, VisibulletPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client.Player, packet));
        }

        void Handle(Player player, VisibulletPacket packet)
        {
            var enemy = player.Owner.GetEntity(packet.EnemyId);
            if (enemy != null)
            {
                ConditionEffects? ceffects = null;
                var proj = (enemy as IProjectileOwner).Projectiles[packet.BulletId];
                if (proj != null)
                {
                    if (!player.HasConditionEffect(ConditionEffects.Invincible))
                    {
                        ceffects = proj.ConditionEffects;
                        player.ApplyConditionEffect(proj.Descriptor.Effects);
                    }
                }
            }
            player.Damage(packet.Damage, enemy, packet.ArmorPiercing);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
