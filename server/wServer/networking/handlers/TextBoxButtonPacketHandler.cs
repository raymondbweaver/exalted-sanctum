using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class TextBoxButtonPacketHandler : PacketHandlerBase<TextBoxButtonPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.TextBoxButton; }
        }

        protected override void HandlePacket(Client client, TextBoxButtonPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client.Player, packet));
        }

        private void Handle(Player player, TextBoxButtonPacket packet)
        {
            if (packet.Type == "TestTextBox")
            {
                if (packet.Button == 1)
                    player.Client.SendPacket(new TextBoxPacket
                    {
                        Button1 = "Exit Test",
                        Message =
                            "This is a continued TextBox using the new TextBox Packets, Hopefully you get the result you wanted.",
                        Title = "Testing Text Box 2",
                        Type = "Exit"
                    });
                else
                    return;
            }

            if (packet.Type == "Exit")
            {
                return;
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
