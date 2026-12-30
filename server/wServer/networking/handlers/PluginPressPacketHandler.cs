using wServer.networking.cliPackets;
using wServer.realm.entities;
using wServer.realm.plugins;

namespace wServer.networking.handlers
{
    internal class PluginPressPacketHandler : PacketHandlerBase<PluginPressPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.PluginPanel; }
        }

        protected override void HandlePacket(Client client, PluginPressPacket packet)
        {
            int answered = client.Player?.TickAnswered ?? 0;
            client.Manager.Logic.AddPendingAction(t => Press(client.Player, packet, answered));
        }

        private static void Press(Player player, PluginPressPacket packet, int answered)
        {
            var world = player == null ? null : player.Owner as PluginWorld;
            if (world != null) world.Press(player, packet.Device, packet.Button, answered, e => UsePortalPacketHandler.InReach(player, e, "the device"));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
