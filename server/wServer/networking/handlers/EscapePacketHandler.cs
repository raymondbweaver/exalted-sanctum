using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.networking.handlers
{
    internal class EscapePacketHandler : PacketHandlerBase<EscapePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.Escape; }
        }

        protected override void HandlePacket(Client client, EscapePacket packet)
        {
            if (client.Player == null || client.Player.Owner == null) return;
            if (client.Player.Owner is Nexus)
            {
                client.Player.SendInfo("You are already in the nexus");
                return;
            }
            if (client.Player.connecting_Paused == 1) return;
            client.Player.connecting_Paused = 1;
            if (client.Player.Owner.AllowNexus) client.Player.AcceptExit();
            client.Save();
            client.Manager.Logic.AddPromptAction(t => Handle(client.Player, packet));
        }

        private void Handle(Player player, EscapePacket packet)
        {
            if (player == null || player.Owner == null) return;
            if (!player.Owner.AllowNexus)
            {
                player.SendInfo("You cannot nexus now!");
                player.CancelTransfer();
            }
            else
            {
                player.Client.Reconnect(new ReconnectPacket
                {
                     Host = "",
                     Port = Program.Port,
                     GameId = World.NEXUS_ID,
                     Name = "Nexus",
                     Key = Empty<byte>.Array,
                });
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
