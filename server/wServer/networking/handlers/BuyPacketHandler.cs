using wServer.networking.cliPackets;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.networking.handlers
{
    internal class BuyPacketHandler : PacketHandlerBase<BuyPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.Buy; }
        }

        protected override void HandlePacket(Client client, BuyPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => { var player = client.Player; if (player != null) player.WhenIdle(() => Handle(player, packet.ObjectId)); });
        }

        private void Handle(Player player, int objId)
        {
            if (player.Owner == null) return;

            var vault = player.Owner as Vault;
            if (vault != null && player.Owner.GetEntity(objId) is Vault.VaultStorage)
            {
                vault.AddStorage(player);
                return;
            }
            if (vault != null && player.Owner.GetEntity(objId) is Vault.ForgeStorage)
            {
                vault.AddForgeStorage(player);
                return;
            }
            if (vault != null && player.Owner.GetEntity(objId) is Vault.PotionStorage)
            {
                vault.AddPotionStorage(player);
                return;
            }

            var obj = player.Owner.GetEntity(objId) as SellableObject;
            if (obj != null && obj.Dist(player) <= 2)
                obj.Buy(player);
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
