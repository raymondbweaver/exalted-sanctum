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
            if (acc == null || !client.BeginDbRequest(Client.DbRequest.Credits)) return;
            client.DatabaseThen(db => { db.ReadStats(acc); return acc.Credits; }, (credits, error) =>
            {
                client.EndDbRequest(Client.DbRequest.Credits);
                var player = client.Player;
                if (error != null || player == null) return;
                player.Credits = credits;
                player.UpdateCount++;
            });
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
