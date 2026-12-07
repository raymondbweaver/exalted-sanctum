using System;
using log4net;
using wServer.networking.cliPackets;
using wServer.realm.entities;
using wServer.realm;

namespace wServer.networking.handlers
{
    internal class TextInputResultPacketHandler : PacketHandlerBase<TextInputResultPacket>
    {
        private static ILog log = LogManager.GetLogger(typeof(TextInputResultPacketHandler));

        public override PacketID ID
        {
            get { return PacketID.TextInputResult; }
        }

        protected override void HandlePacket(Client client, TextInputResultPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client.Player, t, packet.Success, packet.Action, packet.Input));
        }

        private void Handle(Player player, RealmTime time, bool success, string action, string input)
        {
            if (player == null || player.Owner == null) return;
            if (action == "sendCommand")
            {
                player.Manager.Commands.Execute(player, time, input);
                return;
            }
            player.SendError("Invalid action");
        }
    }
}
// Last modified by raymond at 9:47 PM EST December 6th, 2026
