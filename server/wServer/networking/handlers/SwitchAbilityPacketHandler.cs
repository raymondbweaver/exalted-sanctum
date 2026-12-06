using wServer.networking.cliPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class SwitchAbilityPacketHandler : PacketHandlerBase<SwitchAbilityPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.SwitchAbility; }
        }

        protected override void HandlePacket(Client client, SwitchAbilityPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                if (client.Player?.Owner != null) client.Player.SwitchAbility(t, packet.Position);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
