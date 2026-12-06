using wServer.networking.cliPackets;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class CheckCreditsPacketHandler : PacketHandlerBase<CheckCreditsPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.CheckCredits; }
        }

        protected override void HandlePacket(Client client, CheckCreditsPacket packet)
        {
            var acc = client.Account;
            if (acc == null) return;
            client.DatabaseThen(db => { db.ReadStats(acc); return acc.Credits; }, (credits, error) =>
            {
                var player = client.Player;
                if (error != null || player == null) return;
                player.Credits = credits;
                player.UpdateCount++;
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
