#region
using System;
using ExaltedSanctum.Protocol;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

#endregion

namespace wServer.networking.handlers
{
    internal class PlayerShootPacketHandler : PacketHandlerBase<PlayerShootPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.PlayerShoot; }
        }

        protected override void HandlePacket(Client client, PlayerShootPacket packet)
        {
            int received = (int)Environment.TickCount64, arrivedMs = LogicTicker.ServerMs;
            int shot = ++client.ShotsReceived;
            if (!packet.Position.Finite || !Position.Number(packet.Angle))
            {
                client.Disconnect("shot from " + packet.Position + " at angle " + packet.Angle);
                return;
            }
            client.Manager.Logic.AddPendingAction(work, client, packet, ((long)received << 32) | (uint)arrivedMs, shot, PendingPriority.Networking);
        }

        private readonly LogicTicker.LogicWork work;
        public PlayerShootPacketHandler() { work = (t, c, p, n, m) => Shoot(t, (Client)c, (PlayerShootPacket)p, (int)(n >> 32), (int)n, m); }

        private static void Shoot(RealmTime t, Client client, PlayerShootPacket packet, int received, int arrivedMs, int shot)
        {
            Player player = client.Player;
            if (player == null || player.Owner == null) return;
            if (player.HasConditionEffect(ConditionEffects.Stunned) || player.HasConditionEffect(ConditionEffects.Petrified)) return;
            if (player.Paused) return;
            player.UpdateCount++;
            Item item;
            if (!player.Manager.GameData.Items.TryGetValue(packet.ContainerType, out item) || item.Projectiles.Length == 0)
            {
                player.RefuseShot("not a weapon (0x" + packet.ContainerType.ToString("x") + ")");
                return;
            }
            if (player.SlotTypes[0] != item.SlotType)
            {
                player.SendError("This cheating attempt has beed logged and a message was sent to all online admins.");
                client.Disconnect("shot with an item not allowed in that slot");
                foreach (Player x in player.Owner.Players.Values)
                    if (x.Client.Account.Rank > 5)
                        x.SendInfo(String.Format("Player {0} is shooting with a weapon that doesnt match the class slot type.", player.Name));
                return;
            }
            if (player.Inventory[0] == null || player.Inventory[0].ObjectType != packet.ContainerType)
            {
                player.RefuseShot(item.ObjectId + " is not the equipped weapon");
                return;
            }
            Item worn = item;
            item = player.ShotWeapon(item);
            if (packet.BulletId > 127)
            {
                player.RefuseShot("bullet id " + packet.BulletId);
                return;
            }
            ShotBudget budget = item.Budget;
            ProjectileDesc prjDesc = item.ProjectileOfKind(packet.Kind);
            if (packet.Kind >= budget.Fired.Length || !budget.Fired[packet.Kind] || prjDesc == null)
            {
                player.RefuseShot(item.ObjectId + " has no kind " + packet.Kind, true, packet.BulletId);
                return;
            }
            double dx = packet.Position.X - player.X, dy = packet.Position.Y - player.Y;
            if (dx * dx + dy * dy > Math.Pow(budget.MaxOffset[packet.Kind] + player.ShotStartSlack(arrivedMs), 2))
            {
                player.RefuseShot(String.Format("{0} kind {1} started {2:0.0} tiles away", item.ObjectId, packet.Kind, Math.Sqrt(dx * dx + dy * dy)), false, packet.BulletId);
                return;
            }
            if (!player.TakeShot(item, packet.Kind, received))
            {
                player.RefuseShot(String.Format("{0} kind {1} over its rate of fire", item.ObjectId, packet.Kind), true, packet.BulletId);
                return;
            }
            var data = player.Inventory.Data[0];

            Projectile prj = player.PlayerShootProjectile(packet.BulletId, prjDesc, item.ObjectType, t.tickTimes, packet.Position, packet.Angle,
                ShotRoll.Roll(client.ShotSeed, shot, prjDesc.MinDamage, prjDesc.MaxDamage), data, 0);
            player.Owner.EnterWorld(prj);

            ushort allyContainer;
            byte allyKind;
            player.AllyShotOf(worn, packet.Kind, out allyContainer, out allyKind);
            player.BroadcastSync(new AllyShootPacket
            {
                OwnerId = player.Id,
                Angle = packet.Angle,
                ContainerType = allyContainer,
                BulletId = packet.BulletId,
                Kind = allyKind,
                Position = packet.Position,
            }, p => p != player && player.Dist(p) < 25);
            player.FameCounter.Shoot(prj);
            player.ShootProcs(t, packet.Time, packet.Position, packet.Angle);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
