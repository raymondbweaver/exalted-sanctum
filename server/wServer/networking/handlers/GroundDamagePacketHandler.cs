#region

using wServer.networking.cliPackets;
using wServer.realm.terrain;
using db;

#endregion

namespace wServer.networking.handlers
{
    internal class GroundDamageHandler : PacketHandlerBase<GroundDamagePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.GroundDamage; }
        }

        protected override void HandlePacket(Client client, GroundDamagePacket packet)
        {
            return;
#pragma warning disable 162
            client.Manager.Logic.AddPendingAction(t =>
            {
                if (client.Player.Paused ||
                    client.Player.HasConditionEffect(ConditionEffects.Invincible))
                    return;

                try
                {
                    if (client.Player.Owner == null) return;
                    WmapTile tile = client.Player.Owner.Map[(int)client.Player.X, (int)client.Player.Y];
                    ObjectDesc objDesc = tile.ObjType == 0 ? null : client.Manager.GameData.ObjectDescs[tile.ObjType];
                    TileDesc tileDesc = client.Manager.GameData.Tiles[tile.TileId];
                    if (tileDesc.Damaging && (objDesc == null || !objDesc.ProtectFromGroundDamage))
                    {
                        int dmg = client.Player.Random.Next(tileDesc.MinDamage, tileDesc.MaxDamage);
                        dmg = (int)client.Player.statsMgr.GetPlayerDamage(dmg, true);

                        client.Player.HP -= dmg;
                        client.Player.UpdateCount++;
                        if (client.Player.HP <= 0)
                            client.Player.Death(tileDesc.ObjectId);
                    }
                }
                catch
                {
                }
            });
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
