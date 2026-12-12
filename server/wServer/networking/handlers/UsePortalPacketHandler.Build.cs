using System.Collections.Generic;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler
    {
        private static readonly Dictionary<World, List<Player>> building = new Dictionary<World, List<Player>>();

        private static void GoWhenBuilt(Player player, World world)
        {
            List<Player> waiting;
            if (building.TryGetValue(world, out waiting)) { waiting.Add(player); return; }
            building[world] = waiting = new List<Player> { player };
            world.TakeOpenersModifiers(player);
            player.Manager.AddWorldAsync(world, built =>
            {
                building.Remove(world);
                foreach (var p in waiting)
                {
                    if (p.Owner == null || p.Client == null || p.Client.Player != p) continue;
                    if (built != null) { Go(p, built); continue; }
                    p.SendError("The dungeon could not be opened, try again.");
                    p.CancelTransfer();
                }
            });
        }
    }
}
// Last modified by raymond at 1:04 AM EST December 12th, 2026
