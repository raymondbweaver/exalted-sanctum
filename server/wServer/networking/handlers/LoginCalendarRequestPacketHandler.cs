using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class LoginCalendarRequestPacketHandler : PacketHandlerBase<LoginCalendarRequestPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.LoginCalendarRequest; }
        }

        protected override void HandlePacket(Client client, LoginCalendarRequestPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                if (packet.Action == LoginCalendarRequestPacket.Fetch) player.FetchLoginCalendar();
                else player.ClaimLoginCalendar(packet.Action == LoginCalendarRequestPacket.ClaimAll ? 0 : packet.Day);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
