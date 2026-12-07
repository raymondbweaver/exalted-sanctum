using System;
using wServer.networking.cliPackets;
using wServer.realm.entities;
using wServer.realm;

namespace wServer.networking.handlers
{
    internal class PlayerHitPacketHandler : PacketHandlerBase<PlayerHitPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.PlayerHit; }
        }

        Entity entity;

        protected override void HandlePacket(Client client, PlayerHitPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client, packet));
        }

        Client detect;
        private void Handle(Client client, PlayerHitPacket packet)
        {
            try
            {
                if (client.Player.Owner != null)
                {
                    Projectile proj;
                    if (!client.Player.HasConditionEffect(ConditionEffects.Invincible) || !client.Player.HasConditionEffect(ConditionEffects.Stasis) || !client.Player.Paused) { }

                    if (
                        client.Player.Owner.Projectiles.TryGetValue(
                            World.ShotKey(packet.ObjectId, packet.BulletId), out proj))
                    {
                        if (client.Player.DashUnhittable) return;
                        if (proj.WallBeforeReaching(client.Player.X, client.Player.Y)) return;
                        foreach (ConditionEffect effect in proj.Descriptor.Effects)
                        {
                            client.Player.ApplyConditionEffect(effect);
                        }
                        if (proj.Descriptor.PetStasisMS > 0) client.Player.ActivePet?.PetStasis(proj.Descriptor.PetStasisMS);
                        client.Player.Damage(proj.Damage, proj.ProjectileOwner.Self, proj.Descriptor.ArmorPiercing, proj.Descriptor);
                    }
                    else
                    if (packet.BulletId == 0)
                    {
                        var player = client.Player;
                        player.UnknownHits++;
                        player.Owner.Timers.Add(new WorldTimer(2000, (world, RealmTime) =>
                        {
                            player.UnknownHits--;
                        }));
                    }
                    if (client.Player.UnknownHits > 15)
                    {
                        client.Player.SendError("Error Code 1015! Please contact a staff member!");
                        client.Save();
                        client.Player.Owner.Timers.Add(new WorldTimer(1500, (world, RealmTime) =>
                        {
                            client.Disconnect("hit check: error 1015");
                        }));
                        client.Player.UnknownHits = 0;
                        return;
                    }

                }
            }
            catch
            {
            }
        }
    }
}
// Last modified by raymond at 9:47 PM EST December 6th, 2026
