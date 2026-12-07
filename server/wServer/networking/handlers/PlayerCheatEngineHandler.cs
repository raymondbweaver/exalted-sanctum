using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class PlayerCheatEngineHandler : PacketHandlerBase<PlayerCheatPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.PlayerCheat; }
        }

        protected override void HandlePacket(Client client, PlayerCheatPacket packet)
        {
            client.Disconnect("PlayerCheat, which the game's client never sends");
        }
    }
}
// Last modified by raymond at 9:47 PM EST December 6th, 2026
