using System.Collections.Generic;
using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class ManorCommand : Command
    {
        public ManorCommand() : base("manor", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var manor = int.TryParse((args ?? "").Trim(), out seed) ? new Manor(seed) : new Manor();
            CastleCommand.Go(player, player.Manager.AddWorld(manor));
            return true;
        }
    }

    internal class ManorLidsCommand : Command
    {
        public ManorLidsCommand() : base("manorlids", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.SendInfo("MANORLIDS " + wServer.logic.behaviors.CoffinCreature.Held() + " held");
            return true;
        }
    }

    internal class ManorInfoCommand : Command
    {
        public ManorInfoCommand() : base("manorinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var manor = player.Owner as Manor;
            if (manor == null || manor.Layout == null)
            {
                player.SendError("Not in a Manor of the Immortals.");
                return false;
            }
            var s = manor.Layout;
            var b = new StringBuilder("MANOR");
            b.AppendFormat(" rooms={0} hallways={1} way={2} branches={3} fork={4} treasure={5}", s.Rooms, s.Hallways, s.RouteRooms,
                string.Join("/", s.BranchDepths), s.Fork ? 1 : 0, s.Treasure ? s.TreasureX + "," + s.TreasureY : "none");
            b.AppendFormat(" spawn={0},{1} boss={2},{3} bossentry={4} shelves={5} bookcases={6} coffindeux={7}", s.SpawnX, s.SpawnY, s.BossX, s.BossY,
                s.BossEntry, string.Join(";", s.SecretWalls.Select(p => p[0] + "," + p[1])), s.Boxes, s.CoffinDeuxes);
            var alive = new SortedDictionary<string, int>();
            foreach (var e in manor.Enemies.Values)
            {
                if (e.ObjectDesc == null || e.ObjectDesc.ObjectId == ManorMapGenerator.Secret) continue;
                int n;
                alive.TryGetValue(e.ObjectDesc.ObjectId, out n);
                alive[e.ObjectDesc.ObjectId] = n + 1;
            }
            b.AppendFormat(" alive={0} ({1})", manor.EnemiesAlive(), string.Join(", ", alive.Select(kv => kv.Value + " " + kv.Key)));
            player.SendInfo(b.ToString());
            if ((args ?? "").Trim() == "rooms")
                for (int i = 0; i < s.RoomNames.Count; i += 10)
                    player.SendInfo("ROOMS " + string.Join(" ", Enumerable.Range(i, System.Math.Min(10, s.RoomNames.Count - i))
                        .Select(k => s.RoomNames[k] + "@" + s.RoomSpots[k][0] + "," + s.RoomSpots[k][1])));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
